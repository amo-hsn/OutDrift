"""Version 3 models, rebuilt from the approved turnaround sheets in Tools/Blender/Concepts.

Enemy faction: warm charcoal-bronze curved armour, plum-black shadows and bright
red-orange glow seams, engines and core eyes. Crescent and blade shapes, so they
never read as the player's grey jet fighters.

Front of every model = Blender -Y (Unity +Z). Marker names (Muzzle Left, Weak Point 1,
Drone Launch ...) match the ones OutDriftBuilder looks up, so prefabs keep working."""
import math
import random
import bpy
import bmesh
from mathutils import Vector
from nr_lib import *
from nr_lib import _finish
import models_v2  # noqa: F401  (registers the v2 palette entries this file also uses)

PALETTE.update({
    "Faction Bronze": ("6B5444", 0.55, 0.42, 0.0),
    "Faction Plate":  ("4A3A33", 0.60, 0.48, 0.0),
    "Faction Dark":   ("241A22", 0.65, 0.55, 0.0),
    "Faction Plum":   ("3B1E54", 0.50, 0.50, 0.0),
    "Faction Glow":   ("FF5A36", 0.00, 0.25, 7.0),
    "Faction Engine": ("FF7A4D", 0.00, 0.20, 9.0),
    "Navy Panel":     ("2A3150", 0.60, 0.45, 0.0),
    "Wreck Hull":     ("8A919E", 0.55, 0.45, 0.0),
    "Wreck Dark":     ("3A3F4A", 0.60, 0.55, 0.0),
    "Scorch":         ("2A2526", 0.20, 0.90, 0.0),
    "Dead Cyan":      ("38BDF8", 0.00, 0.30, 1.2),
    "Spark":          ("FFB86B", 0.00, 0.20, 8.0),
    "Repair Glow":    ("3DDC97", 0.00, 0.20, 5.0),
    "Station Hull":   ("5C6475", 0.55, 0.45, 0.0),
    "Station Deck":   ("3A4152", 0.50, 0.70, 0.0),
    "Station Navy":   ("1A1B3A", 0.55, 0.55, 0.0),
    "Magenta Light":  ("DB2777", 0.00, 0.30, 5.0),
    "Faction Glass":  ("1A1426", 0.10, 0.05, 0.0),
})


# ------------------------------------------------------------------ shape helpers
def bez(p0, p1, p2, n):
    """Points along a quadratic Bezier (2D), including both ends."""
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c = (1 - t) ** 2, 2 * (1 - t) * t, t * t
        out.append((a * p0[0] + b * p1[0] + c * p2[0], a * p0[1] + b * p1[1] + c * p2[1]))
    return out


