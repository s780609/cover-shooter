"""把重騎兵放到披甲戰馬上 (檢查坐姿與對位, 也是引擎裡組裝方式的示範)。
用法: [HACT=Idle|Walk|Gallop] [RACT=Ride|Ride_Thrust] [FRAME=1] python assemble_cavalry.py   ->  cavalry_team.blend
對位規則: 騎兵骨架的原點放到馬骨架的 saddle 骨頭上並跟著它轉; 馬的 rein 骨 (韁繩末端) 移到騎兵的 prop.L (左手握點)。"""
import bpy, os
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
HACT, RACT, FRAME = os.environ.get('HACT', 'Idle'), os.environ.get('RACT', 'Ride'), int(os.environ.get('FRAME', '1'))
bpy.ops.wm.read_factory_settings(use_empty=True)


def load(path, action, hide=(), face=None):
    before = set(bpy.data.objects)
    acts = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=os.path.join(HERE, path))
    obs = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in obs if o.type == 'ARMATURE')
    act = next(a for a in bpy.data.actions if a not in acts and a.name.split('.')[0] == action)
    arm.animation_data_create()
    arm.animation_data.action = act
    try:
        if arm.animation_data.action_slot is None and act.slots:
            arm.animation_data.action_slot = act.slots[0]
    except Exception as e:
        print('slot', e)
    for o in obs:
        base = o.name.split('.')[0]
        if base in hide or (face and base.startswith('Head_') and base != 'Head_' + face):
            o.hide_render = o.hide_viewport = True
    arm.hide_render = True
    return arm


horse = load('renders/_full_horse_armored.glb', HACT, hide=('Mane',))
rider = load('renders/_full_zhong_qibing.glb', RACT, hide=('Sword',) if False else (), face=os.environ.get('FACE', 'A'))
bpy.context.scene.frame_set(FRAME)
bpy.context.view_layer.update()
sb = horse.pose.bones['saddle']
rider.matrix_world = horse.matrix_world @ sb.matrix @ sb.bone.matrix_local.inverted() @ Matrix.Translation(sb.bone.head_local)
bpy.context.view_layer.update()
hand = rider.matrix_world @ rider.pose.bones['prop.L'].head
rb = horse.pose.bones['rein']
M = rb.matrix.copy()
M.translation = horse.matrix_world.inverted() @ hand
rb.matrix = M
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'cavalry_team.blend'))
print('saved cavalry_team.blend')
