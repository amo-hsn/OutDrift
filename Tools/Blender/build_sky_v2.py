"""Version 2 skybox, following the game palette.
Base: Obsidian Navy #0E1122 fading to Void Black #07070C below and Midnight
Indigo #1A1B3A above. A diagonal nebula band in Cosmic Plum #3B1E54 and
Nebula Violet #6E3482 with faint Deep Ion Blue #1D4ED8 patches, three star
layers, and a ringed gas planet with two moons baked into the panorama.
Run: blender -b --factory-startup -P build_sky_v2.py -- <out.png> [width]"""
import bpy
import math
import os
import sys
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from nr_lib import hex_to_rgb, clear_scene, sphere, torus

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = args[0]
width = int(args[1]) if len(args) > 1 and args[1].isdigit() else 4096

clear_scene()
sc = bpy.context.scene
world = bpy.data.worlds.new("Space Sky")
sc.world = world
world.use_nodes = True
nt = world.node_tree
nodes, links = nt.nodes, nt.links
nodes.clear()


def node(kind, **props):
    n = nodes.new(kind)
    for k, v in props.items():
        setattr(n, k, v)
    return n


def rgba(h, a=1.0):
    return hex_to_rgb(h) + [a]


def ramp(stops):
    r = node("ShaderNodeValToRGB")
    els = r.color_ramp.elements
    while len(els) < len(stops):
        els.new(0.5)
    for el, (pos, col) in zip(els, stops):
        el.position = pos
        el.color = col
    return r


def mix(a, b, blend="ADD", fac=1.0):
    m = node("ShaderNodeMix", data_type="RGBA", blend_type=blend)
    m.inputs["Factor"].default_value = fac
    links.new(a, m.inputs[6])
    if isinstance(b, tuple) or isinstance(b, list):
        m.inputs[7].default_value = b
    else:
        links.new(b, m.inputs[7])
    return m.outputs[2]


direction = node("ShaderNodeTexCoord").outputs["Generated"]

# 1) Base gradient.
sep = node("ShaderNodeSeparateXYZ")
links.new(direction, sep.inputs[0])
up = node("ShaderNodeMapRange")
up.inputs["From Min"].default_value = -1
up.inputs["From Max"].default_value = 1
links.new(sep.outputs["Z"], up.inputs["Value"])
grad = ramp([(0.0, rgba("07070C")), (0.45, rgba("0B0D1C")), (0.6, rgba("0E1122")), (1.0, rgba("16173A"))])
links.new(up.outputs["Result"], grad.inputs["Fac"])
col = grad.outputs["Color"]

