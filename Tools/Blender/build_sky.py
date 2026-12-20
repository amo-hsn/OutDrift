"""OutDrift - renders the skybox panorama (4096 x 2048, equirectangular).
A soft navy-to-indigo gradient (never pure black), teal and magenta nebula
clouds, and two layers of stars. Output: Assets/_Project/Textures/Space Sky.png
Run: blender -b --factory-startup -P Tools/Blender/build_sky.py -- [width]"""
import bpy
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from nr_lib import hex_to_rgb, clear_scene

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
width = int(args[0]) if args else 4096
out = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "_Project", "Textures", "Space Sky.png"))
os.makedirs(os.path.dirname(out), exist_ok=True)

clear_scene()
sc = bpy.context.scene
world = bpy.data.worlds.new("Space Sky")
sc.world = world
world.use_nodes = True
nt = world.node_tree
nodes, links = nt.nodes, nt.links
nodes.clear()


def node(kind, x, y, **props):
    n = nodes.new(kind)
    n.location = (x, y)
    for k, v in props.items():
        setattr(n, k, v)
    return n


def ramp(x, y, stops):
    r = node("ShaderNodeValToRGB", x, y)
    els = r.color_ramp.elements
    while len(els) > len(stops):
        els.remove(els[-1])
    while len(els) < len(stops):
        els.new(0.5)
    for el, (pos, col) in zip(els, stops):
        el.position = pos
        el.color = col
    return r


def rgba(h, a=1.0):
    return hex_to_rgb(h) + [a]


coord = node("ShaderNodeTexCoord", -1400, 0)
direction = coord.outputs["Generated"]

# 1) Gradient: deep navy below, indigo at the horizon, lighter blue above.
sep = node("ShaderNodeSeparateXYZ", -1200, 300)
links.new(direction, sep.inputs[0])
up = node("ShaderNodeMapRange", -1000, 300)
up.inputs["From Min"].default_value = -1
up.inputs["From Max"].default_value = 1
links.new(sep.outputs["Z"], up.inputs["Value"])
grad = ramp(-800, 300, [(0.0, rgba("16213E")), (0.35, rgba("1F2550")), (0.55, rgba("2E2C62")), (0.75, rgba("3B4479")),
                        (1.0, rgba("4A5A96"))])
links.new(up.outputs["Result"], grad.inputs["Fac"])

# 2) Nebula clouds: two noise layers coloured teal and magenta.
def nebula(scale, seed_offset, colour, strength, y):
    mapping = node("ShaderNodeMapping", -1200, y)
    mapping.inputs["Location"].default_value = (seed_offset, seed_offset * 0.7, 0)
    links.new(direction, mapping.inputs["Vector"])
    noise = node("ShaderNodeTexNoise", -1000, y)
    noise.inputs["Scale"].default_value = scale
    noise.inputs["Detail"].default_value = 10
    noise.inputs["Roughness"].default_value = 0.62
    noise.inputs["Distortion"].default_value = 0.25
    links.new(mapping.outputs["Vector"], noise.inputs["Vector"])
    mask = ramp(-800, y, [(0.56, (0, 0, 0, 1)), (0.85, (strength, strength, strength, 1))])
    links.new(noise.outputs["Fac"], mask.inputs["Fac"])
    col = node("ShaderNodeMix", -600, y, data_type="RGBA", blend_type="MULTIPLY")
    col.inputs["Factor"].default_value = 1.0
    links.new(mask.outputs["Color"], col.inputs[6])
    col.inputs[7].default_value = rgba(colour)
    return col


teal = nebula(1.1, 3.1, "2E8A99", 0.55, -100)
magenta = nebula(1.5, 9.7, "E056FD", 0.3, -450)

add1 = node("ShaderNodeMix", -350, 150, data_type="RGBA", blend_type="ADD")
add1.inputs["Factor"].default_value = 1.0
links.new(grad.outputs["Color"], add1.inputs[6])
links.new(teal.outputs[2], add1.inputs[7])
add2 = node("ShaderNodeMix", -150, 150, data_type="RGBA", blend_type="ADD")
add2.inputs["Factor"].default_value = 0.8
links.new(add1.outputs[2], add2.inputs[6])
links.new(magenta.outputs[2], add2.inputs[7])

# 3) Stars: Voronoi points, a sharp bright layer and a faint dense layer.
def stars(scale, size, brightness, y):
    v = node("ShaderNodeTexVoronoi", -1000, y)
    v.inputs["Scale"].default_value = scale
    v.inputs["Randomness"].default_value = 1.0
    links.new(direction, v.inputs["Vector"])
    r = ramp(-800, y, [(0.0, (brightness,) * 3 + (1,)), (size, (0, 0, 0, 1))])
    links.new(v.outputs["Distance"], r.inputs["Fac"])
    return r


big = stars(140, 0.06, 3.0, -800)
small = stars(500, 0.08, 1.0, -1100)
add3 = node("ShaderNodeMix", 50, 150, data_type="RGBA", blend_type="ADD")
add3.inputs["Factor"].default_value = 1.0
links.new(add2.outputs[2], add3.inputs[6])
links.new(big.outputs["Color"], add3.inputs[7])
add4 = node("ShaderNodeMix", 250, 150, data_type="RGBA", blend_type="ADD")
add4.inputs["Factor"].default_value = 1.0
links.new(add3.outputs[2], add4.inputs[6])
links.new(small.outputs["Color"], add4.inputs[7])

bg = node("ShaderNodeBackground", 450, 150)
links.new(add4.outputs[2], bg.inputs["Color"])
outn = node("ShaderNodeOutputWorld", 650, 150)
links.new(bg.outputs["Background"], outn.inputs["Surface"])

# Equirectangular camera.
cam_data = bpy.data.cameras.new("Sky Camera")
cam_data.type = "PANO"
cam_data.panorama_type = "EQUIRECTANGULAR"
cam = bpy.data.objects.new("Sky Camera", cam_data)
sc.collection.objects.link(cam)
cam.rotation_euler = (math.radians(90), 0, 0)
sc.camera = cam

sc.render.engine = "CYCLES"
sc.cycles.samples = 4
sc.cycles.use_denoising = False
sc.render.resolution_x = width
sc.render.resolution_y = width // 2
sc.render.resolution_percentage = 100
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "PNG"
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("SKY", out)
