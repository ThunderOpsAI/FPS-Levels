"""Script-build the 4 modular buildings for Vanguard Breach (Phase 6).

Buildings (do NOT place in levels yet — Phase 9):
1. bld_guardhouse_checkpoint   (single-storey security booth with blast window & overhang roof)
2. bld_maintenance_shed        (compact utility shed with climbable ramp/ladder roof)
3. bld_comms_relay_shack       (2-storey comms relay shack with exterior stair, catwalk & antenna mast)
4. bld_med_bay_bunker          (reinforced concrete med-bay bunker with recessed doorway & parapet)

Each FBX contains:
- <id>_Mesh       (modular detailed geometry, 0 non-manifold edges)
- <id>_Col_<n>    (simple separate box collision meshes)

Output: Assets/Art/Environment/Buildings/<id>.fbx
Preview: Assets/Art/Environment/Buildings/_review/<id>_review.png
Report:  Assets/Art/Environment/Buildings/_review/buildings_report.json
"""

import json
import math
import os
import bmesh
import bpy
from mathutils import Matrix, Vector

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_DIR = os.path.join(REPO_ROOT, "Assets", "Art", "Environment", "Buildings")
REVIEW_DIR = os.path.join(OUT_DIR, "_review")


def add_box(bm, center, size, rx=0.0, ry=0.0, rz=0.0):
    sub = bmesh.new()
    bmesh.ops.create_cube(sub, size=1.0)
    rot = Matrix.Identity(4)
    if rx:
        rot = rot @ Matrix.Rotation(rx, 4, "X")
    if ry:
        rot = rot @ Matrix.Rotation(ry, 4, "Y")
    if rz:
        rot = rot @ Matrix.Rotation(rz, 4, "Z")
    for v in sub.verts:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        v.co = (rot @ p) + Vector(center)
    tmp = bpy.data.meshes.new("_tmp")
    sub.to_mesh(tmp)
    sub.free()
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)


def add_cyl(bm, center, r, depth, segs=12, rx=0.0, ry=0.0, rz=0.0):
    sub = bmesh.new()
    bmesh.ops.create_cone(sub, cap_ends=True, cap_tris=False, segments=segs, radius1=r, radius2=r, depth=depth)
    rot = Matrix.Identity(4)
    if rx:
        rot = rot @ Matrix.Rotation(rx, 4, "X")
    if ry:
        rot = rot @ Matrix.Rotation(ry, 4, "Y")
    if rz:
        rot = rot @ Matrix.Rotation(rz, 4, "Z")
    for v in sub.verts:
        v.co = (rot @ v.co) + Vector(center)
    tmp = bpy.data.meshes.new("_tmp")
    sub.to_mesh(tmp)
    sub.free()
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)


def add_building_shell(bm, w, d, h, wall_t=0.28, door_w=1.8, door_h=2.4):
    """Hollow single room with front doorway opening along -Y (Unity +Z)."""
    # Floor slab
    add_box(bm, (0.0, 0.0, 0.12), (w, d, 0.24))
    # Back wall (+Y)
    add_box(bm, (0.0, d * 0.5 - wall_t * 0.5, h * 0.5), (w, wall_t, h))
    # Left & right walls
    add_box(bm, (-w * 0.5 + wall_t * 0.5, 0.0, h * 0.5), (wall_t, d - wall_t * 2, h))
    add_box(bm, (w * 0.5 - wall_t * 0.5, 0.0, h * 0.5), (wall_t, d - wall_t * 2, h))
    # Front wall split around doorway
    side_w = (w - door_w) * 0.5
    if side_w > 0.1:
        add_box(bm, (-(door_w + side_w) * 0.5, -d * 0.5 + wall_t * 0.5, h * 0.5), (side_w, wall_t, h))
        add_box(bm, ((door_w + side_w) * 0.5, -d * 0.5 + wall_t * 0.5, h * 0.5), (side_w, wall_t, h))
    lintel_h = h - door_h
    if lintel_h > 0.05:
        add_box(bm, (0.0, -d * 0.5 + wall_t * 0.5, door_h + lintel_h * 0.5), (door_w, wall_t, lintel_h))
    # Corner pilasters
    for sx in (-1, 1):
        for sy in (-1, 1):
            add_box(bm, (sx * (w * 0.5 - 0.18), sy * (d * 0.5 - 0.18), h * 0.5), (0.44, 0.44, h + 0.12))


