"""Version 2 models (new art direction from the reference sheets).

- Player Ship: built from the grey + magenta blueprint. Also the main menu ship.
- Duel Ship Green / Duel Ship Orange: same hull, same stats, different accent colour.
- Enemies (left-over war machines): dark worn hulls, red-orange glow (#FF5A36)
  so they never blend into the purple sky or the player's magenta.
- Crystal / Crystal Cluster: cyan-to-violet glass shards (cluster sits on rock).
- Obstacle concepts (war ruins): Wrecked Cruiser, Broken Gate, Old Minefield,
  Defense Wall, Debris Field.
Front of every model = Blender -Y (Unity +Z)."""
import math
import random
import bpy
from nr_lib import *
from nr_lib import _finish

PALETTE.update({
    "Ship Hull":    ("7D8596", 0.55, 0.36, 0.0),
    "Ship Panel":   ("5C6475", 0.60, 0.42, 0.0),
    "Ship Dark":    ("2F3440", 0.65, 0.48, 0.0),
    "Canopy":       ("22335A", 0.10, 0.05, 0.0),
    "Pink Glow":    ("F472B6", 0.00, 0.30, 2.6),
    "Engine Pink":  ("F472B6", 0.00, 0.20, 6.0),
    "Green Glow":   ("3DDC6A", 0.00, 0.30, 2.6),
    "Engine Green": ("3DDC6A", 0.00, 0.20, 6.0),
    "Orange Glow":  ("FF8A3D", 0.00, 0.30, 2.6),
    "Engine Orange": ("FF8A3D", 0.00, 0.20, 6.0),
    "Cyan Light":   ("38BDF8", 0.00, 0.30, 5.0),
    "Old Hull":     ("4A4245", 0.50, 0.62, 0.0),
    "Old Plate":    ("2B2629", 0.60, 0.55, 0.0),
    "Rust":         ("6E4636", 0.30, 0.85, 0.0),
    "Threat Glow":  ("FF5A36", 0.00, 0.25, 7.0),
    "Threat Amber": ("FFB020", 0.00, 0.30, 2.5),
    "Ruin Metal":   ("4B4D5C", 0.55, 0.60, 0.0),
    "Ruin Dark":    ("23242E", 0.60, 0.65, 0.0),
    "Ruin Rock":    ("2A2630", 0.00, 0.92, 0.0),
    "Dead Window":  ("A855F7", 0.00, 0.30, 1.5),
    "Pod Shell":    ("2F3440", 0.70, 0.40, 0.0),
    "Pod Core":     ("38BDF8", 0.00, 0.20, 4.0),
    "Arena Floor":  ("6E6874", 0.05, 0.85, 0.0),
    "Arena Stone":  ("4B4752", 0.10, 0.80, 0.0),
    "Arena Light":  ("F472B6", 0.00, 0.30, 4.0),
})


# ------------------------------------------------------------------ helpers
def nozzle(r, name, x, y, z, radius, length, glow):
    cyl(name, radius, length, "Ship Dark", r, (x, y, z), (90, 0, 0), radius2=radius * 0.85, bevel=0.0, cap=False)
    torus(name + " Ring", radius * 0.9, radius * 0.1, "Ship Panel", r, (x, y + length * 0.5, z), (90, 0, 0),
          major_segs=28, minor_segs=6)
    cyl(name + " Glow", radius * 0.78, 0.05, glow, r, (x, y + length * 0.15, z), (90, 0, 0), bevel=0.0)
    cyl(name + " Cone", radius * 0.3, length * 0.5, "Ship Dark", r, (x, y + length * 0.3, z), (90, 0, 0),
        radius2=0.02, bevel=0.0)
    marker(name + " Flame", r, (x, y + length * 0.55, z))


