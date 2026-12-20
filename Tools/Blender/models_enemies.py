"""OutDrift - enemies, ability projectiles and helper bots.
Enemies use dark plum hulls with Coral Red glow (warm = threat), the player's
helpers use the cyan Team Accent (cool = friend)."""
import math
from nr_lib import *


def build_drone():
    r = root("Enemy Drone")
    sphere("Core", 0.55, "Enemy Hull", r, (0, 0, 0), (1, 1, 0.9))
    sphere("Eye", 0.24, "Enemy Glow", r, (0, -0.42, 0), (1, 0.6, 1))
    torus("Eye Rim", 0.27, 0.05, "Enemy Plate", r, (0, -0.47, 0), (90, 0, 0), 24, 6)
    torus("Ring", 0.9, 0.07, "Enemy Plate", r, (0, 0.05, 0), (90, 0, 0), 40, 8)
    for i in range(4):
        a = 45 + i * 90
        x, z = math.cos(math.radians(a)) * 0.68, math.sin(math.radians(a)) * 0.68
        b = slab("Blade %d" % (i + 1), [(-0.12, -0.25), (0.12, -0.25), (0.08, 0.45), (-0.08, 0.45)],
                 0.06, "Enemy Hull", r, bevel=0.015)
        place(b, (x, 0.05, z), (0, -a + 90, 0))
    cyl("Thruster", 0.18, 0.3, "Enemy Plate", r, (0, 0.6, 0), (90, 0, 0), radius2=0.12)
    cyl("Thruster Glow", 0.1, 0.04, "Enemy Glow", r, (0, 0.76, 0), (90, 0, 0), bevel=0)
    return r


def build_fighter():
    r = root("Enemy Fighter")
    loft("Hull", [
        (-2.0, 0, 0, 0.05, 0.05, 2), (-1.5, 0, 0.02, 0.32, 0.25, 2.2),
        (-0.3, 0, 0.05, 0.55, 0.38, 2.4), (1.0, 0, 0.0, 0.5, 0.32, 2.6), (1.5, 0, 0, 0.3, 0.2, 2.6)],
        "Enemy Hull", r, segs=20)
    sphere("Cockpit", 1.0, "Enemy Glow", r, (0, -0.9, 0.28), (0.2, 0.55, 0.14))
    # Insect-like forward claws and back-swept wings.
    pair(lambda n: slab(n, [(-0.45, 0.1), (-1.6, -1.3), (-1.9, -1.25), (-2.4, 0.9), (-0.45, 1.1)],
                        0.12, "Enemy Plate", r, taper=0.5, z=-0.05), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-1.55, -1.15), (-1.85, -1.12), (-2.15, 0.2), (-1.95, 0.2)],
                        0.03, "Enemy Glow", r, bevel=0.005, z=0.03), "Wing Glow Left", "Wing Glow Right")
    pair(lambda n: loft(n, [(-1.4, -0.9, -0.15, 0.06, 0.06, 2), (-1.1, -0.9, -0.15, 0.16, 0.16, 2.6),
                            (0.3, -0.9, -0.15, 0.16, 0.16, 2.6), (0.5, -0.9, -0.15, 0.1, 0.1, 2)],
                        "Enemy Hull", r, segs=12), "Gun Pod Left", "Gun Pod Right")
    marker("Muzzle Left", r, (-0.9, -1.45, -0.15))
    marker("Muzzle Right", r, (0.9, -1.45, -0.15))
    pair(lambda n: place(slab(n, [(0, 0.6), (-0.7, 1.2), (-0.7, 1.45), (0, 1.4)], 0.07, "Enemy Plate", r),
                         (-0.25, 0, 0.25), (0, 60, 0)), "Fin Left", "Fin Right")
    cyl("Engine", 0.28, 0.4, "Enemy Plate", r, (0, 1.6, 0), (90, 0, 0), radius2=0.22)
    cyl("Engine Glow", 0.18, 0.05, "Enemy Glow", r, (0, 1.8, 0), (90, 0, 0), bevel=0)
    return r


