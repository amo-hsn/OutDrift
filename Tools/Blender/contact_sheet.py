"""Joins preview PNGs into one contact sheet.
blender -b --factory-startup -P contact_sheet.py -- out.png cols name1 name2 ..."""
import bpy
import numpy as np
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index("--") + 1:]
out, cols, names = args[0], int(args[1]), args[2:]
tiles = []
for n in names:
    img = bpy.data.images.load(os.path.join(HERE, "Previews", n + ".png"))
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    tiles.append(px)
w, h = tiles[0].shape[1], tiles[0].shape[0]
rows = (len(tiles) + cols - 1) // cols
sheet = np.zeros((rows * h, cols * w, 4), dtype=np.float32)
sheet[..., 3] = 1
for i, t in enumerate(tiles):
    r, c = divmod(i, cols)
    y0 = (rows - 1 - r) * h  # Blender pixel rows start at the bottom
    sheet[y0:y0 + h, c * w:(c + 1) * w] = t
img = bpy.data.images.new("Sheet", cols * w, rows * h, alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = os.path.join(HERE, "Previews", out)
img.file_format = "PNG"
img.save()
print("SHEET", img.filepath_raw)
