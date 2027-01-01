"""Patched-conic route for the two cinematic fly-bys. Units km, s, TDB days since J2000.

Requires Python 3.11+, NumPy, SciPy and the compact Horizons table. No network.
Geometric barycentres are patched at encounters, planetary GM for the local arcs.
"""
from pathlib import Path
import datetime as dt
import math
import struct

import numpy as np
from scipy.interpolate import CubicHermiteSpline

J2000 = dt.datetime(2000, 1, 1, 12)
DAY = 86400.
AU = 149597870.7
GM = 132712440041.27942
GJ, GU = 126686531.9, 5793951.3
RJ, RU = 71492., 25559.
NORTH = np.array([0., -math.sin(math.radians(23.43928)), math.cos(math.radians(23.43928))])


def ephemeris(source):
    table = {}
    head = struct.Struct('<iidid')
    with source.open('rb') as fp:
        if fp.read(8) != b'SOLICRF1':
            raise ValueError(source)
        for _ in range(int.from_bytes(fp.read(4), 'little')):
            body, centre, epoch, count, step = head.unpack(fp.read(head.size))
            values = np.frombuffer(fp.read(24*count), dtype='<f4').reshape((-1, 6)).astype(float)
            if centre == 10:
                t = epoch + step*np.arange(count)
                table[body] = CubicHermiteSpline(t, values[:, :3], values[:, 3:]*DAY, extrapolate=False)
    return table


def dot(a, b):
    return np.sum(a*b, axis=-1)


def norm(a):
    return np.sqrt(dot(a, a))


def unit(a):
    return a/norm(a)[..., None]


def cs(z):
    """Stumpff C(z), S(z) with series through z^3 at the origin."""
    t = np.sqrt(np.maximum(1e-19, np.abs(z)))
    c = np.where(z > 0, 2.*np.sin(t*.5)**2, 2.*np.sinh(t*.5)**2) / (t*t)
    s = np.where(z > 0, t-np.sin(t), np.sinh(t)-t) / (t**3)
    close = np.abs(z) < 1.e-3
    return (np.where(close, .5-z*(1/24-z*(1/720-z/40320)), c),
            np.where(close, 1/6-z*(1/120-z*(1/5040-z/362880)), s))


def lambert(start, end, tof, positive=True):
    """Short or long way according to the ecliptic pole, zero revolutions.

    f and g universal-variable Lambert solve. The monotone branch terminates
    below the first singularity. Bracketed iteration also handles escape arcs.
    """
    r1, r2 = norm(start), norm(end)
    cos = dot(start, end)/(r1*r2)
    prograde = dot(np.cross(start, end), NORTH) > 0.
    a = np.where(prograde == positive, 1., -1.)*np.sqrt(np.maximum(0., r1*r2*(1+cos)))
    low, high = np.full_like(a, -1600.), np.full_like(a, (2*np.pi-1.e-4)**2)
    for _ in range(62):
        z = .5*(low+high)
        c, s = cs(z)
        y = np.maximum(0., r1+r2+a*(z*s-1)/np.sqrt(c))
        t = ((y/c)**1.5*s + a*np.sqrt(y))/np.sqrt(GM)
        low, high = np.where(t < tof, z, low), np.where(t < tof, high, z)
    f, g, gd = 1.-y/r1, a*np.sqrt(y/GM), 1.-y/r2
    if np.any(np.abs(t-tof) > .002):
        raise ArithmeticError("Outside zero-revolution Lambert bracket")
    return (end-f[..., None]*start)/g[..., None], (gd[..., None]*end-start)/g[..., None]


def encounters(eph, launch, jupiter, uranus):
    earth, jove, ice = eph[399](launch), eph[5](jupiter), eph[7](uranus)
    v0, v1 = lambert(earth, jove, (jupiter-launch)*DAY)
    v2, v3 = lambert(jove, ice, (uranus-jupiter)*DAY)
    vj, vu = eph[5](jupiter, 1)/DAY, eph[7](uranus, 1)/DAY
    rel = norm(v0-eph[399](launch, 1)/DAY)
    incoming, outgoing = v1-vj, v2-vj
    gap = norm(outgoing)-norm(incoming)
    angle = np.arccos(np.clip(dot(unit(incoming), unit(outgoing)), -1., 1.))
    rp = GJ/norm(incoming)**2*(1./np.sin(.5*angle)-1.)
    return dict(depart=rel, gap=gap, rp=rp/RJ, assist=norm(v2)-norm(v1),
                vin=norm(incoming), vu=norm(v3-vu), approach=norm(v3), bend=np.degrees(angle),
                earth=earth, jove=jove, ice=ice, v0=v0, v1=v1, v2=v2, v3=v3, uj=vj, uu=vu)

def axis(ra, dec):
    a, d = np.radians([ra, dec])
    return np.array([np.cos(a)*np.cos(d), np.sin(a)*np.cos(d), np.sin(d)])


POLE_J = axis(268.056595, 64.495303)
POLE_U = axis(257.311, -15.175)


