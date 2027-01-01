"""Build a one-shot Unity photometric pass for The Far Shore.

Run in a closed editor project, with no concurrent asset edits. The only
temporary content change is the surface include for the vehicle. Keep the
original bytes and the complete build log until the exercise is checked.
The regular game build, flight model and instrument tables remain the inputs
for all other shots.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import time

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
INPUT=ROOT/'Assets/Solar/Launch/LaunchSurface.hlsl'
FILTER=HERE/'Receiver.hlsl'

def digest(b):return hashlib.sha256(b).hexdigest()

def variant(old):
    source=old.decode('utf8').replace('\r\n','\n')
    if digest(source.encode('utf8'))!='5c2caf4ac4e421c1fc6aea4ded073b036530224476c1b60b7b446bc196f28c51':
        raise ValueError('Review the material shader before applying the print lens')
    guard='#define WS_ASCENT_SURFACE\n'
    finish='    colour+=skin.emission;'
    if source.count(guard)!=1 or source.count(finish)!=1:raise ValueError('Review surface layout')
    source=source.replace(guard,guard+FILTER.read_text(encoding='utf8')+'\n')
    source=source.replace(finish,finish+'\n    colour*=SolTransmission();')
    return source.replace('\n#endif','\n#undef _LiftKey\n#undef _LiftAmbient\n#undef _LiftDuty\n#endif').encode('utf8')

def build(editor,out):
    if not editor.is_file() or editor.name.lower()!='unity.exe':raise ValueError('Use Unity.exe')
    if out.exists() or any(out.is_relative_to(ROOT/d)for d in ('Assets','Packages','Library','ProjectSettings')):
        raise ValueError('Build to a fresh directory outside editor inputs')
    if (ROOT/'Temp/UnityLockfile').exists():raise RuntimeError('Close the editor first')
    if INPUT.resolve()!=INPUT or INPUT.is_symlink() or INPUT.stat().st_nlink!=1:raise ValueError('Expected an ordinary shader')
    if shutil.disk_usage(ROOT).free<35*2**30:raise OSError('Low disk space')
    current=INPUT.read_bytes()
    temporary=variant(current)
    out.mkdir(parents=True)
    with (out/'original.hlsl').open('xb')as f:f.write(current)
    player=out/'player/SOL.exe'
    log=out/'build.log'
    env=dict(os.environ,SOL_BUILD_PATH=str(player),SOL_SERIAL_IMPORT='1')
    cmd=[str(editor),'-batchmode','-nographics','-job-worker-count','1','-desiredWorkerCount','1',
         '-standbyWorkerCount','0','-idleWorkerShutdownDelay','250','-refreshImportMode','InProcess',
         '-buildTarget','Win64','-projectPath',str(ROOT),'-executeMethod',
         'Wspace.Editor.SolarBuilder.BuildAfterImports','-logFile',str(log)]
    then=time.monotonic()
    if INPUT.read_bytes()!=current:raise ValueError('Shader changed after verification')
    try:
        INPUT.write_bytes(temporary)
        with subprocess.Popen(cmd,cwd=ROOT,env=env,creationflags=subprocess.CREATE_NO_WINDOW|
                            subprocess.BELOW_NORMAL_PRIORITY_CLASS)as p:
            while p.poll() is None:
                try:p.wait(timeout=15)
                except subprocess.TimeoutExpired:
                    print('Receiver build',round(time.monotonic()-then,1),'s',flush=True)
                    if shutil.disk_usage(ROOT).free<30*2**30:
                        p.terminate()
                        p.wait()
                        raise OSError('System reserve')
        if p.returncode:raise RuntimeError('Check the editor build log')
    finally:
        if INPUT.read_bytes()!=temporary:raise RuntimeError('Unexpected concurrent edit. Original in the build directory.')
        INPUT.write_bytes(current)
    info=log.read_text(encoding='utf8',errors='replace')
    if 'SOL_WINDOWS_READY' not in info or 'Shader error' in info or not player.is_file():
        raise ValueError('Check printed shader variant')
    data=dict(shader=digest(current),sensor=digest(FILTER.read_bytes()),compiled=digest(temporary),
              restored=INPUT.read_bytes()==current,seconds=round(time.monotonic()-then,3),
              managed=digest((out/'player/SOL_Data/Managed/Assembly-CSharp.dll').read_bytes()))
    with (out/'optics.json').open('x',encoding='utf8',newline='\n')as f:
        json.dump(data,f,indent=2)
        f.write('\n')
    print('Verified receiver',data,flush=True)

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--editor',type=Path,required=True)
    p.add_argument('--out',type=Path,required=True)
    args=p.parse_args()
    build(args.editor.resolve(),args.out.resolve())
