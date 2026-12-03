"""Render a 3-view (side, front 3/4, top) contact sheet for raw Hunyuan3D GLBs."""

import argparse
import datetime
import math
import os
import sys
import tempfile

import bpy
from mathutils import Vector

try:
    from PIL import Image, ImageDraw, ImageFont
    HAS_PIL = True
except ImportError:
    HAS_PIL = False


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Render 3-view contact sheet for raw GLBs.")
    parser.add_argument("--input-dir", required=True, help="Folder containing *_hunyuan3d-2mini_raw.glb")
    return parser.parse_args(argv)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_studio(scene):
    # Neutral grey world
    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.32, 0.32, 0.34, 1.0)
        bg.inputs[1].default_value = 1.0

    # Key, fill, rim lights
    def add_light(name, energy, loc, rot_deg):
        ldata = bpy.data.lights.new(name=name, type="AREA")
        ldata.energy = energy
        ldata.size = 4.0
        lobj = bpy.data.objects.new(name, ldata)
        scene.collection.objects.link(lobj)
        lobj.location = loc
        lobj.rotation_euler = tuple(math.radians(a) for a in rot_deg)

    add_light("KeyLight", 250.0, (3.0, -3.0, 4.0), (45, 0, 45))
    add_light("FillLight", 120.0, (-3.5, -2.0, 2.0), (65, 0, -55))
    add_light("RimLight", 180.0, (0.0, 4.0, 3.5), (-55, 0, 180))

    # Render settings
    scene.render.resolution_x = 256
    scene.render.resolution_y = 256
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    else:
        scene.render.engine = "CYCLES"
        scene.cycles.samples = 16


def get_mesh_stats_and_bounds(objects):
    min_v = Vector((float("inf"), float("inf"), float("inf")))
    max_v = Vector((float("-inf"), float("-inf"), float("-inf")))
    tris = 0
    for obj in objects:
        if obj.type != "MESH":
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        tris += len(mesh.loop_triangles)
        for corner in obj.bound_box:
            wc = obj.matrix_world @ Vector(corner)
            min_v.x = min(min_v.x, wc.x)
            min_v.y = min(min_v.y, wc.y)
            min_v.z = min(min_v.z, wc.z)
            max_v.x = max(max_v.x, wc.x)
            max_v.y = max(max_v.y, wc.y)
            max_v.z = max(max_v.z, wc.z)
    center = (min_v + max_v) * 0.5
    size = max((max_v - min_v).length, 0.01)
    return tris, center, size


def point_camera_at(cam_obj, pos, target):
    cam_obj.location = pos
    direction = target - pos
    rot_quat = direction.to_track_quat("-Z", "Y")
    cam_obj.rotation_euler = rot_quat.to_euler()


def render_three_views(glb_path, tmp_dir, stem):
    clear_scene()
    scene = bpy.context.scene
    setup_studio(scene)

    bpy.ops.import_scene.gltf(filepath=glb_path)
    mesh_objs = [o for o in scene.objects if o.type == "MESH"]
    if not mesh_objs:
        raise RuntimeError("No mesh objects found in GLB")

    tris, center, diag = get_mesh_stats_and_bounds(mesh_objs)
    dist = diag * 1.45

    cam_data = bpy.data.cameras.new("StudioCam")
    cam_data.lens = 50.0
    cam_obj = bpy.data.objects.new("StudioCam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    views = {
        "side": center + Vector((0.0, -dist, 0.0)),
        "front34": center + Vector((dist * 0.72, -dist * 0.55, dist * 0.35)),
        "top": center + Vector((0.0, -0.001, dist)),
    }

    paths = []
    for vname, vpos in views.items():
        point_camera_at(cam_obj, vpos, center)
        out_p = os.path.join(tmp_dir, f"{stem}_{vname}.png")
        scene.render.filepath = out_p
        bpy.ops.render.render(write_still=True)
        paths.append(out_p)

    return tris, paths