def crystal_material():
    """Cyan at the base fading to violet at the tip, slightly glowing glass."""
    m = bpy.data.materials.get("Crystal Glass")
    if m:
        return m
    m = bpy.data.materials.new("Crystal Glass")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    rng = nt.nodes.new("ShaderNodeMapRange")
    rng.inputs["From Min"].default_value = -0.6
    rng.inputs["From Max"].default_value = 0.6
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.1, hex_to_rgb("38BDF8") + [1]
    e[1].position, e[1].color = 0.95, hex_to_rgb("9B6BF2") + [1]
    mid_el = e.new(0.55)
    mid_el.color = hex_to_rgb("BFD8FF") + [1]
    nt.links.new(tc.outputs["Object"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], rng.inputs["Value"])
    nt.links.new(rng.outputs["Result"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 0.85
    bsdf.inputs["Roughness"].default_value = 0.06
    bsdf.inputs["Coat Weight"].default_value = 1.0
    m.diffuse_color = hex_to_rgb("6FA8F5") + [1]
    return m


def shard(name, radius, height, parent, loc, rot):
    ob = prism(name, radius, height, "Soft White", parent, loc, rot, sides=6, tip=0.22, base_tip=0.08)
    ob.data.materials.clear()
    ob.data.materials.append(crystal_material())
    return ob


# ------------------------------------------------------------------ ships
def build_ship(name, accent, engine_glow):
    r = root(name)
    loft("Hull", [
        (-3.30, 0, -0.05, 0.02, 0.02, 2),
        (-2.90, 0, -0.03, 0.16, 0.12, 2.2),
        (-2.20, 0, 0.00, 0.34, 0.24, 2.6),
        (-1.30, 0, 0.05, 0.48, 0.34, 3.0),
        (-0.20, 0, 0.06, 0.52, 0.38, 3.4),
        (1.20, 0, 0.06, 0.42, 0.36, 3.6),
        (2.40, 0, 0.04, 0.30, 0.30, 3.6),
        (2.80, 0, 0.04, 0.22, 0.22, 3.0),
    ], "Ship Hull", r, segs=28)
    loft("Nose Plate", [
        (-3.0, 0, -0.10, 0.10, 0.06, 2.5), (-2.2, 0, -0.14, 0.30, 0.08, 3),
        (-1.4, 0, -0.18, 0.40, 0.08, 3), (-1.0, 0, -0.18, 0.30, 0.06, 3)], "Ship Dark", r, segs=16)
    sphere("Canopy", 1.0, "Canopy", r, (0, -1.55, 0.30), (0.27, 0.95, 0.22))
    loft("Canopy Frame", [(-2.45, 0, 0.24, 0.035, 0.035, 2), (-1.55, 0, 0.53, 0.04, 0.04, 2),
                          (-0.6, 0, 0.36, 0.035, 0.035, 2)], "Ship Dark", r, segs=8)
    box("Spine", (0.30, 1.9, 0.14), "Ship Panel", r, (0, 0.95, 0.42), bevel=0.05)
    pair(lambda n: box(n, (0.025, 1.3, 0.05), accent, r, (-0.36, -2.0, 0.0), (0, 0, -9), bevel=0.0),
         "Nose Stripe Left", "Nose Stripe Right")

    # Twin engine nacelles with glowing intake frames.
    def nacelle(n):
        return loft(n, [(-0.70, -0.80, -0.02, 0.24, 0.22, 3.5), (-0.40, -0.80, 0.0, 0.34, 0.32, 4),
                        (1.70, -0.80, 0.0, 0.38, 0.34, 4), (2.70, -0.80, 0.0, 0.35, 0.32, 3.6)],
                    "Ship Panel", r, segs=20)
    pair(nacelle, "Nacelle Left", "Nacelle Right")
    pair(lambda n: box(n, (0.66, 0.05, 0.60), accent, r, (-0.80, -0.66, 0.0), bevel=0.02),
         "Intake Frame Left", "Intake Frame Right")
    pair(lambda n: box(n, (0.60, 0.16, 0.54), "Ship Dark", r, (-0.80, -0.70, 0.0), bevel=0.02),
         "Intake Left", "Intake Right")
    pair(lambda n: box(n, (0.30, 0.9, 0.05), "Ship Dark", r, (-0.80, 0.4, 0.33), bevel=0.02),
         "Vent Left", "Vent Right")
    for side in (-1, 1):
        nozzle(r, "Engine " + ("Left" if side < 0 else "Right"), side * 0.80, 2.95, 0.0, 0.33, 0.55, engine_glow)

    # Wings, accent leading edges, wing-tip gun pods.
    pair(lambda n: slab(n, [(-1.05, -0.05), (-2.95, 0.85), (-3.0, 1.35), (-1.05, 1.95)],
                        0.15, "Ship Hull", r, taper=0.5, z=-0.05), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-1.25, 0.10), (-2.85, 0.86), (-2.88, 0.98), (-1.25, 0.26)],
                        0.025, accent, r, bevel=0.004, z=0.03), "Wing Stripe Left", "Wing Stripe Right")
    pair(lambda n: slab(n, [(-1.6, 1.2), (-2.6, 1.15), (-2.6, 1.45), (-1.6, 1.6)],
                        0.03, "Ship Panel", r, bevel=0.004, z=0.035), "Wing Flap Left", "Wing Flap Right")
    pair(lambda n: cyl(n, 0.12, 1.5, "Ship Dark", r, (-3.05, 1.05, -0.03), (90, 0, 0), radius2=0.09),
         "Wing Pod Left", "Wing Pod Right")
    pair(lambda n: cyl(n, 0.04, 1.0, "Ship Panel", r, (-3.05, -0.15, -0.03), (90, 0, 0)),
         "Wing Gun Left", "Wing Gun Right")
    pair(lambda n: sphere(n, 0.07, accent, r, (-3.05, 1.82, -0.03), segs=12, rings=6),
         "Wing Light Left", "Wing Light Right")
    pair(lambda n: sphere(n, 0.05, "Cyan Light", r, (-2.2, 1.25, 0.06), segs=10, rings=5),
         "Wing Lamp Left", "Wing Lamp Right")
    marker("Muzzle Left", r, (-3.05, -0.7, -0.03))
    marker("Muzzle Right", r, (3.05, -0.7, -0.03))
    marker("Muzzle Nose", r, (0, -3.35, -0.05))

    # Under-wing missiles.
    pair(lambda n: cyl(n, 0.07, 0.9, "Ship Dark", r, (-2.0, 0.75, -0.24), (90, 0, 0)), "Missile Left", "Missile Right")
    pair(lambda n: sphere(n, 0.04, accent, r, (-2.0, 0.28, -0.24), segs=10, rings=5),
         "Missile Tip Left", "Missile Tip Right")

    # Canted twin tail fins.
    pair(lambda n: place(slab(n, [(0, 1.0), (-1.0, 1.75), (-1.05, 2.25), (0, 2.45)],
                              0.09, "Ship Hull", r, taper=0.4), (-0.85, 0, 0.30), (0, 72, 0)),
         "Fin Left", "Fin Right")
    pair(lambda n: place(slab(n, [(-0.92, 1.70), (-1.0, 1.76), (-1.05, 2.25), (-0.97, 2.25)],
                              0.11, accent, r, bevel=0.004), (-0.85, 0, 0.30), (0, 72, 0)),
         "Fin Tip Left", "Fin Tip Right")
    pair(lambda n: place(slab(n, [(-0.15, 1.25), (-0.75, 1.65), (-0.75, 2.0), (-0.15, 2.05)],
                              0.11, "Ship Panel", r, bevel=0.004), (-0.85, 0, 0.30), (0, 72, 0)),
         "Fin Panel Left", "Fin Panel Right")
    # Panel detail: side armour, nacelle top plates, belly keel, canopy ribs.
    pair(lambda n: box(n, (0.06, 1.5, 0.32), "Ship Panel", r, (-0.50, -0.6, 0.02), (0, 0, -3), bevel=0.02),
         "Side Armor Left", "Side Armor Right")
    pair(lambda n: box(n, (0.05, 0.6, 0.18), "Ship Dark", r, (-0.47, -1.75, -0.02), (0, 0, -8), bevel=0.01),
         "Side Vent Left", "Side Vent Right")
    pair(lambda n: box(n, (0.40, 1.1, 0.06), "Ship Hull", r, (-0.80, 1.55, 0.33), bevel=0.02),
         "Nacelle Plate Left", "Nacelle Plate Right")
    pair(lambda n: box(n, (0.02, 2.4, 0.04), "Ship Dark", r, (-1.12, 1.0, 0.15), bevel=0.0),
         "Nacelle Seam Left", "Nacelle Seam Right")
    box("Keel", (0.36, 2.8, 0.16), "Ship Dark", r, (0, 0.5, -0.36), bevel=0.05)
    for i, y in enumerate((-2.05, -1.55, -1.05)):
        box("Canopy Rib %d" % (i + 1), (0.50, 0.035, 0.07), "Ship Dark", r, (0, y, 0.38 + (0.12 if i == 1 else 0.06)),
            bevel=0.0)
    pair(lambda n: box(n, (0.03, 0.9, 0.03), accent, r, (-0.30, 0.9, 0.38), bevel=0.0), "Spine Light Left",
         "Spine Light Right")
    sphere("Spine Lamp", 0.05, "Cyan Light", r, (0, 0.2, 0.50), segs=10, rings=5)
    return r