def _strip(name, A, B, thick_at, z_at, material, parent, bevel=0.0, round_edges=0):
    """Solid strip between two matching polylines A and B (same point count): quads only, so curved
    concave shapes shade cleanly. thick_at / z_at give thickness and centre height per point."""
    bm = bmesh.new()

    def col(P):
        bot, top = [], []
        for (x, y) in P:
            t, zc = thick_at(x, y) * 0.5, z_at(x, y)
            bot.append(bm.verts.new((x, y, zc - t)))
            top.append(bm.verts.new((x, y, zc + t)))
        return bot, top

    ab, at = col(A)
    bb, bt = col(B)
    n = len(A)
    for i in range(n - 1):
        bm.faces.new((at[i], at[i + 1], bt[i + 1], bt[i]))      # top
        bm.faces.new((ab[i], bb[i], bb[i + 1], ab[i + 1]))      # bottom
        bm.faces.new((ab[i], ab[i + 1], at[i + 1], at[i]))      # side A
        bm.faces.new((bb[i], bt[i], bt[i + 1], bb[i + 1]))      # side B
    for k in (0, n - 1):                                        # end caps
        if (A[k][0] - B[k][0]) ** 2 + (A[k][1] - B[k][1]) ** 2 > 1e-8:
            bm.faces.new((ab[k], at[k], bt[k], bb[k]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    from nr_lib import _link_mesh
    ob = _link_mesh(name, bm, material, parent)
    _finish(ob, bevel=bevel, smooth_angle=50)
    if round_edges:
        s = ob.modifiers.new("Round", "SUBSURF")
        s.levels = s.render_levels = round_edges
    return ob


class Wing:
    """A curved crescent armour wing (left side, x < 0) and the parts that follow its shape.
    pts = (root_back, outer_ctrl, tip, inner_ctrl, root_front)."""

    def __init__(self, pts, root_thick, tip_thick, z=0.0, droop=0.0):
        self.p = pts
        self.rt, self.tt, self.z, self.droop = root_thick, tip_thick, z, droop
        self.span = max(abs(pts[0][0]), abs(pts[1][0]) * 0.8, abs(pts[2][0]))
        self.x0 = abs(pts[0][0])

    def f(self, x):  # 0 at the root, 1 at the outer end
        return max(0.0, min(1.0, (abs(x) - self.x0) / max(self.span - self.x0, 1e-3)))

    def thick(self, x, y):
        return self.rt + (self.tt - self.rt) * self.f(x)

    def mid(self, x, y):  # wings droop slightly toward the tips, like the sheets' side views
        return self.z - self.droop * self.f(x) ** 1.5

    def top(self, x, y):
        return self.mid(x, y) + self.thick(x, y) * 0.5

    def curves(self, n=18):
        """Outer edge (root_back -> tip) and inner edge (root_front -> tip), same point count."""
        rb, oc, tip, ic, rf = self.p
        return bez(rb, oc, tip, n), bez(rf, ic, tip, n)

    def band(self, t0, t1, o1, o2, n=12):
        """Strip along the outer edge between curve params t0..t1, from o1 to o2 metres inward."""
        rb, oc, tip, ic, rf = self.p
        pts = bez(rb, oc, tip, 60)
        a, b = int(t0 * 60), max(int(t0 * 60) + 2, int(t1 * 60))
        seg = pts[a:b + 1]
        step = max(1, len(seg) // n)
        seg = seg[::step] + ([seg[-1]] if (len(seg) - 1) % step else [])
        outer, inner = [], []
        for i, (x, y) in enumerate(seg):
            k = min(i, len(seg) - 2)
            dx, dy = seg[k + 1][0] - seg[k][0], seg[k + 1][1] - seg[k][1]
            L = math.hypot(dx, dy) or 1.0
            nx, ny = dy / L, -dx / L
            if nx * (ic[0] - x) + ny * (ic[1] - y) < 0:
                nx, ny = -nx, -ny
            outer.append((x + nx * o1, y + ny * o1))
            inner.append((x + nx * o2, y + ny * o2))
        return outer, inner

    def build(self, r, name, material="Faction Bronze", round_edges=1):
        A, B = self.curves()
        return _strip(name, A, B, self.thick, self.mid, material, r, round_edges=round_edges)

    def plate(self, r, name, t0, t1, o1, o2, height, material="Faction Plate", sink=0.25):
        """Raised armour plate lying on the wing's top surface."""
        A, B = self.band(t0, t1, o1, o2)
        return _strip(name, A, B, lambda x, y: height,
                      lambda x, y: self.top(x, y) + height * 0.5 - sink * height, material, r, bevel=0.02)

    def rim(self, r, name, width, material="Faction Glow"):
        """Glowing rim along the outer edge, slightly thicker than the wing so it shows from every side."""
        A, B = self.band(0.0, 1.0, -0.04, width, n=24)
        return _strip(name, A, B, lambda x, y: self.thick(x, y) * 0.72, self.mid, material, r)


def wing_pair(r, name, w, plates=(), slots=(), rim=None, material="Faction Bronze"):
    """Builds a left wing with its plates, glow slots and rim, then mirrors everything to the right."""
    parts = [w.build(r, name + " Left", material)]
    for i, (t0, t1, o1, o2, h) in enumerate(plates):
        parts.append(w.plate(r, "%s Plate Left %d" % (name, i + 1), t0, t1, o1, o2, h))
    for i, (t0, t1, o1, o2, h) in enumerate(slots):
        parts.append(w.plate(r, "%s Glow Left %d" % (name, i + 1), t0, t1, o1, o2, h, "Faction Glow", sink=0.5))
    if rim:
        parts.append(w.rim(r, name + " Rim Left", rim))
    for ob in parts:
        mirror_x(ob, ob.name.replace("Left", "Right"))
    return parts


def eye(r, name, loc, radius, rim_mat="Faction Dark"):
    """Glowing red-orange core eye set in an armoured socket, facing forward (-Y)."""
    torus(name + " Socket", radius * 1.15, radius * 0.28, rim_mat, r, loc, (90, 0, 0), 32, 8)
    sphere(name, radius, "Faction Glow", r, (loc[0], loc[1] + radius * 0.2, loc[2]), (1, 0.6, 1), 20, 10)
    sphere(name + " Hot Core", radius * 0.42, "Faction Engine", r, (loc[0], loc[1] - radius * 0.3, loc[2]), (1, 0.5, 1), 16, 8)
    for k in range(6):
        a = math.radians(k * 60 + 30)
        box("%s Iris %d" % (name, k + 1), (radius * 0.55, radius * 0.2, radius * 0.24), rim_mat, r,
            (loc[0] + math.cos(a) * radius * 1.12, loc[1] - radius * 0.12, loc[2] + math.sin(a) * radius * 1.12),
            (0, -(k * 60 + 30) - 90, 0), bevel=radius * 0.05)


def engine(r, name, x, y, z, radius, length=None):
    """Rear engine pod: bronze shroud, dark ring, bright glow disc and a flame marker."""
    length = length or radius * 1.6
    cyl(name, radius, length, "Faction Plate", r, (x, y, z), (90, 0, 0), radius2=radius * 0.88, verts=24, cap=False)
    torus(name + " Ring", radius * 0.92, radius * 0.12, "Faction Dark", r, (x, y + length * 0.5, z), (90, 0, 0), 24, 6)
    cyl(name + " Nozzle", radius * 0.8, length * 0.55, "Faction Dark", r, (x, y + length * 0.22, z), (90, 0, 0),
        verts=24, radius2=radius * 0.72, bevel=0.0, cap=False)
    cyl(name + " Glow", radius * 0.78, 0.04, "Faction Engine", r, (x, y - length * 0.05, z), (90, 0, 0), bevel=0.0)
    cyl(name + " Cone", radius * 0.3, length * 0.3, "Faction Dark", r, (x, y + length * 0.08, z), (90, 0, 0),
        verts=16, radius2=radius * 0.06, bevel=0.0)
    marker(name + " Flame", r, (x, y + length * 0.6, z))


def turret(r, name, x, y, z, size, barrels=2):
    """Twin-barrel turret on a round base, barrels pointing forward."""
    cyl(name + " Base", size * 0.9, size * 0.45, "Faction Dark", r, (x, y, z), verts=18)
    sphere(name, size * 0.75, "Faction Plate", r, (x, y, z + size * 0.3), (1, 1.1, 0.7), 18, 9)
    for k in range(barrels):
        off = (k - (barrels - 1) / 2) * size * 0.45
        cyl("%s Barrel %d" % (name, k + 1), size * 0.11, size * 1.8, "Faction Dark", r,
            (x + off, y - size * 1.1, z + size * 0.35), (90, 0, 0))
        cyl("%s Sleeve %d" % (name, k + 1), size * 0.17, size * 0.5, "Faction Plate", r,
            (x + off, y - size * 0.45, z + size * 0.35), (90, 0, 0), verts=16)
        cyl("%s Muzzle %d" % (name, k + 1), size * 0.16, size * 0.28, "Faction Plate", r,
            (x + off, y - size * 1.9, z + size * 0.35), (90, 0, 0), verts=16, cap=False)
    box(name + " Light", (size * 0.6, 0.05, size * 0.1), "Faction Glow", r, (x, y - size * 0.62, z + size * 0.5), bevel=0.0)


def body(name, sections, r, material="Faction Bronze"):
    return loft(name, sections, material, r, segs=28, subsurf=1)


def crescent(name, root_back, outer_ctrl, tip, inner_ctrl, root_front, thickness, material, parent,
             taper=0.55, z=0.0, n=14, round_edges=1):
    """Small curved blade (fins, prow arms): rounded crescent slab, left side."""
    w = Wing((root_back, outer_ctrl, tip, inner_ctrl, root_front), thickness, thickness * (1 - taper), z)
    return w.build(parent, name, material, round_edges)


# ------------------------------------------------------------------ enemy fleet
def build_boss():
    """Flagship 2187: slim crescent dreadnought with a hammerhead prow and a core eye.
    Model is ~30 m long and ~28 m wide (scaled 1.3x in game)."""
    r = root("Enemy Boss")
    body("Hull", [(-12.6, 0, 0.2, 1.2, 0.9, 2.4), (-10.5, 0, 0.4, 2.0, 1.5, 2.6), (-5.5, 0, 0.5, 2.5, 1.9, 2.8),
                  (2.0, 0, 0.5, 2.8, 2.0, 3.0), (9.0, 0, 0.4, 2.6, 1.8, 3.0), (13.4, 0, 0.2, 2.0, 1.3, 2.6)], r)
    for i, (y0, y1) in enumerate(((-9.8, -6.2), (-5.6, -1.4), (-0.8, 3.4), (4.0, 8.6))):
        body("Armor Band %d" % (i + 1), [(y0, 0, 0.6, 2.3, 1.75, 2.8), ((y0 + y1) / 2, 0, 0.6, 2.75, 2.05, 3.0),
                                         (y1, 0, 0.6, 2.55, 1.9, 2.9)], r, "Faction Plate")
    body("Spine Ridge", [(-10.0, 0, 1.9, 0.4, 0.4, 2.4), (-6.0, 0, 2.5, 1.0, 0.7, 2.6), (4.0, 0, 2.6, 1.1, 0.8, 2.8),
                         (10.0, 0, 2.0, 0.5, 0.4, 2.6)], r, "Faction Dark")
    body("Keel", [(-9.0, 0, -1.5, 0.8, 0.5, 2.4), (0.0, 0, -2.0, 1.9, 1.0, 2.8), (9.0, 0, -1.5, 1.2, 0.6, 2.6)],
         r, "Faction Dark")
    # Hammerhead prow: two hooked arms around the core eye.
    pair(lambda n: crescent(n, (-1.6, -8.8), (-8.0, -8.0), (-7.2, -14.2), (-4.6, -11.6), (-1.6, -12.6),
                            1.7, "Faction Bronze", r, taper=0.45, z=0.4), "Prow Arm Left", "Prow Arm Right")
    pair(lambda n: box(n, (0.12, 2.0, 0.3), "Faction Glow", r, (-4.6, -11.2, 1.25), (0, 0, 32), bevel=0.0),
         "Prow Seam Left", "Prow Seam Right")
    eye(r, "Core Eye", (0, -13.2, 0.4), 1.6)
    # Main crescent wings: sweep out from the hull and hook forward at the tips.
    w = Wing(((-2.8, 10.5), (-17.5, 9.5), (-14.0, -10.0), (-9.4, 0.6), (-2.8, -3.2)), 2.4, 0.5, 0.0, 0.9)
    wing_pair(r, "Wing", w,
              plates=[(0.02, 0.34, 0.9, 3.6, 0.45), (0.38, 0.66, 0.9, 3.2, 0.45), (0.70, 0.93, 0.8, 2.2, 0.4)],
              slots=[(0.345, 0.375, 1.0, 3.2, 0.5), (0.665, 0.695, 0.9, 2.9, 0.5)],
              rim=0.55)
    # Hull glow seams, vents and bridge.
    for i, y in enumerate((-7.0, -3.0, 1.0, 5.0)):
        pair(lambda n, y=y: box(n, (0.14, 1.6, 0.36), "Faction Glow", r, (-2.75, y + 1.0, 1.0), (0, 0, -4), bevel=0.0),
             "Hull Seam Left %d" % (i + 1), "Hull Seam Right %d" % (i + 1))
    for i, y in enumerate((-4.5, -2.0, 0.5)):
        box("Vent %d" % (i + 1), (2.0, 0.35, 0.22), "Faction Dark", r, (0, y, 3.15), bevel=0.04)
    box("Bridge", (2.4, 3.2, 1.3), "Faction Plate", r, (0, 6.0, 3.2), bevel=0.35)
    box("Bridge Window", (2.0, 0.06, 0.32), "Faction Glow", r, (0, 4.38, 3.4), bevel=0.0)
    sphere("Bridge Glass", 1.0, "Faction Glass", r, (0, 5.2, 3.85), (1.0, 1.4, 0.45), 24, 12)
    cyl("Antenna", 0.08, 3.0, "Faction Dark", r, (0.6, 6.8, 5.1))
    sphere("Antenna Light", 0.22, "Faction Glow", r, (0.6, 6.8, 6.6))
    # Turrets on the wings (the two side weak points) and one on the spine.
    turret(r, "Turret Left", -7.2, -0.8, w.top(-7.2, -0.8) + 0.1, 1.4)
    turret(r, "Turret Right", 7.2, -0.8, w.top(-7.2, -0.8) + 0.1, 1.4)
    turret(r, "Turret Spine", 0, -7.4, 3.0, 1.0)
    # Engines along the rear edge.
    for x, rad in ((-1.7, 1.05), (1.7, 1.05), (-5.0, 0.8), (5.0, 0.8)):
        engine(r, "Engine %s%.0f" % ("L" if x < 0 else "R", abs(x)), x, 13.4 if abs(x) < 3 else 10.6,
               0.2 if abs(x) < 3 else -0.1, rad)
    # Game markers (names used by OutDriftBuilder / BossController).
    tz = w.top(-7.2, -0.8)
    marker("Weak Point 1", r, (0, -14.0, 0.4))
    marker("Weak Point 2", r, (-7.2, -0.8, tz + 1.2))
    marker("Weak Point 3", r, (7.2, -0.8, tz + 1.2))
    marker("Cannon Muzzle Left", r, (-7.2, -3.6, tz + 0.7))
    marker("Cannon Muzzle Right", r, (7.2, -3.6, tz + 0.7))
    marker("Cannon Muzzle Center", r, (0, -15.0, 0.4))
    marker("Drone Launch", r, (0, -11.5, -1.8))
    return r


def build_gunship():
    """Enemy Gunship, ~10 m: stubby crescent escort with two heavy side cannon pods."""
    r = root("Enemy Gunship")
    body("Hull", [(-4.6, 0, 0.1, 0.55, 0.45, 2.4), (-3.6, 0, 0.2, 1.15, 0.85, 2.6), (-0.5, 0, 0.25, 1.55, 1.1, 2.8),
                  (3.0, 0, 0.2, 1.45, 1.0, 2.8), (4.6, 0, 0.1, 1.05, 0.75, 2.6)], r)
    body("Spine", [(-3.2, 0, 1.05, 0.25, 0.2, 2.4), (-0.5, 0, 1.35, 0.6, 0.4, 2.6), (3.0, 0, 1.05, 0.35, 0.3, 2.6)],
         r, "Faction Plate")
    eye(r, "Eye", (0, -4.4, 0.2), 0.55)
    sphere("Bridge Glass", 0.5, "Faction Glass", r, (0, -2.6, 1.0), (0.8, 1.6, 0.45), 20, 10)
    pair(lambda n: loft(n, [(-3.2, -1.05, 0.25, 0.14, 0.6, 2.6), (-0.5, -1.5, 0.3, 0.18, 0.85, 2.8),
                            (2.6, -1.38, 0.25, 0.16, 0.75, 2.6)], "Faction Plate", r, segs=18, subsurf=1),
         "Armor Plate Left", "Armor Plate Right")
    w = Wing(((-1.3, 3.6), (-6.2, 3.1), (-4.9, -4.4), (-3.4, -0.3), (-1.3, -2.0)), 0.9, 0.22, 0.0, 0.35)
    wing_pair(r, "Wing", w, plates=[(0.05, 0.48, 0.35, 1.3, 0.18), (0.54, 0.9, 0.3, 1.1, 0.16)],
              slots=[(0.49, 0.53, 0.4, 1.1, 0.2)], rim=0.2)
    # Heavy side weapon pods (what sets it apart from the flagship and fighter).
    pair(lambda n: cyl(n, 0.6, 3.4, "Faction Plate", r, (-3.7, -0.6, -0.25), (90, 0, 0), radius2=0.45, verts=20),
         "Cannon Pod Left", "Cannon Pod Right")
    pair(lambda n: torus(n, 0.62, 0.08, "Faction Dark", r, (-3.7, 0.4, -0.25), (90, 0, 0), 24, 6),
         "Cannon Pod Band Left", "Cannon Pod Band Right")
    pair(lambda n: cyl(n, 0.18, 1.8, "Faction Dark", r, (-3.7, -3.0, -0.25), (90, 0, 0)), "Cannon Left", "Cannon Right")
    pair(lambda n: cyl(n, 0.28, 0.4, "Faction Plate", r, (-3.7, -3.85, -0.25), (90, 0, 0), verts=20, cap=False),
         "Cannon Muzzle Left", "Cannon Muzzle Right")
    pair(lambda n: box(n, (0.7, 0.05, 0.2), "Faction Glow", r, (-3.7, -2.32, 0.25), bevel=0.0),
         "Cannon Light Left", "Cannon Light Right")
    turret(r, "Turret", 0, -1.2, 1.5, 0.6)
    for i, y in enumerate((-2.0, 0.2, 2.2)):
        pair(lambda n, y=y: box(n, (0.07, 1.2, 0.2), "Faction Glow", r, (-1.52, y, 0.45), bevel=0.0),
             "Seam Left %d" % (i + 1), "Seam Right %d" % (i + 1))
    for x in (-0.8, 0.8):
        engine(r, "Engine %s" % ("Left" if x < 0 else "Right"), x, 4.7, 0.15, 0.58)
    marker("Muzzle Top", r, (0, -2.6, 1.9))
    marker("Muzzle Left", r, (-3.7, -4.0, -0.25))
    marker("Muzzle Right", r, (3.7, -4.0, -0.25))
    return r


def build_fighter():
    """Enemy Fighter, ~7 m: narrow body with two long, thin hooked blade wings."""
    r = root("Enemy Fighter")
    body("Hull", [(-3.0, 0, 0.0, 0.12, 0.1, 2.2), (-2.2, 0, 0.05, 0.45, 0.35, 2.4), (-0.2, 0, 0.1, 0.75, 0.5, 2.6),
                  (1.8, 0, 0.08, 0.6, 0.42, 2.6), (2.6, 0, 0.05, 0.4, 0.3, 2.4)], r)
    body("Canopy Ridge", [(-1.6, 0, 0.35, 0.12, 0.1, 2.2), (-0.4, 0, 0.55, 0.35, 0.22, 2.4),
                          (1.2, 0, 0.45, 0.25, 0.16, 2.4)], r, "Faction Plate")
    eye(r, "Eye", (0, -0.9, 0.62), 0.24)
    sphere("Canopy Glass", 0.3, "Faction Glass", r, (0, -0.15, 0.62), (0.75, 2.1, 0.55), 20, 10)
    pair(lambda n: loft(n, [(-1.6, -0.38, 0.12, 0.08, 0.26, 2.6), (-0.4, -0.55, 0.14, 0.1, 0.34, 2.8),
                            (1.0, -0.48, 0.12, 0.09, 0.3, 2.6)], "Faction Plate", r, segs=16, subsurf=1),
         "Armor Plate Left", "Armor Plate Right")
    w = Wing(((-0.65, 2.3), (-4.6, 2.5), (-3.4, -3.8), (-2.4, 0.3), (-0.65, -0.9)), 0.42, 0.08, 0.0, 0.3)
    wing_pair(r, "Wing", w, plates=[(0.05, 0.55, 0.18, 0.62, 0.08)], slots=[(0.58, 0.62, 0.2, 0.5, 0.1)], rim=0.1)
    pair(lambda n: cyl(n, 0.13, 1.2, "Faction Dark", r, (-1.3, -0.6, 0.28), (90, 0, 0)), "Gun Left", "Gun Right")
    pair(lambda n: cyl(n, 0.18, 0.22, "Faction Plate", r, (-1.3, -1.15, 0.28), (90, 0, 0), verts=16, cap=False),
         "Gun Muzzle Left", "Gun Muzzle Right")
    pair(lambda n: sphere(n, 0.2, "Faction Plate", r, (-1.3, 0.1, 0.28), (1, 1.4, 0.8), 14, 7),
         "Gun Mount Left", "Gun Mount Right")
    pair(lambda n: box(n, (0.05, 1.0, 0.1), "Faction Glow", r, (-0.62, 0.6, 0.3), bevel=0.0), "Seam Left", "Seam Right")
    for x in (-0.38, 0.38):
        engine(r, "Engine %s" % ("Left" if x < 0 else "Right"), x, 2.75, 0.05, 0.3)
    marker("Muzzle Left", r, (-1.3, -1.25, 0.28))
    marker("Muzzle Right", r, (1.3, -1.25, 0.28))
    return r


def build_kamikaze():
    """Enemy Kamikaze, ~3.5 m: armoured dart with a glowing core showing through side vents."""
    r = root("Enemy Kamikaze")
    body("Warhead", [(-1.8, 0, 0, 0.02, 0.02, 2), (-1.2, 0, 0, 0.22, 0.2, 2.2), (-0.5, 0, 0, 0.36, 0.3, 2.4),
                     (-0.2, 0, 0, 0.38, 0.32, 2.4)], r, "Faction Plate")
    body("Body", [(-0.3, 0, 0, 0.36, 0.3, 2.4), (0.6, 0, 0, 0.42, 0.34, 2.6), (1.5, 0, 0, 0.3, 0.26, 2.4)], r)
    body("Armor Collar", [(-0.42, 0, 0, 0.4, 0.34, 2.4), (-0.25, 0, 0, 0.45, 0.38, 2.6), (-0.08, 0, 0, 0.42, 0.35, 2.4)],
         r, "Faction Dark")
    for i, y in enumerate((-0.05, 0.35, 0.75)):
        pair(lambda n, y=y: box(n, (0.05, 0.22, 0.14), "Faction Glow", r, (-0.42, y, 0.05), bevel=0.0),
             "Vent Left %d" % (i + 1), "Vent Right %d" % (i + 1))
    box("Top Vent", (0.16, 0.7, 0.04), "Faction Glow", r, (0, 0.3, 0.34), bevel=0.0)
    for i, y in enumerate((-1.15, -0.75)):
        pair(lambda n, y=y: box(n, (0.04, 0.25, 0.06), "Faction Glow", r, (-0.2 - (y + 1.2) * 0.2, y, 0.1),
                                (0, 0, -18), bevel=0.0), "Nose Seam Left %d" % (i + 1), "Nose Seam Right %d" % (i + 1))
    fin = Wing(((-0.3, 1.35), (-1.7, 1.45), (-1.35, -0.05), (-0.85, 0.7), (-0.3, 0.35)), 0.12, 0.03, 0.0, 0.1)
    wing_pair(r, "Fin", fin, rim=0.05)
    f = crescent("Fin Top", (-0.05, 1.45), (-0.85, 1.65), (-0.55, 0.75), (-0.32, 1.05), (-0.05, 0.9), 0.08,
                 "Faction Bronze", r, taper=0.6, n=8)
    place(f, (0, 0, 0.24), (0, 90, 0))
    for x in (-0.16, 0.16):
        engine(r, "Engine %s" % ("Left" if x < 0 else "Right"), x, 1.6, 0.0, 0.16)
    return r


def build_drone():
    """Enemy Drone, ~3 m wide: rounded armour shell around one big eye, two attached blade fins."""
    r = root("Enemy Drone")
    sphere("Shell", 0.9, "Faction Bronze", r, (0, 0.05, 0), (1, 1.05, 0.55), 28, 14)
    sphere("Shell Top", 0.62, "Faction Plate", r, (0, 0.18, 0.26), (1, 1.1, 0.45), 24, 12)
    torus("Shell Band", 0.9, 0.06, "Faction Dark", r, (0, 0.05, -0.02), (0, 0, 0), 40, 6, flat=0.8)
    eye(r, "Eye", (0, -0.86, 0.0), 0.3)
    for i, a in enumerate((-35, 0, 35)):
        box("Seam %d" % (i + 1), (0.06, 0.55, 0.05), "Faction Glow", r,
            (math.sin(math.radians(a)) * 0.5, 0.3, 0.48), (0, 0, -a), bevel=0.0)
    blade = Wing(((-0.72, 0.62), (-1.65, 0.45), (-1.2, -1.05), (-0.98, -0.2), (-0.72, -0.35)), 0.2, 0.05, 0.0, 0.0)
    wing_pair(r, "Blade", blade, rim=0.06)
    pair(lambda n: box(n, (0.34, 0.55, 0.28), "Faction Dark", r, (-0.8, 0.15, 0.0), bevel=0.06),
         "Fin Mount Left", "Fin Mount Right")
    for name, x in (("Left", -0.3), ("Center", 0.0), ("Right", 0.3)):
        engine(r, "Engine " + name, x, 0.98, 0.02, 0.13)
    return r


# ------------------------------------------------------------------ obstacles (player-side wrecks, enemy wall)
def girder(name, parent, length, loc, rot, w=0.5, mat="Wreck Dark"):
    """Triangular truss girder along local Y."""
    g = root(name)
    g.parent = parent
    g.location = loc
    g.rotation_euler = [math.radians(a) for a in rot]
    for k, (sx, sz) in enumerate(((-w, -w * 0.6), (w, -w * 0.6), (0, w * 0.8))):
        box("Beam %d" % (k + 1), (0.14, length, 0.14), mat, g, (sx, 0, sz), bevel=0.02)
    for k in range(int(length / 1.2)):
        y = -length / 2 + 0.6 + k * 1.2
        box("Strut %d" % (k + 1), (w * 2, 0.08, 0.08), mat, g, (0, y, -w * 0.6), (0, 0, 0), bevel=0.0)
        box("Brace %d" % (k + 1), (0.08, 0.08, w * 1.6), mat, g, (-w * 0.5, y + 0.3, 0.1), (0, 35, 0), bevel=0.0)
        box("Brace B %d" % (k + 1), (0.08, 0.08, w * 1.6), mat, g, (w * 0.5, y + 0.3, 0.1), (0, -35, 0), bevel=0.0)
    return g


def cable(name, parent, a, b, sag, radius=0.05, mat="Wreck Dark"):
    """A sagging cable from point a to point b (a few short cylinders)."""
    a, b = Vector(a), Vector(b)
    pts = []
    for i in range(7):
        t = i / 6
        p = a.lerp(b, t)
        p.z -= sag * 4 * t * (1 - t)
        pts.append(p)
    for i in range(6):
        p0, p1 = pts[i], pts[i + 1]
        d = p1 - p0
        c = cyl("%s %d" % (name, i + 1), radius, d.length + radius, mat, parent, tuple((p0 + p1) / 2), bevel=0.0, verts=8)
        c.rotation_euler = d.to_track_quat("Z", "Y").to_euler()


def jagged_end(r, name, y, half_w, half_h, z, side, rnd, count=9):
    """Torn hull edge: ribs and bent plates sticking out of a broken section (side = +1 or -1 along Y)."""
    for k in range(count):
        x = -half_w + (k + 0.5) * (2 * half_w / count)
        L = rnd.uniform(0.8, 2.2)
        box("Rib %s %d" % (name, k + 1), (0.22, L, rnd.uniform(0.25, 0.4)), "Wreck Dark", r,
            (x, y + side * L * 0.45, z + rnd.uniform(-half_h, half_h) * 0.8),
            (rnd.uniform(-15, 15), 0, rnd.uniform(-20, 20)), bevel=0.02)
    for k in range(4):
        box("Torn Plate %s %d" % (name, k + 1), (rnd.uniform(1.0, 2.0), 0.12, rnd.uniform(0.8, 1.5)), "Wreck Hull", r,
            (rnd.uniform(-half_w, half_w) * 0.8, y + side * rnd.uniform(0.3, 1.0), z + rnd.uniform(-half_h, half_h) * 0.7),
            (rnd.uniform(-40, 40), rnd.uniform(-30, 30), rnd.uniform(-35, 35)), bevel=0.02)
    sphere("Spark %s" % name, 0.14, "Spark", r, (rnd.uniform(-1, 1), y + side * 0.6, z + 0.5), segs=10, rings=5)


def build_wrecked_cruiser():
    """Player-side warship snapped in two, lying across the lane (24 m). Fly over, under or through the gap."""
    r = root("Wrecked Cruiser")
    ship = root("Ship")
    ship.parent = r
    ship.rotation_euler = (0, 0, math.radians(90))      # ship length runs along X (across the lane)
    rnd = random.Random(21)
    # Front half (bow), tilted a little after the break.
    bow = root("Bow")
    bow.parent = ship
    bow.location = (0, -1.0, 0)
    bow.rotation_euler = (math.radians(-4), math.radians(3), math.radians(-5))
    loft("Hull Bow", [(-12.0, 0, 0.0, 0.3, 0.25, 2.4), (-10.5, 0, 0.1, 1.5, 0.9, 2.8), (-7.0, 0, 0.2, 2.5, 1.5, 3.4),
                      (-3.0, 0, 0.2, 2.9, 1.7, 3.6), (-1.6, 0, 0.2, 2.9, 1.7, 3.6)], "Wreck Hull", bow, segs=24)
    loft("Belly Bow", [(-10.0, 0, -0.9, 1.0, 0.5, 3), (-6.0, 0, -1.3, 2.2, 0.7, 3.4), (-1.8, 0, -1.3, 2.4, 0.7, 3.4)],
         "Wreck Dark", bow, segs=20)
    pair(lambda n: box(n, (0.12, 5.5, 1.2), "Navy Panel", bow, (-2.85, -5.0, 0.3), (0, 0, 3), bevel=0.04),
         "Hull Bow Panel Left", "Hull Bow Panel Right")
    box("Deck Bow", (3.2, 5.0, 0.8), "Wreck Hull", bow, (0, -5.0, 1.75), bevel=0.15)
    cyl("Turret Bow Base", 1.0, 0.5, "Wreck Dark", bow, (0, -6.0, 2.35))
    box("Turret Bow", (1.4, 1.8, 0.7), "Wreck Hull", bow, (0, -6.0, 2.85), bevel=0.15)
    pair(lambda n: cyl(n, 0.1, 2.4, "Wreck Dark", bow, (-0.3, -7.6, 2.9), (90, 0, 0)), "Barrel Bow Left", "Barrel Bow Right")
    for k in range(4):
        pair(lambda n, k=k: box(n, (0.06, 0.6, 0.18), "Dead Cyan", bow, (-2.9, -8.5 + k * 1.6, 0.6), bevel=0.0),
             "Window Bow Left %d" % (k + 1), "Window Bow Right %d" % (k + 1))
    jagged_end(bow, "Bow", -1.4, 2.6, 1.4, 0.2, 1, rnd)
    # Rear half (stern) with the bridge tower and engines.
    st = root("Stern")
    st.parent = ship
    st.location = (0, 1.0, 0)
    st.rotation_euler = (math.radians(3), math.radians(-4), math.radians(4))
    loft("Hull Stern", [(1.6, 0, 0.2, 3.0, 1.8, 3.6), (5.0, 0, 0.2, 3.2, 1.9, 3.8), (9.5, 0, 0.1, 3.0, 1.8, 3.6),
                        (11.5, 0, 0.0, 2.6, 1.6, 3.4)], "Wreck Hull", st, segs=24)
    loft("Belly Stern", [(1.8, 0, -1.4, 2.5, 0.7, 3.4), (8.0, 0, -1.5, 2.7, 0.8, 3.4), (11.2, 0, -1.3, 2.2, 0.6, 3.2)],
         "Wreck Dark", st, segs=20)
    pair(lambda n: box(n, (1.2, 6.0, 1.6), "Navy Panel", st, (-3.4, 6.5, 0.0), bevel=0.15), "Hull Stern Pod Left",
         "Hull Stern Pod Right")
    box("Deck Stern", (3.6, 6.0, 0.9), "Wreck Hull", st, (0, 6.0, 1.9), bevel=0.2)
    box("Bridge Tower", (2.4, 2.6, 1.6), "Wreck Dark", st, (0, 6.5, 3.1), bevel=0.25)
    box("Bridge Glass", (2.0, 0.06, 0.35), "Dead Cyan", st, (0, 5.18, 3.3), bevel=0.0)
    cyl("Antenna", 0.06, 2.6, "Wreck Dark", st, (0.6, 7.2, 5.0))
    cyl("Turret Stern Base", 0.9, 0.45, "Wreck Dark", st, (0, 3.2, 2.5))
    box("Turret Stern", (1.3, 1.6, 0.6), "Wreck Hull", st, (0, 3.2, 2.95), bevel=0.15)
    for x in (-1.6, 0.0, 1.6):
        cyl("Engine %s" % {-1.6: "Left", 0.0: "Center", 1.6: "Right"}[x], 0.85, 1.4, "Wreck Dark", st,
            (x, 12.2, 0.0), (90, 0, 0), radius2=0.75)
        cyl("Engine Dead %s" % {-1.6: "Left", 0.0: "Center", 1.6: "Right"}[x], 0.62, 0.05, "Scorch", st,
            (x, 12.85, 0.0), (90, 0, 0), bevel=0.0)
    for k in range(4):
        pair(lambda n, k=k: box(n, (0.06, 0.6, 0.18), "Dead Cyan", st, (-3.05, 3.0 + k * 1.8, 0.7), bevel=0.0),
             "Window Stern Left %d" % (k + 1), "Window Stern Right %d" % (k + 1))
    box("Scorch Mark", (2.2, 2.6, 0.05), "Scorch", st, (0.8, 9.0, 1.85), (0, 0, 15), bevel=0.0)
    jagged_end(st, "Stern", 1.4, 2.8, 1.5, 0.2, -1, rnd)
    # Cables still hanging across the break.
    for k, (x, z) in enumerate(((-1.6, 0.8), (0.4, 1.4), (1.8, -0.4), (-0.6, -0.8))):
        cable("Cable %d" % (k + 1), ship, (x, -1.6, z), (x + 0.3, 1.6, z - 0.2), 0.9 + k * 0.2)
    return r


def build_debris_field():
    """One tight wreck site (~17 m): a snapped engine nacelle, a bent wing, girders and hull plates."""
    r = root("Debris Field")
    rnd = random.Random(5)
    # Snapped engine nacelle (the big readable piece).
    eng = root("Engine Wreck")
    eng.parent = r
    eng.location = (-3.0, 0, 0.5)
    eng.rotation_euler = (math.radians(12), math.radians(-20), math.radians(35))
    loft("Hull Nacelle", [(-3.0, 0, 0, 1.2, 1.2, 2), (-1.5, 0, 0, 1.5, 1.5, 2), (2.0, 0, 0, 1.6, 1.6, 2),
                          (3.4, 0, 0, 1.3, 1.3, 2)], "Wreck Hull", eng, segs=24, subsurf=0)
    torus("Intake Ring", 1.25, 0.18, "Wreck Dark", eng, (0, -3.0, 0), (90, 0, 0), 32, 8)
    cyl("Intake Fan", 1.05, 0.2, "Wreck Dark", eng, (0, -2.7, 0), (90, 0, 0), verts=10)
    for k in range(3):
        torus("Nacelle Band %d" % (k + 1), 1.58, 0.1, "Navy Panel", eng, (0, -0.8 + k * 1.3, 0), (90, 0, 0), 32, 6)
    jagged_end(eng, "Nacelle", 3.5, 1.2, 1.0, 0.0, 1, rnd, count=6)
    # Bent wing.
    w = Wing(((-0.5, 3.0), (-6.5, 2.6), (-7.0, -0.2), (-3.5, -0.6), (-0.5, -1.6)), 0.4, 0.12, 0.0, 0.8)
    wing = root("Wing Wreck")
    wing.parent = r
    wing.location = (5.5, 1.0, -1.0)
    wing.rotation_euler = (math.radians(-25), math.radians(30), math.radians(-60))
    w.build(wing, "Wing Left", "Wreck Hull")
    w.plate(wing, "Wing Panel", 0.1, 0.85, 0.3, 1.2, 0.1, "Navy Panel")
    w.rim(wing, "Wing Edge", 0.12, "Dead Cyan")
    # Girders and hull plates wedged between them.
    girder("Girder 1", r, 9.0, (1.5, -0.5, 2.6), (20, 60, 10))
    girder("Girder 2", r, 6.0, (-1.0, 1.5, -2.5), (-35, 10, 70))
    girder("Girder 3", r, 5.0, (6.5, -1.5, 2.0), (50, -20, 15), w=0.35)
    for k in range(5):
        box("Hull Plate %d" % (k + 1), (rnd.uniform(2.0, 3.5), rnd.uniform(1.5, 2.6), 0.18),
            "Wreck Hull" if k % 2 == 0 else "Navy Panel", r,
            (rnd.uniform(-5, 6), rnd.uniform(-2, 2), rnd.uniform(-3, 3)),
            (rnd.uniform(-60, 60), rnd.uniform(-60, 60), rnd.uniform(0, 90)), bevel=0.05)
    for k in range(4):
        a, b = (rnd.uniform(-4, 4), rnd.uniform(-2, 2), rnd.uniform(-2, 2)), (rnd.uniform(-4, 6), rnd.uniform(-2, 2), rnd.uniform(-2, 3))
        cable("Pipe %d" % (k + 1), r, a, b, rnd.uniform(0.3, 1.0), 0.12, "Wreck Dark")
    sphere("Spark Core", 0.18, "Spark", r, (0.5, 0.0, 0.8), segs=10, rings=5)
    return r


def build_broken_gate():
    """Player-side jump gate (~20 m): a segmented ring with clamps, struts and cyan light strips,
    its bottom segment snapped off. The mesh called "Ring" carries the collision ring in Unity."""
    r = root("Broken Gate")
    torus("Ring", 8.0, 0.95, "Wreck Hull", r, (0, 0, 0), (90, 60, 0), major_segs=72, minor_segs=14, arc=300, flat=1.0)
    torus("Inner Strip", 7.05, 0.16, "Cyan Light", r, (0, -0.55, 0), (90, 60, 0), 72, 6, arc=300)
    torus("Outer Trim", 8.95, 0.22, "Navy Panel", r, (0, 0, 0), (90, 60, 0), 72, 6, arc=300)
    for i in range(10):
        a = math.radians(-60 + 15 + i * 30)
        x, z = math.cos(a) * 8.0, math.sin(a) * 8.0
        box("Clamp %d" % (i + 1), (1.3, 2.6, 2.4), "Wreck Dark", r, (x, 0, z), (0, -math.degrees(a), 0), bevel=0.12)
        box("Clamp Light %d" % (i + 1), (0.5, 0.06, 0.5), "Cyan Light", r, (x * 0.9, -1.32, z * 0.9),
            (0, -math.degrees(a), 0), bevel=0.0)
        if i in (1, 4, 7):
            st = box("Strut %d" % (i + 1), (0.35, 4.6, 0.35), "Wreck Dark", r, (x * 1.12, 0, z * 1.12),
                     (0, -math.degrees(a), 0), bevel=0.04)
    # Broken bottom segment drifting just below, still joined by sparking cables.
    torus("Broken Segment", 8.0, 0.95, "Wreck Hull", r, (0.3, 0.6, -1.4), (96, -245, 6), 24, 14, arc=46)
    box("Segment Clamp", (1.3, 2.6, 2.4), "Wreck Dark", r, (0.6, 0.6, -9.2), (0, 0, 8), bevel=0.12)
    for k, x in enumerate((-2.6, -1.4, 2.0, 3.0)):
        cable("Gate Cable %d" % (k + 1), r, (x * 1.4, 0.0, -7.0), (x * 0.5, 0.4, -8.6), 0.4, 0.07)
    sphere("Spark Left", 0.16, "Spark", r, (-3.6, 0.0, -7.0), segs=10, rings=5)
    sphere("Spark Right", 0.16, "Spark", r, (4.1, 0.0, -6.6), segs=10, rings=5)
    return r


def build_defense_wall():
    """Enemy-faction energy barrier (~24 m): two curved bronze pylons with four red-orange laser beams.
    The beams (Laser 1-4) are switched on and off by LaserFence in Unity."""
    r = root("Defense Wall")
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        px = side * 10.0
        p = root("Pylon " + n)
        p.parent = r
        p.location = (px, 0, -6.5)
        # Curved tower leaning inward toward the beams (built along Y, stood up along Z).
        tower = loft("Pylon " + n, [(0.0, 0, 0, 1.6, 1.5, 2.8), (3.0, side * -0.3, 0, 1.4, 1.35, 3.0),
                                     (7.0, side * -0.9, 0, 1.2, 1.2, 3.0), (10.5, side * -1.6, 0, 0.9, 1.0, 2.8),
                                     (12.6, side * -2.2, 0, 0.5, 0.7, 2.4)], "Faction Bronze", p, segs=24)
        tower.rotation_euler = (math.radians(90), 0, 0)
        box("Pylon Base " + n, (4.2, 3.4, 1.2), "Faction Dark", p, (side * 0.2, 0, 0.3), bevel=0.25)
        box("Pylon Brace " + n, (1.0, 2.6, 5.0), "Faction Plate", p, (side * 1.9, 0, 2.6), (0, side * -14, 0), bevel=0.2)
        box("Pylon Seam " + n, (0.14, 0.14, 8.0), "Faction Glow", p, (side * -0.55, -1.32, 5.6), (0, side * -6, 0),
            bevel=0.0)
        for k in range(4):
            z = 2.6 + k * 2.6
            xin = side * (-1.0 - k * 0.32)
            cyl("Emitter %s %d" % (n, k + 1), 0.42, 1.1, "Faction Dark", p, (xin, 0, z), (0, 90, 0))
            cyl("Emitter Glow %s %d" % (n, k + 1), 0.3, 0.06, "Faction Glow", p, (xin - side * 0.56, 0, z), (0, 90, 0),
                bevel=0.0)
    for k in range(4):
        z = -6.5 + 2.6 + k * 2.6
        span = 2 * (10.0 - 1.6 - k * 0.32)
        cyl("Laser %d" % (k + 1), 0.09, span, "Faction Glow", r, (0, 0, z), (0, 90, 0), bevel=0.0)
    return r


# ------------------------------------------------------------------ meteors
def build_meteor_large():
    r = root("Meteor Large")
    models_v2.rock("Rock", 4.6, r, 31, (1.25, 0.95, 0.8))
    models_v2.grow_crystals(r, 4.6, 3, 41, Vector((-0.4, -0.6, 0.7)), 0.8, 0.55)
    return r


def build_meteor_medium():
    r = root("Meteor Medium")
    models_v2.rock("Rock", 2.6, r, 32, (1.35, 0.8, 0.75))
    models_v2.grow_crystals(r, 2.6, 3, 42, Vector((0.3, -0.5, 0.8)), 0.9, 0.5)
    return r


def build_meteor_small():
    """Small angular chunk: low-detail rock with hard facets, so it reads differently from the round big ones."""
    r = root("Meteor Small")
    ob = ico("Rock", 1.3, None, r, (0, 0, 0), subdiv=1, scale=(1.0, 0.85, 0.9))
    ob.data.materials.append(models_v2.rock_material())
    rnd = random.Random(7)
    for v in ob.data.vertices:
        v.co *= rnd.uniform(0.82, 1.12)
    bev = ob.modifiers.new("Bevel", "BEVEL")
    bev.width = 0.08
    bev.segments = 1
    ob.data.shade_flat()
    models_v2.grow_crystals(r, 1.3, 1, 43, Vector((0.2, -0.6, 0.7)), 0.5, 0.45)
    return r


# ------------------------------------------------------------------ pickups (player side, bright, readable)
ICONS = {
    # 2D outlines (x, z) of each power's hologram icon, about 1 m tall.
    "Fire Rate": [(0.10, 0.55), (-0.32, -0.02), (-0.04, -0.02), (-0.16, -0.55), (0.32, 0.08), (0.03, 0.08)],
    "Shield": [(0.0, 0.52), (0.38, 0.38), (0.36, -0.05), (0.0, -0.52), (-0.36, -0.05), (-0.38, 0.38)],
    "Shot": [(0.0, 0.55), (0.16, 0.36), (0.16, -0.38), (0.22, -0.52), (-0.22, -0.52), (-0.16, -0.38), (-0.16, 0.36)],
}


def icon_shape(name, kind, parent, rotz=0.0):
    """Thick glowing hologram icon standing upright (in the XZ plane), crossed with a copy at 90 degrees
    so it stays readable while the pickup spins. All parts are named "Core ..." so Unity tints them."""
    parts = []

    def flat(n, pts, t=0.16):
        ob = slab(n, pts, t, "Pod Core", parent, bevel=0.02)
        ob.rotation_euler = (math.radians(90), 0, math.radians(rotz))
        parts.append(ob)
        return ob

    if kind in ICONS:
        flat(name, ICONS[kind])
    elif kind == "Laser":
        flat(name, [(-0.45, -0.38), (-0.36, -0.47), (0.45, 0.34), (0.36, 0.43)])
        flat(name + " Streak", [(-0.25, -0.05), (-0.18, -0.12), (0.25, 0.3), (0.18, 0.37)], 0.1)
        sp = sphere(name + " Spark", 0.13, "Pod Core", parent, (0, 0, 0), segs=12, rings=6)
        sp.location = (0.36, 0, 0.36)
        parts.append(sp)
    elif kind == "Spread":
        for k, ang in enumerate((-35, 0, 35)):
            ob = flat("%s %d" % (name, k + 1), [(-0.05, -0.45), (0.05, -0.45), (0.05, 0.2), (0.14, 0.2), (0.0, 0.48),
                                                  (-0.14, 0.2), (-0.05, 0.2)], 0.12)
            ob.rotation_euler = (math.radians(90), math.radians(ang), math.radians(rotz))
    return parts


def build_power_pod(kind):
    """Power-up capsule (~2.5 m): two crossed octagonal frames on a base, holding a glowing hologram icon."""
    r = root("Power " + kind)
    cyl("Base", 0.75, 0.3, "Ship Dark", r, (0, 0, -1.05), verts=8, bevel=0.05)
    cyl("Base Light", 0.62, 0.06, "Pod Core", r, (0, 0, -0.88), verts=8, bevel=0.0).name = "Core Base"
    cyl("Cap", 0.45, 0.22, "Ship Dark", r, (0, 0, 1.08), verts=8, bevel=0.04)
    for k, rz in enumerate((0, 90)):
        torus("Frame %d" % (k + 1), 0.82, 0.11, "Ship Panel", r, (0, 0, 0.0), (90, 22.5, rz), 8, 6, flat=1.0)
        torus("Core Rim %d" % (k + 1), 0.7, 0.035, "Pod Core", r, (0, 0, 0.0), (90, 22.5, rz), 8, 4)
    icon_shape("Core", kind, r, 0)
    icon_shape("Core Cross", kind, r, 90)
    return r


def build_repair_kit():
    """Repair canister (~1.5 m): rugged grey case with handles, clamps and glowing green cross panels."""
    r = root("Repair Kit")
    cyl("Body", 0.42, 1.2, "Ship Hull", r, (0, 0, 0), (0, 0, 22.5), verts=8, bevel=0.05)
    for z in (-0.62, 0.62):
        cyl("End %s" % ("Low" if z < 0 else "High"), 0.48, 0.18, "Ship Dark", r, (0, 0, z), (0, 0, 22.5), verts=8,
            bevel=0.04)
        torus("Band %s" % ("Low" if z < 0 else "High"), 0.45, 0.05, "Pink Glow", r, (0, 0, z * 0.72), (0, 0, 0), 8, 4)
    for i in range(4):
        a = i * 90
        x, y = math.cos(math.radians(a)), math.sin(math.radians(a))
        panel = root("Cross Panel %d" % (i + 1))
        panel.parent = r
        panel.location = (x * 0.4, y * 0.4, 0)
        panel.rotation_euler = (0, 0, math.radians(a + 90))
        box("Panel %d" % (i + 1), (0.46, 0.05, 0.5), "Ship Dark", panel, (0, 0, 0), bevel=0.01)
        box("Cross V %d" % (i + 1), (0.12, 0.07, 0.36), "Repair Glow", panel, (0, -0.02, 0), bevel=0.0)
        box("Cross H %d" % (i + 1), (0.36, 0.07, 0.12), "Repair Glow", panel, (0, -0.02, 0), bevel=0.0)
        b = math.radians(a + 45)
        box("Clamp %d" % (i + 1), (0.16, 0.16, 1.0), "Ship Panel", r, (math.cos(b) * 0.42, math.sin(b) * 0.42, 0),
            (0, 0, a + 45), bevel=0.03)
        box("Side Light %d" % (i + 1), (0.05, 0.05, 0.4), "Cyan Light", r, (math.cos(b) * 0.5, math.sin(b) * 0.5, 0),
            (0, 0, a + 45), bevel=0.0)
    pair(lambda n: torus(n, 0.22, 0.04, "Ship Dark", r, (-0.5, 0, 0.0), (90, 0, 90), 16, 6, arc=180),
         "Handle Left", "Handle Right")
    return r


# ------------------------------------------------------------------ abilities (player side)
def build_hunter_drone():
    """Hunter Drone (~1.4 m): tiny angular interceptor with one bright sensor eye and swept fins. No gun."""
    r = root("Hunter Drone")
    loft("Body", [(-0.7, 0, 0, 0.03, 0.03, 2), (-0.45, 0, 0.0, 0.14, 0.09, 1.6), (0.1, 0, 0.02, 0.2, 0.12, 1.8),
                  (0.55, 0, 0.0, 0.16, 0.1, 2.0)], "Ship Hull", r, segs=16)
    sphere("Sensor Eye", 0.075, "Cyan Light", r, (0, -0.42, 0.08), (1, 1.4, 0.8), 12, 6)
    pair(lambda n: slab(n, [(-0.12, -0.15), (-0.62, 0.3), (-0.64, 0.42), (-0.12, 0.38)], 0.035, "Ship Panel", r,
                        taper=0.4, bevel=0.006), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-0.3, 0.02), (-0.6, 0.31), (-0.61, 0.35), (-0.3, 0.1)], 0.012, "Pink Glow", r,
                        bevel=0.0, z=0.02), "Wing Stripe Left", "Wing Stripe Right")
    pair(lambda n: place(slab(n, [(0, 0.2), (-0.22, 0.42), (-0.22, 0.52), (0, 0.5)], 0.03, "Ship Panel", r,
                              bevel=0.005), (-0.1, 0, 0.08), (0, 60, 0)), "Fin Left", "Fin Right")
    cyl("Engine", 0.09, 0.14, "Ship Dark", r, (0, 0.6, 0), (90, 0, 0), radius2=0.07)
    cyl("Engine Glow", 0.06, 0.02, "Engine Pink", r, (0, 0.67, 0), (90, 0, 0), bevel=0)
    return r


