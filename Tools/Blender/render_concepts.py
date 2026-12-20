"""Renders the version 2 concept sheets for review.
blender -b --factory-startup -P render_concepts.py -- <sky.png> <out folder> [sheet ...]
Sheets: ships, enemies, crystals, obstacles, mock"""
import bpy
import math
import os
import sys
import numpy as np
from mathutils import Vector, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import nr_lib
from nr_lib import hex_to_rgb, _children
import models_v2 as M

args = sys.argv[sys.argv.index("--") + 1:]
SKY, OUT = args[0], args[1]
SHEETS = args[2:] or ["ships", "enemies", "crystals", "obstacles", "mock"]
os.makedirs(OUT, exist_ok=True)
TW, TH = 960, 540
sc = bpy.context.scene


# ------------------------------------------------------------------ render setup
def setup():
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
    sc.view_settings.view_transform = "Standard"
    sc.render.film_transparent = False
    try:
        sc.eevee.taa_render_samples = 32
    except Exception:
        pass
    w = bpy.data.worlds.new("Sky")
    sc.world = w
    w.use_nodes = True
    nt = w.node_tree
    nt.nodes.clear()
    tc = nt.nodes.new("ShaderNodeTexCoord")
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(SKY)
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Rotation"].default_value = (0, 0, math.radians(-25))
    nt.links.new(tc.outputs["Generated"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], env.inputs["Vector"])
    bg = nt.nodes.new("ShaderNodeBackground")
    bg.inputs["Strength"].default_value = 1.0
    o = nt.nodes.new("ShaderNodeOutputWorld")
    nt.links.new(env.outputs["Color"], bg.inputs["Color"])
    nt.links.new(bg.outputs[0], o.inputs["Surface"])

    def sun(name, d, energy, colour, angle=4):
        ld = bpy.data.lights.new(name, "SUN")
        ld.energy = energy
        ld.color = hex_to_rgb(colour)
        ld.angle = math.radians(angle)
        ob = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(ob)
        ob.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler()
    sun("Key", (-0.5, 0.6, -0.7), 3.6, "F4F0FF")
    sun("Rim", (0.4, -1.0, -0.15), 2.6, "B58CFF")
    sun("Fill", (0.6, 0.3, 0.8), 0.7, "38BDF8")
    bloom()


def bloom():
    try:
        ng = bpy.data.node_groups.new("Bloom", "CompositorNodeTree")
        sc.compositing_node_group = ng
        ng.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
        rl = ng.nodes.new("CompositorNodeRLayers")
        gl = ng.nodes.new("CompositorNodeGlare")
        out = ng.nodes.new("NodeGroupOutput")
        for key, val in (("Type", "Bloom"), ("Quality", "High")):
            if key in gl.inputs:
                gl.inputs[key].default_value = val
        if hasattr(gl, "glare_type"):
            gl.glare_type = "BLOOM"
        for key, val in (("Threshold", 1.0), ("Strength", 0.6), ("Size", 0.6)):
            if key in gl.inputs:
                try:
                    gl.inputs[key].default_value = val
                except Exception:
                    pass
        ng.links.new(rl.outputs["Image"], gl.inputs["Image"])
        ng.links.new(gl.outputs["Image"], out.inputs[0])
        print("BLOOM ok")
    except Exception as e:
        print("BLOOM skipped", e)


# ------------------------------------------------------------------ helpers
def bounds(objs):
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for r in objs:
        for o in _children(r):
            if o.type == "MESH":
                ev = o.evaluated_get(dg)
                pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return (lo + hi) / 2, (hi - lo).length / 2


CAM = None


def camera():
    global CAM
    if CAM is None:
        cd = bpy.data.cameras.new("Concept Camera")
        cd.lens = 50
        cd.clip_start = 0.05
        cd.clip_end = 3000
        CAM = bpy.data.objects.new("Concept Camera", cd)
        sc.collection.objects.link(CAM)
        sc.camera = CAM
    return CAM


LABEL = None