def build_player():
    return build_ship("Player Ship", "Pink Glow", "Engine Pink")


def build_duel_green():
    return build_ship("Duel Ship Green", "Green Glow", "Engine Green")


def build_duel_orange():
    return build_ship("Duel Ship Orange", "Orange Glow", "Engine Orange")


# ------------------------------------------------------------------ enemies
def build_drone():
    """Small wave drone, 2.4 m. One shot kills it."""
    r = root("Enemy Drone")
    sphere("Core", 0.70, "Old Hull", r, (0, 0, 0), (1, 1, 0.85))
    torus("Armor Band", 0.70, 0.12, "Old Plate", r, (0, 0, 0), (0, 0, 0), 40, 8)
    torus("Glow Band", 0.74, 0.035, "Threat Glow", r, (0, 0, 0.08), (0, 0, 0), 40, 6)
    sphere("Eye", 0.30, "Threat Glow", r, (0, -0.58, 0), (1, 0.55, 1))
    torus("Eye Rim", 0.33, 0.06, "Old Plate", r, (0, -0.62, 0), (90, 0, 0), 24, 6)
    for i in range(3):
        a = 90 + i * 120
        x, z = math.cos(math.radians(a)) * 0.95, math.sin(math.radians(a)) * 0.95
        b = slab("Vane %d" % (i + 1), [(-0.28, -0.30), (0.28, -0.10), (0.22, 0.70), (-0.22, 0.60)],
                 0.08, "Old Plate", r, bevel=0.015)
        place(b, (x, 0.15, z), (0, -a, 0))
        box("Vane Light %d" % (i + 1), (0.30, 0.06, 0.03), "Threat Glow", b, (0.05, 0.66, 0.0), bevel=0.0)
    cyl("Thruster", 0.24, 0.35, "Old Plate", r, (0, 0.72, 0), (90, 0, 0), radius2=0.16)
    cyl("Thruster Glow", 0.14, 0.04, "Threat Glow", r, (0, 0.9, 0), (90, 0, 0), bevel=0)
    r.scale = (1.35, 1.35, 1.35)
    return r


def build_fighter():
    """Old war fighter, 5 m. Forward-swept wings, strafes and fires aimed shots."""
    r = root("Enemy Fighter")
    loft("Hull", [(-2.5, 0, 0, 0.05, 0.05, 2), (-1.9, 0, 0.02, 0.40, 0.30, 2.4),
                  (-0.4, 0, 0.05, 0.70, 0.46, 3.0), (1.3, 0, 0.0, 0.62, 0.40, 3.2), (2.0, 0, 0, 0.42, 0.3, 3)],
         "Old Hull", r, segs=22)
    box("Cockpit Slit", (0.5, 0.7, 0.06), "Threat Glow", r, (0, -1.25, 0.34), (-12, 0, 0), bevel=0.02)
    pair(lambda n: slab(n, [(-0.55, -0.9), (-3.0, 0.7), (-3.1, 1.3), (-0.55, 1.5)],
                        0.18, "Old Plate", r, taper=0.4, z=-0.05), "Wing Left", "Wing Right")
    pair(lambda n: slab(n, [(-0.75, -0.72), (-2.95, 0.74), (-3.0, 0.92), (-0.75, -0.48)],
                        0.03, "Threat Glow", r, bevel=0.004, z=0.06), "Wing Glow Left", "Wing Glow Right")
    pair(lambda n: place(slab(n, [(0, 0.6), (-0.9, 1.0), (-0.95, 1.4), (0, 1.35)], 0.1, "Old Hull", r, bevel=0.01),
                         (-3.0, 0, -0.05), (0, -70, 0)), "Wing Tip Left", "Wing Tip Right")
    pair(lambda n: box(n, (0.7, 0.7, 0.03), "Rust", r, (-1.6, 0.7, 0.06), (0, 0, 20), bevel=0.0),
         "Wing Rust Left", "Wing Rust Right")
    pair(lambda n: box(n, (0.30, 1.6, 0.18), "Old Plate", r, (-0.55, 0.2, 0.35), bevel=0.04),
         "Armor Left", "Armor Right")
    pair(lambda n: cyl(n, 0.13, 1.6, "Old Plate", r, (-0.85, -0.6, -0.25), (90, 0, 0)), "Gun Left", "Gun Right")
    marker("Muzzle Left", r, (-0.85, -1.45, -0.25))
    marker("Muzzle Right", r, (0.85, -1.45, -0.25))
    box("Fin", (0.08, 1.1, 0.8), "Old Plate", r, (0, 1.2, 0.6), (-20, 0, 0), bevel=0.03)
    cyl("Engine", 0.38, 0.5, "Old Plate", r, (0, 2.15, 0), (90, 0, 0), radius2=0.3)
    cyl("Engine Glow", 0.28, 0.05, "Threat Glow", r, (0, 2.42, 0), (90, 0, 0), bevel=0)
    return r


