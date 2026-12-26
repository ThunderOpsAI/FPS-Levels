"""Build first-person arms (fp_arms.fbx) from Mixamo fp_arms_source.fbx.

Steps:
1. Verify forearm, hand, and finger bones exist (abort if missing).
2. Keep only forearm + hand + finger geometry by vertex weight.
3. Cap open elbow boundary loops.
4. Ensure total triangle count <= 12,000.
5. Remove unused bones from Armature (keep 44 forearm/hand/finger bones).
6. Generate 2048x2048 graphite/titanium + cool-cyan trim textures (_BaseMap, _Mask, _Normal)
   and assign material M_fp_arms.
7. Export fp_arms.fbx with ASSET_SPEC.md FBX settings.
8. Render open-hand pose and fist pose to _review/ for Gate 1 visual review.
"""

import json
import math
import os
import bmesh
import bpy
from mathutils import Euler, Vector
import numpy as np

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC_FBX = os.path.join(REPO_ROOT, "Assets", "Art", "Characters", "FPArms", "RawModels", "fp_arms_source.fbx")
OUT_DIR = os.path.join(REPO_ROOT, "Assets", "Art", "Characters", "FPArms")
REVIEW_DIR = os.path.join(OUT_DIR, "_review")
OUT_FBX = os.path.join(OUT_DIR, "fp_arms.fbx")
REPORT_JSON = os.path.join(REVIEW_DIR, "fp_arms_report.json")

MAX_TRIS = 12000
TEX_SIZE = 2048
WEIGHT_THRESHOLD = 0.35

SIDES = ("Left", "Right")
FINGER_NAMES = ("Thumb", "Index", "Middle", "Ring", "Pinky")


def build_keep_bones():
    bones = []
    for side in SIDES:
        bones.append(f"mixamorig:{side}ForeArm")
        bones.append(f"mixamorig:{side}Hand")
        for fn in FINGER_NAMES:
            for i in (1, 2, 3, 4):
                bones.append(f"mixamorig:{side}Hand{fn}{i}")
    return bones


KEEP_BONES = build_keep_bones()
KEEP_BONES_SET = set(KEEP_BONES)


