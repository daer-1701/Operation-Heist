"""Author the first original guard motion on a reusable Blender skeleton."""

import argparse
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Euler, Matrix, Vector


FPS = 30
STRIDE_METERS = 1.12
WALK_FRAMES = 34
IDLE_FRAMES = 96
LOOK_FRAMES = 78
STANCE_FRACTION = 0.62
LOOK_POSES = ((0.0, 0.0), (.10, -.06), (.24, 1.0), (.46, .96), (.66, -.42), (.82, -.38), (1.0, 0.0))


def build_rig():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    armature = bpy.data.armatures.new("OH_DepotGuardSkeleton")
    rig = bpy.data.objects.new("OH_DepotGuardRig", armature)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    rig.show_in_front = True
    bpy.ops.object.mode_set(mode="EDIT")

    def add(name, head, tail, parent=None):
        bone = armature.edit_bones.new(name)
        bone.head = head
        bone.tail = tail
        if parent:
            bone.parent = armature.edit_bones[parent]
        return bone

    add("Hips", (0, 0, .98), (0, 0, 1.08))
    add("Spine", (0, 0, 1.08), (0, 0, 1.25), "Hips")
    add("Chest", (0, 0, 1.25), (0, 0, 1.44), "Spine")
    add("Neck", (0, 0, 1.44), (0, 0, 1.55), "Chest")
    add("Head", (0, 0, 1.55), (0, 0, 1.77), "Neck")
    for side, x in (("Left", .12), ("Right", -.12)):
        add(f"{side}UpperLeg", (x, 0, .98), (x, -.018, .55), "Hips")
        add(f"{side}LowerLeg", (x, -.018, .55), (x, 0, .105), f"{side}UpperLeg")
        add(f"{side}Foot", (x, 0, .105), (x, -.16, .035), f"{side}LowerLeg")
        add(f"{side}Toes", (x, -.16, .035), (x, -.23, .027), f"{side}Foot")
        sign = 1 if x > 0 else -1
        add(f"{side}Shoulder", (.08 * sign, 0, 1.41), (.23 * sign, 0, 1.41), "Chest")
        add(f"{side}UpperArm", (.23 * sign, 0, 1.41), (.36 * sign, 0, 1.14), f"{side}Shoulder")
        add(f"{side}LowerArm", (.36 * sign, 0, 1.14), (.46 * sign, -.013, .90), f"{side}UpperArm")
        add(f"{side}Hand", (.46 * sign, -.013, .90), (.51 * sign, -.022, .75), f"{side}LowerArm")
    bpy.ops.object.mode_set(mode="OBJECT")
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
    return rig


def look_weight(phase):
    for (start, source), (end, target) in zip(LOOK_POSES, LOOK_POSES[1:]):
        if phase <= end:
            t = max(0.0, (phase - start) / (end - start))
            blend = t * t * (3 - 2 * t)
            return source + (target - source) * blend
    return 0.0


