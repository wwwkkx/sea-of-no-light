"""Small offline sample from the NASA/JPL SBDB Query API. Requires explicit opt-in.

Only the compact numeric elements go into the game. H-limited surveys are biased
toward brighter, better studied objects. This is not a uniform density estimate.
"""
from pathlib import Path
import argparse
import hashlib
import json
import math
import struct
import time
import urllib.parse
import urllib.request

FIELDS = 'pdes,name,epoch,a,e,i,om,w,ma,H,diameter,albedo'
SAMPLES = [('TNO', 9600), ('MBA', 6144), ('TJN', 1024), ('APO', 768)]


def request(folder, group, cap, download):
    url = 'https://ssd-api.jpl.nasa.gov/sbdb_query.api?' + urllib.parse.urlencode({
        'fields': FIELDS, 'sb-class': group, 'sort': 'H,pdes', 'limit': cap, 'full-prec': 'true'})
    local = folder / (group+'.json')
    if local.exists():
        raw = local.read_bytes()
    else:
        if not download:
            raise FileNotFoundError(local)
        time.sleep(2.5)
        q = urllib.request.Request(url, headers={'User-Agent': 'SOL-Helios/1.3 (small body planetarium)'})
        with urllib.request.urlopen(q, timeout=90) as source:
            raw = source.read(3200001)
        if len(raw) > 3200000:
            raise ValueError('Unexpected response length')
    item = json.loads(raw)
    if item.get('fields') != FIELDS.split(',') or not item.get('data'):
        raise ValueError(str(item.get('message', 'Fields missing'))[:300])
    if not local.exists():
        with local.open('xb') as dest:
            dest.write(raw)
    print(group, len(item['data']), len(raw), item['signature'], flush=True)
    return item, url, hashlib.sha256(raw).hexdigest()


def pack(folder, download, output, provenance):
    """P and Q in ecliptic right-handed axes permuted X,Z,Y for our map."""
    data = bytearray()
    manifest = dict(epoch=2461403.5, coordinate='heliocentric ecliptic J2000, au, axes XZY',
                    stride=48, filter='Measured H, ellipse with q > .01 au, a < 200 au, e < .97',
                    bias='A magnitude-limited illustrative sample. Two-body motion after epoch.',
                    records={}, selected={})
    head = struct.Struct('<12f')
    counts = []
    for group, cap in SAMPLES:
        series, url, sha = request(folder, group, cap, download)
        count = 0
        known = 0
        for row in series['data']:
            if None in row[2:10]:
                continue
            epoch, a, e, inc, om, w, ma, h = map(float, row[2:10])
            if not (0.0 <= e < .97 and a < 200. and a*(1.-e) > .01):
                continue
            if row[10]:
                known += 1
            i, n, w, m = map(math.radians, (inc, om, w, ma))
            ci, si, cn, sn, cw, sw = (math.cos(i), math.sin(i), math.cos(n),
                                       math.sin(n), math.cos(w), math.sin(w))
            p = (cn*cw-sn*sw*ci, sw*si, sn*cw+cn*sw*ci)
            q = (-cn*sw-sn*cw*ci, cw*si, -sn*sw+cn*cw*ci)
            assert abs(sum(x*y for x, y in zip(p, q))) < 1.e-12
            daily = .01720209895 / (a**1.5)
            phase = math.remainder(m+(manifest['epoch']-epoch)*daily, 2*math.pi)
            if row[1] in ('Pluto', 'Eris', 'Vesta', 'Ceres', 'Arrokoth', 'Hektor', 'Phaethon', 'Pallas',
                          'Sedna', 'Quaoar', 'Makemake', 'Haumea', 'Juno', 'Patroclus'):
                manifest['selected'][row[1]] = dict(index=len(data)//head.size, designator=row[0], a=a, e=e,
                                                      i=inc, absolute=h, diameter_km=row[10])
            data.extend(head.pack(*(a*k for k in p), e, *(a*math.sqrt(1.-e*e)*k for k in q),
                                  a, phase, daily, h, float(row[10] or 0.)))
            count += 1
        counts.append(count)
        manifest['records'][group] = dict(source=url, api=series['signature'], response_sha256=sha,
                                         sampled=len(series['data']), accepted=count, known_diameter=known)
    manifest['elements'] = sum(counts)
    assert len(data) == manifest['elements']*head.size and 0 < len(data) < 1000000
    binary = struct.pack('<8s4i', b'SBDBEL02', *counts)+data
    manifest['binary_sha256'] = hashlib.sha256(binary).hexdigest()
    with output.open('xb') as f:
        f.write(binary)
    with provenance.open('x', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(manifest, indent=2)+'\n')
    print('Accepted:', counts, sum(counts), len(binary))
    print({k: v['index'] for k, v in manifest['selected'].items()})


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('cache', type=Path)
    p.add_argument('out_bytes', type=Path)
    p.add_argument('report_json', type=Path)
    p.add_argument('--download', action='store_true')
    opts = p.parse_args()
    opts.cache.mkdir(exist_ok=True, parents=True)
    pack(opts.cache, opts.download, opts.out_bytes, opts.report_json)