def _save_rgb_png(arr_u8, path):
    """Save an (H, W, 3) uint8 numpy array as PNG using Blender's built-in image writer."""
    h, w, _ = arr_u8.shape
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[..., :3] = arr_u8.astype(np.float32) / 255.0
    img = bpy.data.images.new(os.path.basename(path), width=w, height=h, alpha=False)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def generate_textures(out_dir):
    """Create 2048x2048 graphite/titanium BaseMap, cool-cyan Mask, and tangent Normal map."""
    base_path = os.path.join(out_dir, "fp_arms_BaseMap.png")
    mask_path = os.path.join(out_dir, "fp_arms_Mask.png")
    norm_path = os.path.join(out_dir, "fp_arms_Normal.png")

    rng = np.random.default_rng(42)
    noise = rng.normal(0.0, 4.0, (TEX_SIZE, TEX_SIZE)).astype(np.float32)

    base = np.zeros((TEX_SIZE, TEX_SIZE, 3), dtype=np.float32)
    # Dark graphite polymer RGB ~(46, 50, 56)
    base[..., 0] = 46.0 + noise
    base[..., 1] = 50.0 + noise
    base[..., 2] = 56.0 + noise

    # Titanium armored knuckle/cuff bands
    yy, xx = np.mgrid[0:TEX_SIZE, 0:TEX_SIZE]
    ti_band = ((yy % 512) > 360) & ((yy % 512) < 460)
    base[ti_band, 0] = 88.0 + noise[ti_band] * 0.7
    base[ti_band, 1] = 94.0 + noise[ti_band] * 0.7
    base[ti_band, 2] = 104.0 + noise[ti_band] * 0.7

    # Subtle micro-hex weave pattern
    hex_mask = (((xx // 8) + (yy // 8)) % 2 == 0) & (~ti_band)
    base[hex_mask] -= 4.0

    # Cool-cyan accent trim lines
    cyan_line = (
        (((yy % 512) >= 354) & ((yy % 512) <= 360))
        | (((yy % 512) >= 460) & ((yy % 512) <= 466))
    )
    base[cyan_line, 0] = 30.0
    base[cyan_line, 1] = 215.0
    base[cyan_line, 2] = 245.0

    # Panel seam lines
    seam_rows = (128, 256, 354, 466, 640, 768, 896, 1024, 1280, 1536, 1792)
    for y_seam in seam_rows:
        base[max(0, y_seam - 1):min(TEX_SIZE, y_seam + 2), :] = (22.0, 24.0, 28.0)

    _save_rgb_png(np.clip(base, 0, 255).astype(np.uint8), base_path)

    # Mask: R = accent/cyan trim, G = panel lines, B = vents
    mask = np.zeros((TEX_SIZE, TEX_SIZE, 3), dtype=np.uint8)
    mask[cyan_line, 0] = 255
    for y_seam in seam_rows:
        mask[max(0, y_seam - 2):min(TEX_SIZE, y_seam + 2), :, 1] = 220
    for vx in range(64, TEX_SIZE, 256):
        mask[120:134, vx:vx + 96, 2] = 200
        mask[1140:1154, vx:vx + 96, 2] = 200
    _save_rgb_png(mask, mask_path)

    # Tangent-space normal map from height (seams recessed, titanium plates raised)
    height = np.zeros((TEX_SIZE, TEX_SIZE), dtype=np.float32)
    height[ti_band] = 0.65
    height[hex_mask] = -0.08
    for y_seam in seam_rows:
        height[max(0, y_seam - 2):min(TEX_SIZE, y_seam + 2), :] = -0.8
    dy, dx = np.gradient(height * 3.0)
    nx = -dx
    ny = dy
    nz = np.ones_like(nx)
    norm_len = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-8
    normal = np.stack([
        (nx / norm_len) * 0.5 + 0.5,
        (ny / norm_len) * 0.5 + 0.5,
        (nz / norm_len) * 0.5 + 0.5,
    ], axis=-1)
    _save_rgb_png(np.clip(normal * 255.0, 0, 255).astype(np.uint8), norm_path)

    return base_path, mask_path, norm_path


def count_tris_and_nonmanifold(mesh_obj):
    bm = bmesh.new()
    bm.from_mesh(mesh_obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    tris = len(bm.faces)
    non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    return tris, non_manifold


def setup_render_scene(mesh_obj, arm_obj):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = "PNG"

    # Neutral dark studio world
    world = bpy.data.worlds.new("FPStudio")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.04, 0.05, 0.07, 1.0)
        bg.inputs[1].default_value = 1.0

    # Key, fill, rim lights
    def add_light(name, loc, energy, color, size=1.2):
        ldata = bpy.data.lights.new(name, type="AREA")
        ldata.energy = energy
        ldata.color = color
        ldata.size = size
        lobj = bpy.data.objects.new(name, ldata)
        scene.collection.objects.link(lobj)
        lobj.location = loc
        direction = Vector((0, 0, 1.35)) - lobj.location
        lobj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    add_light("Key", (0.8, -1.4, 2.0), 120.0, (0.95, 0.97, 1.0), 1.4)
    add_light("Fill", (-1.0, -1.2, 1.5), 55.0, (0.75, 0.88, 1.0), 1.8)
    add_light("Rim", (0.0, 1.3, 1.9), 80.0, (0.4, 0.9, 1.0), 1.2)

    # Camera framed on both hands/forearms
    cdata = bpy.data.cameras.new("ReviewCam")
    cdata.lens = 50.0
    cam = bpy.data.objects.new("ReviewCam", cdata)
    scene.collection.objects.link(cam)
    scene.camera = cam
    return cam


def frame_camera_to_mesh(cam, mesh_obj):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_obj = mesh_obj.evaluated_get(depsgraph)
    corners = [eval_obj.matrix_world @ Vector(c) for c in eval_obj.bound_box]
    xs = [c.x for c in corners]
    ys = [c.y for c in corners]
    zs = [c.z for c in corners]
    center = Vector(((min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5))
    width = max(xs) - min(xs)
    depth = max(ys) - min(ys)
    height = max(zs) - min(zs)
    print(f"FP_ARMS_BBOX: size=({width:.3f}, {depth:.3f}, {height:.3f}) center=({center.x:.3f}, {center.y:.3f}, {center.z:.3f})")
    span = max(width, height, 0.35)
    cam.location = center + Vector((0.0, -span * 1.55, span * 0.25))
    direction = center - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def frame_camera_to_hand(cam, arm_obj, side="Right"):
    bpy.context.view_layer.update()
    pb_hand = arm_obj.pose.bones.get(f"mixamorig:{side}Hand")
    pb_mid = arm_obj.pose.bones.get(f"mixamorig:{side}HandMiddle3")
    if not pb_hand or not pb_mid:
        return
    p_hand = arm_obj.matrix_world @ pb_hand.head
    p_mid = arm_obj.matrix_world @ pb_mid.head
    target = (p_hand + p_mid) * 0.5
    # View from front-above-slightly-outward so curled vs open fingers are unmistakably visible
    offset = Vector((0.0, -0.34, 0.22))
    cam.location = target + offset
    direction = target - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def set_fist_pose(arm_obj, curled: bool):
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "XYZ"
        if not curled:
            pb.rotation_euler = Euler((0.0, 0.0, 0.0), "XYZ")
            continue
        name = pb.name
        if any(f in name for f in ("Index", "Middle", "Ring", "Pinky")) and not name.endswith("4"):
            angle = math.radians(72.0) if name.endswith("1") else math.radians(85.0)
            pb.rotation_euler = Euler((angle, 0.0, 0.0), "XYZ")
        elif "Thumb" in name and not name.endswith("4"):
            if name.endswith("1"):
                pb.rotation_euler = Euler((math.radians(30.0), 0.0, math.radians(-25.0 if "Left" in name else 25.0)), "XYZ")
            else:
                pb.rotation_euler = Euler((math.radians(55.0), 0.0, 0.0), "XYZ")
        else:
            pb.rotation_euler = Euler((0.0, 0.0, 0.0), "XYZ")
    bpy.context.view_layer.update()
    bpy.ops.object.mode_set(mode="OBJECT")


def main():
    os.makedirs(REVIEW_DIR, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC_FBX)

    arm_obj = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    mesh_obj = next((o for o in bpy.data.objects if o.type == "MESH"), None)
    if not arm_obj or not mesh_obj:
        raise RuntimeError("Source FBX missing Armature or Mesh")

    existing_bones = {b.name for b in arm_obj.data.bones}
    missing = [b for b in KEEP_BONES if b not in existing_bones]
    if missing:
        raise RuntimeError(f"Missing required forearm/hand/finger bones: {missing}")

    # Build vertex-group lookup for kept bones
    keep_vg_indices = {vg.index for vg in mesh_obj.vertex_groups if vg.name in KEEP_BONES_SET}
    keep_verts = set()
    for v in mesh_obj.data.vertices:
        wsum = sum(g.weight for g in v.groups if g.group in keep_vg_indices)
        if wsum >= WEIGHT_THRESHOLD:
            keep_verts.add(v.index)

    # Remove all non-arm/hand vertices via bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh_obj.data)
    bm.verts.ensure_lookup_table()
    to_del = [v for v in bm.verts if v.index not in keep_verts]
    bmesh.ops.delete(bm, geom=to_del, context="VERTS")

    # Cap open elbow boundary loops
    boundary_edges = [e for e in bm.edges if e.is_boundary]
    if boundary_edges:
        bmesh.ops.holes_fill(bm, edges=boundary_edges, sides=0)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    # Triangulate for accurate budget check
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(mesh_obj.data)
    bm.free()
    mesh_obj.data.update()

    # Remove unused vertex groups
    for vg in list(mesh_obj.vertex_groups):
        if vg.name not in KEEP_BONES_SET:
            mesh_obj.vertex_groups.remove(vg)

    # Decimate if over budget
    tris_before, _ = count_tris_and_nonmanifold(mesh_obj)
    if tris_before > MAX_TRIS:
        ratio = MAX_TRIS / float(tris_before)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.context.view_layer.objects.active = mesh_obj
        mod = mesh_obj.modifiers.new("BudgetDecimate", type="DECIMATE")
        mod.ratio = min(0.99, ratio * 0.96)
        bpy.ops.object.modifier_apply(modifier=mod.name)

    # Clean Armature: unparent ForeArm roots and remove all non-kept bones
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    ebones = arm_obj.data.edit_bones
    for root_name in ("mixamorig:LeftForeArm", "mixamorig:RightForeArm"):
        if root_name in ebones:
            ebones[root_name].parent = None
    for eb in list(ebones):
        if eb.name not in KEEP_BONES_SET:
            ebones.remove(eb)
    bpy.ops.object.mode_set(mode="OBJECT")

    # Replace materials with M_fp_arms (graphite/titanium + cyan trim, 2048 textures)
    base_path, mask_path, norm_path = generate_textures(OUT_DIR)
    mat = bpy.data.materials.new("M_fp_arms")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out_node = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.65
    bsdf.inputs["Roughness"].default_value = 0.38
    nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

    tex_base = nt.nodes.new("ShaderNodeTexImage")
    tex_base.image = bpy.data.images.load(base_path)
    nt.links.new(tex_base.outputs["Color"], bsdf.inputs["Base Color"])

    tex_norm = nt.nodes.new("ShaderNodeTexImage")
    tex_norm.image = bpy.data.images.load(norm_path)
    tex_norm.image.colorspace_settings.name = "Non-Color"
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nmap.inputs["Strength"].default_value = 0.8
    nt.links.new(tex_norm.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    mesh_obj.data.materials.clear()
    mesh_obj.data.materials.append(mat)
    mesh_obj.name = "fp_arms"

    # Re-verify geometry stats
    tris_final, non_manifold = count_tris_and_nonmanifold(mesh_obj)

    # Clear selection & export FBX (open-hand rest pose)
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=True,
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_scale_options="FBX_SCALE_ALL",
        add_leaf_bones=False,
        bake_anim=False,
    )

    # Render close-up open-hand pose and fist pose on the right hand + wide shot of both arms
    cam = setup_render_scene(mesh_obj, arm_obj)
    set_fist_pose(arm_obj, curled=False)
    frame_camera_to_hand(cam, arm_obj, "Right")
    open_png = os.path.join(REVIEW_DIR, "fp_arms_open_pose.png")
    bpy.context.scene.render.filepath = open_png
    bpy.ops.render.render(write_still=True)

    set_fist_pose(arm_obj, curled=True)
    frame_camera_to_hand(cam, arm_obj, "Right")
    fist_png = os.path.join(REVIEW_DIR, "fp_arms_fist_pose.png")
    bpy.context.scene.render.filepath = fist_png
    bpy.ops.render.render(write_still=True)

    set_fist_pose(arm_obj, curled=False)
    frame_camera_to_mesh(cam, mesh_obj)
    wide_png = os.path.join(REVIEW_DIR, "fp_arms_both_wide.png")
    bpy.context.scene.render.filepath = wide_png
    bpy.ops.render.render(write_still=True)

    report = {
        "source": SRC_FBX,
        "output_fbx": OUT_FBX,
        "tris_before_decimate": tris_before,
        "tris_final": tris_final,
        "non_manifold_edges": non_manifold,
        "bone_count": len(arm_obj.data.bones),
        "bones": [b.name for b in arm_obj.data.bones],
        "textures": [base_path, mask_path, norm_path],
        "renders": [open_png, fist_png],
    }
    with open(REPORT_JSON, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    print("FP_ARMS_DONE", json.dumps({k: report[k] for k in ("tris_before_decimate", "tris_final", "non_manifold_edges", "bone_count")}))


if __name__ == "__main__":
    main()
