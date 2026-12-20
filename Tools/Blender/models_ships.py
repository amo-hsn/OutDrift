"""OutDrift - player ships (Falcon, Viper, Titan, Phantom).
Each ship: ~4-6 m long, front toward Blender -Y. Named parts, Team Accent
stripes (recoloured per player), muzzles and engine flame markers."""
from nr_lib import *


def nav_lights(r, left_pos, right_pos):
    sphere("Nav Light Left", 0.06, "Nav Red", r, left_pos, segs=12, rings=6)
    sphere("Nav Light Right", 0.06, "Nav Green", r, right_pos, segs=12, rings=6)


def engine(r, name, x, y, z, radius, length, glow_name=None, flame_name=None):
    """Nozzle with an inner ring and a glowing core, pointing backwards (+Y)."""
    cyl(name, radius, length, "Gunmetal", r, (x, y, z), (90, 0, 0), radius2=radius * 0.82, bevel=0.03)
    torus(name + " Ring", radius * 0.86, radius * 0.1, "Hull Steel", r, (x, y + length * 0.5, z), (90, 0, 0),
          major_segs=24, minor_segs=6)
    cyl(glow_name or (name + " Glow"), radius * 0.68, 0.06, "Engine Glow", r, (x, y + length * 0.42, z), (90, 0, 0),
        bevel=0.0)
    marker(flame_name or (name + " Flame"), r, (x, y + length * 0.55, z))


def build_falcon():
    r = root("Falcon")
    loft("Hull", [
        (-2.75, 0, -0.04, 0.03, 0.03, 2),
        (-2.35, 0, -0.01, 0.20, 0.16, 2),
        (-1.65, 0, 0.02, 0.40, 0.30, 2.4),
        (-0.60, 0, 0.05, 0.55, 0.40, 2.8),
        (0.60, 0, 0.05, 0.60, 0.42, 3.0),
        (1.60, 0, 0.02, 0.55, 0.38, 3.0),
        (2.30, 0, 0.00, 0.46, 0.34, 3.2),
    ], "Hull Light", r, segs=24)
    sphere("Cockpit", 1.0, "Glass", r, (0, -1.05, 0.30), (0.30, 0.95, 0.30))
    loft("Canopy Frame", [
        (-1.85, 0, 0.30, 0.05, 0.05, 2), (-1.0, 0, 0.58, 0.06, 0.05, 2), (-0.1, 0, 0.40, 0.05, 0.05, 2)
    ], "Gunmetal", r, segs=8, subsurf=1)

    pair(lambda n: slab(n, [(-0.50, -0.35), (-3.05, 0.95), (-3.15, 1.45), (-0.50, 1.85)],
                        0.16, "Hull Light", r, taper=0.55, z=-0.06), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-1.15, 0.20), (-2.95, 1.02), (-3.0, 1.18), (-1.2, 0.42)],
                        0.025, "Team Accent", r, bevel=0.005, z=0.04), "Wing Stripe Left", "Wing Stripe Right")
    pair(lambda n: slab(n, [(-0.35, -1.65), (-1.05, -1.25), (-1.05, -1.10), (-0.35, -1.15)],
                        0.06, "Hull Steel", r, bevel=0.01), "Canard Left", "Canard Right")
    tail_l, tail_r = pair(lambda n: place(slab(n, [(0, 1.10), (-1.10, 1.85), (-1.15, 2.30), (0, 2.35)],
                                               0.09, "Hull Light", r, taper=0.4), (-0.32, 0, 0.30), (0, 72, 0)),
                          "Tail Left", "Tail Right")
    pair(lambda n: place(slab(n, [(-0.55, 1.62), (-1.0, 1.92), (-1.05, 2.12), (-0.6, 1.88)],
                              0.11, "Team Accent", r, bevel=0.005), (-0.32, 0, 0.30), (0, 72, 0)),
         "Tail Stripe Left", "Tail Stripe Right")
    pair(lambda n: box(n, (0.26, 1.3, 0.32), "Gunmetal", r, (-0.56, -0.05, -0.08), bevel=0.06),
         "Intake Left", "Intake Right")
    pair(lambda n: cyl(n, 0.055, 0.9, "Gunmetal", r, (-0.82, -0.55, -0.14), (90, 0, 0)),
         "Gun Left", "Gun Right")
    marker("Muzzle Left", r, (-0.82, -1.05, -0.14))
    marker("Muzzle Right", r, (0.82, -1.05, -0.14))
    engine(r, "Engine", 0, 2.55, 0.0, 0.40, 0.55, flame_name="Engine Flame")
    box("Spine", (0.22, 1.6, 0.14), "Hull Steel", r, (0, 0.95, 0.43), bevel=0.05)
    nav_lights(r, (-3.12, 1.2, -0.04), (3.12, 1.2, -0.04))
    return r