def build_kamikaze():
    r = root("Enemy Kamikaze")
    loft("Body", [
        (-1.6, 0, 0, 0.03, 0.03, 2), (-1.0, 0, 0, 0.35, 0.35, 2), (0.0, 0, 0, 0.55, 0.55, 2),
        (0.8, 0, 0, 0.45, 0.45, 2), (1.1, 0, 0, 0.3, 0.3, 2)], "Enemy Hull", r, segs=16)
    torus("Warning Band", 0.53, 0.07, "Hazard", r, (0, -0.35, 0), (90, 0, 0), 32, 6)
    sphere("Core", 0.3, "Enemy Glow", r, (0, 0.15, 0.42), (1, 1.4, 0.5))
    for i in range(6):
        a = i * 60
        x, z = math.cos(math.radians(a)) * 0.45, math.sin(math.radians(a)) * 0.45
        s = cyl("Spike %d" % (i + 1), 0.12, 0.8, "Enemy Plate", r, (x, -0.1, z), (0, 0, 0), verts=8,
                radius2=0.0, bevel=0)
        # Point the spike outward and a little forward.
        s.rotation_mode = "QUATERNION"
        from mathutils import Vector
        s.rotation_quaternion = Vector((x, -0.6, z)).normalized().to_track_quat("Z", "Y")
        s.location = (x * 1.5, -0.25, z * 1.5)
    for i in range(3):
        a = 90 + i * 120
        f = slab("Fin %d" % (i + 1), [(-0.05, 0.4), (0.05, 0.4), (0.05, 1.15), (-0.05, 1.15)], 0.5,
                 "Enemy Plate", r, bevel=0.02)
        place(f, (math.cos(math.radians(a)) * 0.45, 0, math.sin(math.radians(a)) * 0.45), (0, -a + 90, 0))
    cyl("Thruster Glow", 0.22, 0.05, "Enemy Glow", r, (0, 1.12, 0), (90, 0, 0), bevel=0)
    return r


def build_turret():
    r = root("Turret")
    cyl("Base", 1.0, 0.4, "Station Dark", r, (0, 0, 0.2), verts=32, radius2=0.85)
    torus("Base Ring", 0.92, 0.06, "Hazard", r, (0, 0, 0.42), major_segs=32, minor_segs=6)
    head = bpy.data.objects.new("Head", None)
    bpy.context.scene.collection.objects.link(head)
    head.parent = r
    head.location = (0, 0, 0.75)
    sphere("Dome", 0.7, "Enemy Hull", head, (0, 0, 0), (1, 1, 0.75))
    box("Visor", (0.7, 0.2, 0.18), "Enemy Glow", head, (0, -0.6, 0.12), bevel=0.04)
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        cyl("Barrel " + n, 0.1, 1.4, "Enemy Plate", head, (0.28 * side, -1.0, -0.05), (90, 0, 0))
        cyl("Barrel Tip " + n, 0.14, 0.2, "Enemy Hull", head, (0.28 * side, -1.65, -0.05), (90, 0, 0))
        marker("Muzzle " + n, head, (0.28 * side, -1.8, -0.05))
    return r