def build_gunship():
    """Heavy armoured gunship, 10 m. Slow, fires spreads, always drops a power-up."""
    r = root("Enemy Gunship")
    loft("Hull", [(-4.6, 0, -0.2, 0.6, 0.5, 3), (-3.8, 0, 0, 1.6, 1.0, 4), (1.5, 0, 0, 1.9, 1.15, 4.5),
                  (4.4, 0, 0, 1.6, 1.0, 4), (5.0, 0, 0, 1.2, 0.8, 3)], "Old Hull", r, segs=24)
    box("Prow Plate", (2.6, 1.6, 0.25), "Old Plate", r, (0, -3.7, 0.75), (-14, 0, 0), bevel=0.06)
    box("Prow Glow", (2.0, 0.12, 0.3), "Threat Glow", r, (0, -4.25, 0.25), bevel=0.02)
    for i, y in enumerate((-2.4, -0.6, 1.2, 3.0)):
        pair(lambda n, y=y: box(n, (0.5, 1.5, 1.6), "Old Plate", r, (-2.0, y, 0.1), bevel=0.08),
             "Armor Left %d" % (i + 1), "Armor Right %d" % (i + 1))
    pair(lambda n: box(n, (0.06, 7.0, 0.14), "Threat Glow", r, (-2.27, 0.3, -0.45), bevel=0.0),
         "Side Light Left", "Side Light Right")
    pair(lambda n: box(n, (0.9, 1.8, 0.05), "Rust", r, (-1.2, 1.5, 1.14), bevel=0.0), "Rust Left", "Rust Right")
    # Side cannons
    pair(lambda n: cyl(n, 0.35, 1.4, "Old Plate", r, (-2.6, -1.0, -0.3), (90, 0, 0)), "Cannon Mount Left",
         "Cannon Mount Right")
    pair(lambda n: cyl(n, 0.14, 1.8, "Ship Dark", r, (-2.6, -2.4, -0.3), (90, 0, 0)), "Cannon Left", "Cannon Right")
    marker("Muzzle Left", r, (-2.6, -3.35, -0.3))
    marker("Muzzle Right", r, (2.6, -3.35, -0.3))
    # Top turret
    cyl("Turret Base", 1.0, 0.5, "Old Plate", r, (0, 0.2, 1.35), bevel=0.05)
    box("Turret", (1.4, 1.6, 0.6), "Old Hull", r, (0, 0.1, 1.85), bevel=0.12)
    pair(lambda n: cyl(n, 0.11, 2.0, "Ship Dark", r, (-0.35, -1.4, 1.9), (90, 0, 0)), "Turret Gun Left",
         "Turret Gun Right")
    box("Turret Eye", (0.8, 0.06, 0.14), "Threat Glow", r, (0, -0.72, 2.0), bevel=0.0)
    marker("Muzzle Top", r, (0, -2.5, 1.9))
    box("Bridge", (1.2, 1.4, 0.7), "Old Plate", r, (0, 3.0, 1.4), bevel=0.1)
    box("Bridge Window", (1.0, 0.05, 0.15), "Threat Glow", r, (0, 2.29, 1.5), bevel=0.0)
    for side in (-1, 1):
        cyl("Engine %s" % ("Left" if side < 0 else "Right"), 0.75, 1.0, "Old Plate", r, (side * 1.1, 5.2, 0),
            (90, 0, 0), radius2=0.6)
        cyl("Engine Glow %s" % ("Left" if side < 0 else "Right"), 0.55, 0.05, "Threat Glow", r,
            (side * 1.1, 5.72, 0), (90, 0, 0), bevel=0)
    return r


def build_kamikaze():
    """Suicide dart, 3.2 m. Flashes amber, then rams."""
    r = root("Enemy Kamikaze")
    cyl("Warhead", 0.55, 1.4, "Old Plate", r, (0, -1.0, 0), (90, 0, 0), radius2=0.02, verts=8)
    cyl("Body", 0.55, 1.6, "Old Hull", r, (0, 0.5, 0), (90, 0, 0), verts=8)
    for i, y in enumerate((-0.15, 0.35)):
        torus("Hazard Band %d" % (i + 1), 0.57, 0.06, "Threat Amber", r, (0, y, 0), (90, 0, 0), 16, 6)
    sphere("Core", 0.32, "Threat Glow", r, (0, 1.35, 0))
    for i in range(4):
        a = 45 + i * 90
        f = slab("Fin %d" % (i + 1), [(-0.0, 0.6), (-0.75, 1.0), (-0.8, 1.5), (0, 1.4)], 0.06, "Old Plate", r,
                 bevel=0.01)
        place(f, (0, 0, 0), (0, a, 0))
    for i in range(6):
        a = i * 60
        x, z = math.cos(math.radians(a)) * 0.45, math.sin(math.radians(a)) * 0.45
        cyl("Spike %d" % (i + 1), 0.06, 0.5, "Rust", r, (x * 1.1, -0.9, z * 1.1),
            (90 + z * 60, 0, -x * 60), radius2=0.0, verts=6)
    return r


def build_boss():
    """Boss warship, 30 m (39 m in game). Every 5th wave. Name still to be chosen."""
    r = root("Enemy Boss")
    loft("Hull", [(-13.2, 0, -0.2, 3.4, 2.0, 4), (-12, 0, 0, 4.0, 2.4, 4), (2, 0, 0, 5.2, 3.0, 4.5),
                  (11, 0, 0, 4.6, 2.8, 4), (14, 0, 0, 3.5, 2.2, 3)], "Old Hull", r, segs=28)
    box("Hangar Mouth", (5.2, 0.8, 2.6), "Ship Dark", r, (0, -13.3, -0.4), bevel=0.1)
    box("Hangar Glow", (4.4, 0.2, 1.8), "Threat Glow", r, (0, -13.75, -0.4), bevel=0.0)
    box("Prow Armor", (7.0, 1.2, 0.8), "Old Plate", r, (0, -12.8, 1.6), (-12, 0, 0), bevel=0.15)
    for i, y in enumerate(range(-9, 11, 4)):
        pair(lambda n, y=y: box(n, (1.0, 3.4, 4.0), "Old Plate", r, (-5.2, y, 0.2), bevel=0.15),
             "Armor Left %d" % (i + 1), "Armor Right %d" % (i + 1))
        pair(lambda n, y=y: box(n, (0.1, 2.0, 0.2), "Threat Glow", r, (-5.75, y, 1.2), bevel=0.0),
             "Light Left %d" % (i + 1), "Light Right %d" % (i + 1))
    for i, (x, y) in enumerate(((-2.4, -7), (2.4, -7), (-2.6, 3), (2.6, 3))):
        cyl("Turret Base %d" % (i + 1), 1.2, 0.6, "Old Plate", r, (x, y, 3.1))
        box("Turret %d" % (i + 1), (1.6, 2.0, 0.9), "Old Hull", r, (x, y, 3.7), bevel=0.15)
        cyl("Turret Gun %d" % (i + 1), 0.18, 3.0, "Ship Dark", r, (x, y - 2.2, 3.8), (90, 0, 0))
        box("Turret Eye %d" % (i + 1), (0.9, 0.06, 0.18), "Threat Glow", r, (x, y - 1.02, 3.9), bevel=0.0)
    box("Tower", (3.0, 5.0, 4.0), "Old Plate", r, (0, 8.0, 4.4), bevel=0.25)
    box("Tower Top", (2.0, 3.0, 1.2), "Old Hull", r, (0, 8.6, 7.0), bevel=0.2)
    box("Tower Window", (2.6, 0.08, 0.3), "Threat Glow", r, (0, 5.5, 5.4), bevel=0.0)
    cyl("Antenna", 0.08, 4.0, "Ship Dark", r, (0.6, 8.8, 9.4))
    sphere("Antenna Light", 0.2, "Threat Glow", r, (0.6, 8.8, 11.4))
    pair(lambda n: box(n, (2.4, 4.0, 0.1), "Rust", r, (-2.4, -1.0, 2.97), bevel=0.0), "Rust Left", "Rust Right")
    for i, x in enumerate((-3, 0, 3)):
        cyl("Engine %d" % (i + 1), 1.4, 1.6, "Old Plate", r, (x, 14.6, 0), (90, 0, 0), radius2=1.1)
        cyl("Engine Glow %d" % (i + 1), 1.0, 0.1, "Threat Glow", r, (x, 15.45, 0), (90, 0, 0), bevel=0)
    marker("Weak Point 1", r, (0, -14.0, -0.4))
    marker("Weak Point 2", r, (-2.4, -7.0, 3.8))
    marker("Weak Point 3", r, (2.4, -7.0, 3.8))
    marker("Cannon Muzzle Left", r, (-2.4, -10.8, 3.8))
    marker("Cannon Muzzle Right", r, (2.4, -10.8, 3.8))
    marker("Cannon Muzzle Center", r, (0, -14.2, 0.8))
    marker("Drone Launch", r, (0, -15.0, -0.4))
    return r