def label(text):
    global LABEL
    cam = camera()
    if LABEL is None:
        cu = bpy.data.curves.new("Label", "FONT")
        cu.align_x = "CENTER"
        cu.size = 0.028
        LABEL = bpy.data.objects.new("Label", cu)
        sc.collection.objects.link(LABEL)
        lm = bpy.data.materials.new("Label")
        lm.use_nodes = True
        b = lm.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (0, 0, 0, 1)
        b.inputs["Emission Color"].default_value = (0.92, 0.94, 1, 1)
        b.inputs["Emission Strength"].default_value = 0.9
        cu.materials.append(lm)
        LABEL.parent = cam
        LABEL.location = (0, -0.178, -1)
    LABEL.data.body = text
    LABEL.hide_render = not text


def show_only(roots):
    keep = set()
    for r in roots:
        keep.update(_children(r))
    for o in sc.objects:
        if o.type in ("MESH", "EMPTY") and o.name not in ("Label",):
            o.hide_render = o not in keep


def shoot(roots, direction, path, text="", fill=1.0, w=TW, h=TH, rot=None, target=None):
    show_only(roots)
    cam = camera()
    centre, radius = bounds(roots)
    if target is not None:
        centre = Vector(target)
    d = Vector(direction).normalized()
    cam.location = centre + d * radius * 3.6 / fill
    if rot is not None:
        cam.rotation_euler = Euler(rot)
    else:
        cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    label(text)
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.resolution_percentage = 100
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def load_px(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    return px


def sheet(paths, cols, out, gap=6):
    tiles = [load_px(p) for p in paths]
    h, w = tiles[0].shape[:2]
    rows = (len(tiles) + cols - 1) // cols
    H, W = rows * h + (rows - 1) * gap, cols * w + (cols - 1) * gap
    s = np.zeros((H, W, 4), dtype=np.float32)
    s[..., :3] = np.array(hex_to_rgb("07070C"))
    s[..., 3] = 1
    for i, t in enumerate(tiles):
        r, c = divmod(i, cols)
        y0 = H - (r + 1) * h - r * gap
        x0 = c * (w + gap)
        s[y0:y0 + h, x0:x0 + w] = t
    img = bpy.data.images.new("Sheet", W, H, alpha=True)
    img.pixels = s.ravel()
    img.filepath_raw = out
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    for p in paths:
        os.remove(p)
    print("SHEET", out)


def build(fn, loc=(0, 0, 0), rot=(0, 0, 0)):
    r = fn()
    r.location = loc
    r.rotation_euler = Euler([math.radians(a) for a in rot])
    bpy.context.view_layer.update()
    return r


def tile(name):
    return os.path.join(OUT, "_tile_%s.png" % name)


# ------------------------------------------------------------------ sheets
nr_lib.clear_scene()
setup()

if "ships" in SHEETS:
    p = build(M.build_player)
    tiles = [
        shoot([p], (0.9, -1.2, 0.6), tile("p1"), "PLAYER SHIP  -  front three-quarter", 1.05),
        shoot([p], (0.0, 0.0001, 1.0), tile("p2"), "TOP VIEW", 1.0, rot=(0, 0, math.pi)),
        shoot([p], (1.0, 0.0, 0.08), tile("p3"), "SIDE VIEW", 1.0),
        shoot([p], (-0.5, 1.2, 0.45), tile("p4"), "REAR VIEW (engines)", 1.05),
    ]
    sheet(tiles, 2, os.path.join(OUT, "1 Player Ship.png"))
    g = build(M.build_duel_green, (-8.0, 0, 0))
    o = build(M.build_duel_orange, (8.0, 0, 0))
    tiles = [
        shoot([g], (0.9, -1.2, 0.6), tile("d1"), "DUEL SHIP  -  GREEN (Player 1)", 1.05),
        shoot([o], (0.9, -1.2, 0.6), tile("d2"), "DUEL SHIP  -  ORANGE (Player 2)", 1.05),
        shoot([g, p, o], (0.0, -1.0, 0.55), tile("d3"), "Same hull and stats, only the glow colour differs", 1.15,
              target=(0, 0, 0)),
        shoot([g, o], (-0.6, 1.2, 0.4), tile("d4"), "Rear: engine colour tells you who is who", 1.1),
    ]
    sheet(tiles, 2, os.path.join(OUT, "2 Duel Ships.png"))
    nr_lib.clear_scene()
    CAM = LABEL = None
    setup()

if "enemies" in SHEETS:
    d = build(M.build_drone)
    f = build(M.build_fighter, (20, 0, 0))
    gs = build(M.build_gunship, (45, 0, 0))
    k = build(M.build_kamikaze, (70, 0, 0))
    b = build(M.build_boss, (130, 0, 0))
    view = (0.8, -1.2, 0.55)
    tiles = [
        shoot([d], view, tile("e1"), "DRONE  -  3.2 m, comes in waves, one shot kills", 1.0),
        shoot([f], view, tile("e2"), "FIGHTER  -  5 m, strafes and fires aimed shots", 1.0),
        shoot([gs], view, tile("e3"), "GUNSHIP  -  10 m, armoured, fires spreads", 1.0),
        shoot([k], view, tile("e4"), "KAMIKAZE  -  3 m, flashes amber then rams", 1.0),
        shoot([b], view, tile("e5"), "DREADNOUGHT (boss)  -  30 m, every 5th wave", 1.0),
    ]
    # size line-up next to the player ship
    nr_lib.clear_scene()
    CAM = LABEL = None
    setup()
    row = [(M.build_player, -15), (M.build_drone, -9), (M.build_kamikaze, -5), (M.build_fighter, 1),
           (M.build_gunship, 12)]
    rs = [build(fn, (x, 0, 0)) for fn, x in row]
    tiles.append(shoot(rs, (0.25, -1.0, 0.35), tile("e6"), "Size check: player ship (left) vs enemies", 1.2))
    sheet(tiles, 2, os.path.join(OUT, "3 Enemies.png"))
    nr_lib.clear_scene()
    CAM = LABEL = None
    setup()

if "crystals" in SHEETS:
    c = build(M.build_crystal)
    cc = build(M.build_crystal_cluster, (10, 0, 0))
    tiles = [
        shoot([c], (0.9, -1.2, 0.35), tile("c1"), "CRYSTAL  -  worth 1", 0.8),
        shoot([cc], (0.9, -1.2, 0.5), tile("c2"), "CRYSTAL CLUSTER  -  worth 5", 0.9),
    ]
    sheet(tiles, 2, os.path.join(OUT, "4 Crystals.png"))
    nr_lib.clear_scene()
    CAM = LABEL = None
    setup()

if "obstacles" in SHEETS:
    items = [(M.build_wrecked_cruiser, "1  WRECKED CRUISER  -  fly over, under or through the gap"),
             (M.build_broken_gate, "2  BROKEN GATE  -  fly through the ring"),
             (M.build_minefield, "3  OLD MINEFIELD  -  weave between, or shoot them"),
             (M.build_defense_wall, "4  DEFENSE WALL  -  gap guarded by a laser fence"),
             (M.build_debris_field, "5  DEBRIS FIELD  -  girders, plates and a dead fighter")]
    tiles = []
    for i, (fn, text) in enumerate(items):
        r = build(fn, (i * 80, 0, 0))
        tiles.append(shoot([r], (0.45, -1.2, 0.35), tile("o%d" % i), text, 1.1))
    pl = build(M.build_player, (400, 14, -3))
    gate = build(M.build_broken_gate, (400, -10, 0))
    tiles.append(shoot([pl, gate], (0.0, 1.0, 0.25), tile("o6"), "In the lane: player ship approaching the Broken Gate",
                       1.4, target=(400, -6, 0)))
    sheet(tiles, 2, os.path.join(OUT, "5 Obstacles.png"))
    nr_lib.clear_scene()
    CAM = LABEL = None
    setup()

if "mock" in SHEETS:
    roots = [build(M.build_player, (0, 0, -1.2))]
    for i, (x, z) in enumerate(((0, 5.5), (-4, 6.8), (4, 6.8), (-8, 8.1), (8, 8.1))):
        roots.append(build(M.build_drone, (x, -42 - abs(x) * 0.6, z)))
    roots.append(build(M.build_fighter, (9, -55, -1.0), (0, 0, 15)))
    roots.append(build(M.build_kamikaze, (-6, -28, 0.5), (0, 0, -10)))
    roots.append(build(M.build_gunship, (-16, -80, 2), (0, 0, -20)))
    roots.append(build(M.build_crystal_cluster, (5, -20, -3.5)))
    for i in range(4):
        roots.append(build(M.build_crystal, (-2 + i * 1.6, -14 - i * 2.5, -1.0)))
    roots.append(build(M.build_broken_gate, (2, -170, -2)))
    show_only(roots)
    cam = camera()
    cam.data.lens = 26
    cam.location = (0, 13.5, 4.2)
    cam.rotation_euler = (Vector((0, -40, 1.5)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    # crosshair concept: cyan ring + four ticks, fixed to the camera
    ret = M.torus("Crosshair", 0.016, 0.0012, "Cyan Light", None, (0, 0.035, -1), (0, 0, 0), 48, 6)
    ret.parent = cam
    for i, (dx, dy) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1))):
        t = M.box("Tick %d" % i, (0.008 if dx else 0.0015, 0.0015 if dx else 0.008, 0.001), "Cyan Light", None,
                  (dx * 0.024, 0.035 + dy * 0.024, -1), bevel=0.0)
        t.parent = cam
    roots += [ret]
    label("Endless Run mock-up: chase camera, drone wave, fighter, kamikaze, gunship, crystals, Broken Gate")
    LABEL.location = (0, 0.25, -1)
    LABEL.data.size = 0.022
    sc.render.resolution_x, sc.render.resolution_y = 1600, 900
    sc.render.filepath = os.path.join(OUT, "6 Endless Mock-up.png")
    bpy.ops.render.render(write_still=True)
    print("MOCK done")