# 2) Nebula band along a tilted great circle.
dot = node("ShaderNodeVectorMath", operation="DOT_PRODUCT")
links.new(direction, dot.inputs[0])
dot.inputs[1].default_value = Vector((0.45, -0.15, 0.88)).normalized()
ab = node("ShaderNodeMath", operation="ABSOLUTE")
wobble = node("ShaderNodeMath", operation="MULTIPLY_ADD")
links.new(dot.outputs["Value"], wobble.inputs[2])
wobble.inputs[1].default_value = 0.35
links.new(wobble.outputs[0], ab.inputs[0])
band = node("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
band.inputs["From Min"].default_value = 0.0
band.inputs["From Max"].default_value = 0.36
band.inputs["To Min"].default_value = 1.0
band.inputs["To Max"].default_value = 0.0
links.new(ab.outputs[0], band.inputs["Value"])


def cloud(scale, offset, detail=12, rough=0.62):
    mp = node("ShaderNodeMapping")
    mp.inputs["Location"].default_value = (offset, offset * 0.6, offset * 0.3)
    links.new(direction, mp.inputs["Vector"])
    n = node("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    n.inputs["Distortion"].default_value = 0.35
    links.new(mp.outputs["Vector"], n.inputs["Vector"])
    return n.outputs["Fac"]


def masked(fac, lo, hi, strength, colour):
    r = ramp([(lo, (0, 0, 0, 1)), (hi, (strength,) * 3 + (1,))])
    links.new(fac, r.inputs["Fac"])
    m = node("ShaderNodeMath", operation="MULTIPLY")
    return r.outputs["Color"], colour


wn = node("ShaderNodeMath", operation="SUBTRACT")
links.new(cloud(2.4, 1.7), wn.inputs[0])
wn.inputs[1].default_value = 0.5
links.new(wn.outputs[0], wobble.inputs[0])
# Helpers for float maths and colour scaling.
def fmath(op, a, b=None, val=None):
    n = node("ShaderNodeMath", operation=op)
    links.new(a, n.inputs[0])
    if b is not None:
        links.new(b, n.inputs[1])
    elif val is not None:
        n.inputs[1].default_value = val
    return n.outputs[0]


def scale_col(colour_hex, fac, strength=1.0):
    m = node("ShaderNodeMix", data_type="RGBA", blend_type="MIX")
    links.new(fac, m.inputs["Factor"])
    m.inputs[6].default_value = (0, 0, 0, 1)
    m.inputs[7].default_value = tuple(c * strength for c in hex_to_rgb(colour_hex)) + (1,)
    return m.outputs[2]


def scale_sock(colour_sock, fac):
    m = node("ShaderNodeMix", data_type="RGBA", blend_type="MIX")
    links.new(fac, m.inputs["Factor"])
    m.inputs[6].default_value = (0, 0, 0, 1)
    links.new(colour_sock, m.inputs[7])
    return m.outputs[2]


def band_width(width):
    m = node("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
    m.inputs["From Min"].default_value = 0.0
    m.inputs["From Max"].default_value = width
    m.inputs["To Min"].default_value = 1.0
    m.inputs["To Max"].default_value = 0.0
    links.new(ab.outputs[0], m.inputs["Value"])
    return m.outputs["Result"]


def thresh(fac, lo, hi):
    m = node("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
    m.inputs["From Min"].default_value = lo
    m.inputs["From Max"].default_value = hi
    links.new(fac, m.inputs["Value"])
    return m.outputs["Result"]


wide = band_width(0.62)
mid = band_width(0.34)
core = band_width(0.14)

# Broad violet glow around the band.
glow = fmath("MULTIPLY", fmath("POWER", wide, val=1.6), thresh(cloud(1.3, 4.2), 0.3, 0.75))
col = mix(col, scale_col("4A3376", glow, 0.75), "ADD")
# Mid band: purple-plum clouds.
midc = fmath("MULTIPLY", mid, thresh(cloud(2.2, 9.1), 0.38, 0.7))
tint = ramp([(0.3, rgba("5B2F7A")), (0.75, rgba("8A4A8E"))])
links.new(cloud(3.0, 13.0), tint.inputs["Fac"])
col = mix(col, scale_sock(tint.outputs["Color"], fmath("MULTIPLY", midc, None, 0.7)), "ADD")
# Warm bright core (cream-pink), broken up by noise.
corec = fmath("MULTIPLY", core, thresh(cloud(2.8, 21.0), 0.4, 0.72))
core_tint = ramp([(0.3, rgba("B48AB4")), (0.8, rgba("E8C6C6"))])
links.new(cloud(4.0, 31.0), core_tint.inputs["Fac"])
col = mix(col, scale_sock(core_tint.outputs["Color"], fmath("MULTIPLY", corec, None, 0.55)), "ADD")
# Teal-blue clouds along the band edges and in a few patches.
teal = fmath("MULTIPLY", fmath("MAXIMUM", wide, None, 0.25), thresh(cloud(2.0, 17.3), 0.58, 0.78))
col = mix(col, scale_col("2E5F8F", teal, 0.55), "ADD")
# Magenta specks inside the band.
mag = fmath("MULTIPLY", mid, thresh(cloud(6.5, 41.0), 0.66, 0.8))
col = mix(col, scale_col("C23A7A", mag, 0.6), "ADD")
# Dark dust lanes: thin ridges of noise through the middle of the band.
rn_ = fmath("ABSOLUTE", fmath("SUBTRACT", cloud(3.4, 7.7, detail=8), None, 0.5))
lane = fmath("MULTIPLY", thresh(rn_, 0.07, 0.0), fmath("MULTIPLY", mid, thresh(cloud(1.5, 2.2), 0.35, 0.6)))
keep = fmath("SUBTRACT", fmath("MULTIPLY", lane, None, -0.85), None, -1.0)
col = scale_sock(col, keep)
# Extra star dust inside the band.
BAND_DUST = mid


# 3) Stars.
def stars(scale, size, colour, brightness):
    v = node("ShaderNodeTexVoronoi")
    v.inputs["Scale"].default_value = scale
    v.inputs["Randomness"].default_value = 1.0
    links.new(direction, v.inputs["Vector"])
    r = ramp([(0.0, tuple(c * brightness for c in hex_to_rgb(colour)) + (1,)), (size, (0, 0, 0, 1))])
    links.new(v.outputs["Distance"], r.inputs["Fac"])
    return r.outputs["Color"]


col = mix(col, stars(600, 0.07, "C9D2F0", 0.9), "ADD")
col = mix(col, scale_sock(stars(1400, 0.12, "E6DDF5", 1.4), BAND_DUST), "ADD")
col = mix(col, stars(220, 0.05, "FFFFFF", 2.2), "ADD")
col = mix(col, stars(90, 0.035, "9CC8FF", 4.0), "ADD")
col = mix(col, stars(70, 0.03, "F2B8E0", 3.0), "ADD")
col = mix(col, stars(25, 0.06, "B9A6FF", 0.25), "ADD")
col = mix(col, stars(25, 0.012, "FFFFFF", 8.0), "ADD")

bg = node("ShaderNodeBackground")
links.new(col, bg.inputs["Color"])
outn = node("ShaderNodeOutputWorld")
links.new(bg.outputs["Background"], outn.inputs["Surface"])

# 4) Optional ringed planet (pass "planet" on the command line).
if "planet" in args:
    # 4) Ringed planet + two moons (real geometry, lit by a soft sun).
    planet_dir = Vector((0.42, 1.0, 0.30)).normalized()
    centre = planet_dir * 400
    pm = bpy.data.materials.new("Planet")
    pm.use_nodes = True
    pn = pm.node_tree
    bsdf = pn.nodes["Principled BSDF"]
    tc = pn.nodes.new("ShaderNodeTexCoord")
    wave = pn.nodes.new("ShaderNodeTexWave")
    wave.bands_direction = "Z"
    wave.inputs["Scale"].default_value = 0.05
    wave.inputs["Distortion"].default_value = 5.0
    wave.inputs["Detail Scale"].default_value = 0.6
    wave.inputs["Detail"].default_value = 6
    pn.links.new(tc.outputs["Object"], wave.inputs["Vector"])
    pr = pn.nodes.new("ShaderNodeValToRGB")
    e = pr.color_ramp.elements
    e[0].position, e[0].color = 0.0, rgba("6B5A70")
    e[1].position, e[1].color = 1.0, rgba("E6D8C3")
    mid = e.new(0.55)
    mid.color = rgba("B8977A")
    pn.links.new(wave.outputs["Fac"], pr.inputs["Fac"])
    pn.links.new(pr.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    planet = sphere("Planet", 34.0, None, None, tuple(centre), segs=96, rings=48)
    planet.data.materials.append(pm)
    side = planet_dir.cross(Vector((0, 0, 1))).normalized()
    ring_normal = (Vector((0, 0, 1)) - planet_dir * 0.6 + side * 0.18).normalized()
    planet.rotation_euler = ring_normal.to_track_quat("Z", "Y").to_euler()

    rm = bpy.data.materials.new("Ring")
    rm.use_nodes = True
    rn = rm.node_tree
    rn.nodes.clear()
    rtc = rn.nodes.new("ShaderNodeTexCoord")
    rlen = rn.nodes.new("ShaderNodeVectorMath")
    rlen.operation = "LENGTH"
    rn.links.new(rtc.outputs["Object"], rlen.inputs[0])
    rmap = rn.nodes.new("ShaderNodeMapRange")
    rmap.inputs["From Min"].default_value = 45
    rmap.inputs["From Max"].default_value = 71
    rn.links.new(rlen.outputs["Value"], rmap.inputs["Value"])
    rmusg = rn.nodes.new("ShaderNodeTexWave")
    rmusg.wave_type = "RINGS"
    rr = rn.nodes.new("ShaderNodeValToRGB")
    re_ = rr.color_ramp.elements
    re_[0].position, re_[0].color = 0.0, (0, 0, 0, 1)
    re_[1].position, re_[1].color = 1.0, (0, 0, 0, 1)
    for pos, c in ((0.08, (0.55, 0.5, 0.55, 1)), (0.3, (0.35, 0.3, 0.38, 1)), (0.42, (0.05, 0.05, 0.05, 1)),
                   (0.5, (0.7, 0.64, 0.6, 1)), (0.8, (0.4, 0.36, 0.42, 1)), (0.95, (0.1, 0.1, 0.1, 1))):
        el = re_.new(pos)
        el.color = c
    rn.links.new(rmap.outputs["Result"], rr.inputs["Fac"])
    rd = rn.nodes.new("ShaderNodeBsdfDiffuse")
    rd.inputs["Color"].default_value = rgba("D8CCC4")
    rt = rn.nodes.new("ShaderNodeBsdfTransparent")
    rmix = rn.nodes.new("ShaderNodeMixShader")
    sepc = rn.nodes.new("ShaderNodeSeparateColor")
    rn.links.new(rr.outputs["Color"], sepc.inputs[0])
    rn.links.new(sepc.outputs[0], rmix.inputs[0])
    rn.links.new(rt.outputs[0], rmix.inputs[1])
    rn.links.new(rd.outputs[0], rmix.inputs[2])
    ro = rn.nodes.new("ShaderNodeOutputMaterial")
    rn.links.new(rmix.outputs[0], ro.inputs["Surface"])
    ring = torus("Planet Ring", 58.0, 13.0, None, None, tuple(centre), (0, 0, 0), major_segs=128, minor_segs=4,
                 flat=0.01)
    ring.data.materials.append(rm)
    ring.rotation_euler = ring_normal.to_track_quat("Z", "Y").to_euler()

    for i, (off, rad) in enumerate(((Vector((-60, 0, 22)), 4.0), (Vector((70, 10, 40)), 3.0))):
        moon = sphere("Moon %d" % (i + 1), rad, None, None, tuple(centre + off), segs=32, rings=16)
        mmat = bpy.data.materials.new("Moon %d" % (i + 1))
        mmat.use_nodes = True
        mmat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = rgba("8E8A96")
        moon.data.materials.append(mmat)

    sun_data = bpy.data.lights.new("Sun", "SUN")
    sun_data.energy = 2.6
    sun_data.color = hex_to_rgb("FFF1E0")
    sun = bpy.data.objects.new("Sun", sun_data)
    sc.collection.objects.link(sun)
    sun.rotation_euler = (Vector((-0.45, 1.0, -0.3))).to_track_quat("-Z", "Y").to_euler()


cam_data = bpy.data.cameras.new("Sky Camera")
cam_data.type = "PANO"
cam_data.panorama_type = "EQUIRECTANGULAR"
cam_data.clip_end = 2000
cam = bpy.data.objects.new("Sky Camera", cam_data)
sc.collection.objects.link(cam)
cam.rotation_euler = (math.radians(90), 0, 0)
sc.camera = cam

sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = 48
sc.cycles.use_denoising = False
sc.render.resolution_x = width
sc.render.resolution_y = width // 2
sc.render.resolution_percentage = 100
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "PNG"
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("SKY", out)
