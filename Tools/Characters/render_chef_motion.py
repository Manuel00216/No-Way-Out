"""Render actual 3D animation samples from the saved chef .blend, with no media generation service."""
import argparse
import sys
from pathlib import Path
import bpy
from mathutils import Vector

parser = argparse.ArgumentParser()
parser.add_argument('--project', required=True)
parser.add_argument('--frames', required=True)
args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
root = Path(args.project)
bpy.ops.wm.open_mainfile(filepath=str(root / 'ArtSource/Characters/Chef/ChefCannibal.blend'))
scene = bpy.context.scene
scene.render.resolution_x = 400
scene.render.resolution_y = 560
scene.cycles.samples = 4
scene.camera.data.ortho_scale = 2.08
scene.camera.location = (2.4, -5, 1.25)
scene.camera.rotation_euler = (Vector((0, 0, .92)) - scene.camera.location).to_track_quat('-Z', 'Y').to_euler()
arm = bpy.data.objects['ChefCannibal']
out = Path(args.frames)
out.mkdir(parents=True, exist_ok=True)
for motion in ('Walk', 'Run'):
    action = bpy.data.actions['Chef_' + motion]
    arm.animation_data.action = action
    end = int(action.frame_range[1])
    for i in range(12):
        scene.frame_set(1 + round((end - 1) * i / 12))
        scene.render.filepath = str(out / f'{motion.lower()}-{i:02d}.png')
        bpy.ops.render.render(write_still=True)
        print('MOTION FRAME', motion, i, flush=True)