# ------------------------------------------------------------------ crystals
def build_crystal():
    r = root("Crystal")
    shard("Shard", 0.32, 1.3, r, (0, 0, 0), (0, 0, 0))
    return r


def build_crystal_cluster():
    r = root("Crystal Cluster")
    rock = ico("Rock", 1.0, "Ruin Rock", r, (0, 0, -0.55), subdiv=3, scale=(1.25, 1.1, 0.45))
    displace(rock, 0.25, 0.6, kind="CLOUDS")
    _finish(rock, smooth_angle=50)
    shard("Main Shard", 0.40, 2.1, r, (0, 0, 0.55), (0, 0, 0))
    rnd = random.Random(7)
    for i in range(11):
        a = i * (360 / 11) + rnd.uniform(-10, 10)
        d = rnd.uniform(0.45, 0.95)
        h = rnd.uniform(0.55, 1.35) * (1.2 - d * 0.5)
        tilt = 18 + d * 30
        x, y = math.cos(math.radians(a)) * d, math.sin(math.radians(a)) * d
        shard("Shard %d" % (i + 1), rnd.uniform(0.12, 0.24), h, r, (x, y, -0.15 + h * 0.3),
              (math.degrees(math.atan2(-y, 1)) * 0 + (-y / d) * tilt, (x / d) * tilt, a))
    return r


# ------------------------------------------------------------------ obstacle concepts (war ruins)
def build_wrecked_cruiser():
    """A warship snapped in two, lying across the lane: fly over, under, or through the torn gap."""
    r = root("Wrecked Cruiser")
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        cx = side * 7.6
        box("Hull " + n, (9.0, 5.0, 3.6), "Ruin Metal", r, (cx, 0, 0), bevel=0.35)
        box("Belly " + n, (8.4, 4.2, 1.2), "Ruin Dark", r, (cx, 0, -2.2), bevel=0.25)
        box("Deck " + n, (6.0, 3.6, 1.4), "Ruin Metal", r, (cx + side * 0.8, 0.3, 2.4), bevel=0.2)
        box("Bridge " + n, (2.4, 2.2, 1.6), "Ruin Dark", r, (cx + side * 2.2, 0.6, 3.8), bevel=0.15)
        box("Bridge Glass " + n, (2.0, 0.06, 0.35), "Dead Window", r, (cx + side * 2.2, -0.52, 4.1), bevel=0.0)
        for k in range(6):
            box("Window %s %d" % (n, k + 1), (0.8, 0.06, 0.28), "Dead Window", r,
                (cx - side * 3.2 + side * k * 1.35, -2.53, 0.6), bevel=0.0)
            box("Armor %s %d" % (n, k + 1), (1.2, 0.25, 1.1), "Ruin Dark", r,
                (cx - side * 3.2 + side * k * 1.35, -2.6, -0.8), bevel=0.06)
        cyl("Gun %s" % n, 0.25, 3.0, "Ruin Dark", r, (cx + side * 2.0, -2.5, 2.4), (90, 0, 0))
        cyl("Antenna %s" % n, 0.06, 3.0, "Ruin Dark", r, (cx + side * 2.8, 0.6, 6.0))
        sphere("Beacon %s" % n, 0.16, "Threat Amber", r, (cx + side * 2.8, 0.6, 7.5))
        # torn end: jagged ribs and loose plates
        edge = side * 3.1
        for k in range(7):
            h = 2.5 + (k % 3) * 0.8
            box("Rib %s %d" % (n, k + 1), (0.25, 0.35, h), "Ruin Dark", r,
                (edge - side * (k % 2) * 0.3, -2.2 + k * 0.72, 0.2 + (k % 2) * 0.4), (0, side * (8 + k * 3), 0),
                bevel=0.03)
        for k in range(3):
            box("Torn Plate %s %d" % (n, k + 1), (1.4, 0.12, 1.0), "Ruin Metal", r,
                (edge - side * 0.6, -2.4 + k * 2.0, 1.6 - k), (20 * k, side * 35, 10), bevel=0.03)
        sphere("Spark %s" % n, 0.12, "Threat Glow", r, (edge, -1.0, 0.8))
    return r


def build_broken_gate():
    """A shattered station ring: fly through the middle."""
    r = root("Broken Gate")
    torus("Ring", 8.0, 0.9, "Ruin Metal", r, (0, 0, 0), (90, 0, 15), major_segs=64, minor_segs=14, arc=290, flat=1.0)
    torus("Inner Rail", 7.0, 0.25, "Ruin Dark", r, (0, -0.2, 0), (90, 0, 15), 64, 8, arc=290)
    for i in range(10):
        a = math.radians(15 + i * 29)
        x, z = math.cos(a) * 8.0, math.sin(a) * 8.0
        box("Clamp %d" % (i + 1), (1.0, 2.4, 1.0), "Ruin Dark", r, (x, 0, z), (0, -math.degrees(a), 0), bevel=0.08)
        if i % 3 == 0:
            box("Gate Light %d" % (i + 1), (0.3, 0.08, 0.3), "Threat Amber", r, (x * 0.88, -1.25, z * 0.88),
                bevel=0.0)
    for i in range(4):
        a = math.radians(-60 + i * 8)
        box("Fallen Piece %d" % (i + 1), (1.6, 1.4, 0.9), "Ruin Metal", r,
            (math.cos(a) * (9.5 + i * 1.2), 1.5 + i, math.sin(a) * (9.5 + i)), (i * 25, i * 40, i * 15), bevel=0.1)
    return r