def build_guardhouse_checkpoint():
    bm = bmesh.new()
    cols = []
    w, d, h = 5.2, 4.2, 3.2
    add_building_shell(bm, w, d, h, wall_t=0.28, door_w=1.4, door_h=2.3)
    # Overhang roof slab & fascia
    add_box(bm, (0.0, -0.35, h + 0.18), (w + 0.8, d + 1.4, 0.36))
    # Roof AC unit
    add_box(bm, (1.4, 0.8, h + 0.66), (1.1, 0.9, 0.60))
    # Security barrier awning posts
    for sx in (-2.2, 2.2):
        add_box(bm, (sx, -d * 0.5 - 0.75, 1.6), (0.20, 0.20, 3.2))
    # Armored window sill & frame band
    add_box(bm, (-1.65, -d * 0.5 - 0.08, 1.15), (1.1, 0.22, 0.14))
    add_box(bm, (1.65, -d * 0.5 - 0.08, 1.15), (1.1, 0.22, 0.14))
    cols.append(("Col_Floor", (0.0, 0.0, 0.12), (w, d, 0.24)))
    cols.append(("Col_Roof", (0.0, -0.35, h + 0.18), (w + 0.8, d + 1.4, 0.36)))
    cols.append(("Col_WallBack", (0.0, d * 0.5 - 0.14, h * 0.5), (w, 0.28, h)))
    cols.append(("Col_WallL", (-w * 0.5 + 0.14, 0.0, h * 0.5), (0.28, d, h)))
    cols.append(("Col_WallR", (w * 0.5 - 0.14, 0.0, h * 0.5), (0.28, d, h)))
    return bm, cols


def build_maintenance_shed():
    bm = bmesh.new()
    cols = []
    w, d, h = 6.0, 4.6, 3.0
    add_building_shell(bm, w, d, h, wall_t=0.26, door_w=2.0, door_h=2.4)
    # Flat climbable roof with low parapet trim
    add_box(bm, (0.0, 0.0, h + 0.14), (w + 0.25, d + 0.25, 0.28))
    add_box(bm, (0.0, d * 0.5, h + 0.42), (w + 0.25, 0.18, 0.36))
    # Side access ramp to climbable roof (along +X side)
    ramp_len = 5.4
    add_box(bm, (w * 0.5 + 0.85, 0.0, h * 0.5), (1.45, ramp_len, 0.22), rx=math.atan2(h, ramp_len))
    # Ramp side rails
    add_box(bm, (w * 0.5 + 1.50, 0.0, h * 0.5 + 0.55), (0.08, ramp_len, 0.08), rx=math.atan2(h, ramp_len))
    # Exterior conduit tank
    add_cyl(bm, (-w * 0.5 - 0.55, 0.8, 1.1), 0.42, 2.2, segs=14)
    cols.append(("Col_Floor", (0.0, 0.0, 0.12), (w, d, 0.24)))
    cols.append(("Col_Roof", (0.0, 0.0, h + 0.14), (w + 0.25, d + 0.25, 0.28)))
    cols.append(("Col_WallBack", (0.0, d * 0.5 - 0.13, h * 0.5), (w, 0.26, h)))
    cols.append(("Col_WallL", (-w * 0.5 + 0.13, 0.0, h * 0.5), (0.26, d, h)))
    cols.append(("Col_WallR", (w * 0.5 - 0.13, 0.0, h * 0.5), (0.26, d, h)))
    cols.append(("Col_Ramp", (w * 0.5 + 0.85, 0.0, h * 0.5), (1.45, ramp_len, 0.22)))
    return bm, cols


