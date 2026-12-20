"""
OutDrift - builds every model and exports it to the Unity project.

Run (from the project folder):
  blender -b --factory-startup -P Tools/Blender/build_models.py -- [names...]
With no names, every model is built. Output:
  Assets/_Project/Models/<Category>/<Name>.fbx
  Tools/Blender/Previews/<Name>.png   (quick check renders)
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import nr_lib
import models_ships

MODELS = {}
for module_name in ("models_ships", "models_enemies", "models_world"):
    try:
        mod = __import__(module_name)
        MODELS.update(mod.MODELS)
    except ImportError as e:
        if module_name == "models_ships":
            raise
        print("skip", module_name, e)

PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "_Project", "Models")
PREVIEWS = os.path.join(HERE, "Previews")

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
names = argv or list(MODELS.keys())

for name in names:
    folder, fn = MODELS[name]
    nr_lib.clear_scene()
    r = fn()
    tris = nr_lib.stats(r)
    path = nr_lib.export(r, folder, OUT)
    nr_lib.preview(r, os.path.join(PREVIEWS, name + ".png"))
    print("BUILT %-18s %6d tris -> %s" % (name, tris, path))
