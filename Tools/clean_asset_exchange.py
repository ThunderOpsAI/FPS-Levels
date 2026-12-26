"""Clean raw Hunyuan3D GLB, orient to Unity (+Y forward in Blender -> +Z in Unity), set pivot, add Muzzle empty, and export _unity_exchange.fbx."""

import argparse
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector


def parse_args():
    raw = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--input", required=True, type=Path, help="Raw GLB path")
    p.add_argument("--output", required=True, type=Path, help="Output _unity_exchange.fbx path")
    p.add_argument("--size", required=True, type=float, help="Target longest side in metres")
    p.add_argument("--category", default="Firearm", help="Asset category")
    p.add_argument("--flip-forward", action="store_true", help="Rotate 180 deg around Z (for left-facing weapon inputs)")
    return p.parse_args(raw)


def count_non_manifold(mesh_data):
    bm = bmesh.new()
    bm.from_mesh(mesh_data)
    cnt = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    return cnt


def clean_mesh(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Remove loose bits & fix normals without creating non-manifold edges
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)

    # Keep only the largest connected component if there are tiny floating islands
    bm = bmesh.from_edit_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    bm.edges.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    # Delete loose verts/edges
    for v in list(bm.verts):
        if not v.link_faces:
            bm.verts.remove(v)
    bmesh.update_edit_mesh(obj.data)
    bpy.ops.object.mode_set(mode="OBJECT")

    # If any non-manifold edges exist, dissolve/triangulate cleanly
    if count_non_manifold(obj.data) > 0:
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="DESELECT")
        bpy.ops.mesh.select_non_manifold()
        bpy.ops.mesh.fill_holes(sides=4)
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")


def orient_and_scale(obj, target_size):
    # Apply transforms first
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Find longest bounding-box axis and align it to +X (side profile in Blender)
    dims = obj.dimensions
    if dims.y > dims.x and dims.y >= dims.z:
        obj.rotation_euler = (0.0, 0.0, math.radians(-90.0))
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    elif dims.z > dims.x and dims.z > dims.y:
        obj.rotation_euler = (0.0, math.radians(-90.0), 0.0)
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        # If still longest along Y, rotate around Z
        if obj.dimensions.y > obj.dimensions.x:
            obj.rotation_euler = (0.0, 0.0, math.radians(-90.0))
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

    # Scale longest side to target_size
    max_dim = max(obj.dimensions.x, obj.dimensions.y, obj.dimensions.z)
    if max_dim > 0:
        s = target_size / max_dim
        obj.scale = (s, s, s)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    # Set pivot at pistol grip (approx: y = 25% from rear, z = 25% from bottom, x = center)
    bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    min_x = min(v.x for v in bbox)
    max_x = max(v.x for v in bbox)
    min_y = min(v.y for v in bbox)
    max_y = max(v.y for v in bbox)
    min_z = min(v.z for v in bbox)
    max_z = max(v.z for v in bbox)

    pivot = Vector(((min_x + max_x) * 0.5, min_y + (max_y - min_y) * 0.28, min_z + (max_z - min_z) * 0.25))
    for v in obj.data.vertices:
        v.co -= pivot
    obj.data.update()

    # Recompute bounds for Muzzle empty at +Y tip, barrel height (~62% of Z)
    bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    muzzle_y = max(v.y for v in bbox)
    muzzle_z = min(v.z for v in bbox) + (max(v.z for v in bbox) - min(v.z for v in bbox)) * 0.62
    muzzle_x = (min(v.x for v in bbox) + max(v.x for v in bbox)) * 0.5
    return Vector((muzzle_x, muzzle_y, muzzle_z))


def main():
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(args.input.resolve()))

    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"No meshes in {args.input}")

    # Join if multiple
    bpy.ops.object.select_all(action="DESELECT")
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = args.input.stem.replace("_hunyuan3d-2mini_raw", "")

    clean_mesh(obj)
    cat = args.category.lower()
    if cat in ("grenade", "tactical"):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.rotation_mode = "XYZ"
        if cat == "grenade":
            dims = obj.dimensions
            if dims.x > dims.y and dims.x > dims.z:
                # Horizontal body with nose/front at -X -> rotate +90 deg around Z so -X becomes -Y (Unity +Z)
                obj.rotation_euler = (0.0, 0.0, math.radians(90.0))
            else:
                # Upright body with top at +Z -> rotate +90 deg around X so +Z becomes -Y (Unity +Z)
                obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

        max_dim = max(obj.dimensions.x, obj.dimensions.y, obj.dimensions.z)
        if max_dim > 0:
            s = args.size / max_dim
            obj.scale = (s, s, s)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

        bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
        center_z = (
            (min(v.z for v in bbox) + max(v.z for v in bbox)) * 0.5
            if (cat == "grenade" or "firefly" in obj.name.lower())
            else min(v.z for v in bbox)
        )
        pivot = Vector((
            (min(v.x for v in bbox) + max(v.x for v in bbox)) * 0.5,
            (min(v.y for v in bbox) + max(v.y for v in bbox)) * 0.5,
            center_z,
        ))
        for v in obj.data.vertices:
            v.co -= pivot
        obj.data.update()
        bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
        print(f"{cat.upper()}_BOUNDS: {obj.name} | bbox_min={[round(min(v[i] for v in bbox), 4) for i in range(3)]} | bbox_max={[round(max(v[i] for v in bbox), 4) for i in range(3)]}")
    else:
        muzzle_pos = orient_and_scale(obj, args.size)
        if args.flip_forward:
            obj.rotation_euler = (0.0, 0.0, math.radians(180.0))
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
            bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
            muzzle_pos = Vector((
                (min(v.x for v in bbox) + max(v.x for v in bbox)) * 0.5,
                max(v.y for v in bbox),
                min(v.z for v in bbox) + (max(v.z for v in bbox) - min(v.z for v in bbox)) * 0.62,
            ))
            print(f"FLIPPED_FORWARD: {obj.name}")
        if args.category.lower() == "melee":
            # Rotate -90 deg around Z so Blender +X (longest/striking axis) becomes Blender -Y (= Unity +Z forward)
            obj.rotation_euler = (0.0, 0.0, math.radians(-90.0))
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
            bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
            hit_y = min(v.y for v in bbox)
            hit_x = (min(v.x for v in bbox) + max(v.x for v in bbox)) * 0.5
            hit_z = (min(v.z for v in bbox) + max(v.z for v in bbox)) * 0.5
            muzzle_pos = Vector((hit_x, hit_y, hit_z))
            print(f"MELEE_BOUNDS: {obj.name} | bbox_min={[round(min(v[i] for v in bbox), 4) for i in range(3)]} | bbox_max={[round(max(v[i] for v in bbox), 4) for i in range(3)]} | HitEdge={[round(c, 4) for c in muzzle_pos]}")

        # Add Muzzle (Firearm) or HitEdge (Melee) empty
        empty_name = "HitEdge" if args.category.lower() == "melee" else "Muzzle"
        muzzle = bpy.data.objects.new(empty_name, None)
        muzzle.empty_display_type = "PLAIN_AXES"
        muzzle.empty_display_size = 0.05
        muzzle.location = muzzle_pos
        bpy.context.collection.objects.link(muzzle)

    nm = count_non_manifold(obj.data)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(args.output.resolve()),
        use_selection=False,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
    print(f"EXCHANGE_OK: {args.output.name} | non_manifold={nm} | dims={[round(d, 3) for d in obj.dimensions]}")


if __name__ == "__main__":
    main()
