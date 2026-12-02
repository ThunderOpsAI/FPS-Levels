"""Create a non-destructive, UV-unwrapped mobile review FBX from a generated weapon FBX."""

import argparse
import json
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector


def arguments():
    raw_args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output-dir", type=Path)
    parser.add_argument("--target-triangles", type=int, default=15000)
    parser.add_argument("--overwrite", action="store_true")
    return parser.parse_args(raw_args)


def aim_camera(camera, target):
    camera.rotation_euler = (Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()


def main():
    args = arguments()
    source = args.input.resolve()
    if not source.is_file():
        raise FileNotFoundError(source)
    output_dir = (args.output_dir or source.parent).resolve()
    output_dir.mkdir(parents=True, exist_ok=True)
    stem = source.stem.removesuffix("_unity_exchange")
    output_fbx = output_dir / f"{stem}_mobile_{args.target_triangles // 1000}k.fbx"
    preview_png = output_dir / f"{stem}_mobile_preview.png"
    report_json = output_dir / f"{stem}_mobile_report.json"
    existing = [path for path in (output_fbx, preview_png, report_json) if path.exists()]
    if existing and not args.overwrite:
        raise FileExistsError("Preserving existing outputs; pass --overwrite only when replacement is intended: " + ", ".join(map(str, existing)))
    if args.target_triangles < 1000:
        raise ValueError("Target triangle count must be at least 1,000 for this weapon review asset.")

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    if not meshes:
        raise RuntimeError("The source FBX contains no mesh objects.")
    mesh = max(meshes, key=lambda obj: len(obj.data.polygons))
    for other in list(bpy.context.scene.objects):
        if other != mesh:
            bpy.data.objects.remove(other, do_unlink=True)
    mesh.name = f"{stem}_Mobile"
    bpy.context.view_layer.objects.active = mesh
    mesh.select_set(True)

    source_dimensions = [round(float(value), 6) for value in mesh.dimensions]
    source_faces = len(mesh.data.polygons)
    source_vertices = len(mesh.data.vertices)
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    source_non_manifold = sum(1 for edge in bm.edges if not edge.is_manifold)
    bm.free()

    if source_faces > args.target_triangles:
        modifier = mesh.modifiers.new("MobileTriangleReduction", "DECIMATE")
        modifier.decimate_type = "COLLAPSE"
        modifier.ratio = args.target_triangles / source_faces
        bpy.ops.object.modifier_apply(modifier=modifier.name)

    # Unwrap after decimation so UV islands match the reduced mesh.
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(island_margin=0.015, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    if not mesh.data.uv_layers:
        raise RuntimeError("Blender did not create a UV layer; refusing to export an unwrapped asset.")

    material = bpy.data.materials.new(name="AR9_Pulse_Rifle_Mobile_Mat")
    principled = material.node_tree.nodes.get("Principled BSDF")
    if principled:
        principled.inputs["Base Color"].default_value = (0.18, 0.20, 0.24, 1.0)
        principled.inputs["Metallic"].default_value = 0.72
        principled.inputs["Roughness"].default_value = 0.34
    mesh.data.materials.clear()
    mesh.data.materials.append(material)
    for polygon in mesh.data.polygons:
        polygon.material_index = 0

    # Keep the imported bounds and center; scale/orientation are not guessed here.
    dimensions = [round(float(value), 6) for value in mesh.dimensions]
    triangles = sum(max(1, len(poly.vertices) - 2) for poly in mesh.data.polygons)
    bmesh_data = bmesh.new()
    bmesh_data.from_mesh(mesh.data)
    non_manifold = sum(1 for edge in bmesh_data.edges if not edge.is_manifold)
    bmesh_data.free()

    if bpy.context.scene.camera:
        bpy.data.objects.remove(bpy.context.scene.camera, do_unlink=True)
    target = mesh.matrix_world @ Vector((0.0, 0.0, 0.0))
    camera_data = bpy.data.cameras.new("WeaponReviewCamera")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = max(dimensions) * 1.38
    camera = bpy.data.objects.new("WeaponReviewCamera", camera_data)
    bpy.context.collection.objects.link(camera)
    camera.location = target + Vector((0.0, -2.0, 0.42))
    aim_camera(camera, target)
    bpy.context.scene.camera = camera

    for name, location, energy, size in (
        ("Key", (0.0, -1.3, 1.5), 90.0, 1.8),
        ("Fill", (-1.2, -0.3, 0.5), 45.0, 1.6),
        ("Rim", (0.6, 0.8, 0.9), 75.0, 1.2),
    ):
        light_data = bpy.data.lights.new(name=name, type="AREA")
        light_data.energy = energy
        light_data.shape = "DISK"
        light_data.size = size
        light = bpy.data.objects.new(name, light_data)
        bpy.context.collection.objects.link(light)
        light.location = target + Vector(location)
        aim_camera(light, target)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new("WeaponReviewWorld")
    scene.world.color = (0.025, 0.03, 0.04)
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = str(preview_png)
    bpy.ops.render.render(write_still=True)

    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.export_scene.fbx(
        filepath=str(output_fbx),
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        path_mode="COPY",
        embed_textures=True,
        bake_space_transform=False,
        add_leaf_bones=False,
    )

    report = {
        "source_fbx": str(source),
        "output_fbx": str(output_fbx),
        "preview_png": str(preview_png),
        "source_vertices": source_vertices,
        "source_faces": source_faces,
        "source_non_manifold_edges": source_non_manifold,
        "output_vertices": len(mesh.data.vertices),
        "output_faces": len(mesh.data.polygons),
        "output_triangles": triangles,
        "output_non_manifold_edges": non_manifold,
        "uv_layers": [layer.name for layer in mesh.data.uv_layers],
        "materials": [item.name for item in mesh.data.materials],
        "source_dimensions_blender_xyz": source_dimensions,
        "output_dimensions_blender_xyz": dimensions,
        "status": "UV-unwrapped decimated review FBX; no texture bake, Unity import, or runtime test performed",
    }
    report_json.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print("WEAPON_PREP_REPORT", json.dumps(report), flush=True)


if __name__ == "__main__":
    main()
