"""
OutDrift - Blender helper library.
Shared building blocks for every model: materials from the game palette,
lofted smooth hulls, bevelled panels and wings, mirrored parts, export to FBX
(ready for Unity: 1 unit = 1 metre, front of the model = Unity +Z) and a
quick preview render.

Conventions
- The model's FRONT points to Blender -Y (it becomes Unity +Z).
- Each model is an Empty named like the model, with named child parts
  (Hull, Cockpit, Wing Left ...). Unity keeps these names.
- Material names match the Unity materials the builder creates. Any slot
  called "Team Accent" is recoloured per player by TeamColor.cs.
"""
import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler

# ------------------------------------------------------------------ palette
PALETTE = {
    # name: (hex, metallic, roughness, emission strength)
    "Hull Light":    ("C9D1DE", 0.55, 0.32, 0.0),
    "Hull Steel":    ("8D99AE", 0.65, 0.38, 0.0),
    "Gunmetal":      ("3A4358", 0.70, 0.45, 0.0),
    "Team Accent":   ("3EE6E0", 0.20, 0.30, 0.6),
    "Glass":         ("1E3A5F", 0.10, 0.05, 0.0),
    "Engine Glow":   ("7FE9FF", 0.00, 0.20, 6.0),
    "Nav Red":       ("FF4D5E", 0.00, 0.30, 4.0),
    "Nav Green":     ("2ED47A", 0.00, 0.30, 4.0),
    "Enemy Hull":    ("5B4E63", 0.60, 0.40, 0.0),
    "Enemy Plate":   ("2E2838", 0.70, 0.50, 0.0),
    "Enemy Glow":    ("FF4D5E", 0.00, 0.25, 5.0),
    "Hazard":        ("FFB020", 0.20, 0.40, 0.0),
    "Hazard Glow":   ("FFB020", 0.00, 0.30, 4.0),
    "Rock":          ("6E5F55", 0.00, 0.85, 0.0),
    "Rock Dark":     ("4A3F39", 0.00, 0.90, 0.0),
    "Crystal":       ("FFD95A", 0.00, 0.10, 1.6),
    "Crystal Base":  ("B8923A", 0.40, 0.40, 0.0),
    "Fuel":          ("2ED47A", 0.00, 0.20, 2.5),
    "Ability":       ("E056FD", 0.00, 0.15, 3.0),
    "Soft White":    ("F2F4F8", 0.10, 0.40, 0.0),
    "Station Panel": ("7A8599", 0.50, 0.50, 0.0),
    "Station Dark":  ("33415C", 0.60, 0.55, 0.0),
    "Warm Light":    ("FFD9A0", 0.00, 0.30, 5.0),
    "Spire Crystal": ("9B6BFF", 0.00, 0.08, 1.2),
    "Laser":         ("FF6A3D", 0.00, 0.20, 8.0),
}


def hex_to_rgb(h):
    """sRGB hex to linear RGB (Blender stores linear colours)."""
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return out


