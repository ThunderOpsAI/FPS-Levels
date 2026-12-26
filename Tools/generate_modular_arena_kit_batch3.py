"""Generate Batch 3 modular arena & traversal FBX assets and review contact sheets in Blender."""

import argparse
import math
import os
import re
import sys
from datetime import datetime

import bmesh
import bpy
from mathutils import Matrix, Vector

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUTPUT_DIR = os.path.join(REPO_ROOT, "Assets", "Art", "Environment", "Models")
REVIEW_DIR = os.path.join(REPO_ROOT, "Assets", "Art", "Environment", "_review")

ASSET_FILENAMES = (
    "trv_tether_anchor.fbx",
    "env_blast_door.fbx",
    "env_ramp_stairs_ladder.fbx",
    "env_floor_roof_deck.fbx",
    "env_railing_parapet.fbx",
    "trv_zipline_kit.fbx",
)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def add_box(bm, center, size, rot_x=0.0, rot_y=0.0, rot_z=0.0):
    res = bmesh.ops.create_cube(bm, size=1.0)
    rot = Matrix.Identity(4)
    if rot_x:
        rot = rot @ Matrix.Rotation(rot_x, 4, "X")
    if rot_y:
        rot = rot @ Matrix.Rotation(rot_y, 4, "Y")
    if rot_z:
        rot = rot @ Matrix.Rotation(rot_z, 4, "Z")
    for v in res["verts"]:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        p = rot @ p
        v.co = p + Vector(center)


def add_cylinder(bm, center, radius, depth, segments=16, rot_x=0.0, rot_y=0.0, rot_z=0.0):
    res = bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segments,
        radius1=radius,
        radius2=radius,
        depth=depth,
    )
    rot = Matrix.Identity(4)
    if rot_x:
        rot = rot @ Matrix.Rotation(rot_x, 4, "X")
    if rot_y:
        rot = rot @ Matrix.Rotation(rot_y, 4, "Y")
    if rot_z:
        rot = rot @ Matrix.Rotation(rot_z, 4, "Z")
    for v in res["verts"]:
        p = rot @ v.co
        v.co = p + Vector(center)


