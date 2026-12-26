"""Script-build all 34 weapon attachments for Vanguard Breach (Phase 5).

Specs:
- No source images needed (pure procedural Blender bmesh).
- 500-1,500 tris target per part (clean bevels/segments so silhouette reads crisply on mobile).
- Pivot at mount point (0, 0, 0), front pointing Blender -Y (= Unity +Z forward).
- Output FBX: Assets/Art/Attachments/<id>.fbx
- Contact sheet: Assets/Art/Attachments/_review/attachments_contact_sheet.png
- JSON report: Assets/Art/Attachments/_review/attachments_report.json
"""

import json
import math
import os
import bmesh
import bpy
from mathutils import Matrix, Vector

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_DIR = os.path.join(REPO_ROOT, "Assets", "Art", "Attachments")
REVIEW_DIR = os.path.join(OUT_DIR, "_review")


def add_box(bm, center, size, rx=0.0, ry=0.0, rz=0.0, bevel=0.0):
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel > 0.0:
        edges = list({e for v in verts for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
        verts = list(bm.verts)
    rot = Matrix.Identity(4)
    if rx:
        rot = rot @ Matrix.Rotation(rx, 4, "X")
    if ry:
        rot = rot @ Matrix.Rotation(ry, 4, "Y")
    if rz:
        rot = rot @ Matrix.Rotation(rz, 4, "Z")
    # Transform only newly added verts safely by using a temp bmesh if beveled
    for v in res["verts"]:
        if v.is_valid:
            v.co = (rot @ v.co) + Vector(center)


def add_box_clean(bm, center, size, rx=0.0, ry=0.0, rz=0.0, bevel=0.0):
    sub = bmesh.new()
    res = bmesh.ops.create_cube(sub, size=1.0)
    for v in res["verts"]:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel > 0.0:
        bmesh.ops.bevel(sub, geom=list(sub.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    rot = Matrix.Identity(4)
    if rx:
        rot = rot @ Matrix.Rotation(rx, 4, "X")
    if ry:
        rot = rot @ Matrix.Rotation(ry, 4, "Y")
    if rz:
        rot = rot @ Matrix.Rotation(rz, 4, "Z")
    for v in sub.verts:
        v.co = (rot @ v.co) + Vector(center)
    tmp_mesh = bpy.data.meshes.new("_tmp")
    sub.to_mesh(tmp_mesh)
    sub.free()
    bm.from_mesh(tmp_mesh)
    bpy.data.meshes.remove(tmp_mesh)


def add_cyl(bm, center, r1, r2, depth, segs=24, rx=0.0, ry=0.0, rz=0.0):
    sub = bmesh.new()
    bmesh.ops.create_cone(sub, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    rot = Matrix.Identity(4)
    if rx:
        rot = rot @ Matrix.Rotation(rx, 4, "X")
    if ry:
        rot = rot @ Matrix.Rotation(ry, 4, "Y")
    if rz:
        rot = rot @ Matrix.Rotation(rz, 4, "Z")
    for v in sub.verts:
        v.co = (rot @ v.co) + Vector(center)
    tmp_mesh = bpy.data.meshes.new("_tmp")
    sub.to_mesh(tmp_mesh)
    sub.free()
    bm.from_mesh(tmp_mesh)
    bpy.data.meshes.remove(tmp_mesh)


def add_rail_clamp(bm, z=0.0, length=0.055, width=0.028):
    add_box_clean(bm, (0.0, 0.0, z + 0.005), (width, length, 0.011), bevel=0.002)
    add_cyl(bm, (width * 0.56, 0.0, z + 0.005), 0.0045, 0.0045, 0.008, segs=12, ry=math.pi / 2)


def add_coil_rings(bm, y_start, y_end, count, r, thick=0.006, segs=24):
    for i in range(count):
        t = i / max(1, count - 1)
        y = y_start + (y_end - y_start) * t
        add_cyl(bm, (0.0, y, 0.0), r, r, thick, segs=segs, rx=math.pi / 2)


# --- OPTICS (mount at bottom z=0, forward = -Y) ---
def b_opt_reflex_dot(bm):
    add_rail_clamp(bm, 0.0, 0.052, 0.028)
    add_box_clean(bm, (0.0, 0.0, 0.016), (0.030, 0.052, 0.012), bevel=0.002)
    # Open U-frame window
    add_box_clean(bm, (-0.013, -0.006, 0.034), (0.004, 0.022, 0.028), bevel=0.001)
    add_box_clean(bm, (0.013, -0.006, 0.034), (0.004, 0.022, 0.028), bevel=0.001)
    add_box_clean(bm, (0.0, -0.006, 0.047), (0.030, 0.022, 0.004), bevel=0.001)
    # Dot emitter hood
    add_cyl(bm, (0.0, 0.016, 0.024), 0.006, 0.006, 0.012, segs=16, rx=math.pi / 2)


def b_optic_holo_reflex(bm):
    add_rail_clamp(bm, 0.0, 0.072, 0.034)
    add_box_clean(bm, (0.0, 0.0, 0.018), (0.042, 0.076, 0.018), bevel=0.003)
    # Boxy protective hood
    add_box_clean(bm, (-0.019, -0.004, 0.040), (0.006, 0.054, 0.032), bevel=0.002)
    add_box_clean(bm, (0.019, -0.004, 0.040), (0.006, 0.054, 0.032), bevel=0.002)
    add_box_clean(bm, (0.0, -0.004, 0.054), (0.044, 0.054, 0.006), bevel=0.002)
    # Side battery knob
    add_cyl(bm, (0.024, 0.012, 0.022), 0.008, 0.008, 0.012, segs=18, ry=math.pi / 2)


def b_optic_recon_25x(bm):
    add_rail_clamp(bm, 0.0, 0.068, 0.030)
    add_box_clean(bm, (0.0, 0.0, 0.022), (0.026, 0.050, 0.024), bevel=0.002)
    add_cyl(bm, (0.0, -0.008, 0.042), 0.018, 0.022, 0.095, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.052, 0.042), 0.024, 0.024, 0.020, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, 0.040, 0.042), 0.020, 0.020, 0.018, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.005, 0.062), 0.007, 0.007, 0.012, segs=16)


def b_opt_lpvo_6x(bm):
    add_rail_clamp(bm, 0.0, 0.095, 0.030)
    for ry in (-0.028, 0.028):
        add_cyl(bm, (0.0, ry, 0.038), 0.019, 0.019, 0.016, segs=24, rx=math.pi / 2)
        add_box_clean(bm, (0.0, ry, 0.018), (0.022, 0.016, 0.024), bevel=0.002)
    add_cyl(bm, (0.0, -0.005, 0.038), 0.015, 0.015, 0.195, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.105, 0.038), 0.018, 0.022, 0.035, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, 0.090, 0.038), 0.021, 0.021, 0.038, segs=24, rx=math.pi / 2)
    # Throw lever
    add_box_clean(bm, (0.020, 0.066, 0.044), (0.022, 0.006, 0.006), ry=math.radians(-20))
    add_cyl(bm, (0.0, 0.0, 0.056), 0.008, 0.008, 0.014, segs=16)


