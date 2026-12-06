"""
Signed-distance sculpting of the seated Buddha / Bodhisattva statues.

Pure numpy + scikit-image (marching cubes) + scipy (KD-tree for hair curls);
build_assets.py turns the returned (verts, faces) into Blender meshes.

Authoring space: metres, Z up, the figure faces -Y, seated height ~1.45 m.
The head is sculpted on a finer grid than the body so the face reads clearly.
"""
import math

import numpy as np
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes

F = np.float32


# ----------------------------------------------------------------- primitives
def sph(X, Y, Z, c, r):
    return np.sqrt((X - c[0]) ** 2 + (Y - c[1]) ** 2 + (Z - c[2]) ** 2) - r


def ell(X, Y, Z, c, r):
    """Ellipsoid (Inigo Quilez's bound)."""
    px, py, pz = (X - c[0]) / r[0], (Y - c[1]) / r[1], (Z - c[2]) / r[2]
    k0 = np.sqrt(px * px + py * py + pz * pz)
    k1 = np.sqrt((px / r[0]) ** 2 + (py / r[1]) ** 2 + (pz / r[2]) ** 2) + 1e-9
    return k0 * (k0 - 1.0) / k1


def cone(X, Y, Z, a, b, ra, rb):
    """Capsule whose radius goes linearly from ra (at a) to rb (at b)."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    ba = b - a
    bb = float(ba @ ba)
    px, py, pz = X - a[0], Y - a[1], Z - a[2]
    h = np.clip((px * ba[0] + py * ba[1] + pz * ba[2]) / bb, 0, 1)
    dx, dy, dz = px - ba[0] * h, py - ba[1] * h, pz - ba[2] * h
    return np.sqrt(dx * dx + dy * dy + dz * dz) - (ra + (rb - ra) * h)


def chain(X, Y, Z, pts, r):
    d = None
    for a, b in zip(pts[:-1], pts[1:]):
        e = cone(X, Y, Z, a, b, r, r)
        d = e if d is None else np.minimum(d, e)
    return d


def ring(X, Y, Z, c, R, r, sy=1.0):
    """Horizontal torus around the Z axis through c."""
    q = np.sqrt((X - c[0]) ** 2 + ((Y - c[1]) / sy) ** 2) - R
    return np.sqrt(q * q + (Z - c[2]) ** 2) - r


def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def sub(a, b, k):
    return smax(a, -b, k)


def sstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


# ----------------------------------------------------------------- head
def head_base(X, Y, Z, crowned):
    d = ell(X, Y, Z, (0, 0.012, 1.225), (0.118, 0.128, 0.135))                 # cranium
    d = smin(d, ell(X, Y, Z, (0, -0.018, 1.145), (0.093, 0.098, 0.088)), 0.05)  # jaw
    for s in (-1, 1):
        d = smin(d, ell(X, Y, Z, (s * 0.056, -0.072, 1.165), (0.045, 0.042, 0.046)), 0.03)  # cheeks
    d = smin(d, ell(X, Y, Z, (0, -0.084, 1.088), (0.036, 0.03, 0.028)), 0.03)   # chin
    d = smin(d, cone(X, Y, Z, (0, 0.012, 0.95), (0, 0.0, 1.12), 0.064, 0.058), 0.04)  # neck
    d = smin(d, cone(X, Y, Z, (0, -0.116, 1.238), (0, -0.139, 1.174), 0.010, 0.0135), 0.012)  # nose
    d = smin(d, ell(X, Y, Z, (0, -0.127, 1.167), (0.022, 0.015, 0.012)), 0.01)   # nose wings
    for s in (-1, 1):
        d = sub(d, ell(X, Y, Z, (s * 0.043, -0.132, 1.214), (0.033, 0.02, 0.019)), 0.015)  # eye sockets
        # long ears with pierced lobes
        d = smin(d, ell(X, Y, Z, (s * 0.121, 0.016, 1.185), (0.017, 0.036, 0.062)), 0.012)
        d = smin(d, ell(X, Y, Z, (s * 0.123, 0.002, 1.100), (0.017, 0.028, 0.040)), 0.012)
        d = sub(d, ell(X, Y, Z, (s * 0.124, 0.002, 1.106), (0.03, 0.0075, 0.018)), 0.004)
        d = sub(d, ell(X, Y, Z, (s * 0.137, 0.014, 1.195), (0.009, 0.022, 0.042)), 0.006)
    if not crowned:
        d = smin(d, ell(X, Y, Z, (0, 0.022, 1.338), (0.074, 0.074, 0.072)), 0.03)  # ushnisha
    else:
        d = smin(d, ell(X, Y, Z, (0, 0.03, 1.39), (0.058, 0.058, 0.095)), 0.03)    # topknot
    # beauty lines of the neck
    for z in (1.035, 1.065):
        d = sub(d, ring(X, Y, Z, (0, 0.008, z), 0.066, 0.0035), 0.004)
    return d


def surface_y(fn, x, z, y0=-0.2, y1=0.05, steps=60):
    """Front-most surface point along +Y at (x, z), by marching + bisection."""
    ys = np.linspace(y0, y1, steps).astype(F)
    v = fn(np.full_like(ys, x), ys, np.full_like(ys, z))
    i = int(np.argmax(v < 0))
    a, b = ys[max(i - 1, 0)], ys[i]
    for _ in range(20):
        m = (a + b) / 2
        if fn(np.array([x], F), np.array([m], F), np.array([z], F))[0] < 0:
            b = m
        else:
            a = m
    return float((a + b) / 2)


def curl_centres(crowned):
    """Snail-shell hair curls on the scalp and the ushnisha."""
    if crowned:
        return np.zeros((0, 3), F)
    pts = []
    def fib(n, c, r, keep):
        g = math.pi * (3 - math.sqrt(5))
        for i in range(n):
            zz = 1 - 2 * (i + 0.5) / n
            rr = math.sqrt(1 - zz * zz)
            p = (c[0] + r[0] * rr * math.cos(g * i), c[1] + r[1] * rr * math.sin(g * i), c[2] + r[2] * zz)
            if keep(p):
                pts.append(p)
    def hairline(p):
        x, y, z = p
        front = np.clip(-y / 0.12, 0, 1)
        zh = 1.185 + 0.08 * front - 0.035 * (abs(x) / 0.12) ** 2 * front
        return z > zh and not (abs(x) > 0.095 and z < 1.24 and y < 0.05)  # keep ears clear
    fib(1050, (0, 0.012, 1.225), (0.121, 0.131, 0.138), hairline)
    fib(330, (0, 0.022, 1.338), (0.077, 0.077, 0.075), lambda p: p[2] > 1.30)
    return np.array(pts, F)


def make_head_fn(crowned):
    centres = curl_centres(crowned)
    tree = cKDTree(centres) if len(centres) else None
    base = lambda X, Y, Z: head_base(X, Y, Z, crowned)

    # face details are placed on the actual surface so they always bite in
    def onface(x, z, dy=0.0):
        return (x, surface_y(base, x, z) + dy, z)

    slits, brows = [], []
    for s in (-1, 1):
        slits.append([onface(s * (0.017 + 0.05 * t), 1.204 - 0.0055 * math.sin(math.pi * t) + 0.003 * t, 0.0012) for t in np.linspace(0, 1, 7)])
        brows.append([onface(s * 0.012, 1.243), onface(s * 0.04, 1.254), onface(s * 0.07, 1.246), onface(s * 0.092, 1.228)])
    lids = [onface(s * 0.042, 1.207, 0.011) for s in (-1, 1)]
    lip_u, lip_l = onface(0, 1.130, 0.0095), onface(0, 1.1145, 0.0105)
    mouth = [onface(x, 1.1225 + 2.6 * x * x, 0.0035 - 2.0 * abs(x) * 0.05) for x in np.linspace(-0.031, 0.031, 7)]
    nostrils = [onface(s * 0.0095, 1.159, 0.004) for s in (-1, 1)]

    def fn(X, Y, Z):
        d = base(X, Y, Z)
        for lid in lids:
            d = smin(d, ell(X, Y, Z, lid, (0.03, 0.011, 0.0115)), 0.006)
        for sl in slits:
            d = sub(d, chain(X, Y, Z, sl, 0.0026), 0.002)
        for br in brows:
            d = smin(d, chain(X, Y, Z, br, 0.0035), 0.005)
        d = smin(d, ell(X, Y, Z, lip_u, (0.03, 0.0105, 0.0085)), 0.005)
        d = smin(d, ell(X, Y, Z, lip_l, (0.025, 0.012, 0.0095)), 0.005)
        d = sub(d, chain(X, Y, Z, mouth, 0.0026), 0.0015)
        for n in nostrils:
            d = sub(d, sph(X, Y, Z, n, 0.0045), 0.002)
        if crowned:
            # jewelled diadem with five standing plaques, hair parted in strands
            d = smin(d, ring(X, Y, Z, (0, 0.012, 1.262), 0.124, 0.011, sy=1.08), 0.006)
            for k in range(5):
                a = -math.pi / 2 + (k - 2) * 0.55
                cx, cy = 0.13 * math.cos(a), 0.012 + 0.14 * math.sin(a)
                d = smin(d, ell(X, Y, Z, (cx, cy, 1.302), (0.025, 0.009, 0.036)), 0.004)
                d = smin(d, sph(X, Y, Z, (cx * 1.06, cy * 1.06 - 0.002, 1.3), 0.007), 0.002)
            hair = (Z > 1.27) & (Z < 1.48)
            d = np.where(hair, d - 0.0018 * np.sin(np.arctan2(Y - 0.02, X) * 46), d)
        if tree is not None:
            band = (d < 0.02) & (Z > 1.15)
            P = np.stack([X[band], Y[band], Z[band]], axis=1)
            q, idx = tree.query(P)
            c = centres[idx]
            # curl = sphere with a spiral groove, so each one reads as a snail shell
            v = P - c
            ang = np.arctan2(v[:, 1], v[:, 0])
            groove = 0.0012 * np.sin(ang * 1.0 + q * 900.0)
            d[band] = smin(d[band], q - 0.0102 + groove, 0.002)
        return d
    return fn


# ----------------------------------------------------------------- body
def make_body_fn(crowned):
    def fn(X, Y, Z):
        d = ell(X, Y, Z, (0, 0.04, 0.36), (0.29, 0.23, 0.17))                    # pelvis
        d = smin(d, ell(X, Y, Z, (0, 0.012, 0.56), (0.215, 0.165, 0.18)), 0.07)   # abdomen
        d = smin(d, ell(X, Y, Z, (0, 0.022, 0.78), (0.245, 0.155, 0.17)), 0.07)   # chest
        for s in (-1, 1):
            d = smin(d, ell(X, Y, Z, (s * 0.1, -0.085, 0.82), (0.1, 0.06, 0.07)), 0.05)
            d = smin(d, ell(X, Y, Z, (s * 0.235, 0.03, 0.9), (0.1, 0.1, 0.085)), 0.06)
            d = smin(d, cone(X, Y, Z, (s * 0.22, 0.04, 0.92), (0, 0.03, 0.99), 0.06, 0.06), 0.05)
            d = smin(d, cone(X, Y, Z, (s * 0.29, 0.04, 0.86), (s * 0.345, -0.01, 0.56), 0.075, 0.063), 0.04)
            d = smin(d, cone(X, Y, Z, (s * 0.345, -0.01, 0.56), (s * 0.13, -0.225, 0.36), 0.06, 0.046), 0.03)
            # wide sleeves falling from the forearms
            d = smin(d, ell(X, Y, Z, (s * 0.27, -0.11, 0.41), (0.09, 0.15, 0.1)), 0.06)
            # thighs in the lotus posture
            d = smin(d, cone(X, Y, Z, (s * 0.1, 0.0, 0.2), (s * 0.42, -0.2, 0.13), 0.13, 0.1), 0.05)
        d = smin(d, cone(X, Y, Z, (0, 0.02, 0.9), (0, 0.012, 0.975), 0.062, 0.056), 0.04)  # neck root
        # crossed shins and the upturned sole
        d = smin(d, cone(X, Y, Z, (-0.42, -0.2, 0.135), (0.2, -0.245, 0.235), 0.085, 0.06), 0.04)
        d = smin(d, cone(X, Y, Z, (0.42, -0.2, 0.1), (-0.2, -0.18, 0.12), 0.085, 0.06), 0.04)
        d = smin(d, ell(X, Y, Z, (0.25, -0.255, 0.268), (0.115, 0.052, 0.038)), 0.02)
        for k in range(5):  # toes
            d = smin(d, sph(X, Y, Z, (0.35 + 0.012 * k, -0.29 + 0.02 * k, 0.272), 0.016 - 0.0015 * k), 0.008)
        # robe draped over the lap and the hem in front of the seat
        d = smin(d, ell(X, Y, Z, (0, -0.08, 0.15), (0.56, 0.33, 0.15)), 0.08)
        d = smin(d, ell(X, Y, Z, (0, -0.29, 0.06), (0.42, 0.12, 0.07)), 0.05)
        # hands in dhyana mudra: right over left, thumbs touching
        d = smin(d, ell(X, Y, Z, (0, -0.255, 0.322), (0.115, 0.066, 0.022)), 0.012)
        d = smin(d, ell(X, Y, Z, (0, -0.268, 0.344), (0.112, 0.064, 0.021)), 0.008)
        for f in range(4):  # finger grooves on the upper hand
            x = -0.065 + 0.03 * f
            d = sub(d, cone(X, Y, Z, (x, -0.33, 0.362), (x, -0.22, 0.362), 0.003, 0.003), 0.003)
        for s in (-1, 1):
            d = smin(d, cone(X, Y, Z, (s * 0.075, -0.295, 0.35), (s * 0.006, -0.305, 0.388), 0.014, 0.012), 0.008)

        # ---- drapery: folds and robe edges (displacements)
        torso = sstep(0.35, 0.45, Z) * (1 - sstep(0.9, 0.98, Z))
        d = d - 0.0022 * torso * np.sin(55 * (Z + 0.55 * X - 0.9 * X * X)) * sstep(0.0, -0.08, Y - 0.03)
        lap = 1 - sstep(0.22, 0.32, Z)
        d = d - 0.0045 * lap * np.sin(26 * np.arctan2(Y + 0.05, X))
        sleeve = sstep(0.3, 0.38, Z) * (1 - sstep(0.5, 0.58, Z)) * sstep(0.16, 0.22, np.abs(X))
        d = d - 0.003 * sleeve * np.sin(90 * (Z + 0.3 * Y))
        # diagonal robe edge from the left shoulder to the right waist, plus a sash
        s_edge = (0.55 * (X - 0.2) - 0.83 * (Z - 0.93))
        d = d - 0.006 * (1 - sstep(0.006, 0.014, np.abs(s_edge))) * sstep(0.0, -0.05, Y) * sstep(0.48, 0.55, Z)
        d = d - 0.005 * (1 - sstep(0.008, 0.015, np.abs(Z - 0.52))) * sstep(0.0, -0.08, Y)
        if crowned:
            # beaded necklace hanging on the chest
            t = np.clip((X + 0.13) / 0.26, 0, 1)
            zc = 0.86 - 0.11 * np.sin(np.pi * t)
            bead = (1 - sstep(0.008, 0.016, np.abs(Z - zc))) * (np.abs(X) < 0.13) * sstep(0.0, -0.06, Y)
            d = d - 0.009 * bead * (0.6 + 0.4 * np.abs(np.sin(X * 160)))
        return d
    return fn


# ----------------------------------------------------------------- meshing
def mesh_sdf(fn, bmin, bmax, h, chunk=20):
    xs = np.arange(bmin[0], bmax[0] + h, h, dtype=F)
    ys = np.arange(bmin[1], bmax[1] + h, h, dtype=F)
    zs = np.arange(bmin[2], bmax[2] + h, h, dtype=F)
    vol = np.empty((len(xs), len(ys), len(zs)), F)
    for k0 in range(0, len(zs), chunk):
        X, Y, Z = np.meshgrid(xs, ys, zs[k0:k0 + chunk], indexing="ij")
        vol[:, :, k0:k0 + chunk] = fn(X, Y, Z)
    # close the volume so the cut at the head/body boundary becomes a cap
    vol[[0, -1], :, :] = vol[:, [0, -1], :] = 1.0
    vol[:, :, [0, -1]] = 1.0
    verts, faces, _, _ = marching_cubes(vol, 0.0, spacing=(h, h, h), gradient_direction="ascent")
    return verts + np.asarray(bmin, F), faces


def statue(crowned=False, head_h=0.0016, body_h=0.0045):
    head = mesh_sdf(make_head_fn(crowned), (-0.17, -0.18, 1.0), (0.17, 0.16, 1.5), head_h)
    body = mesh_sdf(make_body_fn(crowned), (-0.66, -0.45, -0.02), (0.66, 0.30, 1.04), body_h)
    return head, body
