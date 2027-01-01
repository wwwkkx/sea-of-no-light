"""Convert spacecraft geometry to a compact, indexed render dataset.

Developer-side packages: spiceypy, numpy, fast-simplification, Pillow.
DSKs are expected in CACHE/dsk. Metadata and source links are kept even when
the raw mission products have been removed from the cache.
"""
from pathlib import Path
import argparse
import hashlib
import io
import json
import math
import struct

import fast_simplification
import numpy as np
from PIL import Image
import spiceypy as sp

BASE = 'https://naif.jpl.nasa.gov/pub/naif/'
INPUTS = [
    ('Arrokoth', 'pds/data/nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/dsk/mu69_porter_2024_v01.bds', 40960),
    ('Ceres', 'DAWN/kernels/dsk/dawn_ceres_grv_icq0128_v2.bds', 107000),
    ('Vesta', 'DAWN/kernels/dsk/dawn_vesta_grv_icq0128_v1.bds', 113000),
    ('Bennu', 'ORX/kernels/dsk/bennu_g_03250mm_alt_obj_0000n00000_v021.bds', 112000),
    ('Itokawa', 'generic_kernels/dsk/asteroids/itokawa/hay_a_amica_5_itokawashape_v1_0_64q.bds', 49152)]
PHOTO = 'https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/'


def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()


def geometry(cache, name, rel, target):
    src = cache/'dsk'/Path(rel).name
    h = sp.dasopr(str(src))
    try:
        seg = sp.dlabfs(h)
        nv, nf = sp.dskz02(h, seg)
        xyz = sp.dskv02(h, seg, 1, nv)
        face = sp.dskp02(h, seg, 1, nf) - 1
    finally:
        sp.dascls(h)
    # DSK cube maps duplicate boundary vertices. A neighbour search catches
    # pairs that land in different quantization bins at the face seam.
    from scipy.spatial import cKDTree
    maximum = np.max(np.linalg.norm(xyz, axis=1))
    ref = xyz.copy()/maximum
    pairs = cKDTree(ref).query_pairs(1.2e-5, output_type='ndarray')
    weld = np.arange(nv)
    if len(pairs):
        for i in range(3):
            np.minimum.at(weld, pairs[:, 1], weld[pairs[:, 0]])
            weld = weld[weld]
    keep, remap = np.unique(weld, return_inverse=True)
    vertices, faces = ref[keep], remap[face].astype('i4')
    if len(faces) > target:
        vertices, faces = fast_simplification.simplify(
            vertices, faces, target_count=target, agg=4.)
    if len(vertices) >= 65536:
        raise ValueError('Vertex range')
    # X eastward at the game equator, Y up. Reflection swaps winding once.
    xyz16 = np.rint(vertices[:, (0, 2, 1)]*32760).astype('<i2')
    final = xyz16.astype(float)/32760
    triangles = faces[:, (0, 2, 1)].astype('<u2')
    a, b, c = (final[triangles[:, i]] for i in range(3))
    area = np.linalg.norm(np.cross(b-a, c-a), axis=1)
    triangles = triangles[area > 1.e-11]
    if not np.all(np.isfinite(final)) or len(triangles) < target*.95:
        raise ArithmeticError('Invalid packed geometry')
    # Convex support error in 384 directions. This checks the outline
    # independently of vertex or face numbering, not internal relief.
    z = np.linspace(-1., 1., 384)
    a = np.arange(len(z))*2.3999632297
    r = np.sqrt(1.-z*z)
    d = np.stack([np.cos(a)*r, np.sin(a)*r, z])
    def support(v):
        return np.hstack([np.max(v@w, axis=0) for w in np.split(d, 24, axis=1)])
    err = np.abs(support(ref)-support(final[:, (0, 2, 1)]))
    if np.max(err) > .01:
        raise ArithmeticError('Silhouette deviation')
    meta = dict(name=name, source=BASE+rel, sha256=sha(src), source_vertices=nv, source_plates=nf,
                vertices=len(xyz16), triangles=len(triangles), maximum_radius_km=float(maximum),
                extents_km=np.ptp(xyz, axis=0).tolist(), max_relative_support_error=float(np.max(err)),
                orientations=384)
    data = struct.pack('<iif', len(xyz16), len(triangles), maximum)+xyz16.tobytes()+triangles.tobytes()
    print(name, len(triangles), np.max(err), len(data))
    return data, meta


def convert(cache, path, report):
    records = dict(credit='See docs/dark/SOURCES.md for mission acknowledgements',
                   packing='SOLROCK3, normalized signed 16-bit positions, uint16 indices',
                   meshes=[], maps=[])
    data = bytearray(b'SOLROCK3')
    for name, rel, count in INPUTS:
        result, meta = geometry(cache, name, rel, count)
        data.extend(result)
        records['meshes'].append(meta)
    # Convert mission map samples to mip sources. Missing coverage stays
    # black here. The shader uses a labelled model at unsampled latitudes.
    for ident, w in [('PIA11707', 3072), ('PIA19866', 2048)]:
        src = cache / (ident+'.jpg')
        im = Image.open(src)
        if im.width != 2*im.height:
            raise ValueError('Map projection')
        buf = io.BytesIO()
        im.resize((w, w//2), Image.Resampling.LANCZOS).save(buf, format='JPEG',
                             quality=95, optimize=True, subsampling=0)
        raw = buf.getvalue()
        data.extend(struct.pack('<i', len(raw)))
        data.extend(raw)
        link = PHOTO+ident[:5].lower()+'/'+ident.lower()+'/'+src.name
        records['maps'].append(dict(id=ident, source=link, width=w, sha256=sha(src)))
    records['output_sha256'] = hashlib.sha256(data).hexdigest()
    records['bytes'] = len(data)
    print('Packed geometry and albedo maps', len(data))
    with path.open('xb') as f:
        f.write(data)
    with report.open('x', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(records, indent=2)+'\n')


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('cache', type=Path)
    p.add_argument('dest', type=Path)
    p.add_argument('report', type=Path)
    args = p.parse_args()
    convert(args.cache, args.dest, args.report)