def build_wingman():
    """Wingman Bot (~2.7 m): compact escort fighter with twin engines and a long nose cannon."""
    r = root("Wingman Bot")
    loft("Body", [(-1.1, 0, 0, 0.08, 0.06, 2), (-0.8, 0, 0.02, 0.26, 0.18, 2.4), (0.0, 0, 0.05, 0.36, 0.24, 2.8),
                  (0.9, 0, 0.03, 0.34, 0.22, 2.8), (1.2, 0, 0.02, 0.28, 0.18, 2.6)], "Ship Hull", r, segs=20)
    sphere("Canopy", 0.16, "Canopy", r, (0, -0.45, 0.2), (0.9, 1.8, 0.6), 14, 7)
    sphere("Sensor Eye", 0.07, "Cyan Light", r, (0, -0.95, 0.06), segs=10, rings=5)
    pair(lambda n: slab(n, [(-0.3, -0.1), (-1.25, 0.45), (-1.3, 0.7), (-0.3, 0.75)], 0.07, "Ship Hull", r,
                        taper=0.5, bevel=0.01), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-0.55, 0.1), (-1.22, 0.5), (-1.24, 0.58), (-0.55, 0.22)], 0.02, "Pink Glow", r,
                        bevel=0.0, z=0.04), "Wing Stripe Left", "Wing Stripe Right")
    pair(lambda n: place(slab(n, [(0, 0.5), (-0.35, 0.85), (-0.38, 1.05), (0, 1.0)], 0.05, "Ship Panel", r,
                              bevel=0.008), (-0.25, 0, 0.18), (0, 70, 0)), "Fin Left", "Fin Right")
    cyl("Cannon", 0.06, 1.1, "Ship Dark", r, (0, -1.35, -0.1), (90, 0, 0))
    cyl("Cannon Mount", 0.12, 0.4, "Ship Panel", r, (0, -0.85, -0.12), (90, 0, 0))
    marker("Muzzle", r, (0, -1.95, -0.1))
    for x in (-0.2, 0.2):
        n = "Left" if x < 0 else "Right"
        cyl("Engine " + n, 0.13, 0.35, "Ship Dark", r, (x, 1.25, 0.0), (90, 0, 0), radius2=0.11)
        cyl("Engine Glow " + n, 0.1, 0.02, "Engine Pink", r, (x, 1.43, 0.0), (90, 0, 0), bevel=0)
    return r