def b_opt_sniper_10x(bm):
    add_rail_clamp(bm, 0.0, 0.12, 0.032)
    for ry in (-0.035, 0.035):
        add_cyl(bm, (0.0, ry, 0.044), 0.021, 0.021, 0.020, segs=24, rx=math.pi / 2)
        add_box_clean(bm, (0.0, ry, 0.020), (0.024, 0.020, 0.028), bevel=0.002)
    add_cyl(bm, (0.0, -0.015, 0.044), 0.017, 0.017, 0.250, segs=24, rx=math.pi / 2)
    # Sunshade bell
    add_cyl(bm, (0.0, -0.165, 0.044), 0.028, 0.028, 0.075, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, 0.112, 0.044), 0.022, 0.022, 0.042, segs=24, rx=math.pi / 2)
    # Elevation & windage turrets
    add_cyl(bm, (0.0, -0.002, 0.068), 0.011, 0.011, 0.022, segs=18)
    add_cyl(bm, (0.024, -0.002, 0.044), 0.011, 0.011, 0.022, segs=18, ry=math.pi / 2)


def b_optic_thermal_threat(bm):
    add_rail_clamp(bm, 0.0, 0.090, 0.034)
    add_box_clean(bm, (0.0, -0.005, 0.038), (0.056, 0.115, 0.052), bevel=0.005)
    # Square objective shroud
    add_box_clean(bm, (0.0, -0.068, 0.038), (0.048, 0.022, 0.046), bevel=0.003)
    # Eyepiece hood
    add_cyl(bm, (0.0, 0.062, 0.038), 0.020, 0.017, 0.028, segs=20, rx=math.pi / 2)
    add_cyl(bm, (0.031, 0.008, 0.038), 0.009, 0.009, 0.014, segs=16, ry=math.pi / 2)
    add_box_clean(bm, (0.0, 0.005, 0.067), (0.032, 0.044, 0.008), bevel=0.002)


