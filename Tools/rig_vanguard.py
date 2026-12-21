"""Add a lightweight Unity-humanoid armature and automatic skin weights to an operator FBX."""

import argparse
from pathlib import Path
import sys
import bpy
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_SOURCE = ROOT / "Assets/Art/Characters/RawModels/Vanguard/Vanguard_Hunyuan3D-2mini_review_30k.fbx"
DEFAULT_OUTPUT = ROOT / "Assets/Art/Characters/Rigged/Vanguard_animated.fbx"


def parse_args():
    raw = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--input", type=Path, default=DEFAULT_SOURCE)
    p.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    p.add_argument("--name", default="Vanguard")
    p.add_argument("--height", type=float, default=1.90)
    p.add_argument("--feet-pivot", action="store_true", help="Shift armature so feet sit at Z=0")
    return p.parse_args(raw)


args = parse_args()
SOURCE = args.input.resolve()
OUTPUT = args.output.resolve()
OP_NAME = args.name
SCALE_H = args.height / 1.90
Z_OFFSET = 0.96 if args.feet_pivot else 0.0

def pt(x, y, z):
    return (x * SCALE_H, y * SCALE_H, (z + Z_OFFSET) * SCALE_H)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(SOURCE))
mesh = max((obj for obj in bpy.context.scene.objects if obj.type == "MESH"), key=lambda obj: len(obj.data.vertices))
for obj in list(bpy.context.scene.objects):
    if obj != mesh:
        bpy.data.objects.remove(obj, do_unlink=True)

armature_data = bpy.data.armatures.new(f"{OP_NAME}_Humanoid")
armature = bpy.data.objects.new(f"{OP_NAME}_Humanoid", armature_data)
bpy.context.collection.objects.link(armature)
bpy.context.view_layer.objects.active = armature
armature.select_set(True)
mesh.select_set(False)
bpy.ops.object.mode_set(mode="EDIT")
bones = {}

def bone(name, head, tail, parent=None, connected=False):
    item = armature_data.edit_bones.new(name)
    item.head, item.tail = head, tail
    if parent:
        item.parent = bones[parent]
        item.use_connect = connected
    bones[name] = item

bone("Hips", pt(0, 0, -0.10), pt(0, 0, 0.12))
bone("Spine", pt(0, 0, 0.12), pt(0, 0, 0.32), "Hips", True)
bone("Spine1", pt(0, 0, 0.32), pt(0, 0, 0.50), "Spine", True)
bone("Neck", pt(0, 0, 0.50), pt(0, 0, 0.68), "Spine1", True)
bone("Head", pt(0, 0, 0.68), pt(0, 0, 0.94), "Neck", True)

for side, sign in (("Left", -1), ("Right", 1)):
    shoulder = pt(sign * 0.08, 0, 0.45)
    upper = pt(sign * 0.23, 0, 0.43)
    elbow = pt(sign * 0.48, 0, 0.36)
    wrist = pt(sign * 0.68, 0, 0.30)
    bone(side + "Shoulder", pt(0, 0, 0.47), shoulder, "Spine1")
    bone(side + "Arm", shoulder, upper, side + "Shoulder", True)
    bone(side + "ForeArm", upper, elbow, side + "Arm", True)
    bone(side + "Hand", elbow, wrist, side + "ForeArm", True)
    bone(side + "UpLeg", pt(sign * 0.09, 0, -0.08), pt(sign * 0.12, 0, -0.52), "Hips")
    bone(side + "Leg", pt(sign * 0.12, 0, -0.52), pt(sign * 0.11, 0, -0.88), side + "UpLeg", True)
    bone(side + "Foot", pt(sign * 0.11, 0, -0.88), pt(sign * 0.11, -0.16, -0.96), side + "Leg", True)
    bone(side + "ToeBase", pt(sign * 0.11, -0.16, -0.96), pt(sign * 0.11, -0.25, -0.96), side + "Foot", True)

bpy.ops.object.mode_set(mode="OBJECT")
mesh.data.name = f"{OP_NAME}_SkinnedMesh"
for polygon in mesh.data.polygons:
    polygon.use_smooth = True

bpy.ops.object.select_all(action="DESELECT")
mesh.select_set(True)
armature.select_set(True)
bpy.context.view_layer.objects.active = armature
bpy.ops.object.parent_set(type="ARMATURE_AUTO")