def build_minefield():
    """Old proximity mines on broken tethers. They can be shot."""
    r = root("Old Minefield")
    rnd = random.Random(3)
    spots = [(-6, 0, 3), (-2, 2, -2), (3, -1, 2.5), (7, 1, -1), (0, 0, 5.5), (-7, 2, -4), (5, 3, -4.5)]
    for i, (x, y, z) in enumerate(spots):
        m = root("Mine %d" % (i + 1))
        m.parent = r
        m.location = (x, y, z)
        sphere("Shell", 0.8, "Old Hull", m)
        torus("Band", 0.82, 0.1, "Old Plate", m, (0, 0, 0), (rnd.uniform(0, 40), 0, 0), 32, 6)
        sphere("Blink", 0.16, "Threat Glow", m, (0, -0.75, 0.25))
        for k in range(10):
            th, ph = rnd.uniform(0, math.pi * 2), math.acos(rnd.uniform(-1, 1))
            d = Vector((math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph)))
            sp = cyl("Spike %d" % (k + 1), 0.09, 0.6, "Rust", m, tuple(d * 1.0), (0, 0, 0), radius2=0.0, verts=8)
            sp.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        cyl("Tether", 0.03, 6.0, "Ruin Dark", m, (0, 0, -3.8))
    return r


def build_defense_wall():
    """Old defence wall with a gap; the gap is guarded by a flickering red laser fence."""
    r = root("Defense Wall")
    for i, x in enumerate((-10, -6, 6, 10)):
        box("Panel %d" % (i + 1), (3.8, 1.2, 13.0), "Ruin Metal", r, (x, 0, 0), bevel=0.12)
        box("Panel Frame %d" % (i + 1), (3.9, 1.3, 0.5), "Ruin Dark", r, (x, 0, 4.0), bevel=0.05)
        box("Panel Frame Low %d" % (i + 1), (3.9, 1.3, 0.5), "Ruin Dark", r, (x, 0, -4.0), bevel=0.05)
        box("Scorch %d" % (i + 1), (1.6, 0.05, 2.0), "Rust", r, (x + 0.5, -0.63, 1.5 - i), bevel=0.0)
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        cyl("Pylon " + n, 0.55, 13.5, "Ruin Dark", r, (side * 4.0, 0, 0), verts=8)
        for k in range(4):
            sphere("Emitter %s %d" % (n, k + 1), 0.22, "Threat Glow", r, (side * 3.6, -0.3, -3 + k * 2.6))
    for k in range(4):
        cyl("Laser %d" % (k + 1), 0.05, 7.2, "Threat Glow", r, (0, -0.3, -3 + k * 2.6), (0, 90, 0), bevel=0)
    return r


def build_debris_field():
    """Girders, hull plates and a dead fighter drifting together."""
    r = root("Debris Field")
    rnd = random.Random(11)
    for i in range(7):
        g = root("Girder %d" % (i + 1))
        g.parent = r
        g.location = (rnd.uniform(-9, 9), rnd.uniform(-3, 3), rnd.uniform(-5, 5))
        g.rotation_euler = (rnd.uniform(0, 3), rnd.uniform(0, 3), rnd.uniform(0, 3))
        L = rnd.uniform(3, 6)
        for sx, sz in ((-0.3, -0.3), (0.3, -0.3), (0, 0.3)):
            box("Beam", (0.12, L, 0.12), "Ruin Dark", g, (sx, 0, sz), bevel=0.02)
        for k in range(int(L)):
            box("Strut", (0.7, 0.08, 0.08), "Ruin Metal", g, (0, -L / 2 + k + 0.5, -0.3), bevel=0.01)
    for i in range(6):
        box("Hull Plate %d" % (i + 1), (rnd.uniform(1.5, 3), rnd.uniform(1.5, 3), 0.15), "Ruin Metal", r,
            (rnd.uniform(-9, 9), rnd.uniform(-3, 3), rnd.uniform(-5, 5)),
            (rnd.uniform(0, 90), rnd.uniform(0, 90), 0), bevel=0.04)
    wreck = build_fighter()
    wreck.parent = r
    wreck.location = (2, 1, 1)
    wreck.rotation_euler = (0.6, 0.9, 0.3)
    for o in wreck.children:
        if o.type == "MESH" and o.data.materials and o.data.materials[0].name == "Threat Glow":
            o.data.materials[0] = mat("Ruin Dark")
    return r


MODELS = {
    "Player Ship": ("Ships", build_player),
    "Duel Ship Green": ("Ships", build_duel_green),
    "Duel Ship Orange": ("Ships", build_duel_orange),
    "Enemy Drone": ("Enemies", build_drone),
    "Enemy Fighter": ("Enemies", build_fighter),
    "Enemy Gunship": ("Enemies", build_gunship),
    "Enemy Kamikaze": ("Enemies", build_kamikaze),
    "Enemy Boss": ("Enemies", build_boss),
    "Crystal": ("Pickups", build_crystal),
    "Crystal Cluster": ("Pickups", build_crystal_cluster),
    "Wrecked Cruiser": ("Obstacles", build_wrecked_cruiser),
    "Broken Gate": ("Obstacles", build_broken_gate),
    "Old Minefield": ("Obstacles", build_minefield),
    "Defense Wall": ("Obstacles", build_defense_wall),
    "Debris Field": ("Obstacles", build_debris_field),
}