def build_cluster_bomb():
    """Cluster Bomb (~1.6 m): finned canister with rows of bomblet pods along its sides."""
    r = root("Cluster Bomb")
    loft("Casing", [(-0.8, 0, 0, 0.05, 0.05, 2), (-0.62, 0, 0, 0.22, 0.22, 2), (-0.35, 0, 0, 0.3, 0.3, 2),
                    (0.5, 0, 0, 0.3, 0.3, 2), (0.75, 0, 0, 0.22, 0.22, 2)], "Ship Hull", r, segs=20)
    for i in range(4):
        a = math.radians(i * 90 + 45)
        for k in range(3):
            cyl("Bomblet Pod %d-%d" % (i + 1, k + 1), 0.075, 0.24, "Ship Dark", r,
                (math.cos(a) * 0.29, -0.2 + k * 0.26, math.sin(a) * 0.29), (90, 0, 0), verts=12)
        box("Pod Light %d" % (i + 1), (0.04, 0.7, 0.04), "Pink Glow", r, (math.cos(a + 0.78) * 0.3, 0.05,
                                                                          math.sin(a + 0.78) * 0.3), bevel=0.0)
    for i in range(4):
        a = i * 90
        f = slab("Fin %d" % (i + 1), [(0.0, 0.45), (-0.32, 0.62), (-0.34, 0.85), (0.0, 0.82)], 0.04, "Ship Panel", r,
                 bevel=0.006)
        f.rotation_euler = (0, math.radians(a), 0)
        f2 = slab("Fin Edge %d" % (i + 1), [(-0.3, 0.6), (-0.34, 0.62), (-0.35, 0.85), (-0.31, 0.84)], 0.05,
                  "Pink Glow", r, bevel=0.0)
        f2.rotation_euler = (0, math.radians(a), 0)
    sphere("Nose Light", 0.05, "Cyan Light", r, (0, -0.8, 0), segs=10, rings=5)
    return r