def mat(name):
    """Returns (creating once) a palette material."""
    m = bpy.data.materials.get(name)
    if m:
        return m
    hx, metal, rough, emit = PALETTE[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    rgb = hex_to_rgb(hx) + [1.0]
    bsdf.inputs["Base Color"].default_value = rgb
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
    if emit > 0:
        bsdf.inputs["Emission Color"].default_value = rgb
        bsdf.inputs["Emission Strength"].default_value = emit
    m.diffuse_color = rgb  # used by the Workbench preview
    return m


# ------------------------------------------------------------------ scene
def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for d in list(coll):
            if d.users == 0:
                coll.remove(d)


def root(name):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "PLAIN_AXES"
    bpy.context.scene.collection.objects.link(e)
    return e


def marker(name, parent, loc, rot=(0, 0, 0)):
    """An empty in the model (muzzles, flame points, bays). Unity keeps it as a Transform."""
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "ARROWS"
    e.empty_display_size = 0.3
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    e.location = loc
    e.rotation_euler = Euler([math.radians(a) for a in rot])
    return e


def _link_mesh(name, bm, material, parent):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if material:
        ob.data.materials.append(mat(material))
    if parent:
        ob.parent = parent
    return ob


def _finish(ob, bevel=0.0, segments=2, smooth_angle=35, subsurf=0):
    me = ob.data
    if bevel > 0:
        b = ob.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = segments
        b.limit_method = "ANGLE"
        b.angle_limit = math.radians(30)
        b.harden_normals = False
    if subsurf > 0:
        s = ob.modifiers.new("Smooth", "SUBSURF")
        s.levels = subsurf
        s.render_levels = subsurf
    me.shade_smooth()
    if smooth_angle < 180:
        me.set_sharp_from_angle(angle=math.radians(smooth_angle))
    return ob


def place(ob, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    ob.location = loc
    ob.rotation_euler = Euler([math.radians(a) for a in rot])
    ob.scale = scale
    return ob


# ------------------------------------------------------------------ shapes
def loft(name, sections, material, parent=None, segs=20, subsurf=1, cap=True, smooth_angle=180):
    """Smooth hull from cross-sections.
    sections: list of (y, cx, cz, half_width, half_height, roundness)
      roundness 2 = ellipse, 3-4 = rounded box, <2 = diamond-ish.
    """
    bm = bmesh.new()
    rings = []
    for (y, cx, cz, w, h, p) in sections:
        ring = []
        for i in range(segs):
            a = 2 * math.pi * i / segs
            c, s = math.cos(a), math.sin(a)
            x = cx + w * math.copysign(abs(c) ** (2.0 / p), c)
            z = cz + h * math.copysign(abs(s) ** (2.0 / p), s)
            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(segs):
            j = (i + 1) % segs
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    if cap:
        for ring in (rings[0], rings[-1]):
            c = bm.verts.new(sum((v.co for v in ring), Vector()) / len(ring))
            for i in range(segs):
                bm.faces.new((ring[i], ring[(i + 1) % segs], c))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = _link_mesh(name, bm, material, parent)
    return _finish(ob, subsurf=subsurf, smooth_angle=smooth_angle)


def slab(name, pts, thickness, material, parent=None, bevel=0.03, taper=0.0, z=0.0):
    """Flat part from a 2D outline in the XY plane (wings, fins, plates).
    thickness is along Z; taper thins it toward the outer end (by |x|)."""
    bm = bmesh.new()
    maxx = max(abs(p[0]) for p in pts) or 1.0
    bot, top = [], []
    for (x, y) in pts:
        t = thickness * (1 - taper * abs(x) / maxx) * 0.5
        bot.append(bm.verts.new((x, y, z - t)))
        top.append(bm.verts.new((x, y, z + t)))
    n = len(pts)
    bm.faces.new(top)
    bm.faces.new(list(reversed(bot)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((bot[i], bot[j], top[j], top[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = _link_mesh(name, bm, material, parent)
    return _finish(ob, bevel=bevel)


def box(name, size, material, parent=None, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.04):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    ob = _link_mesh(name, bm, material, parent)
    place(ob, loc, rot)
    return _finish(ob, bevel=bevel)


def cyl(name, radius, depth, material, parent=None, loc=(0, 0, 0), rot=(0, 0, 0),
        verts=24, radius2=None, bevel=0.02, cap=True):
    """Cylinder (or cone when radius2 is set) along local Z."""
    bm = bmesh.new()
    r2 = radius if radius2 is None else radius2
    bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=verts,
                          radius1=radius, radius2=r2, depth=depth)
    ob = _link_mesh(name, bm, material, parent)
    place(ob, loc, rot)
    return _finish(ob, bevel=bevel, smooth_angle=40)


def sphere(name, radius, material, parent=None, loc=(0, 0, 0), scale=(1, 1, 1), segs=24, rings=12):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=radius)
    ob = _link_mesh(name, bm, material, parent)
    place(ob, loc, (0, 0, 0), scale)
    return _finish(ob, smooth_angle=180)


def ico(name, radius, material, parent=None, loc=(0, 0, 0), subdiv=2, scale=(1, 1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    ob = _link_mesh(name, bm, material, parent)
    place(ob, loc, (0, 0, 0), scale)
    return ob


def torus(name, major, minor, material, parent=None, loc=(0, 0, 0), rot=(0, 0, 0),
          major_segs=48, minor_segs=12, arc=360.0, flat=1.0):
    """Ring around local Z. arc < 360 makes a partial ring. flat squashes the tube in Z."""
    bm = bmesh.new()
    rings = []
    closed = arc >= 359.9
    count = major_segs if closed else major_segs + 1
    for i in range(count):
        a = math.radians(arc) * i / major_segs
        ring = []
        for k in range(minor_segs):
            b = 2 * math.pi * k / minor_segs
            r = major + minor * math.cos(b)
            ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), minor * math.sin(b) * flat)))
        rings.append(ring)
    pairs = list(zip(rings, rings[1:]))
    if closed:
        pairs.append((rings[-1], rings[0]))
    for r0, r1 in pairs:
        for k in range(minor_segs):
            m = (k + 1) % minor_segs
            bm.faces.new((r0[k], r0[m], r1[m], r1[k]))
    if not closed:
        bm.faces.new(rings[0])
        bm.faces.new(list(reversed(rings[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = _link_mesh(name, bm, material, parent)
    place(ob, loc, rot)
    return _finish(ob, smooth_angle=60)


def prism(name, radius, height, material, parent=None, loc=(0, 0, 0), rot=(0, 0, 0),
          sides=6, tip=0.35, base_tip=0.1):
    """Crystal shard: a hexagonal prism with a pointed top (and a short point at the base)."""
    bm = bmesh.new()
    body = height * (1 - tip - base_tip)
    z0 = -height * 0.5 + height * base_tip
    low, high = [], []
    for i in range(sides):
        a = 2 * math.pi * i / sides
        x, y = radius * math.cos(a), radius * math.sin(a)
        low.append(bm.verts.new((x, y, z0)))
        high.append(bm.verts.new((x * 0.92, y * 0.92, z0 + body)))
    top = bm.verts.new((0, 0, height * 0.5))
    bottom = bm.verts.new((0, 0, -height * 0.5))
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((low[i], low[j], high[j], high[i]))
        bm.faces.new((high[i], high[j], top))
        bm.faces.new((low[j], low[i], bottom))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = _link_mesh(name, bm, material, parent)
    place(ob, loc, rot)
    return _finish(ob, smooth_angle=20)


def mirror_x(ob, new_name):
    """Copy of a part mirrored across X (left -> right)."""
    me = ob.data.copy()
    me.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
    me.flip_normals()
    cp = bpy.data.objects.new(new_name, me)
    bpy.context.scene.collection.objects.link(cp)
    cp.parent = ob.parent
    cp.location = (-ob.location.x, ob.location.y, ob.location.z)
    cp.rotation_euler = (ob.rotation_euler.x, -ob.rotation_euler.y, -ob.rotation_euler.z)
    cp.scale = ob.scale
    for m in ob.modifiers:
        n = cp.modifiers.new(m.name, m.type)
        for attr in ("width", "segments", "limit_method", "angle_limit", "levels", "render_levels"):
            if hasattr(m, attr):
                setattr(n, attr, getattr(m, attr))
    return cp


def pair(builder, name_left, name_right, *args, **kwargs):
    """Builds a left part with builder(...) and its mirrored right twin."""
    left = builder(name_left, *args, **kwargs)
    right = mirror_x(left, name_right)
    return left, right


def displace(ob, strength, size, seed=0, kind="VORONOI"):
    """Noise displacement (meteor craters and lumps)."""
    tex = bpy.data.textures.new(ob.name + " Noise", kind if kind != "CLOUDS" else "CLOUDS")
    if kind == "VORONOI":
        tex.noise_scale = size
        tex.distance_metric = "DISTANCE"
    else:
        tex.noise_scale = size
        tex.noise_depth = 3
    d = ob.modifiers.new("Displace", "DISPLACE")
    d.texture = tex
    d.strength = strength
    d.texture_coords = "LOCAL"
    ob.location = ob.location  # keep
    tex["seed"] = seed
    return d


def apply_modifiers(ob):
    bpy.context.view_layer.objects.active = ob
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


# ------------------------------------------------------------------ export
def _children(ob):
    out = [ob]
    for c in ob.children:
        out += _children(c)
    return out


def stats(r):
    tris = 0
    dg = bpy.context.evaluated_depsgraph_get()
    for o in _children(r):
        if o.type == "MESH":
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            me.calc_loop_triangles()
            tris += len(me.loop_triangles)
            ev.to_mesh_clear()
    return tris


def export(r, folder, out_root):
    path = os.path.join(out_root, folder, r.name + ".fbx")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in _children(r):
        o.select_set(True)
    bpy.context.view_layer.objects.active = r
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", add_leaf_bones=False, use_custom_props=False,
        path_mode="STRIP")
    return path


def preview(r, out_png, size=420):
    """Fast Workbench render from the front three-quarter view."""
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sh = sc.display.shading
    sh.light = "STUDIO"
    sh.color_type = "MATERIAL"
    sh.show_cavity = True
    sh.cavity_type = "BOTH"
    sh.show_shadows = False
    sh.background_type = "VIEWPORT" if hasattr(sh, "background_type") else sh.background_type
    sc.render.resolution_x = size
    sc.render.resolution_y = size
    sc.render.film_transparent = False
    sc.world = sc.world or bpy.data.worlds.new("World")
    sc.world.color = hex_to_rgb("2A2457")

    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for o in _children(r):
        if o.type == "MESH":
            ev = o.evaluated_get(dg)
            pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
    if not pts:
        return
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (lo + hi) / 2
    radius = (hi - lo).length / 2

    cam_data = bpy.data.cameras.new("Preview Camera")
    cam_data.lens = 50
    cam = bpy.data.objects.new("Preview Camera", cam_data)
    sc.collection.objects.link(cam)
    direction = Vector((0.9, -1.2, 0.75)).normalized()
    cam.location = center + direction * radius * 3.0
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam_data.clip_end = radius * 20
    sc.camera = cam
    sc.render.filepath = out_png
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
