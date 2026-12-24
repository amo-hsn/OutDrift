"""Builds the three player fighters from the concept sheets, bakes their 2K textures and exports them.
Run (from the project folder):
  blender -b --factory-startup -P Tools/Blender/build_fighter.py -- [preview] [names...]
  preview  only renders orthographic views (top, front, side, 3/4) to compare with the sheets
Output: Assets/_Project/Models/Ships/<Name>.fbx and Assets/_Project/Textures/Ships/<Name> Base/Metal/Normal/Emission.png"""
import os
import sys
import math
import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import nr_lib
import models_fighter

PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
MODEL_OUT = os.environ.get("OUTDRIFT_MODEL_OUT") or os.path.join(PROJECT, "Assets", "_Project", "Models")
TEX_OUT = os.environ.get("OUTDRIFT_TEX_OUT") or os.path.join(PROJECT, "Assets", "_Project", "Textures", "Ships")
PREV = os.environ.get("OUTDRIFT_PREVIEW_OUT") or os.path.join(HERE, "Previews", "Fighter")
SIZE = int(os.environ.get("OUTDRIFT_TEX_SIZE", "2048"))


def meshes(r):
    return [o for o in nr_lib._children(r) if o.type == "MESH"]


def bounds(r):
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for o in meshes(r):
        ev = o.evaluated_get(dg)
        pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def studio(sc):
    sc.world = sc.world or bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.55, 0.57, 0.6, 1)
    bg.inputs[1].default_value = 0.6
    for name, rot, energy in (("Key", (50, 10, -30), 4.0), ("Fill", (60, 0, 140), 1.5), ("Rim", (-40, 0, 200), 2.0)):
        ld = bpy.data.lights.new(name, "SUN")
        ld.energy = energy
        lo = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(lo)
        lo.rotation_euler = [math.radians(a) for a in rot]


def render_views(r, prefix, engine="CYCLES", samples=48, size=900):
    sc = bpy.context.scene
    sc.render.engine = engine
    if engine == "CYCLES":
        sc.cycles.samples = samples
        sc.cycles.device = "CPU"
        sc.cycles.use_denoising = True
    else:
        sh = sc.display.shading
        sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_cavity = True; sh.cavity_type = "BOTH"
    sc.render.resolution_x = size
    sc.render.resolution_y = int(size * 0.62)
    lo, hi = bounds(r)
    c = (lo + hi) / 2
    ext = max(hi.x - lo.x, hi.y - lo.y, hi.z - lo.z)
    cd = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    views = {
        "top": ((c.x, c.y, hi.z + 30), (0, 0, math.radians(90))),       # nose to the left, like the sheet
        "front": ((c.x, lo.y - 30, c.z), (math.radians(90), 0, 0)),
        "side": ((lo.x - 30, c.y, c.z), (math.radians(90), 0, math.radians(-90))),
    }
    for name, (loc, rot) in views.items():
        cd.type = "ORTHO"
        cd.ortho_scale = ext * 1.08
        cd.clip_end = 200
        cam.location = loc
        cam.rotation_euler = rot
        sc.render.filepath = os.path.join(PREV, "%s %s.png" % (prefix, name))
        bpy.ops.render.render(write_still=True)
    cd.type = "PERSP"
    cd.lens = 50
    d = Vector((-1.0, -1.25, 0.7)).normalized()
    cam.location = c + d * ext * 1.55
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(PREV, "%s three-quarter.png" % prefix)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


# ------------------------------------------------------------------ baking
def join_all(r):
    """Applies modifiers and joins every part into one mesh called Hull (markers stay as children)."""
    bpy.ops.object.select_all(action="DESELECT")
    parts = meshes(r)
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes(r):
        o.select_set(True)
    hull = meshes(r)[0]
    bpy.context.view_layer.objects.active = hull
    bpy.ops.object.join()
    hull.name = "Hull"
    hull.data.name = "Hull"
    return hull