def main():
    args = parse_args()
    input_dir = os.path.abspath(args.input_dir)
    review_dir = os.path.join(input_dir, "_review")
    os.makedirs(review_dir, exist_ok=True)

    date_str = datetime.datetime.now().strftime("%Y%m%d")
    out_png = os.path.join(review_dir, f"contact_{date_str}.png")
    if os.path.exists(out_png):
        idx = 2
        while os.path.exists(os.path.join(review_dir, f"contact_{date_str}_{idx}.png")):
            idx += 1
        out_png = os.path.join(review_dir, f"contact_{date_str}_{idx}.png")

    glbs = sorted(
        f for f in os.listdir(input_dir) if f.endswith("_hunyuan3d-2mini_raw.glb")
    )
    if not glbs:
        print("No *_hunyuan3d-2mini_raw.glb files found.")
        return

    failed = []
    rows = []
    with tempfile.TemporaryDirectory() as tmp_dir:
        for fname in glbs:
            stem = fname.replace("_hunyuan3d-2mini_raw.glb", "")
            glb_path = os.path.join(input_dir, fname)
            try:
                tris, view_paths = render_three_views(glb_path, tmp_dir, stem)
                rows.append((stem, tris, view_paths))
                print(f"OK: {stem} ({tris} tris)")
            except Exception as exc:
                failed.append((fname, str(exc)))
                print(f"FAILED: {fname} -> {exc}")

        if not rows:
            print("No GLBs rendered successfully.")
            return

        if HAS_PIL:
            cell = 256
            label_h = 28
            sheet_w = cell * 3
            sheet_h = (cell + label_h) * len(rows)
            sheet = Image.new("RGBA", (sheet_w, sheet_h), (45, 45, 48, 255))
            draw = ImageDraw.Draw(sheet)
            font = ImageFont.load_default()
            for r_idx, (stem, tris, vpaths) in enumerate(rows):
                y0 = r_idx * (cell + label_h)
                for c_idx, vp in enumerate(vpaths):
                    im = Image.open(vp).convert("RGBA")
                    sheet.paste(im, (c_idx * cell, y0))
                draw.rectangle([0, y0 + cell, sheet_w, y0 + cell + label_h], fill=(30, 30, 34, 255))
                draw.text((8, y0 + cell + 7), f"{stem}  |  {tris:,} tris  (Side / Front 3-4 / Top)", fill=(235, 235, 240, 255), font=font)
            sheet.save(out_png)
        else:
            # Fallback using Blender's built-in image API if PIL is unavailable
            cell = 256
            sheet_w = cell * 3
            sheet_h = cell * len(rows)
            sheet = bpy.data.images.new("ContactSheet", width=sheet_w, height=sheet_h, alpha=True)
            pixels = [0.2, 0.2, 0.22, 1.0] * (sheet_w * sheet_h)
            for r_idx, (stem, tris, vpaths) in enumerate(rows):
                y_base = (len(rows) - 1 - r_idx) * cell
                for c_idx, vp in enumerate(vpaths):
                    im = bpy.data.images.load(vp)
                    im_px = list(im.pixels)
                    x_base = c_idx * cell
                    for py in range(cell):
                        src_off = py * cell * 4
                        dst_off = ((y_base + py) * sheet_w + x_base) * 4
                        pixels[dst_off : dst_off + cell * 4] = im_px[src_off : src_off + cell * 4]
                    bpy.data.images.remove(im)
            sheet.pixels = pixels
            sheet.filepath_raw = out_png
            sheet.file_format = "PNG"
            sheet.save()

    print(f"CONTACT_SHEET: {out_png}")
    if failed:
        print("FAILED_GLBS:")
        for fname, err in failed:
            print(f"  - {fname}: {err}")
    else:
        print("FAILED_GLBS: none")


if __name__ == "__main__":
    main()
