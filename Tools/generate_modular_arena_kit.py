import argparse
import math
import os
import re
import sys
from datetime import datetime

import bpy
import bmesh


OUTPUT_DIR = os.path.abspath(os.path.join(
    os.path.dirname(__file__), "..", "Assets", "Art", "Environment", "Models"
))
ASSET_FILENAMES = (
    "env_wall_panel_4m.fbx",
    "env_pillar_structural.fbx",
    "env_catwalk_4m.fbx",
    "env_cover_barrier.fbx",
    "env_cargo_container.fbx",
)


def resolve_output_dir(argv=None):
    """Return a fresh output directory, keeping rerolls separate from source models."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--reroll",
        action="store_true",
        help="write this generated set under Models/_rerolls instead of the source folder",
    )
    parser.add_argument(
        "--run-id",
        help="optional safe folder name for a reroll (defaults to the current timestamp)",
    )
    args = parser.parse_args(argv)

    if args.run_id and not args.reroll:
        parser.error("--run-id requires --reroll")

    if args.reroll:
        run_id = args.run_id or datetime.now().strftime("%Y%m%d_%H%M%S")
        if not re.fullmatch(r"[A-Za-z0-9_-]+", run_id):
            parser.error("--run-id may contain only letters, numbers, underscores, and hyphens")
        output_dir = os.path.join(OUTPUT_DIR, "_rerolls", run_id)
    else:
        output_dir = OUTPUT_DIR

    os.makedirs(output_dir, exist_ok=True)
    existing = [
        os.path.join(output_dir, filename)
        for filename in ASSET_FILENAMES
        if os.path.exists(os.path.join(output_dir, filename))
    ]
    if existing:
        raise FileExistsError(
            "Refusing to overwrite existing generated assets: " + ", ".join(existing)
        )
    return output_dir


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def finalize_and_export(obj, filename, output_dir):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)

    # Smart UV unwrap
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")

    # Apply transforms
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    out_path = os.path.join(output_dir, filename)
    if os.path.exists(out_path):
        raise FileExistsError(f"Refusing to overwrite existing generated asset: {out_path}")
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
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    evaluated_mesh = evaluated.to_mesh()
    try:
        evaluated_mesh.calc_loop_triangles()
        tri_count = len(evaluated_mesh.loop_triangles)
    finally:
        evaluated.to_mesh_clear()
    print(f"[ModularKit] Exported {filename}: {tri_count} tris -> {out_path}")


def add_box(bm, center, size):
    res = bmesh.ops.create_cube(bm, size=1.0)
    for v in res["verts"]:
        v.co.x = v.co.x * size[0] + center[0]
        v.co.y = v.co.y * size[1] + center[1]
        v.co.z = v.co.z * size[2] + center[2]


def build_mesh(name, boxes):
    clear_scene()
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    for center, size in boxes:
        add_box(bm, center, size)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    bev = obj.modifiers.new(name="Bevel", type="BEVEL")
    bev.width = 0.025
    bev.segments = 2
    bev.limit_method = "ANGLE"
    return obj


def main(argv=None):
    output_dir = resolve_output_dir(argv)

    # 1. env_wall_panel_4m (4m wide x 4m tall x 0.55m thick, pilasters, horizontal ribs, conduit)
    wall_boxes = [
        ((0.0, 0.0, 2.0), (4.0, 0.42, 4.0)),
        ((-1.8, 0.0, 2.0), (0.38, 0.58, 4.0)),
        ((1.8, 0.0, 2.0), (0.38, 0.58, 4.0)),
        ((0.0, 0.0, 0.22), (4.0, 0.56, 0.44)),
        ((0.0, 0.0, 3.78), (4.0, 0.56, 0.44)),
        ((0.0, 0.0, 2.0), (3.3, 0.50, 0.22)),
        ((-0.85, 0.26, 2.0), (0.14, 0.08, 3.2)),
        ((0.85, 0.26, 2.0), (0.14, 0.08, 3.2)),
        ((0.0, -0.26, 2.0), (0.14, 0.08, 3.2)),
    ]
    finalize_and_export(build_mesh("env_wall_panel_4m", wall_boxes), "env_wall_panel_4m.fbx", output_dir)

    # 2. env_pillar_structural (1.4m x 8m x 1.4m with base/cap collars & vertical flanges)
    pillar_boxes = [
        ((0.0, 0.0, 4.0), (0.95, 0.95, 8.0)),
        ((0.0, 0.0, 0.35), (1.45, 1.45, 0.7)),
        ((0.0, 0.0, 0.85), (1.22, 1.22, 0.3)),
        ((0.0, 0.0, 7.65), (1.45, 1.45, 0.7)),
        ((0.0, 0.0, 7.15), (1.22, 1.22, 0.3)),
        ((0.0, 0.0, 4.0), (1.18, 0.24, 6.4)),
        ((0.0, 0.0, 4.0), (0.24, 1.18, 6.4)),
    ]
    finalize_and_export(build_mesh("env_pillar_structural", pillar_boxes), "env_pillar_structural.fbx", output_dir)

    # 3. env_catwalk_4m (4m x 3m deck with steel grating ribs & safety rails)
    catwalk_boxes = [
        ((0.0, 0.0, 0.14), (4.0, 3.0, 0.24)),
        ((0.0, 1.45, 0.72), (4.0, 0.07, 0.07)),
        ((0.0, 1.45, 1.15), (4.0, 0.07, 0.07)),
        ((0.0, -1.45, 0.72), (4.0, 0.07, 0.07)),
        ((0.0, -1.45, 1.15), (4.0, 0.07, 0.07)),
    ]
    for i in range(-3, 4):
        x = i * 0.62
        catwalk_boxes.append(((x, 0.0, 0.02), (0.12, 3.05, 0.16)))
        if i % 2 == 0:
            catwalk_boxes.append(((x, 1.45, 0.68), (0.07, 0.07, 0.96)))
            catwalk_boxes.append(((x, -1.45, 0.68), (0.07, 0.07, 0.96)))
    finalize_and_export(build_mesh("env_catwalk_4m", catwalk_boxes), "env_catwalk_4m.fbx", output_dir)

    # 4. env_cover_barrier (3m x 1.3m x 0.85m Jersey-style ballistic barrier with ribs)
    barrier_boxes = [
        ((0.0, 0.0, 0.16), (3.0, 0.88, 0.32)),
        ((0.0, 0.0, 0.55), (2.92, 0.64, 0.48)),
        ((0.0, 0.0, 1.0), (2.82, 0.44, 0.44)),
        ((-1.25, 0.0, 0.65), (0.28, 0.78, 1.15)),
        ((1.25, 0.0, 0.65), (0.28, 0.78, 1.15)),
        ((0.0, 0.0, 0.65), (0.24, 0.72, 1.1)),
    ]
    finalize_and_export(build_mesh("env_cover_barrier", barrier_boxes), "env_cover_barrier.fbx", output_dir)

    # 5. env_cargo_container (6m x 3m x 2.6m corrugated industrial container)
    container_boxes = [
        ((0.0, 0.0, 1.5), (5.92, 2.52, 2.92)),
        ((-2.9, 0.0, 1.5), (0.22, 2.74, 3.0)),
        ((2.9, 0.0, 1.5), (0.22, 2.74, 3.0)),
        ((0.0, 0.0, 0.12), (6.08, 2.74, 0.24)),
        ((0.0, 0.0, 2.88), (6.08, 2.74, 0.24)),
    ]
    for i in range(-5, 6):
        container_boxes.append(((i * 0.48, 0.0, 1.5), (0.14, 2.64, 2.45)))
    finalize_and_export(build_mesh("env_cargo_container", container_boxes), "env_cargo_container.fbx", output_dir)


if __name__ == "__main__":
    blender_args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    main(blender_args)