def arc(vi, vo, gm, pole):
    """Positive a is the magnitude of the (negative) hyperbolic semimajor axis."""
    speed = norm(vi)
    if abs(speed - norm(vo)) > 1.e-6:
        raise ValueError('Unmatched flyby velocities')
    a = gm/speed**2
    x, y = unit(vi-vo), unit(vi+vo)
    e = 2.*speed/norm(vi-vo)
    rp = (e-1.)*a
    # Equatorial-plane nodes +/- N x h are reachable only for cos(nu) > -1/e.
    h = unit(np.cross(x, y))
    b = unit(np.cross(pole, h))
    cos = abs(dot(x, b))
    nodes = [a*(e*e-1.)/(1.+e*cos)]
    if e*cos < 1.:
        nodes.append(a*(e*e-1.)/(1.-e*cos))
    return dict(a=a, e=e, rp=rp, node=nodes, normal=h, radial=x, forward=y, gm=gm, vi=vi, vo=vo,
                seconds=a/speed, periapsis_speed=np.sqrt(gm*(2./rp+1./a)))


def time(y, m, d, h=0):
    return (dt.datetime(y, m, d, h)-J2000).total_seconds()/DAY


def solve(eph, day):
    from scipy.optimize import brentq
    # Fix departure time and pick the free Jupiter argument by sliding the
    # Uranus encounter until the planetocentric asymptotes have equal speed.
    # The edited ascent ends at T+11176 s. Place the point-mass transfer
    # at that handover, after propulsion, separation and the short coast.
    t0 = time(2033, 5, 7, 12) + (25*60 + 11176 + 69.184)/DAY
    t1 = time(2035, 3, 29) + day
    t2 = brentq(lambda t: encounters(eph, t0, t1, t)['gap'], time(2037, 2, 1), time(2043, 12, 15))
    m = encounters(eph, t0, t1, t2)
    j = arc(m['v1']-m['uj'], m['v2']-m['uj'], GJ, POLE_J)
    return (t0, t1, t2), m, j


def next_leg(m, rp, clock):
    """Target the second B plane by specifying periapsis radius and clock angle."""
    vi = m['v3']-m['uu']
    d = unit(vi)
    z = unit(np.cross(d, m['uu']))
    y = np.cross(z, d)
    delta = 2.*np.arcsin(1./(1.+rp*norm(vi)**2/GU))
    vo = norm(vi)*(d*np.cos(delta) + (np.cos(clock)*y+np.sin(clock)*z)*np.sin(delta))
    return arc(vi, vo, GU, POLE_U)


def verify_leg(position, velocity, until, target, speed):
    """Cross-check Lambert's endpoint with an independent ODE integrator."""
    from scipy.integrate import solve_ivp

    def rhs(t, state):
        r = state[:3]
        return np.r_[state[3:], -GM*r/norm(r)**3]

    result = solve_ivp(rhs, [0., DAY*until], np.r_[position, velocity], method="DOP853",
                       rtol=1.e-12, atol=1.e-10, max_step=12.*DAY)
    assert result.success
    final = result.y[:, -1]
    dp, dv = norm(final[:3]-target), norm(final[3:]-speed)
    if dp > .3 or dv > 1.e-7:
        raise ArithmeticError((dp, dv))
    return dict(days=until, position_difference_km=dp, speed_difference_kms=dv)


def beyond(initial, velocity, epoch):
    from scipy.integrate import solve_ivp

    def rhs(t, s):
        return np.r_[s[3:], -GM*s[:3]/norm(s[:3])**3]

    # Signed outward heliocentric distance events. The throat centre lies on
    # the extrapolated escape asymptote; it is a fiction, not an observed body.
    radii = [30., 39., 44., 50., 57.5]
    events = [lambda t, s, r=r: norm(s[:3])-r*AU for r in radii]
    result = solve_ivp(rhs, [0., DAY*365.25*48.], np.r_[initial, velocity], method="DOP853",
                       rtol=3.e-12, atol=1.e-10, max_step=36.*DAY, events=events)
    if not result.success or any(len(t) != 1 for t in result.t_events):
        raise ArithmeticError("Escape trajectory does not reach the outer boundary")
    return [dict(au=r, days=epoch+t[0]/DAY, at=(J2000+dt.timedelta(seconds=epoch*DAY+t[0])).isoformat(),
                 icrs_au=(e[0][:3]/AU).tolist(), velocity_kms=e[0][3:].tolist(),
                 speed_kms=norm(e[0][3:])) for r, t, e in zip(radii, result.t_events, result.y_events)]


def ring_checks(flyby, pole, width, height):
    """Dense sampling in hyperbolic anomaly against conservative ring boxes."""
    h = np.linspace(-2., 2., 200001)
    a, e = flyby['a'], flyby['e']
    dx, dy = a*(e-np.cosh(h)), a*np.sqrt(e*e-1.)*np.sinh(h)
    z = np.abs(dx*dot(flyby['radial'], pole)+dy*dot(flyby['forward'], pole))
    in_plane = np.sqrt(np.maximum(0., dx*dx+dy*dy-z*z))
    nearest = np.min(in_plane[z < height])
    if nearest <= width:
        raise ArithmeticError('Ring volume intersection')
    return dict(ring_outer_km=width, half_height_km=height, minimum_cylindrical_radius_km=nearest,
                anomalies=len(h), equator_crossings_km=flyby['node'])