def b_opt_canted_iron(bm):
    add_rail_clamp(bm, 0.0, 0.036, 0.028)
    # 45-degree canted offset arm
    add_box_clean(bm, (0.018, 0.0, 0.022), (0.034, 0.024, 0.010), ry=math.radians(45), bevel=0.002)
    # Folding iron post & ears
    add_box_clean(bm, (0.032, 0.0, 0.040), (0.018, 0.016, 0.022), ry=math.radians(45), bevel=0.002)
    add_box_clean(bm, (0.039, 0.0, 0.048), (0.004, 0.014, 0.016), ry=math.radians(45))
    add_cyl(bm, (0.028, 0.0, 0.050), 0.002, 0.002, 0.012, segs=12, ry=math.radians(45))


# --- BARRELS / MUZZLES (mount at rear y=0, forward = -Y) ---
def b_barrel_suppressor(bm):
    add_cyl(bm, (0.0, -0.09, 0.0), 0.019, 0.019, 0.18, segs=28, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.008, 0.0), 0.015, 0.018, 0.020, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.178, 0.0), 0.014, 0.019, 0.012, segs=24, rx=math.pi / 2)
    add_coil_rings(bm, -0.035, -0.155, 5, 0.020, 0.005, segs=24)


def b_brl_suppressor_hex(bm):
    add_cyl(bm, (0.0, -0.095, 0.0), 0.021, 0.021, 0.19, segs=6, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.01, 0.0), 0.016, 0.020, 0.022, segs=12, rx=math.pi / 2)
    add_coil_rings(bm, -0.04, -0.16, 6, 0.022, 0.006, segs=6)


def b_brl_compensator(bm):
    add_box_clean(bm, (0.0, -0.032, 0.0), (0.028, 0.064, 0.026), bevel=0.003)
    add_cyl(bm, (0.0, -0.004, 0.0), 0.014, 0.014, 0.018, segs=20, rx=math.pi / 2)
    for py in (-0.022, -0.042):
        add_box_clean(bm, (0.0, py, 0.014), (0.018, 0.010, 0.006), bevel=0.001)


def b_brl_muzzle_brake(bm):
    add_cyl(bm, (0.0, -0.006, 0.0), 0.014, 0.014, 0.016, segs=20, rx=math.pi / 2)
    for by in (-0.022, -0.044, -0.066):
        add_box_clean(bm, (0.0, by, 0.0), (0.038, 0.012, 0.028), bevel=0.002)
    add_cyl(bm, (0.0, -0.042, 0.0), 0.012, 0.012, 0.068, segs=20, rx=math.pi / 2)


def b_brl_flash_hider(bm):
    add_cyl(bm, (0.0, -0.012, 0.0), 0.014, 0.014, 0.024, segs=20, rx=math.pi / 2)
    for ang in (0, 120, 240):
        rad = math.radians(ang)
        px = math.cos(rad) * 0.012
        pz = math.sin(rad) * 0.012
        add_box_clean(bm, (px, -0.042, pz), (0.007, 0.048, 0.007), ry=-rad, bevel=0.001)