def build_viper():
    r = root("Viper")
    loft("Hull", [
        (-3.05, 0, -0.02, 0.02, 0.02, 2),
        (-2.6, 0, 0.0, 0.13, 0.11, 2),
        (-1.6, 0, 0.02, 0.30, 0.22, 2.2),
        (-0.4, 0, 0.04, 0.42, 0.28, 2.6),
        (0.8, 0, 0.03, 0.46, 0.27, 3.0),
        (1.9, 0, 0.0, 0.38, 0.22, 3.0),
    ], "Hull Light", r, segs=22)
    sphere("Cockpit", 1.0, "Glass", r, (0, -0.85, 0.22), (0.24, 0.85, 0.22))
    # Forward-swept wings: the signature silhouette.
    pair(lambda n: slab(n, [(-0.40, 0.95), (-2.60, 0.15), (-2.72, 0.42), (-0.40, 1.65)],
                        0.10, "Hull Light", r, taper=0.6, z=-0.02), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-1.0, 0.92), (-2.55, 0.30), (-2.6, 0.42), (-1.0, 1.06)],
                        0.02, "Team Accent", r, bevel=0.004, z=0.035), "Wing Stripe Left", "Wing Stripe Right")
    pair(lambda n: place(slab(n, [(0, 1.30), (-0.75, 1.75), (-0.78, 2.0), (0, 2.0)],
                              0.07, "Hull Steel", r, taper=0.3), (-0.55, 0, 0.12), (0, 50, 0)),
         "Fin Left", "Fin Right")
    pair(lambda n: loft(n, [
        (0.2, -0.55, -0.05, 0.05, 0.05, 2), (0.6, -0.55, -0.05, 0.20, 0.18, 2.6),
        (1.9, -0.55, -0.05, 0.22, 0.20, 2.8), (2.15, -0.55, -0.05, 0.20, 0.18, 2.8)],
        "Gunmetal", r, segs=14), "Nacelle Left", "Nacelle Right")
    engine(r, "Engine Left", -0.55, 2.25, -0.05, 0.20, 0.35, flame_name="Engine Flame Left")
    engine(r, "Engine Right", 0.55, 2.25, -0.05, 0.20, 0.35, flame_name="Engine Flame Right")
    pair(lambda n: cyl(n, 0.04, 0.7, "Gunmetal", r, (-0.25, -2.0, -0.12), (90, 0, 0)), "Gun Left", "Gun Right")
    marker("Muzzle Left", r, (-0.25, -2.4, -0.12))
    marker("Muzzle Right", r, (0.25, -2.4, -0.12))
    loft("Nose Stripe", [(-2.2, 0, 0.0, 0.215, 0.18, 2.2), (-2.05, 0, 0.0, 0.24, 0.19, 2.2)],
         "Team Accent", r, segs=22, subsurf=0)
    nav_lights(r, (-2.7, 0.3, -0.02), (2.7, 0.3, -0.02))
    return r


def build_titan():
    r = root("Titan")
    loft("Hull", [
        (-2.5, 0, 0.0, 0.25, 0.22, 3),
        (-2.2, 0, 0.0, 0.62, 0.45, 3.5),
        (-1.0, 0, 0.05, 0.95, 0.62, 4),
        (0.8, 0, 0.05, 1.05, 0.66, 4),
        (2.1, 0, 0.0, 0.95, 0.58, 4),
        (2.4, 0, 0.0, 0.85, 0.52, 4),
    ], "Hull Steel", r, segs=24)
    box("Armor Top", (1.3, 2.4, 0.18), "Gunmetal", r, (0, -0.2, 0.70), bevel=0.07)
    box("Armor Stripe", (0.3, 2.45, 0.2), "Team Accent", r, (0, -0.2, 0.71), bevel=0.04)
    sphere("Cockpit", 1.0, "Glass", r, (0, -1.55, 0.42), (0.42, 0.55, 0.26))
    pair(lambda n: box(n, (0.12, 0.9, 0.22), "Gunmetal", r, (-0.38, -1.55, 0.48), (0, 0, 0), bevel=0.03),
         "Visor Guard Left", "Visor Guard Right")
    # Short thick wings with weapon pods.
    pair(lambda n: slab(n, [(-0.9, -0.6), (-2.4, -0.1), (-2.45, 0.9), (-0.9, 1.5)],
                        0.32, "Hull Steel", r, taper=0.3, bevel=0.06), "Wing Left", "Wing Right")
    pair(lambda n: loft(n, [
        (-1.6, -2.45, 0, 0.12, 0.12, 2), (-1.2, -2.45, 0, 0.26, 0.26, 2.6),
        (0.8, -2.45, 0, 0.28, 0.28, 2.8), (1.1, -2.45, 0, 0.2, 0.2, 2.6)],
        "Gunmetal", r, segs=16), "Weapon Pod Left", "Weapon Pod Right")
    pair(lambda n: torus(n, 0.29, 0.05, "Team Accent", r, (-2.45, -0.9, 0), (90, 0, 0), 24, 6),
         "Pod Band Left", "Pod Band Right")
    pair(lambda n: cyl(n, 0.09, 0.8, "Gunmetal", r, (-2.45, -1.9, 0), (90, 0, 0)), "Cannon Left", "Cannon Right")
    marker("Muzzle Left", r, (-2.45, -2.35, 0))
    marker("Muzzle Right", r, (2.45, -2.35, 0))
    for i, (x, z) in enumerate([(-0.5, 0.25), (0.5, 0.25), (-0.5, -0.25), (0.5, -0.25)]):
        engine(r, "Engine %d" % (i + 1), x, 2.65, z, 0.24, 0.45, flame_name="Engine Flame %d" % (i + 1))
    for i in range(5):
        box("Vent %d" % (i + 1), (0.9, 0.08, 0.05), "Gunmetal", r, (0, 0.6 + i * 0.22, 0.72), bevel=0.01)
    nav_lights(r, (-2.45, 0.4, 0.2), (2.45, 0.4, 0.2))
    return r


