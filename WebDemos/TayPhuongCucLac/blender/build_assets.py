"""
Tây Phương Cực Lạc – procedural asset builder for Blender (5.x).

Run headless:
    blender -b -P build_assets.py -- ../models/pureland.glb
or with the pip `bpy` module:
    python build_assets.py ../models/pureland.glb

Every asset is an Empty at the origin whose children are meshes, one mesh per
material, so the Three.js side can draw hundreds of copies with InstancedMesh.
Authoring is Z-up, front facing -Y (glTF export turns it into Y-up, front +Z).
"""
import math
import sys

import bpy  # noqa: E402  (must come before bmesh when used as a module)
import bmesh
from mathutils import Euler, Matrix, Quaternion, Vector

OUT = sys.argv[-1] if sys.argv[-1].endswith(".glb") else "pureland.glb"
TAU = math.tau

# --------------------------------------------------------------------------
# scene reset & materials
# --------------------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

MATS = {}


def mat(name, color, metal=0.0, rough=0.5, emit=None, emit_strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1.0)
        b.inputs["Emission Strength"].default_value = emit_strength
    MATS[name] = m
    return m


mat("Gold", (1.0, 0.72, 0.30), metal=1.0, rough=0.22)
mat("PaleGold", (1.0, 0.86, 0.55), metal=1.0, rough=0.3)
mat("Jade", (0.30, 0.78, 0.58), rough=0.25, emit=(0.15, 0.5, 0.35), emit_strength=0.35)
mat("Lapis", (0.10, 0.22, 0.72), metal=0.2, rough=0.2)
mat("WhiteJade", (0.95, 0.93, 0.87), rough=0.35)
mat("Vermilion", (0.78, 0.14, 0.08), rough=0.45)
mat("Jewel", (1.0, 1.0, 1.0), rough=0.1, emit=(1.0, 1.0, 1.0), emit_strength=1.2)
mat("Petal", (1.0, 1.0, 1.0), rough=0.45, emit=(1.0, 1.0, 1.0), emit_strength=0.45)
mat("Pod", (1.0, 0.82, 0.25), metal=0.4, rough=0.35, emit=(1.0, 0.7, 0.2), emit_strength=0.6)
mat("Pad", (0.22, 0.62, 0.40), rough=0.4, emit=(0.1, 0.35, 0.2), emit_strength=0.15)
mat("Stair", (1.0, 1.0, 1.0), metal=0.6, rough=0.25)
mat("Statue", (1.0, 0.78, 0.38), metal=1.0, rough=0.28)
mat("Leaf", (1.0, 1.0, 1.0), metal=0.3, rough=0.25)
mat("HaloGold", (1.0, 0.78, 0.40), metal=1.0, rough=0.3, emit=(1.0, 0.7, 0.3), emit_strength=0.3)


def root(name):
    e = bpy.data.objects.new(name, None)
    scene.collection.objects.link(e)
    return e


def link(obj, parent=None, material=None):
    if obj.name not in scene.collection.objects:
        scene.collection.objects.link(obj)
    if material:
        obj.data.materials.clear()
        obj.data.materials.append(MATS[material])
    if parent:
        obj.parent = parent
    return obj


def smooth(me, on=True):
    for p in me.polygons:
        p.use_smooth = on


def from_bm(name, bm, material, parent=None, smooth_on=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    smooth(me, smooth_on)
    return link(bpy.data.objects.new(name, me), parent, material)


def mesh(name, verts, faces, material, parent=None, smooth_on=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    smooth(me, smooth_on)
    return link(bpy.data.objects.new(name, me), parent, material)


def transform_bm(bm, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    m = Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)


def prim(kind, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), seg=16, **kw):
    """Return a bmesh primitive, already transformed."""
    bm = bmesh.new()
    if kind == "cube":
        bmesh.ops.create_cube(bm, size=1.0)
    elif kind == "cyl":
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=1, radius2=kw.get("top", 1), depth=1)
    elif kind == "sphere":
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg // 2), radius=1)
    elif kind == "ico":
        bmesh.ops.create_icosphere(bm, subdivisions=kw.get("sub", 1), radius=1)
    elif kind == "torus":
        # thin ring built from a circle sweep
        R, r, n, m = 1.0, kw.get("minor", 0.08), seg * 2, 8
        verts = []
        for i in range(n):
            a = TAU * i / n
            for j in range(m):
                b = TAU * j / m
                verts.append(bm.verts.new(((R + r * math.cos(b)) * math.cos(a),
                                           (R + r * math.cos(b)) * math.sin(a),
                                           r * math.sin(b))))
        for i in range(n):
            for j in range(m):
                a = verts[i * m + j]
                b_ = verts[((i + 1) % n) * m + j]
                c = verts[((i + 1) % n) * m + (j + 1) % m]
                d = verts[i * m + (j + 1) % m]
                bm.faces.new((a, b_, c, d))
    transform_bm(bm, loc, rot, scale)
    return bm


