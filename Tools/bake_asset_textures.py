"""Bake tangent-space normal (from raw GLB) and procedural BaseMap (AO/curvature wear), plus Mask, then export <id>.fbx."""

import argparse
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


def parse_args():
    raw = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--raw-glb", required=True, type=Path)
    p.add_argument("--reduced-fbx", required=True, type=Path)
    p.add_argument("--exchange-fbx", required=True, type=Path)
    p.add_argument("--id", required=True, help="Game ID, e.g. wpn_ar9_pulse")
    p.add_argument("--tex-size", type=int, default=2048)
    p.add_argument("--category", default="Firearm", help="Asset category")
    p.add_argument("--output-dir", required=True, type=Path)
    return p.parse_args(raw)


def match_high_to_low(high, low):
    # Match bounding-box center & longest-axis scale of high-poly to low-poly
    low_bb = [low.matrix_world @ Vector(c) for c in low.bound_box]
    high_bb = [high.matrix_world @ Vector(c) for c in high.bound_box]
    low_min = Vector((min(v.x for v in low_bb), min(v.y for v in low_bb), min(v.z for v in low_bb)))
    low_max = Vector((max(v.x for v in low_bb), max(v.y for v in low_bb), max(v.z for v in low_bb)))
    high_min = Vector((min(v.x for v in high_bb), min(v.y for v in high_bb), min(v.z for v in high_bb)))
    high_max = Vector((max(v.x for v in high_bb), max(v.y for v in high_bb), max(v.z for v in high_bb)))

    low_size = low_max - low_min
    high_size = high_max - high_min
    s = max(low_size.x, low_size.y, low_size.z) / max(high_size.x, high_size.y, high_size.z, 1e-5)
    high.scale = (s, s, s)
    bpy.context.view_layer.objects.active = high
    high.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    high_bb = [high.matrix_world @ Vector(c) for c in high.bound_box]
    high_center = (
        Vector((min(v.x for v in high_bb), min(v.y for v in high_bb), min(v.z for v in high_bb)))
        + Vector((max(v.x for v in high_bb), max(v.y for v in high_bb), max(v.z for v in high_bb)))
    ) * 0.5
    low_center = (low_min + low_max) * 0.5
    high.location += low_center - high_center
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)