def b_barrel_rifled_choke(bm):
    add_cyl(bm, (0.0, -0.045, 0.0), 0.018, 0.019, 0.090, segs=24, rx=math.pi / 2)
    # Toothed breaching crown
    for i in range(8):
        rad = math.radians(i * 45)
        add_box_clean(bm, (math.cos(rad) * 0.017, -0.095, math.sin(rad) * 0.017), (0.005, 0.018, 0.005), ry=-rad)


def b_barrel_accelerator(bm):
    add_cyl(bm, (0.0, -0.14, 0.0), 0.013, 0.013, 0.28, segs=24, rx=math.pi / 2)
    add_coil_rings(bm, -0.05, -0.25, 7, 0.020, 0.010, segs=24)
    add_box_clean(bm, (0.0, -0.14, 0.018), (0.012, 0.22, 0.008), bevel=0.001)


def b_brl_short_cqb(bm):
    add_cyl(bm, (0.0, -0.065, 0.0), 0.015, 0.015, 0.13, segs=24, rx=math.pi / 2)
    add_coil_rings(bm, -0.02, -0.10, 4, 0.017, 0.007, segs=12)
    add_cyl(bm, (0.0, -0.132, 0.0), 0.018, 0.014, 0.016, segs=20, rx=math.pi / 2)


# --- UNDERBARREL / GRIPS (mount at top z=0, forward = -Y) ---
def b_grp_vertical_foregrip(bm):
    add_rail_clamp(bm, -0.010, 0.042, 0.028)
    add_cyl(bm, (0.0, 0.0, -0.062), 0.017, 0.019, 0.096, segs=20)
    for rz in (-0.032, -0.050, -0.068, -0.086):
        add_cyl(bm, (0.0, 0.0, rz), 0.0195, 0.0195, 0.006, segs=20)


def b_grp_angled_foregrip(bm):
    add_rail_clamp(bm, -0.010, 0.095, 0.028)
    add_box_clean(bm, (0.0, -0.01, -0.030), (0.028, 0.098, 0.030), rx=math.radians(22), bevel=0.004)
    add_box_clean(bm, (0.0, 0.025, -0.042), (0.028, 0.022, 0.026), bevel=0.003)


def b_grp_stubby_grip(bm):
    add_rail_clamp(bm, -0.010, 0.038, 0.028)
    add_cyl(bm, (0.0, 0.0, -0.038), 0.017, 0.020, 0.048, segs=20)
    for rz in (-0.028, -0.042):
        add_cyl(bm, (0.0, 0.0, rz), 0.020, 0.020, 0.006, segs=20)


def b_grp_bipod_folded(bm):
    add_rail_clamp(bm, -0.010, 0.050, 0.032)
    add_box_clean(bm, (0.0, 0.0, -0.020), (0.038, 0.036, 0.020), bevel=0.002)
    for sx in (-0.016, 0.016):
        add_cyl(bm, (sx, -0.085, -0.020), 0.007, 0.008, 0.165, segs=16, rx=math.pi / 2)
        add_box_clean(bm, (sx, -0.170, -0.020), (0.018, 0.016, 0.014), bevel=0.002)


def b_grp_laser_peq(bm):
    add_rail_clamp(bm, -0.010, 0.072, 0.032)
    add_box_clean(bm, (0.0, 0.0, -0.024), (0.052, 0.086, 0.024), bevel=0.003)
    add_cyl(bm, (-0.014, -0.045, -0.024), 0.007, 0.007, 0.010, segs=16, rx=math.pi / 2)
    add_cyl(bm, (0.014, -0.045, -0.024), 0.007, 0.007, 0.010, segs=16, rx=math.pi / 2)


def b_grp_tac_flashlight(bm):
    add_rail_clamp(bm, -0.010, 0.045, 0.028)
    add_cyl(bm, (0.0, -0.02, -0.024), 0.014, 0.014, 0.105, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.078, -0.024), 0.019, 0.015, 0.026, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, 0.036, -0.024), 0.011, 0.014, 0.014, segs=18, rx=math.pi / 2)