def animate(rig, name, length, movement):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create().action = action
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = 1
    scene.frame_end = length + 1
    planted_samples = {}
    seen_rotation = {}
    first_pose = {}
    loop_error = 0.0
    extension_max = 0.0
    walking = movement == "walk"
    for sample in range(length + 1):
        phase = (sample % length) / length
        angle = math.tau * phase
        poses = {}

        def pose(name, head=None, aim=None, angles=(0, 0, 0), fixed_orientation=False):
            bone = rig.pose.bones[name]
            rest = bone.bone.matrix_local
            parent = bone.parent
            if parent:
                parent_pose = poses[parent.name]
                basis = parent_pose @ parent.bone.matrix_local.inverted() @ rest
            else:
                basis = rest
            orientation = (rest if fixed_orientation else basis).to_quaternion()
            origin = basis.to_translation() if head is None else Vector(head)
            if aim is not None:
                direction = Vector(aim) - origin
                orientation = (orientation @ Vector((0, 1, 0))).rotation_difference(direction.normalized()) @ orientation
            orientation = Euler(angles, "XYZ").to_quaternion() @ orientation
            target = Matrix.Translation(origin) @ orientation.to_matrix().to_4x4()
            args = {}
            if parent:
                args = {"parent_matrix": parent_pose, "parent_matrix_local": parent.bone.matrix_local}
            local = bone.bone.convert_local_to_pose(target, rest, invert=True, **args)
            bone.matrix_basis = local
            rotation = bone.rotation_quaternion.copy()
            if name in seen_rotation:
                rotation.make_compatible(seen_rotation[name])
                bone.rotation_quaternion = rotation
            seen_rotation[name] = rotation
            bone.keyframe_insert(data_path="location", frame=sample + 1, group=name)
            bone.keyframe_insert(data_path="rotation_quaternion", frame=sample + 1, group=name)
            poses[name] = target
            return origin

        stride_sway = math.sin(angle) if walking else 0
        breath = math.sin(angle) if not walking else 0
        glance = look_weight(phase) if movement == "look" else 0
        weight_shift = look_weight(max(0, phase - .07)) * (1 - phase ** 6) if movement == "look" else 0
        hip_z = .877 + .023 * math.sin(angle) ** 2 if walking else .967 + .003 * breath
        pose("Hips", head=(.021 * stride_sway + .009 * breath + .02 * weight_shift, 0, hip_z),
             angles=(.045 if walking else 0, .037 * stride_sway, .075 * math.cos(angle) if walking else .04 * weight_shift))
        pose("Spine", angles=(-.018 + .012 * breath, -.018 * stride_sway, -.066 * math.cos(angle) if walking else 0))
        chest_yaw = -.08 * math.cos(angle) if walking else .022 * breath + .16 * weight_shift
        pose("Chest", angles=(.012 * breath, -.018 * stride_sway, chest_yaw))
        pose("Neck", angles=(-.02 if walking else 0, 0, 0))
        head_yaw = .045 * math.cos(angle) if walking else .09 * math.sin(angle) + .47 * glance
        pose("Head", angles=(-.025 * breath + .03 * glance, 0, head_yaw))

        planted_feet = []
        for side, sign, shift in (("Left", 1, 0.0), ("Right", -1, 0.5)):
            leg_phase = (phase + shift) % 1.0
            step = STRIDE_METERS * STANCE_FRACTION / 2
            in_stance = leg_phase <= STANCE_FRACTION
            if not walking:
                ankle = Vector((sign * .143, 0, .105))
            elif in_stance:
                ankle = Vector((sign * .136, STRIDE_METERS * leg_phase - step, .105))
            else:
                swing = (leg_phase - STANCE_FRACTION) / (1 - STANCE_FRACTION)
                cycle = swing ** 2 * (3 - 2 * swing)
                ankle = Vector((sign * (.136 + .011 * math.sin(math.pi * swing)),
                                step - 2 * step * cycle, .105 + .115 * math.sin(math.pi * swing) ** 1.5))

            upper = rig.pose.bones[f"{side}UpperLeg"].bone
            lower = rig.pose.bones[f"{side}LowerLeg"].bone
            hip = poses["Hips"] @ rig.data.bones["Hips"].matrix_local.inverted() @ upper.head_local
            axis = ankle - hip
            distance = axis.length
            length_a, length_b = upper.length, lower.length
            extension_max = max(extension_max, distance / (length_a + length_b))
            if distance >= length_a + length_b:
                raise ValueError(f"{name}: target outside leg reach at frame {sample + 1} ({side})")
            axis.normalize()
            along = (length_a ** 2 + distance ** 2 - length_b ** 2) / (2 * distance)
            forward = Vector((sign * .09, -1, 0))
            bend = (forward - axis * forward.dot(axis)).normalized()
            knee = hip + axis * along + bend * math.sqrt(max(0, length_a ** 2 - along ** 2))
            pose(f"{side}UpperLeg", head=hip, aim=knee)
            pose(f"{side}LowerLeg", head=knee, aim=ankle)
            roll = .24 * math.sin(math.tau * swing) * math.sin(math.pi * swing) if walking and not in_stance else 0
            pose(f"{side}Foot", head=ankle, angles=(roll, 0, 0), fixed_orientation=True)
            pose(f"{side}Toes")
            if (not walking or in_stance) and sample < length:
                loop = int(phase + shift) if walking else 0
                planted_feet.append((f"{side}Foot", loop))

            swing_arm = -math.cos(angle + math.tau * shift) if walking else 0
            pose(f"{side}Shoulder", angles=(0, .023 * sign * swing_arm, 0))
            arm = rig.data.bones[f"{side}UpperArm"]
            shoulder = (poses[f"{side}Shoulder"]
                        @ rig.data.bones[f"{side}Shoulder"].matrix_local.inverted()
                        @ arm.head_local)
            elbow = shoulder + Vector((sign * .073, -.073 * swing_arm, -.286))
            pose(f"{side}UpperArm", aim=elbow)
            wrist = elbow + Vector((sign * .021, -.058 - .050 * swing_arm, -.232))
            pose(f"{side}LowerArm", aim=wrist)
            pose(f"{side}Hand", angles=(.026 * swing_arm, 0, 0))

        scene.frame_set(sample + 1)
        for foot, loop in planted_feet:
            position = rig.pose.bones[foot].head.copy()
            if walking:
                position.y -= phase * STRIDE_METERS
            planted_samples.setdefault((foot, loop), []).append(position)
        if sample == 0:
            first_pose = {bone.name: bone.matrix.copy() for bone in rig.pose.bones}
        if sample == length:
            loop_error = max(abs(value - rest_value) for bone in rig.pose.bones
                             for row, rest_row in zip(bone.matrix, first_pose[bone.name])
                             for value, rest_value in zip(row, rest_row))

    drift = max(((point - values[0]).length for values in planted_samples.values() for point in values), default=0.0)
    if drift > .001 or loop_error > .001:
        raise ValueError(f"{name}: stance drift {drift:.5f} m, loop difference {loop_error:.5f}")
    scene.frame_set(1)
    return {"clip": name, "frames": length + 1, "seconds": length / FPS,
            "maxLegExtensionRatio": extension_max, "stanceDriftMeters": drift,
            "loopMatrixDifference": loop_error}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True, type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    args.out.mkdir(parents=True, exist_ok=True)
    rig = build_rig()
    reports = []
    clips = (
        ("DepotGuardIdle", IDLE_FRAMES, "idle"),
        ("DepotGuardLook", LOOK_FRAMES, "look"),
        ("DepotGuardWalk", WALK_FRAMES, "walk"),
    )
    for name, length, movement in clips:
        reports.append(animate(rig, name, length, movement))
        bpy.ops.export_scene.fbx(
            filepath=str(args.out / f"{name}.fbx"), use_selection=True, object_types={"ARMATURE"},
            axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
            bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False, bake_anim_simplify_factor=0.0,
        )
    reports[-1]["referenceWalkSpeedMetersPerSecond"] = STRIDE_METERS * FPS / WALK_FRAMES
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = WALK_FRAMES + 1
    bpy.ops.wm.save_as_mainfile(filepath=str(args.out / "DepotGuardMotion.blend"))
    (args.out / "DepotGuardMotion.json").write_text(json.dumps(reports, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