def merge(bms):
    """Merge many bmeshes into one."""
    out = bmesh.new()
    for b in bms:
        tmp = bpy.data.meshes.new("_tmp")
        b.to_mesh(tmp)
        out.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)
        b.free()
    return out


def solidify(obj, thickness):
    mod = obj.modifiers.new("solid", "SOLIDIFY")
    mod.thickness = thickness
    mod.offset = 0
    return obj


# --------------------------------------------------------------------------
# Lotus
# --------------------------------------------------------------------------
def petal_bm(length=1.0, width=0.45, cup=0.18, curl=0.25, nu=7, nv=12):
    """A cupped, pointed petal; length along +Z, concave side toward +Y."""
    bm = bmesh.new()
    grid = []
    for j in range(nv + 1):
        v = j / nv
        w = width * (math.sin(math.pi * min(1.0, v ** 0.85)) ** 0.75) * (1.0 - 0.15 * v)
        row = []
        for i in range(nu + 1):
            u = -1 + 2 * i / nu
            x = u * w * 0.5
            y = cup * (u * u) * (w / width) + curl * v * v
            z = v * length
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for j in range(nv):
        for i in range(nu):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    return bm


def lotus_bm(rings, base_r=0.08, sink=0.0):
    """rings: list of (count, length, width, tilt_deg, radius, z, curl)."""
    parts = []
    for k, (count, L, W, tilt, r, z, curl) in enumerate(rings):
        for i in range(count):
            p = petal_bm(L, W, cup=0.16 * W / 0.45, curl=curl)
            phi = TAU * i / count + (k % 2) * math.pi / count
            m = (Matrix.Rotation(phi, 4, "Z") @ Matrix.Translation((0, -r, z))
                 @ Matrix.Rotation(math.radians(tilt), 4, "X"))
            bmesh.ops.transform(p, matrix=m, verts=p.verts)
            parts.append(p)
    return merge(parts)


def build_lotus():
    R = root("Lotus")
    bm = lotus_bm([
        (8, 0.95, 0.50, 72, 0.18, 0.05, -0.05),
        (8, 0.90, 0.48, 52, 0.15, 0.08, 0.05),
        (8, 0.80, 0.44, 32, 0.12, 0.12, 0.10),
        (6, 0.62, 0.38, 14, 0.08, 0.16, 0.12),
    ])
    solidify(from_bm("Lotus_petals", bm, "Petal", R), 0.025)
    # seed pod + stamens
    pod = prim("cyl", loc=(0, 0, 0.30), scale=(0.17, 0.17, 0.14), seg=20, top=1.25)
    st = [prim("ico", loc=(0.2 * math.cos(a), 0.2 * math.sin(a), 0.36), scale=(0.025,) * 3, sub=1)
          for a in [TAU * i / 18 for i in range(18)]]
    from_bm("Lotus_pod", merge([pod] + st), "Pod", R)
    return R


def build_pad():
    R = root("LotusPad")
    n, m = 36, 5
    verts, faces = [(0, 0, 0.0)], []
    for j in range(1, m + 1):
        rr = j / m
        for i in range(n):
            a = 0.25 + (TAU - 0.5) * i / (n - 1)  # leave a notch
            ripple = 0.03 * math.sin(a * 7) * rr
            verts.append((rr * math.cos(a), rr * math.sin(a), 0.06 * rr * rr + ripple))
    for i in range(n - 1):
        faces.append((0, 1 + i, 2 + i))
    for j in range(m - 1):
        for i in range(n - 1):
            a = 1 + j * n + i
            b = 1 + (j + 1) * n + i
            faces.append((a, b, b + 1, a + 1))
    solidify(mesh("LotusPad_leaf", verts, faces, "Pad", R), 0.02)
    return R