def build_mine():
    """Player Mine (~1.8 m): flat armoured disc with four folding prongs and a pulsing cyan core."""
    r = root("Mine")
    cyl("Disc", 0.9, 0.3, "Ship Hull", r, (0, 0, 0), verts=32, bevel=0.06)
    cyl("Disc Top", 0.62, 0.12, "Ship Panel", r, (0, 0, 0.2), verts=32, bevel=0.04)
    torus("Rim Light", 0.86, 0.035, "Cyan Light", r, (0, 0, 0.0), (0, 0, 0), 48, 4)
    sphere("Core", 0.24, "Cyan Light", r, (0, 0, 0.28), (1, 1, 0.6), 18, 9)
    torus("Core Ring", 0.3, 0.05, "Ship Dark", r, (0, 0, 0.28), (0, 0, 0), 24, 6)
    for i in range(4):
        a = i * 90 + 45
        x, y = math.cos(math.radians(a)), math.sin(math.radians(a))
        box("Prong %d" % (i + 1), (0.36, 0.16, 0.1), "Ship Dark", r, (x * 0.8, y * 0.8, 0.12), (0, -12, a), bevel=0.02)
        box("Prong Light %d" % (i + 1), (0.12, 0.05, 0.03), "Pink Glow", r, (x * 0.82, y * 0.82, 0.18), (0, 0, a),
            bevel=0.0)
    return r


