"""OutDrift - meteors, pickups, obstacles, hangar, arena and background decor."""
import math
import random
import bmesh
from mathutils import Vector
from nr_lib import *


# ---------------------------------------------------------------- meteors
def meteor(name, radius, seed, stretch):
    random.seed(seed)
    r = root(name)
    rock = ico("Rock", radius, "Rock", r, subdiv=4, scale=stretch)
    lumps = bpy.data.textures.new(name + " Lumps", "CLOUDS")
    lumps.noise_scale = 0.9 * radius
    lumps.noise_depth = 2
    d1 = rock.modifiers.new("Lumps", "DISPLACE")
    d1.texture, d1.strength, d1.mid_level = lumps, radius * 0.45, 0.5
    craters = bpy.data.textures.new(name + " Craters", "VORONOI")
    craters.noise_scale = 0.45 * radius
    craters.distance_metric = "DISTANCE_SQUARED"
    d2 = rock.modifiers.new("Craters", "DISPLACE")
    d2.texture, d2.strength, d2.mid_level = craters, -radius * 0.22, 0.0
    # Different seed = different lumps: shift where the noise is sampled.
    off = bpy.data.objects.new(name + " Noise Origin", None)
    bpy.context.scene.collection.objects.link(off)
    off.location = (random.uniform(-50, 50), random.uniform(-50, 50), random.uniform(-50, 50))
    for d in (d1, d2):
        d.texture_coords = "OBJECT"
        d.texture_coords_object = off
    apply_modifiers(rock)
    bpy.data.objects.remove(off, do_unlink=True)
    # Darken the dips (craters) with a second material for colour variation.
    rock.data.materials.append(mat("Rock Dark"))
    bm = bmesh.new()
    bm.from_mesh(rock.data)
    dists = sorted(f.calc_center_median().length for f in bm.faces)
    cut = dists[int(len(dists) * 0.3)]
    for f in bm.faces:
        if f.calc_center_median().length < cut:
            f.material_index = 1
    # Reduce to a game-friendly triangle count.
    bm.to_mesh(rock.data)
    bm.free()
    dec = rock.modifiers.new("Decimate", "DECIMATE")
    dec.ratio = 0.35
    rock.data.shade_smooth()
    rock.data.set_sharp_from_angle(angle=math.radians(50))
    rock.rotation_euler = (random.uniform(0, 6.28), random.uniform(0, 6.28), random.uniform(0, 6.28))
    return r


# ---------------------------------------------------------------- pickups
def build_crystal():
    r = root("Crystal")
    prism("Shard Main", 0.22, 1.1, "Crystal", r, (0, 0, 0.1))
    for i, (a, tilt, h) in enumerate([(20, 28, 0.7), (130, 32, 0.6), (240, 25, 0.75), (300, 40, 0.45)]):
        x, y = math.cos(math.radians(a)) * 0.16, math.sin(math.radians(a)) * 0.16
        s = prism("Shard %d" % (i + 1), 0.13, h, "Crystal", r, (x, y, -0.05))
        s.rotation_euler = (0, math.radians(tilt), math.radians(a))
    ico("Base Rock", 0.22, "Crystal Base", r, (0, 0, -0.42), subdiv=1, scale=(1.3, 1.1, 0.5))
    return r


def build_fuel_cell():
    r = root("Fuel Cell")
    cyl("Body", 0.3, 0.95, "Hull Steel", r, verts=28, bevel=0.03)
    cyl("Window", 0.315, 0.45, "Fuel", r, verts=28, bevel=0.0)
    for z in (-0.25, 0.25):
        torus("Rib", 0.32, 0.03, "Gunmetal", r, (0, 0, z), major_segs=28, minor_segs=6).name = \
            "Rib Top" if z > 0 else "Rib Bottom"
    cyl("Cap Top", 0.24, 0.12, "Gunmetal", r, (0, 0, 0.53), verts=24, radius2=0.18)
    cyl("Cap Bottom", 0.24, 0.12, "Gunmetal", r, (0, 0, -0.53), verts=24, radius2=0.28)
    torus("Handle", 0.16, 0.03, "Gunmetal", r, (0, 0, 0.62), (90, 0, 0), 20, 6, arc=180)
    cyl("Valve", 0.05, 0.12, "Hazard", r, (0.22, 0, 0.5), (0, 50, 0), verts=12)
    return r