def unwrap(hull):
    bpy.ops.object.select_all(action="DESELECT")
    hull.select_set(True)
    bpy.context.view_layer.objects.active = hull
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004, area_weight=0.0, scale_to_bounds=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake_pass(hull, mats, img, route):
    """route: 'col' / 'metal' / 'rough' / 'emit' routed through an Emission shader and baked as EMIT;
    'normal' / 'ao' bake with the real BSDF."""
    for m in mats.values():
        nt = m.nt
        tex = nt.nodes.get("Bake Target") or nt.nodes.new("ShaderNodeTexImage")
        tex.name = "Bake Target"
        tex.image = img
        nt.nodes.active = tex
        for l in list(m.out.inputs["Surface"].links):
            nt.links.remove(l)
        if route in ("normal", "ao"):
            nt.links.new(m.bsdf.outputs[0], m.out.inputs["Surface"])
        else:
            em = nt.nodes.get("Bake Emit") or nt.nodes.new("ShaderNodeEmission")
            em.name = "Bake Emit"
            for l in list(em.inputs["Color"].links):
                nt.links.remove(l)
            if route == "col":
                nt.links.new(m.col, em.inputs["Color"])
            elif route == "metal":
                nt.links.new(m.metal, em.inputs["Color"])
            elif route == "rough":
                nt.links.new(m.rough, em.inputs["Color"])
            elif route == "emit":
                nt.links.new(m.emit, em.inputs["Color"])
                em.inputs["Strength"].default_value = 1.0 if m.emit_strength > 0 else 0.0
            if route != "emit":
                em.inputs["Strength"].default_value = 1.0
            nt.links.new(em.outputs[0], m.out.inputs["Surface"])
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 24 if route == "ao" else 1
    sc.render.bake.margin = 8
    bpy.ops.object.select_all(action="DESELECT")
    hull.select_set(True)
    bpy.context.view_layer.objects.active = hull
    if route == "normal":
        bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", margin=8)
    elif route == "ao":
        bpy.ops.object.bake(type="AO", margin=8)
    else:
        bpy.ops.object.bake(type="EMIT", margin=8)


def new_image(name, color_space):
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=True, float_buffer=False)
    img.colorspace_settings.name = color_space
    return img


def pixels(img):
    a = np.empty(SIZE * SIZE * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(SIZE, SIZE, 4)


def save(img, path, arr=None):
    if arr is not None:
        img.pixels.foreach_set(np.clip(arr, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()


def bake_and_export(name, r, mats):
    os.makedirs(TEX_OUT, exist_ok=True)
    hull = join_all(r)
    unwrap(hull)
    imgs = {k: new_image("%s %s" % (name, k), cs) for k, cs in
            (("col", "sRGB"), ("metal", "Non-Color"), ("rough", "Non-Color"), ("emit", "sRGB"), ("normal", "Non-Color"), ("ao", "Non-Color"))}
    for k in ("col", "metal", "rough", "emit", "normal", "ao"):
        bake_pass(hull, mats, imgs[k], k)
        print("BAKED", name, k)
    col, ao = pixels(imgs["col"]), pixels(imgs["ao"])
    # Ambient occlusion darkens seams and tight corners in the base colour (grime that reads as real wear).
    base = col.copy()
    base[..., :3] *= (0.55 + 0.45 * ao[..., :1])
    base[..., 3] = 1
    metal = np.zeros_like(col)
    m = pixels(imgs["metal"])[..., 0]
    rgh = pixels(imgs["rough"])[..., 0]
    metal[..., 0] = m; metal[..., 1] = m; metal[..., 2] = m
    metal[..., 3] = 1.0 - rgh                       # Unity URP: smoothness in the metallic map's alpha
    out = os.path.join(TEX_OUT, name)
    save(imgs["col"], out + " Base.png", base)
    save(imgs["metal"], out + " Metal.png", metal)
    save(imgs["normal"], out + " Normal.png")
    save(imgs["emit"], out + " Emission.png")

    # One material on the exported hull, named so OutDriftBuilder maps it to the baked Unity material.
    # It is exported with no image links (the FBX would store absolute texture paths); Unity assigns the textures.
    skin = bpy.data.materials.new(name + " Skin")
    skin.use_nodes = True
    hull.data.materials.clear()
    hull.data.materials.append(skin)
    path = nr_lib.export(r, "Ships", MODEL_OUT)
    print("EXPORTED", path, nr_lib.stats(r), "tris")
    # The textures are linked afterwards only for the preview renders.
    nt = skin.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    for key, sock, cs in (("Base", "Base Color", "sRGB"), ("Emission", "Emission Color", "sRGB")):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(out + " %s.png" % key)
        nt.links.new(t.outputs[0], bsdf.inputs[sock])
    bsdf.inputs["Emission Strength"].default_value = 2.0
    tm = nt.nodes.new("ShaderNodeTexImage"); tm.image = bpy.data.images.load(out + " Metal.png")
    tm.image.colorspace_settings.name = "Non-Color"
    nt.links.new(tm.outputs[0], bsdf.inputs["Metallic"])
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    nt.links.new(tm.outputs["Alpha"], inv.inputs[1]); nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = bpy.data.images.load(out + " Normal.png")
    tn.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])
    return hull


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
preview = "preview" in args
names = [a for a in args if a != "preview"] or list(models_fighter.VARIANTS.keys())
for name in names:
    nr_lib.clear_scene()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    sc = bpy.context.scene
    studio(sc)
    r, mats = models_fighter.build_fighter(name)
    lo, hi = bounds(r)
    print("SIZE %s %.2f x %.2f x %.2f" % (name, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z))
    if preview:
        render_views(r, name, engine="BLENDER_WORKBENCH", size=900)
        continue
    bake_and_export(name, r, mats)
    render_views(r, name + " baked", engine="CYCLES", samples=48, size=1100)