def b_grp_underbarrel_gl(bm):
    add_rail_clamp(bm, -0.010, 0.145, 0.032)
    add_box_clean(bm, (0.0, 0.0, -0.020), (0.042, 0.180, 0.024), bevel=0.003)
    add_cyl(bm, (0.0, -0.025, -0.048), 0.023, 0.023, 0.230, segs=24, rx=math.pi / 2)
    add_box_clean(bm, (0.0, 0.068, -0.048), (0.038, 0.032, 0.034), bevel=0.003)


# --- MAGAZINES (mount at top z=0) ---
def b_mag_extended_45(bm):
    add_box_clean(bm, (0.0, 0.0, -0.035), (0.024, 0.062, 0.075), bevel=0.003)
    add_box_clean(bm, (0.0, -0.010, -0.105), (0.024, 0.062, 0.075), rx=math.radians(14), bevel=0.003)
    add_box_clean(bm, (0.0, -0.032, -0.172), (0.026, 0.064, 0.075), rx=math.radians(26), bevel=0.003)
    add_box_clean(bm, (0.0, -0.048, -0.205), (0.029, 0.068, 0.014), rx=math.radians(28), bevel=0.002)


def b_mag_extended_drum(bm):
    add_box_clean(bm, (0.0, 0.0, -0.032), (0.024, 0.056, 0.068), bevel=0.002)
    add_cyl(bm, (-0.058, 0.0, -0.085), 0.050, 0.050, 0.064, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.058, 0.0, -0.085), 0.050, 0.050, 0.064, segs=24, rx=math.pi / 2)
    add_box_clean(bm, (0.0, 0.0, -0.078), (0.058, 0.054, 0.046), bevel=0.002)


def b_mag_speed_pull(bm):
    add_box_clean(bm, (0.0, 0.0, -0.068), (0.024, 0.062, 0.135), bevel=0.003)
    # Rubber speed-pull loop at bottom
    add_box_clean(bm, (0.0, 0.0, -0.140), (0.028, 0.066, 0.018), bevel=0.003)
    add_cyl(bm, (0.0, -0.026, -0.162), 0.005, 0.005, 0.032, segs=12)
    add_cyl(bm, (0.0, 0.026, -0.162), 0.005, 0.005, 0.032, segs=12)
    add_cyl(bm, (0.0, 0.0, -0.178), 0.006, 0.006, 0.056, segs=12, rx=math.pi / 2)


def b_mag_heat_vent(bm):
    add_box_clean(bm, (0.0, 0.0, -0.072), (0.028, 0.066, 0.144), bevel=0.003)
    for rz in (-0.035, -0.060, -0.085, -0.110):
        add_box_clean(bm, (0.0, 0.0, rz), (0.033, 0.048, 0.009), bevel=0.001)


def b_mag_coupled(bm):
    for sx in (-0.020, 0.020):
        add_box_clean(bm, (sx, 0.0, -0.072), (0.024, 0.060, 0.144), bevel=0.003)
    for rz in (-0.042, -0.098):
        add_box_clean(bm, (0.0, 0.0, rz), (0.068, 0.036, 0.018), bevel=0.002)


def b_mag_battery_cell(bm):
    add_box_clean(bm, (0.0, 0.0, -0.062), (0.038, 0.076, 0.124), bevel=0.004)
    # Recessed cyan charge window ribs
    add_box_clean(bm, (0.0, 0.0, -0.062), (0.042, 0.046, 0.068), bevel=0.002)
    add_cyl(bm, (0.0, 0.039, -0.062), 0.010, 0.010, 0.010, segs=16, rx=math.pi / 2)


# --- STOCKS (mount at front y=0, extending toward +Y) ---
def b_stk_skeleton(bm):
    add_box_clean(bm, (0.0, 0.012, 0.0), (0.030, 0.024, 0.044), bevel=0.002)
    add_box_clean(bm, (0.0, 0.125, 0.010), (0.016, 0.220, 0.016), bevel=0.002)
    add_box_clean(bm, (0.0, 0.125, -0.038), (0.016, 0.225, 0.016), rx=math.radians(12), bevel=0.002)
    add_box_clean(bm, (0.0, 0.120, -0.015), (0.014, 0.016, 0.068), bevel=0.002)
    add_box_clean(bm, (0.0, 0.236, -0.028), (0.032, 0.022, 0.118), bevel=0.004)