def build_ammo_crate():
    r = root("Ammo Crate")
    box("Crate", (1.0, 0.65, 0.5), "Gunmetal", r, (0, 0, 0), bevel=0.05)
    box("Lid", (1.04, 0.69, 0.08), "Hull Steel", r, (0, 0, 0.27), bevel=0.025)
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        box("Stripe " + n, (0.14, 0.67, 0.36), "Hazard", r, (0.34 * side, 0, -0.02), bevel=0.01)
        box("Handle " + n, (0.06, 0.3, 0.08), "Hull Steel", r, (0.53 * side, 0, 0.06), bevel=0.02)
    for i in range(3):
        x = -0.18 + i * 0.18
        cyl("Shell %d" % (i + 1), 0.06, 0.28, "Crystal Base", r, (x, 0, 0.42), verts=14, bevel=0.01)
        cyl("Shell Tip %d" % (i + 1), 0.06, 0.12, "Hull Steel", r, (x, 0, 0.62), verts=14, radius2=0.0, bevel=0)
    return r


def build_repair_kit():
    r = root("Repair Kit")
    box("Case", (0.9, 0.35, 0.62), "Soft White", r, bevel=0.06)
    box("Cross Vertical", (0.14, 0.06, 0.42), "Fuel", r, (0, -0.19, 0), bevel=0.015)
    box("Cross Horizontal", (0.42, 0.06, 0.14), "Fuel", r, (0, -0.19, 0), bevel=0.015)
    torus("Handle", 0.15, 0.035, "Gunmetal", r, (0, 0, 0.32), (90, 0, 0), 20, 6, arc=180)
    for side in (-1, 1):
        box("Latch " + ("Left" if side < 0 else "Right"), (0.1, 0.06, 0.08), "Gunmetal", r,
            (0.3 * side, -0.18, 0.25), bevel=0.01)
    box("Seam", (0.92, 0.37, 0.03), "Hull Steel", r, (0, 0, 0.05), bevel=0.005)
    return r


def build_ability_orb():
    r = root("Ability Orb")
    sphere("Core", 0.3, "Ability", r, segs=28, rings=14)
    torus("Ring Inner", 0.46, 0.035, "Soft White", r, (0, 0, 0), (60, 0, 0), 40, 6)
    torus("Ring Outer", 0.56, 0.03, "Soft White", r, (0, 0, 0), (-50, 30, 0), 44, 6)
    for i, d in enumerate([(1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1)]):
        o = ico("Stud %d" % (i + 1), 0.06, "Ability", r, tuple(c * 0.68 for c in d), subdiv=1)
        o.data.shade_flat()
    return r


# ---------------------------------------------------------------- obstacles
def build_gate_ring():
    r = root("Gate Ring")
    segments = 8
    for i in range(segments):
        a0 = i * 360 / segments + 3
        seg = torus("Segment %d" % (i + 1), 7.0, 0.55, "Station Panel", r, (0, 0, 0), (90, -a0, 0),
                    major_segs=8, minor_segs=10, arc=360 / segments - 6, flat=1.4)
        a = math.radians(i * 360 / segments)
        x, z = math.cos(a) * 7.0, math.sin(a) * 7.0
        box("Clamp %d" % (i + 1), (1.6, 1.6, 1.6), "Station Dark", r, (x, 0, z), (0, -i * 360 / segments, 0),
            bevel=0.15)
        sphere("Light %d" % (i + 1), 0.25, "Hazard Glow" if i % 2 else "Warm Light", r,
               (math.cos(a) * 6.1, -0.6, math.sin(a) * 6.1), segs=12, rings=6)
    torus("Inner Trim", 6.35, 0.12, "Team Accent", r, (0, -0.55, 0), (90, 0, 0), 64, 6)
    return r