# ------------------------------------------------------------------ meteors and crystal rocks
def rock_material():
    m = bpy.data.materials.get("Meteor Rock")
    if m:
        return m
    m = bpy.data.materials.new("Meteor Rock")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 1.8
    nz.inputs["Detail"].default_value = 8
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    rp = nt.nodes.new("ShaderNodeValToRGB")
    e = rp.color_ramp.elements
    e[0].position, e[0].color = 0.35, hex_to_rgb("2B2731") + [1]
    e[1].position, e[1].color = 0.7, hex_to_rgb("5A4F57") + [1]
    nt.links.new(nz.outputs["Fac"], rp.inputs["Fac"])
    nt.links.new(rp.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.92
    m.diffuse_color = hex_to_rgb("3E3740") + [1]
    return m


def rock(name, radius, parent, seed, squash=(1.0, 0.9, 0.8)):
    ob = ico(name, radius, None, parent, (0, 0, 0), subdiv=4, scale=squash)
    ob.data.materials.append(rock_material())
    for i, (strength, size) in enumerate(((0.38, 0.55), (0.12, 0.2))):
        tex = bpy.data.textures.new("%s Lumps %d" % (name, i), "CLOUDS")
        tex.noise_scale = radius * size
        tex.noise_depth = 3
        tex.noise_basis = "IMPROVED_PERLIN" if i == 0 else "BLENDER_ORIGINAL"
        d = ob.modifiers.new("Lumps %d" % i, "DISPLACE")
        d.texture = tex
        d.strength = radius * strength
        d.texture_coords = "GLOBAL"
    tex = bpy.data.textures.new(name + " Craters", "VORONOI")
    tex.noise_scale = radius * 0.22
    d = ob.modifiers.new("Craters", "DISPLACE")
    d.texture = tex
    d.strength = radius * 0.16
    d.mid_level = 1.0
    d.texture_coords = "GLOBAL"
    ob.location = (seed * 31.7, seed * 17.3, 0)  # different noise per rock (GLOBAL coords)
    bpy.context.view_layer.update()
    for m in list(ob.modifiers):
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.modifier_apply(modifier=m.name)
    ob.location = (0, 0, 0)
    ob.data.shade_flat()
    ob.data.shade_smooth()
    ob.data.set_sharp_from_angle(angle=math.radians(32))
    return ob


def grow_crystals(parent, radius, count, seed, around=Vector((0, 0, 1)), spread=1.0, size=1.0):
    """Clusters of shards pushed out of a rock's surface, mostly on the 'around' side."""
    rnd = random.Random(seed)
    for i in range(count):
        d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))).normalized()
        d = (d * spread + around).normalized()
        base = d * radius * 0.78
        for k in range(rnd.randint(3, 6)):
            tilt = Vector((rnd.uniform(-0.45, 0.45), rnd.uniform(-0.45, 0.45), rnd.uniform(-0.45, 0.45)))
            axis = (d + tilt).normalized()
            h = rnd.uniform(0.5, 1.0) * radius * 0.55 * size * (1.4 if k == 0 else 1.0)
            sh = shard("Crystal %d-%d" % (i + 1, k + 1), h * 0.17, h, parent, (0, 0, 0), (0, 0, 0))
            sh.location = base + axis * h * 0.4 + tilt * radius * 0.08
            sh.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()


def build_meteor_small():
    r = root("Meteor Small")
    rock("Rock", 1.3, r, 1)
    return r


def build_meteor_medium():
    r = root("Meteor Medium")
    rock("Rock", 2.6, r, 2, (1.0, 0.85, 0.9))
    grow_crystals(r, 2.6, 2, 5, Vector((0.3, -0.5, 0.8)), 0.6, 0.8)
    return r


def build_meteor_large():
    r = root("Meteor Large")
    rock("Rock", 4.6, r, 3, (1.1, 0.95, 0.85))
    grow_crystals(r, 4.6, 3, 9, Vector((-0.4, -0.6, 0.7)), 0.7, 0.7)
    return r


def build_crystal_rock():
    """Big crystal-covered asteroid that frames the lane (scenery and solid obstacle)."""
    r = root("Crystal Rock")
    rock("Rock", 9.0, r, 4, (1.25, 0.9, 0.7))
    grow_crystals(r, 9.0, 7, 13, Vector((0, -0.6, 0.8)), 0.9, 1.0)
    return r


MODELS.update({
    "Meteor Small": ("Meteors", build_meteor_small),
    "Meteor Medium": ("Meteors", build_meteor_medium),
    "Meteor Large": ("Meteors", build_meteor_large),
    "Crystal Rock": ("Environment", build_crystal_rock),
})


# ------------------------------------------------------------ extra v2 pieces
def build_old_mine():
    """One old proximity mine (2.4 m). Explodes on contact; can be shot."""
    r = root("Old Mine")
    rnd = random.Random(3)
    sphere("Shell", 0.8, "Old Hull", r)
    torus("Band", 0.82, 0.1, "Old Plate", r, (0, 0, 0), (20, 0, 0), 32, 6)
    sphere("Blink", 0.16, "Threat Glow", r, (0, -0.75, 0.25))
    for k in range(12):
        th, ph = rnd.uniform(0, math.pi * 2), math.acos(rnd.uniform(-1, 1))
        d = Vector((math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph)))
        sp = cyl("Spike %d" % (k + 1), 0.09, 0.6, "Rust", r, tuple(d * 1.0), (0, 0, 0), radius2=0.0, verts=8)
        sp.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    cyl("Tether", 0.03, 2.5, "Ruin Dark", r, (0, 0, -2.0))
    return r


def build_power_pod():
    """Power-up container: a hexagonal cage around a glowing core (the core colour is set per type in Unity)."""
    r = root("Power Pod")
    sphere("Core", 0.5, "Pod Core", r)
    for z in (-0.75, 0.75):
        torus("Ring %s" % ("Low" if z < 0 else "High"), 0.62, 0.09, "Pod Shell", r, (0, 0, z), (0, 0, 0), 6, 6)
        cyl("Cap %s" % ("Low" if z < 0 else "High"), 0.32, 0.18, "Pod Shell", r, (0, 0, z * 1.12), verts=6)
    for i in range(6):
        a = math.radians(i * 60)
        box("Strut %d" % (i + 1), (0.09, 0.09, 1.5), "Pod Shell", r, (math.cos(a) * 0.62, math.sin(a) * 0.62, 0),
            bevel=0.02)
    return r


def lathe(name, profile, material, parent=None, segs=96):
    """Surface of revolution around Z from (radius, height) points."""
    bm = bmesh.new()
    rings = []
    for (rad, z) in profile:
        ring = [bm.verts.new((rad * math.cos(2 * math.pi * i / segs), rad * math.sin(2 * math.pi * i / segs), z))
                for i in range(segs)]
        rings.append(ring)
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(segs):
            j = (i + 1) % segs
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    from nr_lib import _link_mesh
    ob = _link_mesh(name, bm, material, parent)
    return _finish(ob, smooth_angle=40)


