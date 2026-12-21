import bpy, os, mathutils, sys
argv = sys.argv[sys.argv.index('--')+1:]
clips = argv[0].split(',')  # e.g. Running,Idle
out = argv[1]
ROOT = os.path.expanduser("~/workspace/projects/spiral-horror-coop")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f"{ROOT}/Assets_Raw/Core/_extracted/CORE_Char_Tinkerer/source/Frank.fbx")
for o in list(bpy.context.scene.objects):
    if o.name == "Skate_Board": bpy.data.objects.remove(o, do_unlink=True)
target = [o for o in bpy.context.scene.objects if o.type=='ARMATURE'][0]
target.name = "TinkererArmature"
# scale target root to 0.75m
def bbox():
    mins=[1e9]*3;maxs=[-1e9]*3
    for o in bpy.context.scene.objects:
        if o.type=='MESH' and o.parent and 'Tinkerer' in o.parent.name or o.type=='MESH':
            for c in o.bound_box:
                w=o.matrix_world@mathutils.Vector(c)
                for i in range(3): mins[i]=min(mins[i],w[i]);maxs[i]=max(maxs[i],w[i])
    return mins,maxs
mins,maxs=bbox(); f=0.75/(maxs[2]-mins[2])
for o in bpy.context.scene.objects:
    if o.parent is None:
        o.scale=[s*f for s in o.scale]; o.location.z-=mins[2]*f
bpy.context.view_layer.update()
print("TARGET height", bbox()[1][2]-bbox()[0][2], "arm scale", tuple(target.scale), flush=True)
for o in bpy.context.scene.objects:
    if o.type=='MESH': o.hide_viewport=True

MAP = {
 'mixamorig:Hips':'CC_Base_Hip','mixamorig:Spine':'CC_Base_Waist',
 'mixamorig:Spine1':'CC_Base_Spine01','mixamorig:Spine2':'CC_Base_Spine02',
 'mixamorig:Neck':'CC_Base_NeckTwist01','mixamorig:Head':'CC_Base_Head',
 'mixamorig:LeftShoulder':'CC_Base_L_Clavicle','mixamorig:LeftArm':'CC_Base_L_Upperarm',
 'mixamorig:LeftForeArm':'CC_Base_L_Forearm','mixamorig:LeftHand':'CC_Base_L_Hand',
 'mixamorig:RightShoulder':'CC_Base_R_Clavicle','mixamorig:RightArm':'CC_Base_R_Upperarm',
 'mixamorig:RightForeArm':'CC_Base_R_Forearm','mixamorig:RightHand':'CC_Base_R_Hand',
 'mixamorig:LeftUpLeg':'CC_Base_L_Thigh','mixamorig:LeftLeg':'CC_Base_L_Calf',
 'mixamorig:LeftFoot':'CC_Base_L_Foot','mixamorig:LeftToeBase':'CC_Base_L_ToeBase',
 'mixamorig:RightUpLeg':'CC_Base_R_Thigh','mixamorig:RightLeg':'CC_Base_R_Calf',
 'mixamorig:RightFoot':'CC_Base_R_Foot','mixamorig:RightToeBase':'CC_Base_R_ToeBase',
}
# rest world rotations
bpy.context.view_layer.objects.active = target
rest = {}
for src_name, tgt_name in MAP.items():
    b = target.data.bones.get(tgt_name)
    if b: rest[tgt_name] = (target.matrix_world @ b.matrix_local).to_quaternion()