# ------------------------------------------------------------------ v2 additions
from bpy_extras.object_utils import world_to_camera_view


def emit_mat(name, hexcol, strength, alpha=1.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0, 0, 0, 1)
    b.inputs["Emission Color"].default_value = hex_to_rgb(hexcol) + [1]
    b.inputs["Emission Strength"].default_value = strength
    if alpha < 1.0:
        b.inputs["Alpha"].default_value = alpha
        try:
            m.surface_render_method = "BLENDED"
        except Exception:
            m.blend_method = "BLEND"
    return m


def hud_plane(name, cam, x, y, w, h, material, z=-1.0):
    bm = __import__("bmesh").new()
    import bmesh as _b
    _b.ops.create_grid(bm, x_segments=1, y_segments=1, size=0.5)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    ob.data.materials.append(material)
    ob.parent = cam
    ob.location = (x, y, z)
    ob.scale = (w, h, 1)
    return ob


def hud_text(name, cam, text, x, y, size, material, align="LEFT", z=-1.0):
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = text
    cu.size = size
    cu.align_x = align
    ob = bpy.data.objects.new(name, cu)
    sc.collection.objects.link(ob)
    cu.materials.append(material)
    ob.parent = cam
    ob.location = (x, y, z)
    return ob


if "meteors" in SHEETS:
    ms = build(M.build_meteor_small)
    mm = build(M.build_meteor_medium, (20, 0, 0))
    ml = build(M.build_meteor_large, (45, 0, 0))
    cr = build(M.build_crystal_rock, (100, 0, 0))
    view = (0.5, -1.2, 0.45)
    tiles = [
        shoot([ms], view, tile("m1"), "METEOR SMALL  -  bumps you aside, small damage", 0.9),
        shoot([mm], view, tile("m2"), "METEOR MEDIUM  -  a few crystals growing on it", 0.95),
        shoot([ml], view, tile("m3"), "METEOR LARGE  -  heavy, pushes you hard", 1.0),
        shoot([cr], (0.3, -1.2, 0.5), tile("m4"), "CRYSTAL ROCK  -  big asteroid framing the lane", 1.0),
    ]
    sheet(tiles, 2, os.path.join(OUT, "7 Meteors and Crystal Rocks.png"))
    nr_lib.clear_scene()
    CAM = LABEL = None
    setup()

