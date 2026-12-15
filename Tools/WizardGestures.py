"""Blender 5.3 -b -P Tools/WizardGestures.py. Preserve the source wizard and bake four additive motions."""
import bpy, math, json
from pathlib import Path
from mathutils import Matrix, Euler

root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Assets/Champions/Wizard.fbx'))
rig=bpy.data.objects['WizardRig']
scene=bpy.context.scene
scene.render.fps=30
rig.animation_data.action=next(a for a in bpy.data.actions if a.name.endswith('Idle'))
scene.frame_set(1)
rest={b.name:b.matrix.copy() for b in rig.pose.bones}
for a in bpy.data.actions: a.use_fake_user=True
rig.animation_data_clear()
bones=['Spine','Head','HatTip','UpperArm.L','Forearm.L','Hand.L','UpperArm.R','Forearm.R']
# Torso lean, twist, head tilt, left lift and swing, staff pitch, right lift and swing.
casts=[
 ('Lance',18,4, ( -8, 14,  6,  8,  28,  14, 12,  8), ( 16,-21, -8, 30,-42,-49, 22,-16)),
 ('Ward',24,7, ( 10, -7, -7,  5, -17, -12, 18, 15), ( -7, 13, 13, 51,  5,  7, 69, 58)),
 ('Nova',21,6, ( 12, 26, -5, 28, -43,  -7, 28, 40), (-11,-22, 10, 41, 21,-19, 50,-20)),
 ('Meteor',32,15,(-12,  9, 21, 67,  -5,   6, 83, 22), ( 23,-16,-13, 15,-23,-43, 16, 28))]
# Rotations are expressed in the standing character's frame, independently per joint.
def offsets(p):
    lean,twist,nod,lift,swing,pitch,right,reach=p
    return [(lean,0,twist),(-nod,0,0),(lean*.72,0,0),(0,-lift,swing),
        (-lift*.32,0,0),(pitch+lift*.32,lift*.74,-swing*.4),(0,right,reach),(-right*.48,0,reach*.27)]

payload={'bones':bones,'frames':[],'lengths':[]}
begin=1
for name,count,peak,prep,release in casts:
    payload['lengths'].append(count+1)
    scene.timeline_markers.new(name,frame=begin)
    keys=[(0,[0]*8),(peak,prep),(peak+4,release),(count,[0]*8)]
    for frame in range(count+1):
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if a<=frame<=b: break
        t=(frame-a)/(b-a)
        t=t*t*(3-2*t)
        rot=offsets([x+(y-x)*t for x,y in zip(u,v)])
        # Forward kinematics from the rest pose, retaining local socket translations.
        pose={}
        for bone in rig.pose.bones:
            n=bone.name
            mat=rest[n].copy()
            if bone.parent:
                parent=bone.parent.name
                mat=pose[parent]@rest[parent].inverted()@mat
            if n in bones:
                q=Euler(tuple(math.radians(r) for r in rot[bones.index(n)])).to_quaternion()
                origin=mat.translation.copy()
                mat=q.to_matrix().to_4x4()@mat
                mat.translation=origin
            pose[n]=mat
            bone.matrix=mat
            bpy.context.view_layer.update()
            bone.rotation_mode='QUATERNION'
            bone.keyframe_insert('rotation_quaternion',frame=begin+frame)
            bone.keyframe_insert('location',frame=begin+frame)
        for n in bones:
            bone=rig.pose.bones[n]
            parent=bone.parent.name
            inherited=rig.pose.bones[parent].matrix@rest[parent].inverted()@rest[n]
            q=bone.matrix.to_quaternion()@inherited.to_quaternion().inverted()
            payload['frames'].append(dict(x=q.x,y=-q.z,z=q.y,w=q.w))
    begin+=count+1
scene.frame_end=begin-1
scene.frame_set(1)
(root/'Assets/Resources/Village/Gestures.json').write_text(json.dumps(payload,separators=(',',':')))
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Tools/WizardGestures.blend'))
