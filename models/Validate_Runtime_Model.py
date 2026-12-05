# Fix62: offline copy of GroundVehicleVisual's runtime-model checks (model.json + meshes.bin + 3 PNGs).
# Usage: python Validate_Runtime_Model.py <model folder> [<model folder> ...]
import json, math, os, struct, sys

def check(folder):
    m = json.load(open(os.path.join(folder, 'model.json'), encoding='utf-8'))
    assert m.get('schema') == 1 and m.get('units') == 'metres' and m.get('forward') == '+Z' and m.get('up') == '+Y', 'schema'
    parts = m['meshes']
    assert 3 <= len(parts) <= 256, 'mesh count'
    data = open(os.path.join(folder, 'meshes.bin'), 'rb').read()
    magic, ver, count = struct.unpack_from('<Iii', data, 0)
    assert magic == 827148615 and ver == 1 and count == len(parts), 'header'
    off, total, tris = 12, 0, {0: 0, 1: 0, 2: 0}
    for p in parts:
        nv, ni = struct.unpack_from('<ii', data, off); off += 8
        assert 3 <= nv <= 60000 and 3 <= ni <= 60000 and ni % 3 == 0, 'counts ' + p['name']
        assert nv == p['vertexCount'] and ni == p['indexCount'], 'manifest counts ' + p['name']
        assert 0 <= p['lod'] <= 2, 'lod'
        total += nv
        assert total <= 150000, 'vertex budget'
        verts = struct.unpack_from('<%df' % (nv * 8), data, off); off += nv * 32
        assert all(math.isfinite(v) for v in verts), 'nonfinite'
        idx = struct.unpack_from('<%di' % ni, data, off); off += ni * 4
        assert all(0 <= i < nv for i in idx), 'index'
        tris[p['lod']] += ni // 3
    assert off == len(data), 'trailing data'
    for t in ('BaseColor', 'Normal', 'MaskMap'):
        png = open(os.path.join(folder, t + '.png'), 'rb').read(24)
        assert png[:8] == b'\x89PNG\r\n\x1a\n', t
        w, h = struct.unpack('>II', png[16:24])
        print('   %s %dx%d' % (t, w, h))
    print('OK %s meshes=%d vertices=%d triangles LOD0/1/2=%d/%d/%d turretPivot=%s gunPivot=%s muzzle=%s' % (
        folder, len(parts), total, tris[0], tris[1], tris[2], m['turretPivot'], m['gunPivot'], m['muzzleOffset']))

ok = True
for f in sys.argv[1:]:
    try:
        check(f)
    except Exception as e:
        ok = False
        print('FAIL %s: %s' % (f, e))
sys.exit(0 if ok else 1)
