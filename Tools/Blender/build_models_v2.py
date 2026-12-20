"""Exports every version 2 model to the Unity project.
Run (from the project folder):
  blender -b --factory-startup -P Tools/Blender/build_models_v2.py -- [names...]
Output: Assets/_Project/Models/<Category>/<Name>.fbx and Tools/Blender/Previews/<Name>.png"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import nr_lib
import models_v2

PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "_Project", "Models")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for name in argv or list(models_v2.EXPORT.keys()):
    folder, fn = models_v2.EXPORT[name]
    nr_lib.clear_scene()
    r = fn()
    path = nr_lib.export(r, folder, OUT)
    nr_lib.preview(r, os.path.join(HERE, "Previews", name + ".png"))
    print("BUILT %-18s %7d tris -> %s" % (name, nr_lib.stats(r), path))