def build_boss():
    r = root("Boss Carrier")
    # Huge wedge hull, about 30 m wide. Its front (toward the player) is -Y.
    slab("Hull", [(0, -9), (-6, -5), (-15, 3), (-14, 7), (-5, 8), (5, 8), (14, 7), (15, 3), (6, -5)],
         3.4, "Enemy Hull", r, taper=0.55, bevel=0.25)
    loft("Bridge", [(-4, 0, 1.6, 0.5, 0.4, 2), (-2.5, 0, 2.2, 2.4, 1.3, 3), (3, 0, 2.2, 2.8, 1.5, 3.5),
                    (6, 0, 1.8, 2.2, 1.0, 3.5)], "Enemy Plate", r, segs=20)
    box("Bridge Windows", (3.2, 0.2, 0.35), "Enemy Glow", r, (0, -3.0, 2.7), bevel=0.05)
    box("Drone Bay", (5, 2.2, 1.2), "Enemy Plate", r, (0, -6.0, -1.0), bevel=0.15)
    box("Bay Glow", (4.2, 0.1, 0.7), "Enemy Glow", r, (0, -7.15, -1.0), bevel=0.0)
    marker("Drone Launch", r, (0, -8.0, -1.0))
    # Three glowing reactors on the front: the weak points.
    for i, x in enumerate((-8.5, 0.0, 8.5)):
        y = -2.0 if x != 0 else -5.2
        z = 1.2 if x != 0 else 0.9
        wp = bpy.data.objects.new("Weak Point %d" % (i + 1), None)
        bpy.context.scene.collection.objects.link(wp)
        wp.parent = r
        wp.location = (x, y - 1.2, z)
        cyl("Reactor Housing", 2.1, 1.2, "Enemy Plate", wp, (0, 0.4, 0), (90, 0, 0), verts=24)
        sphere("Reactor Core", 1.6, "Enemy Glow", wp, (0, -0.2, 0), (1, 0.7, 1))
        for k in range(4):
            a = 45 + k * 90
            box("Clamp %d" % (k + 1), (0.35, 0.8, 0.35), "Enemy Hull", wp,
                (math.cos(math.radians(a)) * 1.95, -0.1, math.sin(math.radians(a)) * 1.95), (0, -a, 0), bevel=0.05)
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        cyl("Cannon " + n, 0.45, 4.0, "Enemy Plate", r, (11.5 * side, -1.5, -0.6), (90, 0, 0))
        marker("Cannon Muzzle " + n, r, (11.5 * side, -3.7, -0.6))
        loft("Wing Pod " + n, [(-1.5, 12 * side, 0, 0.4, 0.4, 2), (0, 12 * side, 0, 1.2, 1.1, 2.6),
                               (5, 12 * side, 0, 1.2, 1.1, 2.6), (6.2, 12 * side, 0, 0.8, 0.7, 2.6)],
             "Enemy Plate", r, segs=16)
    marker("Cannon Muzzle Center", r, (0, -9.4, 0))
    for i in range(4):
        x = -6 + i * 4
        cyl("Engine %d" % (i + 1), 1.0, 1.6, "Enemy Plate", r, (x, 8.6, 0), (90, 0, 0), radius2=0.85)
        cyl("Engine Glow %d" % (i + 1), 0.75, 0.1, "Enemy Glow", r, (x, 9.4, 0), (90, 0, 0), bevel=0)
    for i in range(6):
        box("Armor Rib %d" % (i + 1), (1.0, 9.0, 0.4), "Enemy Plate", r, (-10 + i * 4, 1.5, 1.7),
            (0, 0, 0), bevel=0.1)
    return r


# ---------------------------------------------------------- ability props
def build_missile():
    r = root("Missile")
    loft("Body", [(-0.7, 0, 0, 0.02, 0.02, 2), (-0.45, 0, 0, 0.11, 0.11, 2), (0.5, 0, 0, 0.12, 0.12, 2),
                  (0.6, 0, 0, 0.1, 0.1, 2)], "Soft White", r, segs=14)
    torus("Band", 0.12, 0.025, "Team Accent", r, (0, -0.25, 0), (90, 0, 0), 20, 5)
    for i in range(4):
        a = 45 + i * 90
        f = slab("Fin %d" % (i + 1), [(-0.03, 0.3), (0.03, 0.3), (0.03, 0.6), (-0.03, 0.6)], 0.22, "Gunmetal",
                 r, bevel=0.01)
        place(f, (math.cos(math.radians(a)) * 0.14, 0, math.sin(math.radians(a)) * 0.14), (0, -a + 90, 0))
    cyl("Exhaust Glow", 0.08, 0.03, "Engine Glow", r, (0, 0.62, 0), (90, 0, 0), bevel=0)
    return r


def build_mine():
    r = root("Mine")
    sphere("Shell", 0.5, "Gunmetal", r)
    torus("Band", 0.5, 0.06, "Hazard", r, major_segs=32, minor_segs=6)
    for i, d in enumerate([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)]):
        from mathutils import Vector
        s = cyl("Prong %d" % (i + 1), 0.06, 0.35, "Hull Steel", r, tuple(c * 0.6 for c in d), bevel=0.01)
        s.rotation_mode = "QUATERNION"
        s.rotation_quaternion = Vector(d).to_track_quat("Z", "Y")
        sphere("Prong Tip %d" % (i + 1), 0.08, "Hazard Glow", r, tuple(c * 0.8 for c in d), segs=10, rings=5)
    sphere("Blink Light", 0.12, "Hazard Glow", r, (0, 0, 0.5), segs=12, rings=6)
    return r