def main():
    args = parse_args()
    args.output_dir.mkdir(parents=True, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 8

    # 1. Import reduced mesh
    bpy.ops.import_scene.fbx(filepath=str(args.reduced_fbx.resolve()))
    low_objs = [o for o in scene.objects if o.type == "MESH"]
    if not low_objs:
        raise RuntimeError(f"No mesh in {args.reduced_fbx}")
    low = low_objs[0]
    low.name = args.id

    # 2. Import exchange FBX to grab Muzzle empty (and high-poly mesh for grenade normal bake)
    before = set(scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(args.exchange_fbx.resolve()))
    added = set(scene.objects) - before
    muzzle_pos = Vector((0.0, 0.3, 0.05))
    exchange_meshes = []
    cat = args.category.lower()
    use_exchange_high = cat in ("grenade", "tactical")
    for o in added:
        if o.type == "EMPTY" and "Muzzle" in o.name:
            muzzle_pos = o.location.copy()
        if use_exchange_high and o.type == "MESH":
            exchange_meshes.append(o)
        else:
            bpy.data.objects.remove(o, do_unlink=True)

    # 3. High-poly source for normal bake (already oriented exchange mesh for grenades/tactical; raw GLB otherwise)
    high = None
    if use_exchange_high and exchange_meshes:
        bpy.ops.object.select_all(action="DESELECT")
        for h in exchange_meshes:
            h.select_set(True)
        bpy.context.view_layer.objects.active = exchange_meshes[0]
        if len(exchange_meshes) > 1:
            bpy.ops.object.join()
        high = bpy.context.view_layer.objects.active
        high.name = f"{args.id}_High"
    else:
        before = set(scene.objects)
        bpy.ops.import_scene.gltf(filepath=str(args.raw_glb.resolve()))
        high_objs = [o for o in (set(scene.objects) - before) if o.type == "MESH"]
        if high_objs:
            bpy.ops.object.select_all(action="DESELECT")
            for h in high_objs:
                h.select_set(True)
            bpy.context.view_layer.objects.active = high_objs[0]
            if len(high_objs) > 1:
                bpy.ops.object.join()
            high = bpy.context.view_layer.objects.active
            high.name = f"{args.id}_High"
            match_high_to_low(high, low)

    sz = args.tex_size

    # 4. Procedural BaseMap material (matte graphite + dark titanium + AO + curvature wear)
    mat = bpy.data.materials.new(name=f"M_{args.id}")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out_node = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

    geom = nt.nodes.new("ShaderNodeNewGeometry")
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 8
    ao.inputs["Distance"].default_value = 0.08

    ramp_wear = nt.nodes.new("ShaderNodeValToRGB")
    ramp_wear.color_ramp.elements[0].position = 0.45
    ramp_wear.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
    ramp_wear.color_ramp.elements[1].position = 0.62
    ramp_wear.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
    nt.links.new(geom.outputs["Pointiness"], ramp_wear.inputs["Fac"])

    mix_base = nt.nodes.new("ShaderNodeMix")
    mix_base.data_type = "RGBA"
    mix_base.inputs["A"].default_value = (0.09, 0.10, 0.12, 1.0)  # matte graphite
    mix_base.inputs["B"].default_value = (0.22, 0.24, 0.27, 1.0)  # dark titanium edge wear
    nt.links.new(ramp_wear.outputs["Color"], mix_base.inputs["Factor"])

    mix_ao = nt.nodes.new("ShaderNodeMix")
    mix_ao.data_type = "RGBA"
    mix_ao.blend_type = "MULTIPLY"
    mix_ao.inputs["Factor"].default_value = 0.75
    nt.links.new(mix_base.outputs["Result"], mix_ao.inputs["A"])
    nt.links.new(ao.outputs["Color"], mix_ao.inputs["B"])
    nt.links.new(mix_ao.outputs["Result"], bsdf.inputs["Base Color"])

    low.data.materials.clear()
    low.data.materials.append(mat)
    for p in low.data.polygons:
        p.material_index = 0

    # 5. Bake BaseMap
    base_img = bpy.data.images.new(f"{args.id}_BaseMap", width=sz, height=sz, alpha=False)
    tex_node = nt.nodes.new("ShaderNodeTexImage")
    tex_node.image = base_img
    nt.nodes.active = tex_node

    bpy.ops.object.select_all(action="DESELECT")
    low.select_set(True)
    bpy.context.view_layer.objects.active = low
    scene.cycles.bake_type = "DIFFUSE"
    scene.render.bake.use_pass_direct = False
    scene.render.bake.use_pass_indirect = False
    scene.render.bake.use_pass_color = True
    scene.render.bake.use_selected_to_active = False
    scene.render.bake.margin = 4
    bpy.ops.object.bake(type="DIFFUSE")

    base_path = args.output_dir / f"{args.id}_BaseMap.png"
    base_img.filepath_raw = str(base_path.resolve())
    base_img.file_format = "PNG"
    base_img.save()

    # 6. Bake Tangent-Space Normal from high-poly to low-poly
    norm_img = bpy.data.images.new(f"{args.id}_Normal", width=sz, height=sz, alpha=False)
    norm_img.colorspace_settings.name = "Non-Color"
    tex_node.image = norm_img
    nt.nodes.active = tex_node

    if high is not None:
        bpy.ops.object.select_all(action="DESELECT")
        high.select_set(True)
        low.select_set(True)
        bpy.context.view_layer.objects.active = low
        scene.cycles.bake_type = "NORMAL"
        scene.render.bake.normal_space = "TANGENT"
        scene.render.bake.use_selected_to_active = True
        scene.render.bake.cage_extrusion = 0.015 if use_exchange_high else 0.05
        scene.render.bake.margin = 4
        bpy.ops.object.bake(type="NORMAL")
        bpy.data.objects.remove(high, do_unlink=True)
    else:
        norm_img.pixels.foreach_set([0.5, 0.5, 1.0, 1.0] * (sz * sz))

    norm_path = args.output_dir / f"{args.id}_Normal.png"
    norm_img.filepath_raw = str(norm_path.resolve())
    norm_img.file_format = "PNG"
    norm_img.save()

    # 7. Mask: black fallback
    mask_img = bpy.data.images.new(f"{args.id}_Mask", width=sz, height=sz, alpha=False)
    mask_img.pixels.foreach_set([0.0, 0.0, 0.0, 1.0] * (sz * sz))
    mask_path = args.output_dir / f"{args.id}_Mask.png"
    mask_img.filepath_raw = str(mask_path.resolve())
    mask_img.file_format = "PNG"
    mask_img.save()

    # Clean up temporary bake node
    nt.nodes.remove(tex_node)

    # Add Muzzle empty for non-grenade/tactical assets
    if not use_exchange_high:
        muzzle = bpy.data.objects.new("Muzzle", None)
        muzzle.empty_display_type = "PLAIN_AXES"
        muzzle.empty_display_size = 0.05
        muzzle.location = muzzle_pos
        bpy.context.collection.objects.link(muzzle)

    # Stats
    bm = bmesh.new()
    bm.from_mesh(low.data)
    tris = sum(max(1, len(f.verts) - 2) for f in bm.faces)
    nm = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()

    # Export final <id>.fbx
    out_fbx = args.output_dir / f"{args.id}.fbx"
    bpy.ops.export_scene.fbx(
        filepath=str(out_fbx.resolve()),
        use_selection=False,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
    print(f"GAME_READY_OK: {args.id} | tris={tris} | non_manifold={nm} | tex={sz} | accent_mask=black_fallback")


if __name__ == "__main__":
    main()