def build_pillar():
    r = root("Pillar")
    cyl("Shaft", 1.1, 30, "Station Panel", r, verts=24, bevel=0.0)
    for i in range(7):
        z = -12 + i * 4
        cyl("Collar %d" % (i + 1), 1.35, 0.5, "Station Dark", r, (0, 0, z), verts=24, bevel=0.06)
        for k in range(2):
            a = math.radians(90 * k + (45 if i % 2 else 0))
            sphere("Light %d%s" % (i + 1, "ab"[k]), 0.14, "Warm Light", r,
                   (math.cos(a) * 1.42, math.sin(a) * 1.42, z), segs=10, rings=5)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        box("Rail %d" % (k + 1), (0.25, 0.25, 29), "Gunmetal", r, (math.cos(a) * 1.15, math.sin(a) * 1.15, 0),
            (0, 0, 45 + 90 * k), bevel=0.04)
    return r


def build_girder():
    r = root("Girder")
    length, height, depth = 32.0, 2.2, 1.6
    for zname, z in (("Top", height / 2), ("Bottom", -height / 2)):
        for yname, y in (("Front", -depth / 2), ("Back", depth / 2)):
            box("Chord %s %s" % (zname, yname), (length, 0.35, 0.35), "Station Dark", r, (0, y, z), bevel=0.05)
    n = 14
    for i in range(n):
        x = -length / 2 + (i + 0.5) * length / n
        for yname, y in (("Front", -depth / 2), ("Back", depth / 2)):
            ang = math.degrees(math.atan2(height, length / n)) * (1 if i % 2 else -1)
            box("Strut %d %s" % (i + 1, yname), (0.18, 0.18, math.hypot(height, length / n)), "Station Panel", r,
                (x, y, 0), (0, 90 - ang, 0), bevel=0.02)
        box("Tie %d" % (i + 1), (0.15, depth, 0.15), "Station Panel", r, (x, 0, height / 2), bevel=0.02)
    for i in range(0, n, 3):
        x = -length / 2 + (i + 0.5) * length / n
        box("Hazard Plate %d" % (i + 1), (1.0, 0.05, 0.5), "Hazard", r, (x, -depth / 2 - 0.2, -height / 2),
            bevel=0.01)
    return r


def build_laser_fence():
    r = root("Laser Fence")
    for side in (-1, 1):
        n = "Left" if side < 0 else "Right"
        x = 6.5 * side
        cyl("Post " + n, 0.45, 4.0, "Station Dark", r, (x, 0, 0), verts=16, bevel=0.05)
        box("Emitter " + n, (0.9, 0.9, 0.9), "Gunmetal", r, (x - 0.3 * side, 0, 0), bevel=0.12)
        cyl("Lens " + n, 0.25, 0.1, "Laser", r, (x - 0.78 * side, 0, 0), (0, 90, 0), bevel=0)
        cyl("Cap " + n, 0.55, 0.3, "Hazard", r, (x, 0, 2.1), verts=16, bevel=0.04)
        cyl("Foot " + n, 0.55, 0.3, "Hazard", r, (x, 0, -2.1), verts=16, bevel=0.04)
    cyl("Beam", 0.12, 11.4, "Laser", r, (0, 0, 0), (0, 90, 0), verts=10, bevel=0)
    return r