def build_comms_relay_shack():
    bm = bmesh.new()
    cols = []
    w, d, h1, h2 = 6.2, 5.2, 3.2, 3.0
    # Lower storey
    add_building_shell(bm, w, d, h1, wall_t=0.28, door_w=1.8, door_h=2.4)
    # Mid floor deck
    add_box(bm, (0.0, 0.0, h1 + 0.14), (w + 0.4, d + 0.4, 0.28))
    # Upper storey (offset back slightly to create front balcony)
    uw, ud = 5.4, 3.8
    add_box(bm, (0.0, 0.6, h1 + 0.28 + h2 * 0.5), (uw, ud, h2))
    # Upper roof & parapet
    roof_z = h1 + 0.28 + h2 + 0.16
    add_box(bm, (0.0, 0.6, roof_z), (uw + 0.4, ud + 0.4, 0.32))
    # Balcony railing
    add_box(bm, (0.0, -d * 0.5 - 0.08, h1 + 0.78), (w + 0.2, 0.10, 0.96))
    # Exterior side stair up to balcony
    add_box(bm, (-w * 0.5 - 0.75, 0.0, h1 * 0.5), (1.2, 4.8, 0.20), rx=math.atan2(h1, 4.8))
    # Comms antenna mast & dish
    add_cyl(bm, (1.6, 1.4, roof_z + 2.2), 0.11, 4.2, segs=12)
    add_cyl(bm, (1.6, 1.15, roof_z + 3.4), 0.68, 0.16, segs=16, rx=math.radians(72))
    add_box(bm, (-1.4, 1.1, roof_z + 0.55), (1.2, 1.0, 0.75))
    cols.append(("Col_Lower", (0.0, 0.0, h1 * 0.5), (w, d, h1)))
    cols.append(("Col_MidDeck", (0.0, 0.0, h1 + 0.14), (w + 0.4, d + 0.4, 0.28)))
    cols.append(("Col_Upper", (0.0, 0.6, h1 + 0.28 + h2 * 0.5), (uw, ud, h2)))
    cols.append(("Col_Stair", (-w * 0.5 - 0.75, 0.0, h1 * 0.5), (1.2, 4.8, 0.20)))
    return bm, cols


def build_med_bay_bunker():
    bm = bmesh.new()
    cols = []
    w, d, h = 7.4, 5.8, 3.6
    # Heavy reinforced concrete base & beveled roof bunker
    add_building_shell(bm, w, d, h, wall_t=0.42, door_w=2.2, door_h=2.5)
    add_box(bm, (0.0, 0.0, h + 0.25), (w + 0.4, d + 0.4, 0.50))
    # Parapet battlements around roof
    for sx in (-1, 1):
        add_box(bm, (sx * (w * 0.5 - 0.1), 0.0, h + 0.78), (0.36, d + 0.2, 0.56))
    add_box(bm, (0.0, d * 0.5 - 0.1, h + 0.78), (w + 0.2, 0.36, 0.56))
    # Sloped blast buttresses on both sides
    for sx in (-1, 1):
        for by in (-1.6, 0.0, 1.6):
            add_box(bm, (sx * (w * 0.5 + 0.35), by, 1.25), (0.72, 0.48, 2.50), ry=sx * math.radians(18))
    # Recessed med-bay entry porch
    add_box(bm, (0.0, -d * 0.5 - 0.55, h - 0.55), (3.4, 1.2, 0.32))
    add_box(bm, (-1.55, -d * 0.5 - 0.95, (h - 0.6) * 0.5), (0.32, 0.32, h - 0.6))
    add_box(bm, (1.55, -d * 0.5 - 0.95, (h - 0.6) * 0.5), (0.32, 0.32, h - 0.6))
    cols.append(("Col_Floor", (0.0, 0.0, 0.12), (w, d, 0.24)))
    cols.append(("Col_Roof", (0.0, 0.0, h + 0.25), (w + 0.4, d + 0.4, 0.50)))
    cols.append(("Col_WallBack", (0.0, d * 0.5 - 0.21, h * 0.5), (w, 0.42, h)))
    cols.append(("Col_WallL", (-w * 0.5 + 0.21, 0.0, h * 0.5), (0.42, d, h)))
    cols.append(("Col_WallR", (w * 0.5 - 0.21, 0.0, h * 0.5), (0.42, d, h)))
    return bm, cols