missing_groups = [item.name for item in armature_data.bones if mesh.vertex_groups.get(item.name) is None]
assigned = sum(1 for vertex in mesh.data.vertices if vertex.groups)
if assigned != len(mesh.data.vertices):
    # Hunyuan's dense closed shells can defeat Blender's heat solver. Use normalized
    # four-bone distance weights in that case; this remains a real, deformable skin.
    for modifier in list(mesh.modifiers):
        mesh.modifiers.remove(modifier)
    mesh.parent = None
    mesh.vertex_groups.clear()
    points = np.asarray([tuple(mesh.matrix_world @ vertex.co) for vertex in mesh.data.vertices], dtype=np.float64)
    deform_bones = [item for item in armature_data.bones if item.use_deform]
    scores = np.zeros((len(points), len(deform_bones)), dtype=np.float64)
    for column, item in enumerate(deform_bones):
        head = np.asarray(tuple(armature.matrix_world @ item.head_local), dtype=np.float64)
        tail = np.asarray(tuple(armature.matrix_world @ item.tail_local), dtype=np.float64)
        segment = tail - head
        length_sq = float(np.dot(segment, segment))
        projection = np.clip(((points - head) @ segment) / max(length_sq, 1e-8), 0.0, 1.0)
        delta = points - (head + projection[:, None] * segment)
        radius = 0.24 if any(part in item.name for part in ("Arm", "Leg", "Foot", "Hand")) else 0.30
        scores[:, column] = np.exp(-np.einsum("ij,ij->i", delta, delta) / (radius * radius))
    strongest = np.argpartition(scores, -4, axis=1)[:, -4:]
    chosen = np.take_along_axis(scores, strongest, axis=1)
    chosen /= np.maximum(chosen.sum(axis=1, keepdims=True), 1e-12)
    for column, item in enumerate(deform_bones):
        group = mesh.vertex_groups.new(name=item.name)
        vertex_indices, influence_indices = np.where(strongest == column)
        if len(vertex_indices):
            vertex_weights = chosen[vertex_indices, influence_indices]
            quantized = np.round(vertex_weights, 3)
            for weight in np.unique(quantized):
                bucket = vertex_indices[quantized == weight]
                if weight > 0.0:
                    group.add(bucket.tolist(), float(weight), "REPLACE")
    armature_modifier = mesh.modifiers.new(f"{OP_NAME}_Armature", "ARMATURE")
    armature_modifier.object = armature
    mesh.parent = armature
    assigned = sum(1 for vertex in mesh.data.vertices if vertex.groups)
    if assigned != len(mesh.data.vertices):
        raise RuntimeError(f"Only {assigned}/{len(mesh.data.vertices)} vertices received fallback skin weights")

scene = bpy.context.scene
scene.render.fps = 30
armature.animation_data_create()

def create_cycle(name, frames, pose_at_frame):
    action = bpy.data.actions.new(name=name)
    armature.animation_data.action = action
    for frame in frames:
        scene.frame_set(frame)
        for bone_name, euler in pose_at_frame(frame).items():
            pose_bone = armature.pose.bones.get(bone_name)
            pose_bone.rotation_mode = "XYZ"
            pose_bone.rotation_euler = euler
            pose_bone.keyframe_insert(data_path="rotation_euler", frame=frame, group=bone_name)
    action.use_fake_user = True
    scene.frame_set(frames[0])

create_cycle(
    "Idle",
    (1, 8, 16, 24, 31),
    lambda frame: {
        "Spine": (0.012 * np.sin(frame * np.pi / 15), 0, 0),
        "Spine1": (0.009 * np.sin(frame * np.pi / 15), 0, 0),
        "Head": (-0.004 * np.sin(frame * np.pi / 15), 0, 0),
    },
)

def walk_pose(frame):
    phase = (frame - 1) / 24.0 * 2 * np.pi
    swing = 0.34 * np.sin(phase)
    knee = 0.25 * max(0.0, -np.sin(phase))
    return {
        "LeftUpLeg": (swing, 0, 0), "RightUpLeg": (-swing, 0, 0),
        "LeftLeg": (knee, 0, 0), "RightLeg": (0.25 * max(0.0, np.sin(phase)), 0, 0),
        "LeftArm": (-swing * 0.65, 0, 0), "RightArm": (swing * 0.65, 0, 0),
        "LeftForeArm": (-0.16, 0, 0), "RightForeArm": (-0.16, 0, 0),
        "Spine": (0.02 * np.sin(2 * phase), 0, 0),
        "Hips": (0, 0, 0.025 * np.sin(phase)),
    }

create_cycle("Walk", (1, 7, 13, 19, 25), walk_pose)
if missing_groups:
    print("Bones without a vertex group:", missing_groups)

OUTPUT.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
armature.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = armature
bpy.ops.export_scene.fbx(
    filepath=str(OUTPUT), use_selection=True, object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
    armature_nodetype="NULL", bake_anim=True, bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, apply_unit_scale=True,
    axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_mesh_modifiers=True,
)
print(f"Rigged {OP_NAME}: {OUTPUT}; vertices={len(mesh.data.vertices)}; faces={len(mesh.data.polygons)}; weighted={assigned}")