def b_stk_heavy_cheek(bm):
    add_box_clean(bm, (0.0, 0.018, 0.0), (0.034, 0.036, 0.048), bevel=0.003)
    add_box_clean(bm, (0.0, 0.130, -0.016), (0.036, 0.215, 0.088), bevel=0.005)
    # Raised cheek rest
    add_box_clean(bm, (0.0, 0.145, 0.042), (0.030, 0.125, 0.026), bevel=0.004)
    add_box_clean(bm, (0.0, 0.242, -0.024), (0.040, 0.024, 0.122), bevel=0.004)


def b_stk_collapsed_wire(bm):
    add_box_clean(bm, (0.0, 0.016, 0.0), (0.038, 0.032, 0.048), bevel=0.003)
    for sx in (-0.016, 0.016):
        add_cyl(bm, (sx, 0.105, 0.0), 0.005, 0.005, 0.180, segs=14, rx=math.pi / 2)
    add_box_clean(bm, (0.0, 0.198, -0.018), (0.038, 0.016, 0.096), bevel=0.004)


# --- SIGNATURE MODULES (mount at rear/center y=0, forward = -Y) ---
def b_sig_cryo_coil(bm):
    add_cyl(bm, (0.0, -0.060, 0.0), 0.022, 0.022, 0.120, segs=24, rx=math.pi / 2)
    add_coil_rings(bm, -0.020, -0.100, 6, 0.030, 0.008, segs=24)
    for i in range(4):
        rad = math.radians(i * 90 + 45)
        add_box_clean(bm, (math.cos(rad) * 0.031, -0.060, math.sin(rad) * 0.031), (0.008, 0.105, 0.008), ry=-rad)


def b_sig_arc_capacitor(bm):
    add_box_clean(bm, (0.0, -0.042, 0.0), (0.040, 0.084, 0.038), bevel=0.004)
    # Two forward arc prongs
    for sx in (-0.016, 0.016):
        add_box_clean(bm, (sx, -0.108, 0.0), (0.007, 0.056, 0.012), bevel=0.001)
    add_cyl(bm, (0.0, -0.042, 0.024), 0.010, 0.010, 0.016, segs=18)


def b_sig_emp_core(bm):
    add_cyl(bm, (0.0, -0.045, 0.0), 0.020, 0.020, 0.062, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.012, 0.0), 0.030, 0.030, 0.016, segs=24, rx=math.pi / 2)
    add_cyl(bm, (0.0, -0.078, 0.0), 0.030, 0.030, 0.016, segs=24, rx=math.pi / 2)
    # Cage struts around glowing core
    for i in range(6):
        rad = math.radians(i * 60)
        add_box_clean(bm, (math.cos(rad) * 0.029, -0.045, math.sin(rad) * 0.029), (0.006, 0.068, 0.006), ry=-rad)