def export(dest, report, source, *, solution=None, origin=None, attributes=None):
    import json
    import hashlib
    if solution is None:
        (t0, tj, tu), m, j = solve(ephemeris(source), 122.)
        u = next_leg(m, 2.83*RU, -.1)
    else:
        (t0, tj, tu), m, j, u = solution
    arcs = [verify_leg(m['earth'], m['v0'], tj-t0, m['jove'], m['v1']),
            verify_leg(m['jove'], m['v2'], tu-tj, m['ice'], m['v3'])]
    events = beyond(m['ice'], m['uu']+u['vo'], tu)
    parking = 6371.+207.
    delta = np.sqrt(m['depart']**2+2.*398600.435507/parking)-np.sqrt(398600.435507/parking)
    source_code = [
        origin or '// Generated by tools/dark/navigation/assist.py from SolAstroOrbits.bytes.',
        '// ICRS, km, seconds and TDB days since J2000. Positive |semimajor axis|.',
        'using Wspace.Flight;', '', 'namespace Wspace', '{', '    internal static class AssistData', '    {']
    book = dict(source_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                model='Two-body patched conics. Geometric centres. No full N-body or launch solution.',
                epoch='TDB days since J2000, UTC departure offset assumed 69.184 s', departure_tdb=t0,
                earth_v_infinity_kms=m['depart'], impulsive_from_207km_kms=delta,
                endpoint_tests=arcs, encounters={}, escape=events)
    if attributes:
        book.update(attributes)
        source_code.append(f"        internal const double BeltEpoch = {attributes['belt_epoch']:.15g};")
    for name, flyby, day, radius, planet, pos, pole, width, thick in [
            ('Jupiter', j, tj, RJ, m['uj'], m['jove'], POLE_J, 280000., 6400.),
            ('Uranus', u, tu, RU, m['uu'], m['ice'], POLE_U, 107500., 1800.)]:
        vi, vo = flyby['vi'], flyby['vo']
        r1, r2 = norm(vi+planet), norm(vo+planet)
        energy_drift = abs(norm(vi)**2 - norm(vo)**2)
        assert energy_drift < 1.e-7 and r2 > r1 and flyby['rp'] > radius
        book['encounters'][name] = dict(epoch_tdb=day, at=(J2000+dt.timedelta(days=day)).isoformat(),
            from_centre_km=flyby['rp'], above_equatorial_radius_km=flyby['rp']-radius,
            planet_vinf_kms=norm(vi), inertial_in_kms=r1, inertial_out_kms=r2, gain_kms=r2-r1,
            periapsis_kms=flyby['periapsis_speed'], deflection_degrees=np.degrees(2*np.arcsin(1./flyby['e'])),
            planet_c3_drift_km2_s2=energy_drift, rings=ring_checks(flyby, pole, width, thick),
            v_in_kms=vi.tolist(), v_out_kms=vo.tolist(), sun_to_planet_km=pos.tolist())
        source_code.append('        internal static readonly Flyby '+name+' = new Flyby(')
        source_code.append('            '+', '.join(f'{x:.16g}' for x in
            [day, radius, flyby['gm'], flyby['a'], flyby['e']])+',')
        vectors = [flyby['radial'], flyby['forward'], unit(-pos), pole, planet]
        for n, vec in enumerate(vectors):
            source_code.append('            new D3('+', '.join(f'{x:.16g}' for x in vec)+
                               ('));' if n==len(vectors)-1 else '),'))
    for name, value in (('Mouth', events[-1]['icrs_au']), ('Ice', events[2]['icrs_au']),
                        ('DebrisSpeed', events[2]['velocity_kms'])):
        source_code.append('        internal static readonly D3 '+name+' = new D3('+
                           ', '.join(f'{x:.16g}' for x in value)+');')
    source_code.append(f"        internal const double MouthEpoch = {events[-1]['days']:.15g};")
    source_code.append(f"        internal const double IceEpoch = {events[2]['days']:.15g};")
    source_code += ['    }', '}', '']
    for target, text in [(dest, '\n'.join(source_code)), (report, json.dumps(book, indent=2)+'\n')]:
        target.parent.mkdir(parents=True, exist_ok=True)
        with target.open('x', encoding='utf-8', newline='\n') as file:
            file.write(text)
    for key, encounter in book['encounters'].items():
        print(key, encounter['at'], encounter['above_equatorial_radius_km'], encounter['gain_kms'])
    for event in events:
        print(event['au'], event['at'], event['speed_kms'])
    print('Independent endpoint residuals (km)', *[v['position_difference_km'] for v in arcs])


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out_cs', type=Path)
    parser.add_argument('report_json', type=Path)
    parser.add_argument('--source', default=Path('Assets/Solar/Resources/SolAstroOrbits.bytes'), type=Path)
    inputs = parser.parse_args()
    export(inputs.out_cs, inputs.report_json, inputs.source)
