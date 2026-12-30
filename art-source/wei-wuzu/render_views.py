"""算出三視圖 / 姿勢預覽圖。 用法: python render_views.py [action] [frame] [tag] [views]"""
import bpy, sys, os
from math import radians
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
args = [a for a in sys.argv[1:] if not a.startswith('-')]
action = args[0] if len(args) > 0 else 'Stand_Ready'
frame = int(args[1]) if len(args) > 1 else 1
tag = args[2] if len(args) > 2 else action
views = args[3].split(',') if len(args) > 3 else ['front', 'side', 'back']
RES = int(os.environ.get('RES', '900'))
SPP = int(os.environ.get('SPP', '24'))

bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, 'wei_wuzu.blend'))
scene = bpy.context.scene
arm = bpy.data.objects['WeiWuzu_Rig']
arm.hide_render = True
act = bpy.data.actions[action]
arm.animation_data.action = act
try:
    if arm.animation_data.action_slot is None and act.slots:
        arm.animation_data.action_slot = act.slots[0]
except Exception as e:
    print('slot', e)
scene.frame_set(frame)

scene.render.engine = 'CYCLES'
scene.cycles.samples = SPP
scene.cycles.use_denoising = True
scene.cycles.device = 'CPU'
scene.render.resolution_x = RES
scene.render.resolution_y = int(RES * 1.15)
scene.render.film_transparent = False
scene.view_settings.view_transform = 'Standard'

world = bpy.data.worlds.new('W')
world.use_nodes = True
bg = world.node_tree.nodes.get('Background')
bg.inputs[0].default_value = (0.86, 0.83, 0.74, 1)
bg.inputs[1].default_value = 0.5
scene.world = world

cam_d = bpy.data.cameras.new('Cam')
cam_d.type = 'ORTHO'
cam_d.ortho_scale = float(os.environ.get('ORTHO', '2.35'))
cam = bpy.data.objects.new('Cam', cam_d)
scene.collection.objects.link(cam)
scene.camera = cam
sun_d = bpy.data.lights.new('Sun', 'SUN')
sun_d.energy = 2.0
sun_d.angle = radians(8)
sun = bpy.data.objects.new('Sun', sun_d)
scene.collection.objects.link(sun)

CZ = float(os.environ.get('CZ', '0.98'))
CX = float(os.environ.get('CX', '0.0'))
VIEWS = {  # 相機位置, 太陽方向(從光源指向場景的反方向)
    'front': ((CX, -8, CZ), (-0.5, -1, 0.9)),
    'side': ((8, 0, CZ), (1, -0.5, 0.9)),
    'back': ((-CX, 8, CZ), (0.5, 1, 0.9)),
    'persp': ((4.5, -6.5, 2.2), (0.2, -1, 0.9)),
    'right': ((-8, 0, CZ), (-1, -0.5, 0.9)),
}
os.makedirs(os.path.join(HERE, 'renders'), exist_ok=True)
for v in views:
    pos, sdir = VIEWS[v]
    target = Vector((CX if v == 'front' else (-CX if v == 'back' else 0), 0, CZ))
    cam.location = pos
    cam.rotation_euler = (target - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    sun.rotation_euler = Vector(sdir).to_track_quat('Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(HERE, 'renders', f'{tag}_{v}.png')
    bpy.ops.render.render(write_still=True)
    print('rendered', scene.render.filepath)