ATTACHMENTS = [
    ("att_opt_reflex_dot", b_opt_reflex_dot),
    ("optic_holo_reflex", b_optic_holo_reflex),
    ("optic_recon_25x", b_optic_recon_25x),
    ("att_opt_lpvo_6x", b_opt_lpvo_6x),
    ("att_opt_sniper_10x", b_opt_sniper_10x),
    ("optic_thermal_threat", b_optic_thermal_threat),
    ("att_opt_canted_iron", b_opt_canted_iron),
    ("barrel_suppressor", b_barrel_suppressor),
    ("att_brl_suppressor_hex", b_brl_suppressor_hex),
    ("att_brl_compensator", b_brl_compensator),
    ("att_brl_muzzle_brake", b_brl_muzzle_brake),
    ("att_brl_flash_hider", b_brl_flash_hider),
    ("barrel_rifled_choke", b_barrel_rifled_choke),
    ("barrel_accelerator", b_barrel_accelerator),
    ("att_brl_short_cqb", b_brl_short_cqb),
    ("att_grp_vertical_foregrip", b_grp_vertical_foregrip),
    ("att_grp_angled_foregrip", b_grp_angled_foregrip),
    ("att_grp_stubby_grip", b_grp_stubby_grip),
    ("att_grp_bipod_folded", b_grp_bipod_folded),
    ("att_grp_laser_peq", b_grp_laser_peq),
    ("att_grp_tac_flashlight", b_grp_tac_flashlight),
    ("att_grp_underbarrel_gl", b_grp_underbarrel_gl),
    ("att_mag_extended_45", b_mag_extended_45),
    ("mag_extended_drum", b_mag_extended_drum),
    ("mag_speed_pull", b_mag_speed_pull),
    ("mag_heat_vent", b_mag_heat_vent),
    ("att_mag_coupled", b_mag_coupled),
    ("att_mag_battery_cell", b_mag_battery_cell),
    ("att_stk_skeleton", b_stk_skeleton),
    ("att_stk_heavy_cheek", b_stk_heavy_cheek),
    ("att_stk_collapsed_wire", b_stk_collapsed_wire),
    ("att_sig_cryo_coil", b_sig_cryo_coil),
    ("att_sig_arc_capacitor", b_sig_arc_capacitor),
    ("att_sig_emp_core", b_sig_emp_core),
]


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(REVIEW_DIR, exist_ok=True)
    report = []
    preview_paths = []

    for att_id, builder in ATTACHMENTS:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bm = bmesh.new()
        builder(bm)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        mesh = bpy.data.meshes.new(att_id)
        bm.to_mesh(mesh)
        bm.free()

        obj = bpy.data.objects.new(att_id, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)

        # Smart UV unwrap
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
        bpy.ops.object.mode_set(mode="OBJECT")

        mat = bpy.data.materials.new(name=f"M_{att_id}")
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (0.14, 0.16, 0.19, 1.0)
            bsdf.inputs["Metallic"].default_value = 0.72
            bsdf.inputs["Roughness"].default_value = 0.36
        obj.data.materials.append(mat)

        # Tri/non-manifold check
        bm_chk = bmesh.new()
        bm_chk.from_mesh(obj.data)
        nm = sum(1 for e in bm_chk.edges if not e.is_manifold)
        bmesh.ops.triangulate(bm_chk, faces=bm_chk.faces[:])
        tris = len(bm_chk.faces)
        bm_chk.free()

        fbx_path = os.path.join(OUT_DIR, f"{att_id}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=True,
            apply_scale_options="FBX_SCALE_ALL",
            mesh_smooth_type="FACE",
        )

        # Workbench thumbnail for contact sheet
        scene = bpy.context.scene
        scene.render.engine = "BLENDER_WORKBENCH"
        scene.display.shading.light = "STUDIO"
        scene.render.resolution_x = 256
        scene.render.resolution_y = 256
        scene.render.image_settings.file_format = "PNG"
        bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
        min_v = Vector((min(p.x for p in bbox), min(p.y for p in bbox), min(p.z for p in bbox)))
        max_v = Vector((max(p.x for p in bbox), max(p.y for p in bbox), max(p.z for p in bbox)))
        center = (min_v + max_v) * 0.5
        diag = max((max_v - min_v).length, 0.05)
        cdata = bpy.data.cameras.new("Cam")
        cobj = bpy.data.objects.new("Cam", cdata)
        scene.collection.objects.link(cobj)
        scene.camera = cobj
        cobj.location = center + Vector((diag * 1.15, -diag * 1.05, diag * 0.55))
        cobj.rotation_euler = (center - cobj.location).to_track_quat("-Z", "Y").to_euler()
        thumb_path = os.path.join(REVIEW_DIR, f"_{att_id}.png")
        scene.render.filepath = thumb_path
        bpy.ops.render.render(write_still=True)
        preview_paths.append(thumb_path)

        report.append({
            "id": att_id,
            "tris": tris,
            "non_manifold": nm,
            "dims": [round(float(d), 4) for d in obj.dimensions],
            "fbx": fbx_path,
        })
        print(f"ATT_OK  {att_id}: {tris} tris, {nm} non-manifold")

    rep_path = os.path.join(REVIEW_DIR, "attachments_report.json")
    with open(rep_path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    print(f"ATTACHMENTS_DONE: {len(report)} parts -> {rep_path}")


if __name__ == "__main__":
    main()