def build_station_wreck():
    random.seed(7)
    r = root("Station Wreck")
    cyl("Module", 2.4, 9.0, "Station Panel", r, (0, 0, 0), (0, 90, 15), verts=24, bevel=0.06)
    for i in range(5):
        torus("Rib %d" % (i + 1), 2.45, 0.16, "Station Dark", r, (-3.6 + i * 1.8, 0, 0), (0, 90, 15), 32, 6)
    # Torn end: bent hull plates sticking out.
    for i in range(6):
        a = i * 60 + random.uniform(-10, 10)
        p = torus("Torn Plate %d" % (i + 1), 2.4, 0.06, "Station Dark", r, (4.7, 0, 0),
                  (random.uniform(-20, 20) + 0, 90 + random.uniform(-25, 25), a), 6, 4, arc=random.uniform(25, 45),
                  flat=8)
    slab("Solar Panel", [(-1.5, -4.5), (1.5, -4.5), (1.5, 4.5), (-1.5, 4.5)], 0.08, "Glass", r, bevel=0.02)
    place(bpy.data.objects["Solar Panel"], (-1.5, 0, 3.4), (12, 0, 25))
    for i in range(4):
        box("Panel Frame %d" % (i + 1), (3.1, 0.08, 0.12), "Hull Steel", r, (-1.5, -4.5 + i * 3, 3.4),
            (12, 0, 25), bevel=0.01)
    box("Broken Spar", (0.35, 0.35, 6.0), "Gunmetal", r, (2.0, 1.0, -3.0), (25, 35, 0), bevel=0.04)
    cyl("Antenna", 0.07, 3.0, "Hull Steel", r, (-3.0, 0, 2.8), (0, -20, 0), verts=8)
    sphere("Antenna Light", 0.15, "Nav Red", r, (-3.5, 0, 4.2), segs=10, rings=5)
    box("Docking Hatch", (1.2, 1.2, 0.3), "Hazard", r, (-4.6, 0, 0), (0, 90, 15), bevel=0.1)
    return r


def build_crystal_spire():
    random.seed(11)
    r = root("Crystal Spire")
    ico("Rock Base", 3.0, "Rock", r, (0, 0, -6.5), subdiv=2, scale=(1.3, 1.1, 0.6))
    prism("Spire Main", 1.0, 13, "Spire Crystal", r, (0, 0, 0))
    for i in range(6):
        a = math.radians(i * 60 + random.uniform(-15, 15))
        h = random.uniform(4, 8)
        s = prism("Spire %d" % (i + 1), random.uniform(0.4, 0.7), h, "Spire Crystal", r,
                  (math.cos(a) * 1.4, math.sin(a) * 1.4, -6.5 + h * 0.45))
        s.rotation_euler = (math.cos(a + 1.57) * 0.35, math.sin(a + 1.57) * -0.35 + 0.0, a)
    return r


def build_turret_tower():
    r = root("Turret Tower")
    cyl("Pylon", 1.4, 9.0, "Station Dark", r, (0, 0, -5.0), verts=8, radius2=0.9, bevel=0.08)
    cyl("Platform", 2.2, 0.5, "Station Panel", r, (0, 0, -0.35), verts=16, bevel=0.08)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        box("Brace %d" % (k + 1), (0.3, 0.3, 3.0), "Gunmetal", r, (math.cos(a) * 1.4, math.sin(a) * 1.4, -1.8),
            (math.sin(a) * 20, -math.cos(a) * 20, 0), bevel=0.04)
        sphere("Warning Light %d" % (k + 1), 0.15, "Hazard Glow", r, (math.cos(a) * 2.1, math.sin(a) * 2.1, -0.3),
               segs=10, rings=5)
    from models_enemies import build_turret
    t = build_turret()
    t.parent = r
    t.location = (0, 0, -0.1)
    return r