def build_phantom():
    r = root("Phantom")
    # Flying-wing body: one wide chevron, no tail.
    slab("Hull", [(0, -2.6), (-0.7, -1.6), (-3.2, 1.0), (-3.0, 1.45), (-1.4, 1.0), (-0.6, 1.7), (0, 1.25),
                  (0.6, 1.7), (1.4, 1.0), (3.0, 1.45), (3.2, 1.0), (0.7, -1.6)],
         0.34, "Hull Light", r, taper=0.75, bevel=0.05)
    loft("Spine", [
        (-2.45, 0, 0.02, 0.05, 0.04, 2), (-1.8, 0, 0.08, 0.35, 0.22, 2.2),
        (-0.4, 0, 0.12, 0.55, 0.30, 2.6), (0.9, 0, 0.08, 0.50, 0.24, 3), (1.4, 0, 0.04, 0.4, 0.15, 3)],
        "Hull Light", r, segs=22)
    sphere("Cockpit", 1.0, "Glass", r, (0, -1.15, 0.28), (0.28, 0.75, 0.18))
    pair(lambda n: slab(n, [(-0.75, -1.45), (-3.05, 0.98), (-2.95, 1.12), (-0.7, -1.25)],
                        0.02, "Team Accent", r, bevel=0.004, z=0.07), "Edge Stripe Left", "Edge Stripe Right")
    pair(lambda n: box(n, (0.75, 0.32, 0.12), "Gunmetal", r, (-0.8, 1.22, 0.05), (0, 0, 0), bevel=0.04),
         "Exhaust Left", "Exhaust Right")
    pair(lambda n: box(n, (0.6, 0.06, 0.05), "Engine Glow", r, (-0.8, 1.39, 0.05), bevel=0.0),
         "Engine Glow Left", "Engine Glow Right")
    marker("Engine Flame Left", r, (-0.8, 1.45, 0.05))
    marker("Engine Flame Right", r, (0.8, 1.45, 0.05))
    pair(lambda n: slab(n, [(-1.8, 0.25), (-2.2, 0.55), (-2.15, 0.62), (-1.75, 0.32)],
                        0.4, "Gunmetal", r, bevel=0.02), "Winglet Left", "Winglet Right")
    pair(lambda n: cyl(n, 0.05, 0.6, "Gunmetal", r, (-0.95, -0.9, -0.08), (90, 0, 0)), "Gun Left", "Gun Right")
    marker("Muzzle Left", r, (-0.95, -1.25, -0.08))
    marker("Muzzle Right", r, (0.95, -1.25, -0.08))
    for i in range(3):
        pair(lambda n, i=i: box(n, (0.45, 0.05, 0.03), "Gunmetal", r, (-0.5, -0.3 + i * 0.18, 0.4), bevel=0.0),
             "Vent Left %d" % (i + 1), "Vent Right %d" % (i + 1))
    nav_lights(r, (-3.15, 1.22, 0), (3.15, 1.22, 0))
    return r


MODELS = {
    "Falcon": ("Ships", build_falcon),
    "Viper": ("Ships", build_viper),
    "Titan": ("Ships", build_titan),
    "Phantom": ("Ships", build_phantom),
}