for clip in clips:
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=f"{ROOT}/Assets/Animations/Mixamo/MIXAMO_{clip}.fbx")
    new = [o for o in bpy.context.scene.objects if o not in before]
    source = [o for o in new if o.type=='ARMATURE'][0]
    # source height approx from hips rest z
    src_hips_rest = (source.matrix_world @ source.data.bones['mixamorig:Hips'].matrix_local).translation
    tgt_hips_rest = (target.matrix_world @ target.data.bones['CC_Base_Hip'].matrix_local).translation
    ratio = 0.75 / 1.8  # target mesh height / source character height
    print(clip, "srcHipsZ", round(src_hips_rest.z,3), "tgtHipsZ", round(tgt_hips_rest.z,3), "ratio", round(ratio,3),
          "srcScale", tuple(round(s,4) for s in source.scale))
    action = bpy.data.actions.new(name=clip)
    if not target.animation_data: target.animation_data_create()
    target.animation_data.action = action
    # frame range from source action
    src_action = source.animation_data.action if source.animation_data else None
    f0, f1 = (int(src_action.frame_range[0]), int(src_action.frame_range[1])) if src_action else (1, 30)
    print(clip, "frames", f0, f1)
    # bones ordered by depth
    pairs = [(s,t) for s,t in MAP.items() if s in source.pose.bones and t in target.pose.bones]
    def depth(name):
        d=0; b=target.data.bones[name]
        while b.parent: d+=1; b=b.parent
        return d
    pairs.sort(key=lambda p: depth(p[1]))
    # rest local quats + parent map
    rest_local = {}
    parent_of = {}
    for src_name, tgt_name in pairs:
        b = target.data.bones[tgt_name]
        rest_local[tgt_name] = b.matrix_local.to_quaternion()
        # nearest mapped ancestor
        anc = b.parent
        while anc and anc.name not in rest:
            anc = anc.parent
        parent_of[tgt_name] = anc.name if anc else None
    src_rest = {s: (source.matrix_world @ source.data.bones[s].matrix_local).to_quaternion()
                for s, _ in pairs}
    collected = {t: [] for _, t in pairs}
    hips_loc = []
    for frame in range(f0, f1+1):
        print('FRAME', frame, flush=True)
        bpy.context.scene.frame_set(frame)
        bpy.context.view_layer.update()
        desired_world = {}
        for src_name, tgt_name in pairs:
            spb = source.pose.bones[src_name]
            tpb = target.pose.bones[tgt_name]
            src_world_q = (source.matrix_world @ spb.matrix).to_quaternion()
            delta = src_world_q @ src_rest[src_name].inverted()
            desired_q = delta @ rest[tgt_name]
            desired_world[tgt_name] = desired_q
            parent = parent_of[tgt_name]
            parent_world_q = desired_world[parent] if parent else \
                target.matrix_world.to_quaternion()
            # pose_q = rest_local^-1 * parent_world^-1 * desired_world
            # (rest_local here is bone matrix_local quat in armature space;
            #  convert: armature-space rest = parent_armature_rest * local)
            # Use armature-space formulation instead:
            arm_q = target.matrix_world.to_quaternion()
            desired_arm = arm_q.inverted() @ desired_q
            parent_arm = arm_q.inverted() @ parent_world_q
            local_rest = parent_arm.inverted() @ \
                (arm_q.inverted() @ rest[tgt_name])
            pose_q = local_rest.inverted() @ parent_arm.inverted() @ desired_arm
            tpb.rotation_mode = 'QUATERNION'
            tpb.rotation_quaternion = pose_q
            collected[tgt_name].append((frame, tuple(pose_q)))
            if tgt_name == 'CC_Base_Hip':
                src_pos = (source.matrix_world @ spb.matrix).translation
                # hips pose location is in bone local (rest) space, scaled
                # by armature object scale; convert world offset to local:
                world_target = src_pos * ratio
                rest_world_pos = src_hips_rest * ratio
                offset_world = world_target - rest_world_pos
                # bone local axes: rest world quat
                local_offset = rest[tgt_name].inverted() @ offset_world
                arm_scale = target.scale[0]
                tpb.location = local_offset / max(1e-6, arm_scale) * \
                    (target.data.bones[tgt_name].length /
                     max(1e-6, target.data.bones[tgt_name].length))
                hips_loc.append((frame, tuple(tpb.location)))
    print('WRITING FCURVES', flush=True)
    for tgt_name, keys in collected.items():
        for i in range(4):
            fc = action.fcurve_ensure_for_datablock(
                target,
                data_path=f'pose.bones["{tgt_name}"].rotation_quaternion',
                index=i)
            fc.keyframe_points.add(len(keys))
            fc.keyframe_points.foreach_set(
                'co', [v for fr, q in keys for v in (fr, q[i])])
            fc.update()
    for i in range(3):
        fc = action.fcurve_ensure_for_datablock(
            target, data_path='pose.bones["CC_Base_Hip"].location', index=i)
        fc.keyframe_points.add(len(hips_loc))
        fc.keyframe_points.foreach_set(
            'co', [v for fr, q in hips_loc for v in (fr, q[i])])
        fc.update()
    track = target.animation_data.nla_tracks.new()
    track.name = clip
    track.strips.new(clip, f0, action)
    target.animation_data.action = None
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    print(clip, "baked", flush=True)

for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        o.hide_viewport = True  # export still includes them; faster bake
        for mod in o.modifiers:
            mod.show_viewport = False
bpy.ops.wm.save_as_mainfile(filepath=out + '.blend')
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=out, use_selection=False, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL', bake_anim=True,
    bake_anim_use_all_actions=True, bake_anim_use_nla_strips=True,
    bake_anim_force_startend_keying=True, add_leaf_bones=False,
    armature_nodetype='NULL', object_types={'ARMATURE', 'MESH'},
    mesh_smooth_type='FACE')
print("EXPORTED", out, flush=True)
