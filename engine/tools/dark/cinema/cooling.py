"""Optional offline pacing. Leave the driver's power and thermal policy alone."""
import atexit
import ctypes as ct
import os
from pathlib import Path
import shutil
import subprocess as sp
import time
from functools import lru_cache


@lru_cache(maxsize=1)
def reader():
    # Read-only handle. On hosts without the legacy query (or without this
    # particular driver layout), keep using the command line utility.
    try:
        if os.name!='nt':return None
        handle=ct.c_void_p()
        lib=ct.CDLL(str(Path(os.environ['SystemRoot'])/'System32/nvml.dll'))
        fn=lib.nvmlDeviceGetTemperature
        fn.argtypes=(ct.c_void_p,ct.c_uint,ct.POINTER(ct.c_uint))
        if lib.nvmlInit_v2():return None
        atexit.register(lib.nvmlShutdown)
        if lib.nvmlDeviceGetHandleByIndex_v2(0,ct.byref(handle)):return None
        def query():
            temp=ct.c_uint()
            if fn(handle,0,ct.byref(temp)):raise OSError('No temperature reading')
            return int(temp.value)
        query()
        return query
    except (OSError,AttributeError,KeyError):
        return None


class Pacing:
    def __init__(self,width=0):
        self.limit=int(os.environ.get('SOL_CAPTURE_TEMP_C','0'))
        self.sensor=reader() if self.limit else None
        self.exe=shutil.which('nvidia-smi') if self.limit else None
        if self.limit and (not (self.sensor or self.exe) or not 60<=self.limit<=85):
            raise RuntimeError('Thermal pacing needs a sensor and a target of 60 to 85 C')
        self.width=width
        self.next=self.last=self.rest=self.delay=0.
        self.gap_scale=1.
        self.checks=self.holds=self.peak=self.latest=0
        self.settles=0;self.settleTime=0.

    def temperature(self):
        # A power-state transition can transiently return zero with status
        # SUCCESS. Hold submissions until a fresh reading arrives. Never let a
        # missing value, or the last good value, authorise another exposure.
        for attempt in range(7):
            try:
                if self.sensor and (not self.exe or not attempt%2):
                    value=self.sensor()
                else:
                    raw=sp.check_output([self.exe,'--id=0','--query-gpu=temperature.gpu',
                                        '--format=csv,noheader,nounits'],creationflags=getattr(sp,'CREATE_NO_WINDOW',0),
                                        timeout=3)
                    value=int(raw.strip())
                if 0<value<115:break
            except (OSError,ValueError,sp.SubprocessError):
                pass
            time.sleep(.18*(attempt+1))
        else:raise RuntimeError('Missing GPU temperature after seven reads')
        self.checks+=1
        self.peak=max(value,self.peak)
        self.latest=value
        return value

    def gate(self,start=False):
        if not self.limit:return
        now=time.monotonic()
        if now>=self.next:
            sample=self.temperature()
            cutoff=self.limit-4 if start else self.limit
            # The colour pass shares the host with a separately paced camera.
            # Yield to the camera until its next safe gap. A single queued
            # colour transform is only dispatched below the existing limit.
            if (not self.width and os.environ.get('SOL_COLOUR_COOPERATIVE')=='1'
                    and sample>=cutoff):
                t0=time.monotonic()
                self.holds+=1
                while sample>=cutoff:
                    if time.monotonic()-t0>75:raise RuntimeError('GPU not cooling for colour')
                    # Long GPU exposures can leave a short gap for the
                    # on-board grade. Sample near the edge with NVML, keeping
                    # the lower command-line cadence on hosts without it.
                    time.sleep(.062 if self.sensor and sample<=cutoff+1 else .161)
                    sample=self.temperature()
                self.rest+=time.monotonic()-t0
            # Short heat spikes after a transfer can clear while the next
            # command is still being prepared. Read again before scheduling
            # a long cooldown. Never submit a frame at/above the cutoff.
            # Longer or hotter spikes keep the full hysteresis below.
            if (not start and os.environ.get('SOL_RECORD_SETTLE')=='1'
                    and cutoff<=sample<=cutoff+1):
                t0=time.monotonic()
                self.settles+=1
                while cutoff<=sample<=cutoff+1 and time.monotonic()-t0<1.725:
                    time.sleep(.163)
                    sample=self.temperature()
                self.settleTime+=time.monotonic()-t0
                if self.width and sample<cutoff:
                    self.gap_scale=min(3.65,self.gap_scale*1.069)
            if sample>=cutoff:
                begin=time.monotonic()
                self.holds+=1
                self.gap_scale=min(3.65,self.gap_scale*1.15)
                while sample>self.limit-6:
                    time.sleep(.32)
                    sample=self.temperature()
                    elapsed=time.monotonic()-begin
                    if elapsed>=14 and sample<=self.limit-3:break
                    if elapsed>=75:raise RuntimeError('GPU not cooling between exposures')
                self.rest+=time.monotonic()-begin
            elif self.gap_scale>1 and sample<self.limit-4:
                self.gap_scale=max(1.,self.gap_scale*.981)
            self.next=time.monotonic()+(.085 if self.sensor else .78)
        if self.width and not start:
            # Control the supply of subframes before the device gets hot.
            # Do not let a backlog induce a burst after cooling.
            base=.075 if self.width>=3200 else (.043 if self.width>=1800 else .022)
            target=base*max(self.gap_scale,1+.134*max(0,self.latest-self.limit+8))
            gap=self.last+target-time.monotonic()
            if gap>0:
                self.delay+=gap
                time.sleep(gap)
        self.last=time.monotonic()

    def report(self):
        return dict(limit_C=self.limit, sensor_reads=self.checks, holds=self.holds,
                    settle_count=self.settles,settle_s=round(self.settleTime,3),
                    seconds=round(self.rest,3), max_sampled_C=self.peak, gap_s=round(self.delay,3),
                    final_gap_scale=round(self.gap_scale,4),sensor='NVML' if self.sensor else 'nvidia-smi' if self.limit else 'disabled')