def build_cluster_bomb():
    r = root("Cluster Bomb")
    loft("Casing", [(-0.75, 0, 0, 0.15, 0.15, 2), (-0.55, 0, 0, 0.35, 0.35, 2), (0.45, 0, 0, 0.35, 0.35, 2),
                    (0.7, 0, 0, 0.2, 0.2, 2)], "Gunmetal", r, segs=18)
    for k in range(3):
        torus("Seam %d" % (k + 1), 0.355, 0.025, "Hazard", r, (0, -0.3 + k * 0.3, 0), (90, 0, 0), 24, 5)
    for i in range(4):
        a = i * 90
        f = slab("Fin %d" % (i + 1), [(-0.04, 0.35), (0.04, 0.35), (0.04, 0.85), (-0.04, 0.85)], 0.35,
                 "Hull Steel", r, bevel=0.015)
        place(f, (math.cos(math.radians(a)) * 0.3, 0, math.sin(math.radians(a)) * 0.3), (0, -a + 90, 0))
    return r


def build_bomblet():
    r = root("Bomblet")
    sphere("Shell", 0.22, "Gunmetal", r)
    torus("Band", 0.22, 0.035, "Hazard Glow", r, major_segs=20, minor_segs=5)
    return r


def build_hunter_drone():
    r = root("Hunter Drone")
    loft("Body", [(-0.55, 0, 0, 0.04, 0.04, 2), (-0.3, 0, 0, 0.22, 0.14, 2.4), (0.35, 0, 0, 0.25, 0.15, 2.6),
                  (0.5, 0, 0, 0.18, 0.1, 2.6)], "Soft White", r, segs=16)
    sphere("Sensor", 0.09, "Team Accent", r, (0, -0.38, 0.06), segs=12, rings=6)
    pair(lambda n: slab(n, [(-0.15, -0.05), (-0.7, 0.25), (-0.7, 0.38), (-0.15, 0.35)], 0.04, "Gunmetal", r,
                        bevel=0.008), "Wing Left", "Wing Right")
    pair(lambda n: cyl(n, 0.08, 0.12, "Team Accent", r, (-0.62, 0.3, 0), (0, 0, 0), verts=14),
         "Rotor Left", "Rotor Right")
    cyl("Exhaust Glow", 0.1, 0.03, "Engine Glow", r, (0, 0.52, 0), (90, 0, 0), bevel=0)
    return r


def build_wingman():
    r = root("Wingman Bot")
    loft("Body", [(-1.0, 0, 0, 0.05, 0.05, 2), (-0.6, 0, 0, 0.3, 0.22, 2.4), (0.6, 0, 0, 0.36, 0.24, 2.8),
                  (0.9, 0, 0, 0.28, 0.2, 2.8)], "Hull Light", r, segs=18)
    sphere("Sensor Eye", 0.13, "Team Accent", r, (0, -0.62, 0.12), (1, 0.7, 0.7), segs=14, rings=7)
    pair(lambda n: slab(n, [(-0.3, -0.2), (-1.3, 0.35), (-1.35, 0.55), (-0.3, 0.6)], 0.06, "Hull Light", r,
                        taper=0.5, bevel=0.01), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-0.7, 0.05), (-1.28, 0.38), (-1.3, 0.45), (-0.7, 0.16)], 0.015, "Team Accent", r,
                        bevel=0.003, z=0.035), "Wing Stripe Left", "Wing Stripe Right")
    cyl("Gun", 0.05, 0.6, "Gunmetal", r, (0, -0.85, -0.18), (90, 0, 0))
    marker("Muzzle", r, (0, -1.2, -0.18))
    cyl("Engine", 0.2, 0.25, "Gunmetal", r, (0, 1.0, 0), (90, 0, 0), radius2=0.16)
    cyl("Engine Glow", 0.13, 0.03, "Engine Glow", r, (0, 1.12, 0), (90, 0, 0), bevel=0)
    return r


MODELS = {
    "Enemy Drone": ("Enemies", build_drone),
    "Enemy Fighter": ("Enemies", build_fighter),
    "Enemy Kamikaze": ("Enemies", build_kamikaze),
    "Turret": ("Enemies", build_turret),
    "Boss Carrier": ("Enemies", build_boss),
    "Missile": ("Abilities", build_missile),
    "Mine": ("Abilities", build_mine),
    "Cluster Bomb": ("Abilities", build_cluster_bomb),
    "Bomblet": ("Abilities", build_bomblet),
    "Hunter Drone": ("Abilities", build_hunter_drone),
    "Wingman Bot": ("Abilities", build_wingman),
}