# ---------------------------------------------------------------- hangar, arena, decor
def build_hangar():
    r = root("Launch Hangar")
    w, h, back, front = 12.0, 7.0, 16.0, -8.0
    length = back - front
    mid = (back + front) / 2
    box("Floor", (w, length, 0.5), "Station Dark", r, (0, mid, -h / 2), bevel=0.05)
    box("Ceiling", (w, length, 0.5), "Station Dark", r, (0, mid, h / 2), bevel=0.05)
    box("Wall Left", (0.5, length, h), "Station Panel", r, (-w / 2, mid, 0), bevel=0.05)
    box("Wall Right", (0.5, length, h), "Station Panel", r, (w / 2, mid, 0), bevel=0.05)
    box("Back Wall", (w, 0.5, h), "Station Panel", r, (0, back, 0), bevel=0.05)
    n = 7
    for i in range(n):
        y = front + 1.0 + i * (length - 2) / (n - 1)
        box("Rib %d Left" % (i + 1), (0.6, 0.5, h), "Gunmetal", r, (-w / 2 + 0.4, y, 0), bevel=0.06)
        box("Rib %d Right" % (i + 1), (0.6, 0.5, h), "Gunmetal", r, (w / 2 - 0.4, y, 0), bevel=0.06)
        box("Rib %d Top" % (i + 1), (w, 0.5, 0.6), "Gunmetal", r, (0, y, h / 2 - 0.4), bevel=0.06)
        box("Light Strip %d" % (i + 1), (3.0, 0.25, 0.08), "Warm Light", r, (0, y + 1.2, h / 2 - 0.3), bevel=0.0)
    for i in range(6):
        box("Floor Stripe %d" % (i + 1), (0.8, 0.25, 0.05), "Hazard", r, (-3.0 + i * 1.2, front + 0.9, -h / 2 + 0.27),
            (0, 0, 45), bevel=0.0)
    for i in range(3):
        slab("Launch Arrow %d" % (i + 1), [(-0.8, 0.5), (0, -0.4), (0.8, 0.5), (0.5, 0.5), (0, 0.0), (-0.5, 0.5)],
             0.04, "Team Accent", r, bevel=0.0, z=-h / 2 + 0.27)
        bpy.data.objects["Launch Arrow %d" % (i + 1)].location.y = 2.0 - i * 2.4
    box("Shutter Frame Top", (w + 1, 1.0, 1.0), "Gunmetal", r, (0, front - 0.3, h / 2 + 0.2), bevel=0.1)
    shutter = box("Shutter", (w - 0.6, 0.35, h - 0.4), "Station Panel", r, (0, front - 0.3, 0), bevel=0.05)
    for i in range(5):
        box("Shutter Slat %d" % (i + 1), (w - 0.8, 0.08, 0.18), "Station Dark", shutter, (0, -0.2, -2.6 + i * 1.3),
            bevel=0.02)
    box("Shutter Stripe", (w - 0.8, 0.06, 0.4), "Hazard", shutter, (0, -0.21, -h / 2 + 0.6), bevel=0.0)
    box("Console", (1.6, 0.8, 1.1), "Gunmetal", r, (-w / 2 + 1.4, back - 1.5, -h / 2 + 0.8), bevel=0.08)
    box("Console Screen", (1.3, 0.05, 0.6), "Team Accent", r, (-w / 2 + 1.4, back - 1.92, -h / 2 + 1.05), (-15, 0, 0),
        bevel=0.0)
    for i in range(3):
        cyl("Fuel Tank %d" % (i + 1), 0.45, 1.8, "Hull Steel", r, (w / 2 - 1.0, back - 1.2 - i * 1.1, -h / 2 + 1.1),
            verts=16)
    return r


def build_arena_ring():
    r = root("Arena Ring")
    torus("Outer Ring", 72, 1.6, "Station Panel", r, (0, 0, 0), (0, 0, 0), 96, 10, flat=0.8)
    torus("Inner Trim", 70.2, 0.3, "Team Accent", r, (0, 0, 0.4), (0, 0, 0), 96, 6)
    for i in range(12):
        a = math.radians(i * 30)
        x, y = math.cos(a) * 72, math.sin(a) * 72
        box("Pylon %d" % (i + 1), (3.0, 3.0, 9.0), "Station Dark", r, (x, y, 0), (0, 0, i * 30), bevel=0.3)
        sphere("Beacon %d" % (i + 1), 0.7, "Warm Light" if i % 3 else "Hazard Glow", r, (x, y, 5.0),
               segs=14, rings=7)
    return r


def build_space_station():
    r = root("Space Station")
    sphere("Hub", 6.0, "Station Panel", r, segs=32, rings=16)
    cyl("Spindle", 2.0, 34, "Station Dark", r, verts=16)
    torus("Habitat Ring", 22, 2.2, "Station Panel", r, (0, 0, 0), (0, 0, 0), 64, 12)
    for i in range(6):
        a = math.radians(i * 60)
        box("Spoke %d" % (i + 1), (16, 1.0, 1.0), "Gunmetal", r, (math.cos(a) * 14, math.sin(a) * 14, 0),
            (0, 0, i * 60), bevel=0.1)
    for i in range(16):
        a = math.radians(i * 22.5)
        box("Window %d" % (i + 1), (0.4, 3.0, 0.9), "Warm Light", r, (math.cos(a) * 24.1, math.sin(a) * 24.1, 0),
            (0, 0, i * 22.5), bevel=0.0)
    for side in (-1, 1):
        n = "Top" if side > 0 else "Bottom"
        slab("Solar Array " + n, [(-3, -12), (3, -12), (3, 12), (-3, 12)], 0.15, "Glass", r, bevel=0.05,
             z=16 * side)
        sphere("Beacon " + n, 0.8, "Nav Red", r, (0, 0, 17.5 * side), segs=12, rings=6)
    return r


