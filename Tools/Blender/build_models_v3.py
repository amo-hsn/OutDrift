"""Exports the version 3 models (approved redesigns) to the Unity project.
Run (from the project folder):
  blender -b --factory-startup -P Tools/Blender/build_models_v3.py -- [names...]
Output: Assets/_Project/Models/<Category>/<Name>.fbx and Tools/Blender/Previews/<Name>.png"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import nr_lib
import models_v3

PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.environ.get("OUTDRIFT_MODEL_OUT") or os.path.join(PROJECT, "Assets", "_Project", "Models")
PREV = os.environ.get("OUTDRIFT_PREVIEW_OUT") or os.path.join(HERE, "Previews")


def top_view(r, out_png, size=640):
    """Orthographic top view (front at the top of the image), to compare with the turnaround sheets."""
    import bpy
    from mathutils import Vector
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for o in nr_lib._children(r):
        if o.type == "MESH":
            ev = o.evaluated_get(dg)
            pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    cam_data = bpy.data.cameras.new("Top Camera")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = max(hi.x - lo.x, hi.y - lo.y) * 1.1
    cam = bpy.data.objects.new("Top Camera", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    c = (lo + hi) / 2
    cam.location = (c.x, c.y, hi.z + 50)
    cam.rotation_euler = (0, 0, 3.14159265)
    cam_data.clip_end = 500
    sc = bpy.context.scene
    sc.camera = cam
    sc.render.filepath = out_png
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


def flatten(r):
    """Moves every part that sits inside a sub-group straight under the model root, keeping its exact
    world position and rotation, then removes the empty sub-groups. FBX export (with baked axes) loses
    the rotation of nested groups, which tipped the Defense Wall pylons and stood the Wrecked Cruiser on end.
    Game markers (ARROWS empties) are kept."""
    import bpy
    bpy.context.view_layer.update()
    for o in nr_lib._children(r):
        if o is r or o.parent is r:
            continue
        if o.type == "MESH" or (o.type == "EMPTY" and o.empty_display_type == "ARROWS"):
            mw = o.matrix_world.copy()
            o.parent = r
            o.matrix_world = mw
    bpy.context.view_layer.update()
    for o in list(nr_lib._children(r)):
        if o is not r and o.type == "EMPTY" and o.empty_display_type != "ARROWS" and not o.children:
            bpy.data.objects.remove(o, do_unlink=True)


argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for name in argv or list(models_v3.EXPORT.keys()):
    folder, fn = models_v3.EXPORT[name]
    nr_lib.clear_scene()
    r = fn()
    flatten(r)
    path = nr_lib.export(r, folder, OUT)
    nr_lib.preview(r, os.path.join(PREV, name + ".png"), size=640)
    if os.environ.get("OUTDRIFT_TOPVIEW"):
        top_view(r, os.path.join(PREV, name + " Top.png"))
    print("BUILT %-18s %7d tris -> %s" % (name, nr_lib.stats(r), path))