if "mock2" in SHEETS:
    roots = [build(M.build_player, (0, 0, 0))]
    flame = emit_mat("Flame", "F472B6", 3.0)
    for side in (-1, 1):
        f = M.cyl("Flame %d" % side, 0.26, 2.6, "Engine Pink", roots[0], (side * 0.80, 4.5, 0), (90, 0, 0),
                  radius2=0.02, bevel=0.0)
        f.data.materials[0] = flame
    roots.append(build(M.build_crystal_rock, (17, -30, -6), (10, 0, 35)))
    roots.append(build(M.build_crystal_rock, (-19, -42, 4), (-15, 20, -140)))
    roots.append(build(M.build_crystal_rock, (24, -95, 12), (40, 10, 70)))
    for fn, loc in ((M.build_meteor_medium, (7, -38, 8)), (M.build_meteor_small, (-5, -20, 4.5)),
                    (M.build_meteor_large, (-10, -75, -7)), (M.build_meteor_small, (8, -16, -3)),
                    (M.build_meteor_medium, (4, -105, 13)), (M.build_meteor_small, (-12, -48, 9)),
                    (M.build_meteor_small, (13, -60, -4))):
        roots.append(build(fn, loc, (loc[0] * 13 % 360, loc[1] * 7 % 360, 0)))
    for i, (x, z) in enumerate(((0, 6), (-4, 7.3), (4, 7.3), (-8, 8.6), (8, 8.6))):
        roots.append(build(M.build_drone, (x, -58 - abs(x) * 0.6, z)))
    roots.append(build(M.build_fighter, (11, -70, 2.5), (0, 0, 15)))
    roots.append(build(M.build_kamikaze, (-6.5, -34, 0.5), (0, 0, -10)))
    roots.append(build(M.build_wrecked_cruiser, (30, -200, 30), (0, 0, 25)))
    for i in range(4):
        roots.append(build(M.build_crystal, (-1.8 + i * 1.2, -12 - i * 3.0, 1.0)))
    show_only(roots)
    cam = camera()
    cam.data.lens = 28
    cam.location = (0, 15.5, 4.8)
    cam.rotation_euler = (Vector((0, -40, 2.4)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    # Turn the sky so the nebula band crosses the view diagonally.
    mp = [n for n in sc.world.node_tree.nodes if n.type == "MAPPING"][0]
    view = (Vector((0, -40, 2.4)) - cam.location).normalized()
    sky_px = load_px(SKY)
    SH, SW = sky_px.shape[:2]
    lum = sky_px[..., :3].mean(axis=2)

    def sample(d):
        u = math.atan2(d.y, -d.x) / (2 * math.pi) + 0.5
        v = math.atan2(d.z, math.hypot(d.x, d.y)) / math.pi + 0.5
        return lum[min(SH - 1, int(v * SH)), min(SW - 1, int(u * SW)) % SW]

    probes = [(view + Vector((dx, 0, dz)) * 0.35).normalized() for dx in (-1, 0, 1) for dz in (-0.5, 0, 0.5)]
    best = max(range(0, 360, 3), key=lambda a: sum(sample(Euler((0, 0, math.radians(a))).to_matrix() @ p)
                                                   for p in probes))
    mp.inputs["Rotation"].default_value = (0, 0, math.radians(best))
    print("SKY ROT", best)
    import random as _r
    rr = _r.Random(5)
    for i in range(28):
        loc = (rr.uniform(-30, 30), rr.uniform(-140, -15), rr.uniform(-14, 18))
        if abs(loc[0]) < 5 and abs(loc[2] - 2) < 4:
            continue
        mrock = build(M.build_meteor_small, loc, (rr.uniform(0, 360), rr.uniform(0, 360), 0))
        mrock.scale = (rr.uniform(0.2, 0.6),) * 3
        roots.append(mrock)
    roots.append(build(M.build_debris_field, (-15, -80, -3)))
    label("")
    bpy.context.view_layer.update()

    hw = math.tan(cam.data.angle_x / 2)
    hh = hw * 9 / 16
    cyan = emit_mat("HUD Cyan", "38BDF8", 1.0)
    dim = emit_mat("HUD Dim", "38BDF8", 0.18)
    white = emit_mat("HUD White", "F2F4F8", 0.9)
    pink = emit_mat("HUD Pink", "F472B6", 1.0)
    panel = emit_mat("HUD Panel", "0E1122", 0.6, alpha=0.6)

    # Crosshair where the shots land: a dot and four short ticks, 60 m ahead of the nose.
    u, v, _ = world_to_camera_view(sc, cam, Vector((0, -60, 0.2)))
    cx, cy = (u - 0.5) * 2 * hw, (v - 0.5) * 2 * hh
    hud_plane("Aim Dot", cam, cx, cy, 0.0035, 0.0035, cyan)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        hud_plane("Aim Tick", cam, cx + dx * 0.016, cy + dy * 0.016, 0.010 if dx else 0.0022,
                  0.0022 if dx else 0.010, cyan)

    # Top-left: hull bar (10 segments) + shield indicator.
    x0, y0 = -hw + 0.04, hh - 0.05
    hud_plane("Panel TL", cam, x0 + 0.13, y0 - 0.032, 0.29, 0.085, panel, z=-1.001)
    hud_text("Hull Label", cam, "HULL", x0, y0 - 0.006, 0.018, white)
    for i in range(10):
        hud_plane("Hull Seg", cam, x0 + 0.075 + i * 0.019, y0, 0.016, 0.012, cyan if i < 8 else dim)
    hud_text("Shield Label", cam, "SHIELD", x0, y0 - 0.050, 0.018, white)
    hud_plane("Shield Pip", cam, x0 + 0.085, y0 - 0.044, 0.016, 0.016, pink)
    hud_text("Shield State", cam, "ON", x0 + 0.1, y0 - 0.050, 0.018, pink)

    # Top-right: crystals + pause.
    xr = hw - 0.04
    hud_plane("Panel TR", cam, xr - 0.105, y0 - 0.005, 0.2, 0.045, panel, z=-1.001)
    ci = hud_plane("Crystal Icon", cam, xr - 0.185, y0 - 0.005, 0.014, 0.014, cyan)
    ci.rotation_euler = (0, 0, math.radians(45))
    ci.scale = (0.011, 0.018, 1)
    hud_text("Crystal Count", cam, "128", xr - 0.168, y0 - 0.014, 0.024, white)
    hud_plane("Pause Box", cam, xr - 0.03, y0 - 0.005, 0.034, 0.034, dim)
    hud_plane("Pause Bar L", cam, xr - 0.036, y0 - 0.005, 0.005, 0.018, white, z=-0.999)
    hud_plane("Pause Bar R", cam, xr - 0.024, y0 - 0.005, 0.005, 0.018, white, z=-0.999)

    # Bottom-left: current weapon / power-up with its timer.
    yb = -hh + 0.06
    hud_plane("Panel BL", cam, x0 + 0.13, yb, 0.29, 0.07, panel, z=-1.001)
    hud_text("Weapon Label", cam, "WEAPON", x0, yb + 0.012, 0.014, white)
    hud_text("Weapon Name", cam, "POWER SHOT", x0, yb - 0.012, 0.024, cyan)
    for i in range(10):
        hud_plane("Timer Seg", cam, x0 + 0.165 + i * 0.010, yb - 0.003, 0.008, 0.006, cyan if i < 6 else dim)
    # Top-centre: wave.
    hud_text("Wave", cam, "WAVE 3", 0, y0 - 0.012, 0.02, white, align="CENTER")

    sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
    sc.render.filepath = os.path.join(OUT, "8 Endless Mock-up v2.png")
    bpy.ops.render.render(write_still=True)
    print("MOCK2 done")