# --------------------------------------------------------------------------
# Jewel tree
# --------------------------------------------------------------------------
def leaf_bm(L=0.5, W=0.36):
    """Bodhi leaf: broad heart-shaped base and a long drip tip, gently cupped."""
    bm = bmesh.new()
    rows = []
    nv = 6
    for j in range(nv + 1):
        v = j / nv
        w = W * 0.5 * (math.sin(math.pi * min(v / 0.8, 1.0)) ** 0.7) if v < 0.97 else 0.0
        row = [bm.verts.new((u * w, 0.03 * abs(u) + 0.04 * v * v, v * L)) for u in (-1, 0, 1)]
        rows.append(row)
    for j in range(nv):
        for i in range(2):
            bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
    return bm


def build_tree():
    """A tiered jewel tree as in Pure Land paintings: a gold trunk carrying three
    canopies of jewelled bodhi leaves, with pearl strands hanging from the rims."""
    R = root("JewelTree")
    import random
    rnd = random.Random(7)
    gold, leaves, jewels = [prim("cyl", loc=(0, 0, 2.9), scale=(0.2, 0.2, 5.8), seg=10, top=0.35)], [], []
    gold.append(prim("cyl", loc=(0, 0, 0.25), scale=(0.45, 0.45, 0.5), seg=12, top=0.5))
    tiers = [(3.0, 2.4, 34), (4.3, 1.85, 26), (5.4, 1.2, 18)]
    for h, rad, n in tiers:
        gold.append(prim("torus", loc=(0, 0, h), scale=(rad, rad, rad), seg=24, minor=0.035 / rad))
        for k in range(6):
            a = TAU * k / 6
            end = Vector((rad * math.cos(a), rad * math.sin(a), h))
            d = end - Vector((0, 0, h - 0.5))
            sp = prim("cyl", scale=(0.05, 0.05, d.length), seg=6, top=0.6)
            bmesh.ops.transform(sp, matrix=Matrix.Translation(Vector((0, 0, h - 0.5)) + d / 2)
                                @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4(), verts=sp.verts)
            gold.append(sp)
            jewels.append(prim("ico", loc=end + Vector((0, 0, 0.06)), scale=(0.1,) * 3, sub=1))
        for row in range(2):
            for k in range(n):
                a = TAU * (k + 0.5 * row) / n + rnd.uniform(-0.05, 0.05)
                rr = rad * (1.0 - 0.28 * row)
                pos = Vector((rr * math.cos(a), rr * math.sin(a), h + 0.12 - 0.05 * row))
                radial = Vector((math.cos(a), math.sin(a), 0))
                z = (radial * (0.75 - 0.25 * row) + Vector((0, 0, -0.65))).normalized()
                y = (radial - z * radial.dot(z)).normalized()
                x = y.cross(z)
                m = Matrix((x, y, z)).transposed().to_4x4()
                m.translation = pos
                lf = leaf_bm(0.55 + rnd.uniform(-0.05, 0.08), 0.4)
                bmesh.ops.transform(lf, matrix=m, verts=lf.verts)
                leaves.append(lf)
            # upright leaves on top of each canopy
        for k in range(n // 2):
            a = TAU * k / (n // 2)
            pos = Vector((0.55 * rad * math.cos(a), 0.55 * rad * math.sin(a), h + 0.05))
            radial = Vector((math.cos(a), math.sin(a), 0))
            z = (radial * 0.5 + Vector((0, 0, 0.85))).normalized()
            y = (radial - z * radial.dot(z)).normalized()
            m = Matrix((y.cross(z), y, z)).transposed().to_4x4(); m.translation = pos
            lf = leaf_bm(0.6, 0.42)
            bmesh.ops.transform(lf, matrix=m, verts=lf.verts)
            leaves.append(lf)
        # strands of pearls hanging from the rim
        for k in range(10):
            a = TAU * (k + 0.5) / 10
            for t in range(4):
                jewels.append(prim("ico", loc=(rad * 1.02 * math.cos(a), rad * 1.02 * math.sin(a), h - 0.25 - 0.17 * t),
                                   scale=(0.055 if t < 3 else 0.085,) * 3, sub=0 if t < 3 else 1))
    # wish-fulfilling jewel at the crown
    jewels.append(prim("ico", loc=(0, 0, 6.05), scale=(0.2, 0.2, 0.3), sub=2))
    gold.append(prim("sphere", loc=(0, 0, 5.8), scale=(0.16,) * 3, seg=10))
    from_bm("JewelTree_trunk", merge(gold), "Gold", R)
    from_bm("JewelTree_leaves", merge(leaves), "Leaf", R, smooth_on=False)
    from_bm("JewelTree_jewels", merge(jewels), "Jewel", R, smooth_on=False)
    return R


# --------------------------------------------------------------------------
# Pavilion / pagoda with upturned eaves
# --------------------------------------------------------------------------
def roof_bm(w, d, h, top_scale=0.18, lift=0.55, n=64, m=12):
    bm = bmesh.new()
    rows = []
    for j in range(m + 1):
        t = j / m
        row = []
        for i in range(n):
            a = TAU * i / n + math.pi / 4
            cx, cy = math.cos(a), math.sin(a)
            k = max(abs(cx), abs(cy))
            sx, sy = cx / k, cy / k  # unit square
            sc = 1 + (top_scale - 1) * t
            corner = (abs(sx) * abs(sy)) ** 6
            z = h * t ** 1.8 + lift * corner * (1 - t) ** 2.2
            row.append(bm.verts.new((sx * w * sc, sy * d * sc, z)))
        rows.append(row)
    for j in range(m):
        for i in range(n):
            bm.faces.new((rows[j][i], rows[j][(i + 1) % n], rows[j + 1][(i + 1) % n], rows[j + 1][i]))
    bm.faces.new(rows[m])
    return bm


def build_pavilion(name, w=3.0, d=3.0, tiers=3, story=2.2, roof_color="Gold"):
    R = root(name)
    white, red, gold, roofs, jewel, lapis = [], [], [], [], [], []
    # podium with steps
    white.append(prim("cube", loc=(0, 0, 0.3), scale=(w * 2 + 1.6, d * 2 + 1.6, 0.6)))
    white.append(prim("cube", loc=(0, 0, 0.75), scale=(w * 2 + 0.8, d * 2 + 0.8, 0.3)))
    z = 0.9
    for t in range(tiers):
        f = 1 - 0.2 * t
        ww, dd = w * f, d * f
        hh = story * (1 if t == 0 else 0.7)
        # columns
        nx = max(2, round(ww / 1.2) + 1)
        ny = max(2, round(dd / 1.2) + 1)
        cols = set()
        for i in range(nx):
            x = -ww * 0.85 + 1.7 * ww * i / (nx - 1)
            cols.add((round(x, 3), -dd * 0.85)); cols.add((round(x, 3), dd * 0.85))
        for i in range(ny):
            y = -dd * 0.85 + 1.7 * dd * i / (ny - 1)
            cols.add((-ww * 0.85, round(y, 3))); cols.add((ww * 0.85, round(y, 3)))
        for (x, y) in cols:
            red.append(prim("cyl", loc=(x, y, z + hh / 2), scale=(0.11 * f + 0.04, 0.11 * f + 0.04, hh), seg=10))
            gold.append(prim("cyl", loc=(x, y, z + hh - 0.08), scale=(0.17 * f + 0.05,) * 2 + (0.16,), seg=10))
        # inner hall (lapis walls with a glowing door)
        lapis.append(prim("cube", loc=(0, 0, z + hh * 0.45), scale=(ww * 1.35, dd * 1.35, hh * 0.9)))
        jewel.append(prim("cube", loc=(0, -dd * 0.68, z + hh * 0.35), scale=(ww * 0.45, 0.04, hh * 0.6)))
        # lintel beam band
        gold.append(prim("cube", loc=(0, 0, z + hh + 0.06), scale=(ww * 1.85, dd * 1.85, 0.16)))
        # roof
        rb = roof_bm(ww * 1.35, dd * 1.35, 0.9 * f + 0.3, top_scale=0.42 if t < tiers - 1 else 0.12, lift=0.6 * f)
        transform_bm(rb, loc=(0, 0, z + hh + 0.12))
        roofs.append(rb)
        # corner bells
        for sx in (-1, 1):
            for sy in (-1, 1):
                jewel.append(prim("ico", loc=(sx * ww * 1.33, sy * dd * 1.33, z + hh + 0.55 * f), scale=(0.09,) * 3))
        z += hh + 0.12 + (0.9 * f + 0.3) * 0.62
    # finial: stacked jewels and spire
    gold.append(prim("cyl", loc=(0, 0, z + 0.35), scale=(0.08, 0.08, 1.2), seg=8, top=0.3))
    for k in range(4):
        gold.append(prim("sphere", loc=(0, 0, z + 0.1 + 0.25 * k), scale=(0.2 - 0.03 * k,) * 3, seg=10))
    jewel.append(prim("ico", loc=(0, 0, z + 1.05), scale=(0.18, 0.18, 0.26), sub=2))

    from_bm(name + "_white", merge(white), "WhiteJade", R, smooth_on=False)
    from_bm(name + "_red", merge(red), "Vermilion", R)
    from_bm(name + "_gold", merge(gold), "Gold", R)
    from_bm(name + "_lapis", merge(lapis), "Lapis", R, smooth_on=False)
    from_bm(name + "_jewel", merge(jewel), "Jewel", R)
    solidify(from_bm(name + "_roof", merge(roofs), roof_color, R), 0.08)
    return R


# --------------------------------------------------------------------------
# Railing segment (4 m along X) and stairs (tinted per instance)
# --------------------------------------------------------------------------
def build_railing():
    R = root("Railing")
    white, gold = [], []
    for x in (-2, 2):
        white.append(prim("cube", loc=(x, 0, 0.55), scale=(0.22, 0.22, 1.1)))
        gold.append(prim("sphere", loc=(x, 0, 1.22), scale=(0.15, 0.15, 0.18), seg=10))
    white.append(prim("cube", loc=(0, 0, 0.98), scale=(4, 0.14, 0.12)))
    white.append(prim("cube", loc=(0, 0, 0.18), scale=(4, 0.16, 0.12)))
    for i in range(9):
        x = -1.6 + 3.2 * i / 8
        gold.append(prim("cyl", loc=(x, 0, 0.58), scale=(0.04, 0.04, 0.72), seg=6))
    from_bm("Railing_white", merge(white), "WhiteJade", R, smooth_on=False)
    from_bm("Railing_gold", merge(gold), "Gold", R)
    return R


def build_stairs():
    """Steps rise toward +Y from z=-1.2 (water level) to 0; width along X."""
    R = root("Stairs")
    steps, gold = [], []
    n = 6
    for i in range(n):
        steps.append(prim("cube", loc=(0, i * 0.5 + 0.25 - n * 0.5, -1.2 + (i + 0.5) * 0.2), scale=(6, 0.5 + 0.02, 0.2 * (i + 1))))
    for sx in (-3.2, 3.2):
        steps.append(prim("cube", loc=(sx, -n * 0.25, -0.4), scale=(0.35, n * 0.5, 1.6)))
        gold.append(prim("sphere", loc=(sx, -n * 0.5 + 0.1, 0.55), scale=(0.24,) * 3, seg=12))
        gold.append(prim("sphere", loc=(sx, -0.1, 0.55), scale=(0.24,) * 3, seg=12))
    from_bm("Stairs_steps", merge(steps), "Stair", R, smooth_on=False)
    from_bm("Stairs_gold", merge(gold), "Gold", R)
    return R


# --------------------------------------------------------------------------
# Statues: sculpted as signed distance fields (statue_sdf.py), then decimated
# --------------------------------------------------------------------------
sys.path.insert(0, __import__("os").path.dirname(__import__("os").path.abspath(__file__)))
import statue_sdf  # noqa: E402


def build_statue(name, crowned):
    R = root(name)
    (hv, hf), (bv, bf) = statue_sdf.statue(crowned)
    for part, v, f, ratio in (("head", hv, hf, 0.11), ("body", bv, bf, 0.085)):
        ob = mesh(f"{name}_{part}", v, f, "Statue", R)
        dm = ob.modifiers.new("decimate", "DECIMATE")
        dm.ratio = ratio
    jew = []
    if not crowned:
        jew.append(prim("ico", loc=(0, -0.119, 1.253), scale=(0.0065,) * 3, sub=2))     # urna
        jew.append(prim("ico", loc=(0, -0.045, 1.385), scale=(0.018, 0.012, 0.02), sub=2))  # ushnisha jewel
    else:
        for k in range(5):
            a = -math.pi / 2 + (k - 2) * 0.55
            jew.append(prim("ico", loc=(0.138 * math.cos(a), 0.012 + 0.148 * math.sin(a) - 0.004, 1.3), scale=(0.0085,) * 3, sub=1))
    from_bm(name + "_jewel", merge(jew), "Jewel", R)
    return R


def halo_bm(cx, cz, y, rx, rz, flame=0.05, point=0.0, nr=22, nt=128):
    """Flat relief plate in the XZ plane facing -Y: concentric ridges, a lotus
    rosette in the middle and a flame-scalloped rim."""
    bm = bmesh.new()
    centre = bm.verts.new((cx, y, cz))
    rows = []
    for j in range(1, nr + 1):
        rr = j / nr
        row = []
        for i in range(nt):
            t = TAU * i / nt
            st = math.sin(t)
            edge = 1 + flame * max(0.0, math.sin(16 * t)) ** 3 * (rr ** 6)
            x = rx * rr * math.cos(t) * edge
            z = rz * rr * st * edge + point * max(0.0, st) ** 10 * rr
            relief = 0.012 * math.cos(rr * TAU * 4) ** 10
            if rr < 0.42:
                relief += 0.016 * abs(math.cos(4 * t)) ** 2 * math.sin(math.pi * rr / 0.42)
            relief += 0.01 * math.sin(math.pi * rr) * 0.5
            row.append(bm.verts.new((cx + x, y - relief, cz + z)))
        rows.append(row)
    for i in range(nt):
        bm.faces.new((centre, rows[0][i], rows[0][(i + 1) % nt]))
    for j in range(nr - 1):
        for i in range(nt):
            bm.faces.new((rows[j][i], rows[j + 1][i], rows[j + 1][(i + 1) % nt], rows[j][(i + 1) % nt]))
    return bm


def build_halo():
    R = root("Halo")
    head = halo_bm(0, 1.24, 0.2, 0.36, 0.36, flame=0.07)
    body = halo_bm(0, 0.70, 0.33, 0.78, 0.95, flame=0.05, point=0.35, nr=26)
    solidify(from_bm("Halo_plate", merge([head, body]), "HaloGold", R), 0.014)
    return R


def build_throne():
    R = root("Throne")
    bm = lotus_bm([
        (14, 1.25, 0.55, 78, 1.05, 0.0, -0.1),
        (14, 1.15, 0.52, 62, 0.95, 0.1, 0.0),
        (12, 1.00, 0.50, 45, 0.80, 0.2, 0.08),
        (10, 0.80, 0.42, 30, 0.62, 0.3, 0.1),
    ])
    solidify(from_bm("Throne_petals", bm, "Petal", R), 0.04)
    seat = prim("cyl", loc=(0, 0, 0.65), scale=(0.95, 0.95, 0.25), seg=32)
    base = prim("cyl", loc=(0, 0, -0.35), scale=(0.9, 0.9, 0.7), seg=32, top=0.7)
    from_bm("Throne_seat", merge([seat, base]), "Pod", R)
    return R


# --------------------------------------------------------------------------
build_lotus()
build_pad()
build_tree()
build_pavilion("Pavilion", w=2.4, d=2.4, tiers=3)
build_pavilion("Palace", w=6.5, d=3.6, tiers=2, story=3.0)
build_railing()
build_stairs()
build_statue("Buddha", crowned=False)
build_statue("Bodhisattva", crowned=True)
build_halo()
build_throne()

# apply modifiers on export; report sizes
for o in scene.objects:
    if o.type == "MESH":
        print(f"{o.name:24s} verts={len(o.data.vertices):6d} dims={tuple(round(x, 2) for x in o.dimensions)}")

bpy.ops.export_scene.gltf(filepath=OUT, export_format="GLB", export_apply=True,
                          export_yup=True, use_selection=False)
print("wrote", OUT)

# Also write the same model as an embedded glTF (pure JSON, buffer as a base64
# data URI) saved as .json, for static hosts that refuse binary model files.
import base64, json, struct
with open(OUT, "rb") as f:
    data = f.read()
pos, doc, binchunk = 12, None, b""
while pos < len(data):
    length, ctype = struct.unpack_from("<II", data, pos)
    chunk = data[pos + 8:pos + 8 + length]
    if ctype == 0x4E4F534A:
        doc = json.loads(chunk)
    elif ctype == 0x004E4942:
        binchunk = chunk
    pos += 8 + length
doc["buffers"][0]["uri"] = "data:application/octet-stream;base64," + base64.b64encode(binchunk).decode()
with open(OUT[:-4] + ".json", "w") as f:
    json.dump(doc, f, separators=(",", ":"))
print("wrote", OUT[:-4] + ".json")