# ------------------------------------------------------------------ PvP arena
def build_arena():
    """Orbital duel arena (~280 m): a round station with tiered ring walls, eight docking towers,
    cyan and magenta light strips and low cover platforms. Ships fly inside radius 62, above z = -15."""
    r = root("Arena")
    lathe = models_v2.lathe
    cyl("Floor", 78, 2.0, "Station Deck", r, (0, 0, -23), verts=96, bevel=0.0)
    cyl("Floor Core", 14, 0.4, "Station Navy", r, (0, 0, -21.9), verts=64, bevel=0.0)
    for rad, mat in ((14, "Cyan Light"), (26, "Cyan Light"), (46, "Station Navy"), (70, "Magenta Light")):
        torus("Floor Ring %d" % rad, rad, 0.25, mat, r, (0, 0, -21.95), (0, 0, 0), 96, 4, flat=0.25)
    for i in range(8):
        a = math.radians(i * 45)
        box("Floor Spoke %d" % (i + 1), (0.5, 30, 0.12), "Station Navy", r,
            (math.cos(a) * 42, math.sin(a) * 42, -21.95), (0, 0, i * 45 + 90), bevel=0.0)
    # Tiered ring walls.
    prof = [(78, -22), (78, -17), (80, -17)]
    z, rad = -17.0, 80.0
    for i in range(6):
        z += 3.0
        prof += [(rad, z), (rad + 5.0, z)]
        rad += 5.0
    prof += [(rad, z + 6), (rad + 4, z + 6), (rad + 4, -30), (78, -30)]
    lathe("Ring Wall", prof, "Station Hull", r, segs=160)
    for i, (rr, zz) in enumerate(((78.2, -17.2), (88.2, -8.2), (98.2, 0.8))):
        torus("Tier Light %d" % (i + 1), rr, 0.3, "Cyan Light" if i % 2 == 0 else "Magenta Light", r,
              (0, 0, zz), (0, 0, 0), 160, 4, flat=0.6)
    torus("Outer Rim", rad + 2, 1.6, "Station Navy", r, (0, 0, z + 6.4), (0, 0, 0), 160, 8, flat=0.6)
    torus("Outer Rim Light", rad + 2, 0.35, "Magenta Light", r, (0, 0, z + 7.3), (0, 0, 0), 160, 4)
    # Eight docking towers on the rim with antennas.
    for i in range(8):
        a = math.radians(i * 45 + 22.5)
        x, y = math.cos(a) * (rad + 4), math.sin(a) * (rad + 4)
        ang = math.degrees(a)
        box("Tower %d" % (i + 1), (12, 14, 26), "Station Hull", r, (x, y, -6), (0, 0, ang), bevel=0.8)
        box("Tower Cap %d" % (i + 1), (14, 16, 3), "Station Navy", r, (x, y, 8), (0, 0, ang), bevel=0.5)
        box("Tower Window %d" % (i + 1), (0.6, 10, 1.2), "Cyan Light", r,
            (x - math.cos(a) * 6.2, y - math.sin(a) * 6.2, 2), (0, 0, ang), bevel=0.0)
        box("Tower Light %d" % (i + 1), (0.6, 2.4, 14), "Magenta Light", r,
            (x - math.cos(a) * 6.2, y - math.sin(a) * 6.2, -8), (0, 0, ang), bevel=0.0)
        for k in (-1, 1):
            ox, oy = -math.sin(a) * 4 * k, math.cos(a) * 4 * k
            cyl("Antenna %d-%d" % (i + 1, (k + 3) // 2), 0.3, 12, "Station Navy", r, (x + ox, y + oy, 15.5))
            sphere("Beacon %d-%d" % (i + 1, (k + 3) // 2), 0.6, "Cyan Light", r, (x + ox, y + oy, 21.8))
    # Low cover platforms near the floor (landmarks, below the lowest flight height).
    for i in range(4):
        a = math.radians(i * 90 + 45)
        x, y = math.cos(a) * 34, math.sin(a) * 34
        box("Platform %d" % (i + 1), (14, 9, 2.0), "Station Hull", r, (x, y, -19.5), (0, 0, i * 90 + 45), bevel=0.4)
        box("Platform Edge %d" % (i + 1), (14.2, 9.2, 0.3), "Cyan Light", r, (x, y, -18.4), (0, 0, i * 90 + 45), bevel=0.0)
        cyl("Platform Leg %d" % (i + 1), 1.2, 3.0, "Station Navy", r, (x, y, -21.5), verts=12)
    # Central core pillar under the floor (seen through the floor ring lights).
    cyl("Core Pillar", 10, 8, "Station Navy", r, (0, 0, -28), verts=32)
    return r


EXPORT = {
    "Enemy Boss": ("Enemies", build_boss),
    "Enemy Gunship": ("Enemies", build_gunship),
    "Enemy Fighter": ("Enemies", build_fighter),
    "Enemy Kamikaze": ("Enemies", build_kamikaze),
    "Enemy Drone": ("Enemies", build_drone),
    "Wrecked Cruiser": ("Obstacles", build_wrecked_cruiser),
    "Debris Field": ("Obstacles", build_debris_field),
    "Broken Gate": ("Obstacles", build_broken_gate),
    "Defense Wall": ("Obstacles", build_defense_wall),
    "Meteor Large": ("Meteors", build_meteor_large),
    "Meteor Medium": ("Meteors", build_meteor_medium),
    "Meteor Small": ("Meteors", build_meteor_small),
    "Power Fire Rate": ("Pickups", lambda: build_power_pod("Fire Rate")),
    "Power Laser": ("Pickups", lambda: build_power_pod("Laser")),
    "Power Shield": ("Pickups", lambda: build_power_pod("Shield")),
    "Power Shot": ("Pickups", lambda: build_power_pod("Shot")),
    "Power Spread": ("Pickups", lambda: build_power_pod("Spread")),
    "Repair Kit": ("Pickups", build_repair_kit),
    "Hunter Drone": ("Abilities", build_hunter_drone),
    "Wingman Bot": ("Abilities", build_wingman),
    "Cluster Bomb": ("Abilities", build_cluster_bomb),
    "Mine": ("Abilities", build_mine),
    "Arena": ("Environment", build_arena),
}