BUILDINGS = [
    ("bld_guardhouse_checkpoint", build_guardhouse_checkpoint),
    ("bld_maintenance_shed", build_maintenance_shed),
    ("bld_comms_relay_shack", build_comms_relay_shack),
    ("bld_med_bay_bunker", build_med_bay_bunker),
]


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(REVIEW_DIR, exist_ok=True)
    report = []

    for bld_id, builder in BUILDINGS:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bm, cols = builder()
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        mesh = bpy.data.meshes.new(f"{bld_id}_Mesh")
        bm.to_mesh(mesh)
        bm.free()

        obj = bpy.data.objects.new(f"{bld_id}_Mesh", mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)

        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
        bpy.ops.object.mode_set(mode="OBJECT")

        mat = bpy.data.materials.new(name=f"M_{bld_id}")
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (0.22, 0.24, 0.27, 1.0)
            bsdf.inputs["Metallic"].default_value = 0.25
            bsdf.inputs["Roughness"].default_value = 0.65
        obj.data.materials.append(mat)

        # Stats check
        bm_chk = bmesh.new()
        bm_chk.from_mesh(obj.data)
        nm = sum(1 for e in bm_chk.edges if not e.is_manifold)
        bmesh.ops.triangulate(bm_chk, faces=bm_chk.faces[:])
        tris = len(bm_chk.faces)
        bm_chk.free()

        # Separate simple box collision meshes
        col_objs = []
        for cname, ccenter, csize in cols:
            cbm = bmesh.new()
            add_box(cbm, ccenter, csize)
            cmesh = bpy.data.meshes.new(f"{bld_id}_{cname}")
            cbm.to_mesh(cmesh)
            cbm.free()
            cobj = bpy.data.objects.new(f"{bld_id}_{cname}", cmesh)
            bpy.context.collection.objects.link(cobj)
            cobj.select_set(True)
            col_objs.append(cobj)

        fbx_path = os.path.join(OUT_DIR, f"{bld_id}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=True,
            apply_scale_options="FBX_SCALE_ALL",
            mesh_smooth_type="FACE",
        )

        # Hide collision meshes before rendering preview
        for cobj in col_objs:
            cobj.hide_render = True
            cobj.hide_viewport = True

        scene = bpy.context.scene
        scene.render.engine = "BLENDER_WORKBENCH"
        scene.display.shading.light = "STUDIO"
        scene.render.resolution_x = 1024
        scene.render.resolution_y = 768
        scene.render.image_settings.file_format = "PNG"
        bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
        min_v = Vector((min(p.x for p in bbox), min(p.y for p in bbox), min(p.z for p in bbox)))
        max_v = Vector((max(p.x for p in bbox), max(p.y for p in bbox), max(p.z for p in bbox)))
        center = (min_v + max_v) * 0.5
        diag = (max_v - min_v).length
        cdata = bpy.data.cameras.new("Cam")
        cobj_cam = bpy.data.objects.new("Cam", cdata)
        scene.collection.objects.link(cobj_cam)
        scene.camera = cobj_cam
        cobj_cam.location = center + Vector((diag * 0.85, -diag * 0.90, diag * 0.55))
        cobj_cam.rotation_euler = (center - cobj_cam.location).to_track_quat("-Z", "Y").to_euler()
        review_png = os.path.join(REVIEW_DIR, f"{bld_id}_review.png")
        scene.render.filepath = review_png
        bpy.ops.render.render(write_still=True)

        report.append({
            "id": bld_id,
            "tris": tris,
            "non_manifold": nm,
            "colliders": len(col_objs),
            "dims": [round(float(d), 2) for d in obj.dimensions],
            "fbx": fbx_path,
            "review_png": review_png,
        })
        print(f"BLD_OK  {bld_id}: {tris} tris, {nm} non-manifold, {len(col_objs)} colliders")

    rep_path = os.path.join(REVIEW_DIR, "buildings_report.json")
    with open(rep_path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    print(f"BUILDINGS_DONE: {len(report)} buildings -> {rep_path}")


if __name__ == "__main__":
    main()