def check_manifold_and_tris(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()

    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    evaluated_mesh = evaluated.to_mesh()
    try:
        evaluated_mesh.calc_loop_triangles()
        tri_count = len(evaluated_mesh.loop_triangles)
    finally:
        evaluated.to_mesh_clear()
    return tri_count, non_manifold


def setup_material(obj):
    mat = bpy.data.materials.new(name="M_ArenaModular_Preview")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (0.14, 0.16, 0.19, 1.0)
        bsdf.inputs["Metallic"].default_value = 0.65
        bsdf.inputs["Roughness"].default_value = 0.42
    obj.data.materials.append(mat)


def render_review_sheet(obj, asset_id):
    os.makedirs(REVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 768
    scene.render.image_settings.file_format = "PNG"

    # Compute bounding box center & size
    bbox = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    min_v = Vector((min(p.x for p in bbox), min(p.y for p in bbox), min(p.z for p in bbox)))
    max_v = Vector((max(p.x for p in bbox), max(p.y for p in bbox), max(p.z for p in bbox)))
    center = (min_v + max_v) * 0.5
    diag = (max_v - min_v).length
    dist = max(diag * 1.45, 1.2)

    cam_data = bpy.data.cameras.new("ReviewCam")
    cam_obj = bpy.data.objects.new("ReviewCam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    cam_pos = center + Vector((dist * 0.72, -dist * 0.72, dist * 0.45))
    cam_obj.location = cam_pos
    direction = center - cam_pos
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    out_png = os.path.join(REVIEW_DIR, f"{asset_id}_review.png")
    scene.render.filepath = out_png
    bpy.ops.render.render(write_still=True)
    return out_png


def finalize_and_export(obj, filename, output_dir):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    setup_material(obj)

    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    tri_count, non_manifold = check_manifold_and_tris(obj)
    if non_manifold != 0:
        raise RuntimeError(f"{filename} has {non_manifold} non-manifold edges!")

    os.makedirs(output_dir, exist_ok=True)
    out_path = os.path.join(output_dir, filename)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
    )

    asset_id = os.path.splitext(filename)[0]
    review_png = render_review_sheet(obj, asset_id)
    print(f"[Batch3] {filename}: {tri_count} tris, {non_manifold} non-manifold -> {out_path} | review: {review_png}")
    return tri_count, non_manifold, out_path, review_png


def build_object(name, build_fn):
    clear_scene()
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    build_fn(bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    return obj


# ---------------------------------------------------------------------------
# 1. trv_tether_anchor (0.60m, pivot at wall back-centre)
# ---------------------------------------------------------------------------
def build_tether_anchor(bm):
    # Base mounting plate (on Blender -Y face = Unity +Z forward)
    add_box(bm, (0.0, -0.025, 0.0), (0.56, 0.05, 0.56))
    add_box(bm, (0.0, -0.06, 0.0), (0.42, 0.04, 0.42))
    # Corner bolt bosses
    for sx in (-0.21, 0.21):
        for sz in (-0.21, 0.21):
            add_cylinder(bm, (sx, -0.055, sz), 0.032, 0.04, segments=8, rot_x=math.radians(90))
    # Central reinforced lug bracket
    add_box(bm, (-0.09, -0.13, 0.0), (0.05, 0.14, 0.22))
    add_box(bm, (0.09, -0.13, 0.0), (0.05, 0.14, 0.22))
    # Crossbar & ring lug
    add_cylinder(bm, (0.0, -0.17, 0.0), 0.028, 0.24, segments=12, rot_y=math.radians(90))
    add_cylinder(bm, (0.0, -0.22, -0.02), 0.09, 0.035, segments=16, rot_x=math.radians(90))
    # Top cyan beacon housing
    add_box(bm, (0.0, -0.07, 0.22), (0.14, 0.06, 0.06))


# ---------------------------------------------------------------------------
# 2. env_blast_door (4.0m wide x 3.2m tall, bottom centre pivot)
# ---------------------------------------------------------------------------
def build_blast_door(bm):
    # Left & right reinforced frame pillars
    add_box(bm, (-1.80, 0.0, 1.60), (0.40, 0.50, 3.20))
    add_box(bm, (1.80, 0.0, 1.60), (0.40, 0.50, 3.20))
    # Top header beam & bottom threshold
    add_box(bm, (0.0, 0.0, 3.00), (4.00, 0.55, 0.40))
    add_box(bm, (0.0, 0.0, 0.08), (4.00, 0.52, 0.16))
    # Dual sliding door leaves
    add_box(bm, (-0.82, 0.0, 1.48), (1.58, 0.22, 2.64))
    add_box(bm, (0.82, 0.0, 1.48), (1.58, 0.22, 2.64))
    # Armor ribs & central locking chevrons
    for sx in (-0.82, 0.82):
        add_box(bm, (sx, -0.13, 2.15), (1.20, 0.05, 0.28))
        add_box(bm, (sx, -0.13, 0.85), (1.20, 0.05, 0.28))
        add_box(bm, (sx, 0.13, 2.15), (1.20, 0.05, 0.28))
        add_box(bm, (sx, 0.13, 0.85), (1.20, 0.05, 0.28))
    # Status beacon bar on header
    add_box(bm, (0.0, -0.29, 3.00), (1.20, 0.04, 0.10))


# ---------------------------------------------------------------------------
# 3. env_ramp_stairs_ladder (3-piece traversal kit, bottom centre pivot)
# ---------------------------------------------------------------------------
def build_ramp_stairs_ladder(bm):
    # Piece A: Ramp (left, x = -2.2)
    add_box(bm, (-2.2, 0.0, 0.80), (1.60, 3.20, 0.16), rot_x=math.radians(26.5))
    add_box(bm, (-2.95, 0.0, 0.88), (0.10, 3.20, 0.24), rot_x=math.radians(26.5))
    add_box(bm, (-1.45, 0.0, 0.88), (0.10, 3.20, 0.24), rot_x=math.radians(26.5))

    # Piece B: Stair flight (center, x = 0.0)
    steps = 10
    for i in range(steps):
        y = -1.35 + i * 0.30
        z = 0.10 + i * 0.20
        add_box(bm, (0.0, y, z), (1.40, 0.32, 0.12))
    # Stair stringers
    add_box(bm, (-0.74, 0.0, 1.00), (0.08, 3.40, 0.22), rot_x=math.radians(33.7))
    add_box(bm, (0.74, 0.0, 1.00), (0.08, 3.40, 0.22), rot_x=math.radians(33.7))

    # Piece C: Vertical ladder (right, x = +2.0)
    add_box(bm, (1.70, 0.0, 1.60), (0.08, 0.10, 3.20))
    add_box(bm, (2.30, 0.0, 1.60), (0.08, 0.10, 3.20))
    for i in range(10):
        z = 0.30 + i * 0.30
        add_cylinder(bm, (2.0, 0.0, z), 0.025, 0.56, segments=8, rot_y=math.radians(90))


# ---------------------------------------------------------------------------
# 4. env_floor_roof_deck (floor panel, roof beam panel, support pillar)
# ---------------------------------------------------------------------------
def build_floor_roof_deck(bm):
    # Floor deck panel (left, x = -2.2)
    add_box(bm, (-2.2, 0.0, 0.10), (2.00, 2.00, 0.20))
    add_box(bm, (-2.2, 0.0, 0.21), (1.70, 1.70, 0.04))

    # Roof beam panel (center, x = 0.2)
    add_box(bm, (0.2, 0.0, 0.12), (2.00, 2.00, 0.24))
    for ry in (-0.65, 0.0, 0.65):
        add_box(bm, (0.2, ry, 0.28), (1.96, 0.18, 0.12))

    # Support pillar (right, x = +2.2)
    add_box(bm, (2.2, 0.0, 0.15), (0.70, 0.70, 0.30))
    add_box(bm, (2.2, 0.0, 1.60), (0.46, 0.46, 2.60))
    add_box(bm, (2.2, 0.0, 3.05), (0.70, 0.70, 0.30))


# ---------------------------------------------------------------------------
# 5. env_railing_parapet (straight, corner, end pieces)
# ---------------------------------------------------------------------------
def build_railing_parapet(bm):
    # Straight 2.0m section (left, x = -1.6)
    for px in (-2.5, -1.6, -0.7):
        add_box(bm, (px, 0.0, 0.55), (0.14, 0.14, 1.10))
        add_box(bm, (px, 0.0, 0.06), (0.22, 0.22, 0.12))
    add_box(bm, (-1.6, 0.0, 1.02), (1.90, 0.10, 0.10))
    add_box(bm, (-1.6, 0.0, 0.62), (1.90, 0.08, 0.08))
    add_box(bm, (-1.6, 0.0, 0.14), (1.90, 0.12, 0.16))

    # 90-degree corner section (center-right, x = 0.8)
    add_box(bm, (0.8, 0.0, 0.55), (0.16, 0.16, 1.10))
    add_box(bm, (1.7, 0.0, 0.55), (0.14, 0.14, 1.10))
    add_box(bm, (0.8, -0.9, 0.55), (0.14, 0.14, 1.10))
    add_box(bm, (1.25, 0.0, 1.02), (0.95, 0.10, 0.10))
    add_box(bm, (1.25, 0.0, 0.62), (0.95, 0.08, 0.08))
    add_box(bm, (0.8, -0.45, 1.02), (0.10, 0.95, 0.10))
    add_box(bm, (0.8, -0.45, 0.62), (0.08, 0.95, 0.08))

    # End parapet cap (far right, x = 2.6)
    add_box(bm, (2.6, 0.0, 0.55), (0.20, 0.20, 1.10))
    add_box(bm, (2.6, 0.0, 0.06), (0.28, 0.28, 0.12))


# ---------------------------------------------------------------------------
# 6. trv_zipline_kit (post and trolley as separate meshes, max 3,000 tris)
# ---------------------------------------------------------------------------
def build_zipline_kit_post_and_trolley():
    clear_scene()
    # Mesh 1: Post (anchored base plate, H-beam column, angled brace, top pulley housing & cable lug)
    bm_post = bmesh.new()
    # Base plate + anchor bolts
    add_box(bm_post, (0.0, 0.0, 0.05), (0.64, 0.64, 0.10))
    for bx in (-0.23, 0.23):
        for by in (-0.23, 0.23):
            add_cylinder(bm_post, (bx, by, 0.12), 0.032, 0.06, segments=8)
    # Main vertical post (2.4 m tall)
    add_box(bm_post, (0.0, 0.0, 1.25), (0.20, 0.22, 2.30))
    # Front/back reinforcing ribs
    add_box(bm_post, (0.0, 0.13, 1.15), (0.10, 0.06, 2.10))
    add_box(bm_post, (0.0, -0.13, 1.15), (0.10, 0.06, 2.10))
    # Angled gusset strut
    add_box(bm_post, (0.0, -0.26, 0.42), (0.10, 0.42, 0.10), rot_x=math.radians(48.0))
    # Top cantilever bracket & cable anchor shroud
    add_box(bm_post, (0.0, -0.16, 2.34), (0.26, 0.56, 0.16))
    add_box(bm_post, (0.0, -0.34, 2.22), (0.20, 0.24, 0.16))
    # Pulley drum (axis along X)
    add_cylinder(bm_post, (0.0, -0.36, 2.22), 0.11, 0.08, segments=16, rot_y=math.radians(90.0))
    # Cable clamp ring
    add_cylinder(bm_post, (0.0, -0.50, 2.22), 0.05, 0.12, segments=12, rot_x=math.radians(90.0))
    bmesh.ops.recalc_face_normals(bm_post, faces=bm_post.faces[:])
    mesh_post = bpy.data.meshes.new("ZiplinePost")
    bm_post.to_mesh(mesh_post)
    bm_post.free()
    obj_post = bpy.data.objects.new("ZiplinePost", mesh_post)
    bpy.context.collection.objects.link(obj_post)

    # Mesh 2: Trolley (separate mesh offset cleanly beside post at x = +0.9m)
    bm_trolley = bmesh.new()
    tx = 0.90
    tz = 1.65
    # Side cheeks
    add_box(bm_trolley, (tx - 0.06, 0.0, tz), (0.03, 0.34, 0.22))
    add_box(bm_trolley, (tx + 0.06, 0.0, tz), (0.03, 0.34, 0.22))
    # Twin cable wheels
    add_cylinder(bm_trolley, (tx, -0.09, tz + 0.05), 0.065, 0.06, segments=16, rot_y=math.radians(90.0))
    add_cylinder(bm_trolley, (tx, 0.09, tz + 0.05), 0.065, 0.06, segments=16, rot_y=math.radians(90.0))
    # Cross bridge & lower carabiner shackle
    add_box(bm_trolley, (tx, 0.0, tz - 0.09), (0.14, 0.22, 0.05))
    add_cylinder(bm_trolley, (tx, 0.0, tz - 0.19), 0.03, 0.16, segments=12)
    # Handlebar grip T-bar
    add_cylinder(bm_trolley, (tx, 0.0, tz - 0.30), 0.025, 0.44, segments=12, rot_y=math.radians(90.0))
    add_cylinder(bm_trolley, (tx - 0.17, 0.0, tz - 0.30), 0.033, 0.13, segments=12, rot_y=math.radians(90.0))
    add_cylinder(bm_trolley, (tx + 0.17, 0.0, tz - 0.30), 0.033, 0.13, segments=12, rot_y=math.radians(90.0))
    bmesh.ops.recalc_face_normals(bm_trolley, faces=bm_trolley.faces[:])
    mesh_trolley = bpy.data.meshes.new("ZiplineTrolley")
    bm_trolley.to_mesh(mesh_trolley)
    bm_trolley.free()
    obj_trolley = bpy.data.objects.new("ZiplineTrolley", mesh_trolley)
    bpy.context.collection.objects.link(obj_trolley)

    return [obj_post, obj_trolley]


def export_zipline_kit(output_dir):
    objs = build_zipline_kit_post_and_trolley()
    total_tris = 0
    total_nm = 0
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objs:
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        setup_material(obj)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        t, nm = check_manifold_and_tris(obj)
        total_tris += t
        total_nm += nm
        print(f"  part {obj.name}: {t} tris, {nm} non-manifold")
    if total_nm != 0:
        raise RuntimeError(f"trv_zipline_kit has {total_nm} non-manifold edges!")
    if total_tris > 3000:
        raise RuntimeError(f"trv_zipline_kit exceeds 3,000 tris budget: {total_tris}")

    os.makedirs(output_dir, exist_ok=True)
    out_path = os.path.join(output_dir, "trv_zipline_kit.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
    )
    # Render combined preview from post
    review_png = render_review_sheet(objs[0], "trv_zipline_kit")
    print(f"[Batch3] trv_zipline_kit.fbx: {total_tris} total tris, {total_nm} non-manifold -> {out_path} | review: {review_png}")


def main():
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--only", default="", help="Optional single asset id to build (e.g. trv_zipline_kit)")
    args = parser.parse_args(argv)

    if args.only == "trv_zipline_kit":
        export_zipline_kit(OUTPUT_DIR)
        return

    builders = [
        ("trv_tether_anchor.fbx", build_tether_anchor),
        ("env_blast_door.fbx", build_blast_door),
        ("env_ramp_stairs_ladder.fbx", build_ramp_stairs_ladder),
        ("env_floor_roof_deck.fbx", build_floor_roof_deck),
        ("env_railing_parapet.fbx", build_railing_parapet),
    ]
    for filename, fn in builders:
        if args.only and os.path.splitext(filename)[0] != args.only:
            continue
        obj = build_object(os.path.splitext(filename)[0], fn)
        finalize_and_export(obj, filename, OUTPUT_DIR)
    if not args.only:
        export_zipline_kit(OUTPUT_DIR)


if __name__ == "__main__":
    main()