def build_satellite():
    r = root("Satellite")
    box("Body", (1.6, 1.6, 2.2), "Crystal Base", r, bevel=0.1)
    cyl("Dish", 1.6, 0.5, "Soft White", r, (0, -1.4, 0.4), (70, 0, 0), verts=28, radius2=0.2)
    cyl("Feed", 0.05, 1.2, "Gunmetal", r, (0, -2.0, 0.7), (70, 0, 0), verts=8)
    pair(lambda n: slab(n, [(-1.0, -0.8), (-5.0, -0.8), (-5.0, 0.8), (-1.0, 0.8)], 0.06, "Glass", r, bevel=0.01),
         "Panel Left", "Panel Right")
    sphere("Blink Light", 0.12, "Nav Green", r, (0, 0, 1.2), segs=10, rings=5)
    return r


def build_cargo_cluster():
    r = root("Cargo Cluster")
    colors = ["Station Panel", "Hazard", "Station Dark", "Team Accent"]
    spots = [(0, 0, 0, 0), (0, 0, 2.7, 8), (3.2, 0.5, 0.2, -12), (-2.9, -0.3, 1.4, 20)]
    for i, (x, y, z, rot) in enumerate(spots):
        c = box("Container %d" % (i + 1), (2.6, 6.0, 2.6), colors[i % len(colors)], r, (x, y, z), (rot, 0, rot * 0.5),
                bevel=0.12)
        for k in range(4):
            box("Container %d Rib %d" % (i + 1, k + 1), (2.7, 0.15, 2.7), "Gunmetal", c, (0, -2.4 + k * 1.6, 0),
                bevel=0.03)
    for i in range(2):
        box("Strap %d" % (i + 1), (7.0, 0.3, 0.12), "Gunmetal", r, (0, -1.5 + i * 3, 1.4), (0, 15, 0), bevel=0.02)
    return r


MODELS = {
    "Meteor Small A": ("Meteors", lambda: meteor("Meteor Small A", 1.0, 1, (1.0, 0.85, 0.8))),
    "Meteor Small B": ("Meteors", lambda: meteor("Meteor Small B", 1.0, 2, (1.2, 0.9, 0.7))),
    "Meteor Small C": ("Meteors", lambda: meteor("Meteor Small C", 1.0, 3, (0.9, 1.0, 1.0))),
    "Meteor Large A": ("Meteors", lambda: meteor("Meteor Large A", 3.0, 4, (1.1, 0.9, 0.8))),
    "Meteor Large B": ("Meteors", lambda: meteor("Meteor Large B", 3.0, 5, (1.3, 0.8, 0.9))),
    "Crystal": ("Pickups", build_crystal),
    "Fuel Cell": ("Pickups", build_fuel_cell),
    "Ammo Crate": ("Pickups", build_ammo_crate),
    "Repair Kit": ("Pickups", build_repair_kit),
    "Ability Orb": ("Pickups", build_ability_orb),
    "Gate Ring": ("Obstacles", build_gate_ring),
    "Pillar": ("Obstacles", build_pillar),
    "Girder": ("Obstacles", build_girder),
    "Laser Fence": ("Obstacles", build_laser_fence),
    "Station Wreck": ("Obstacles", build_station_wreck),
    "Crystal Spire": ("Obstacles", build_crystal_spire),
    "Turret Tower": ("Obstacles", build_turret_tower),
    "Launch Hangar": ("Environment", build_hangar),
    "Arena Ring": ("Environment", build_arena_ring),
    "Space Station": ("Environment", build_space_station),
    "Satellite": ("Environment", build_satellite),
    "Cargo Cluster": ("Environment", build_cargo_cluster),
}