def build_arena():
    """The duel arena from the reference art: a dusty round floor, tiered stands,
    towers with pink lights, a control tower, and a rock cave around it open to the sky.
    Floor at z = -22; ships fly inside radius 60 between z = -15 and z = 30."""
    r = root("Arena")
    cyl("Floor", 76, 2.0, "Arena Floor", r, (0, 0, -23), verts=96, bevel=0.0)
    for rad in (8, 9, 22, 46, 70):
        torus("Floor Line %d" % rad, rad, 0.12, "Ruin Dark", r, (0, 0, -21.98), (0, 0, 0), 96, 4, flat=0.2)
    # Barrier wall + stands (stepped).
    prof = [(76, -22), (76, -18.5), (78, -18.5)]
    z = -18.5
    rad = 78
    for i in range(12):
        z += 2.2
        prof += [(rad, z), (rad + 3.0, z)]
        rad += 3.0
    prof += [(rad, z + 4), (rad + 2, z + 4), (rad + 2, -26)]
    lathe("Stands", prof, "Arena Stone", r, segs=128)
    lathe("Stand Trim", [(76.2, -18.4), (76.2, -18.0), (78.2, -18.0)], "Arena Light", r, segs=128)
    # Pylons on the floor edge.
    for i in range(12):
        a = math.radians(i * 30 + 15)
        x, y = math.cos(a) * 70, math.sin(a) * 70
        box("Pylon %d" % (i + 1), (1.6, 1.6, 6.0), "Ruin Dark", r, (x, y, -19), (0, 0, math.degrees(a)), bevel=0.15)
        box("Pylon Light %d" % (i + 1), (1.7, 0.3, 2.2), "Arena Light", r, (x, y, -18), (0, 0, math.degrees(a)),
            bevel=0.0)
    # Towers around the stands, each with pink light slits.
    for i in range(8):
        a = math.radians(i * 45 + 22.5)
        x, y = math.cos(a) * 118, math.sin(a) * 118
        h = 34 + (i % 3) * 8
        box("Tower %d" % (i + 1), (7, 7, h), "Arena Stone", r, (x, y, -8 + h / 2), (0, 0, math.degrees(a)), bevel=0.4)
        box("Tower Cap %d" % (i + 1), (9, 9, 2), "Ruin Dark", r, (x, y, -8 + h + 1), (0, 0, math.degrees(a)), bevel=0.3)
        for k in range(3):
            box("Tower Light %d-%d" % (i + 1, k + 1), (0.6, 7.2, 0.5), "Arena Light", r,
                (x, y, -2 + k * 9), (0, 0, math.degrees(a)), bevel=0.0)
        cyl("Antenna %d" % (i + 1), 0.25, 8, "Ruin Dark", r, (x, y, -8 + h + 6))
        sphere("Beacon %d" % (i + 1), 0.6, "Threat Glow", r, (x, y, -8 + h + 10))
    # Control tower at the far side.
    cx, cy = 0, 112
    cyl("Control Base", 12, 30, "Arena Stone", r, (cx, cy, 2), verts=16, bevel=0.3)
    cyl("Control Deck", 16, 4, "Ruin Dark", r, (cx, cy, 19), verts=16, bevel=0.3)
    torus("Control Ring Light", 16.1, 0.35, "Arena Light", r, (cx, cy, 19), (0, 0, 0), 64, 6)
    cyl("Control Top", 9, 10, "Arena Stone", r, (cx, cy, 26), verts=16, radius2=6, bevel=0.3)
    sphere("Control Dome", 6, "Ruin Dark", r, (cx, cy, 31), (1, 1, 0.6))
    for k in range(4):
        cyl("Control Spire %d" % (k + 1), 0.35, 10, "Ruin Dark", r,
            (cx + math.cos(k * 1.57) * 5, cy + math.sin(k * 1.57) * 5, 38))
        sphere("Spire Light %d" % (k + 1), 0.5, "Threat Glow", r,
               (cx + math.cos(k * 1.57) * 5, cy + math.sin(k * 1.57) * 5, 43.2))
    # Rock cave around everything, open to the sky above.
    cave = lathe("Cave Wall", [(132, -30), (138, 0), (136, 30), (128, 55), (112, 72), (96, 80), (90, 79)],
                 "Meteor Rock", r, segs=160)
    cave.data.materials.clear()
    cave.data.materials.append(rock_material())
    sub = cave.modifiers.new("Subdivide", "SUBSURF")
    sub.levels = sub.render_levels = 2
    sub.subdivision_type = "SIMPLE"
    for i, (strength, size) in enumerate(((9.0, 22.0), (3.0, 6.0))):
        tex = bpy.data.textures.new("Cave Lumps %d" % i, "CLOUDS")
        tex.noise_scale = size
        tex.noise_basis = "IMPROVED_PERLIN"
        d = cave.modifiers.new("Cave Lumps %d" % i, "DISPLACE")
        d.texture = tex
        d.strength = strength
        d.texture_coords = "GLOBAL"
    # Hanging cables near the cave lip.
    for i in range(6):
        a = math.radians(i * 60 + 10)
        x, y = math.cos(a) * 104, math.sin(a) * 104
        cyl("Cable %d" % (i + 1), 0.3, 22, "Ruin Dark", r, (x, y, 62), (8, 0, math.degrees(a)), verts=8)
    return r


EXPORT = {
    "Player Ship": ("Ships", build_player),
    "Duel Ship Green": ("Ships", build_duel_green),
    "Duel Ship Orange": ("Ships", build_duel_orange),
    "Enemy Drone": ("Enemies", build_drone),
    "Enemy Fighter": ("Enemies", build_fighter),
    "Enemy Gunship": ("Enemies", build_gunship),
    "Enemy Kamikaze": ("Enemies", build_kamikaze),
    "Enemy Boss": ("Enemies", build_boss),
    "Crystal": ("Pickups", build_crystal),
    "Crystal Cluster": ("Pickups", build_crystal_cluster),
    "Power Pod": ("Pickups", build_power_pod),
    "Wrecked Cruiser": ("Obstacles", build_wrecked_cruiser),
    "Broken Gate": ("Obstacles", build_broken_gate),
    "Old Mine": ("Obstacles", build_old_mine),
    "Defense Wall": ("Obstacles", build_defense_wall),
    "Debris Field": ("Obstacles", build_debris_field),
    "Meteor Small": ("Meteors", build_meteor_small),
    "Meteor Medium": ("Meteors", build_meteor_medium),
    "Meteor Large": ("Meteors", build_meteor_large),
    "Crystal Rock": ("Environment", build_crystal_rock),
    "Arena": ("Environment", build_arena),
}
