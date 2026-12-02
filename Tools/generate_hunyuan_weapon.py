"""Generate one or more raw static weapon meshes using the installed Hunyuan3D-2mini runtime."""

from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import time


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", required=True, nargs="+", type=Path, help="One or more source PNGs; processed sequentially")
    parser.add_argument("--output-dir", type=Path, help="Shared output folder (defaults to each source's parent/3D weapon assets)")
    parser.add_argument("--steps", type=int, default=30)
    parser.add_argument("--guidance-scale", type=float, default=5.0)
    parser.add_argument("--octree-resolution", type=int, default=256)
    parser.add_argument("--num-chunks", type=int, default=8000)
    parser.add_argument("--seed", type=int, default=1234)
    parser.add_argument("--overwrite", action="store_true", help="Replace this asset's existing generated outputs")
    args = parser.parse_args()

    sources = [source.resolve() for source in args.input]
    missing_sources = [source for source in sources if not source.is_file()]
    if missing_sources:
        parser.error("Input image(s) do not exist: " + ", ".join(map(str, missing_sources)))

    tool_root = Path(r"C:\Tools\Hunyuan3D-2")
    if not (tool_root / ".venv" / "Scripts" / "python.exe").is_file():
        parser.error(f"Expected Hunyuan3D virtual environment under {tool_root}")

    # Reuse the already downloaded checkpoints; do not attempt a network fetch.
    cache_root = tool_root / "model_cache"
    os.environ["HF_HOME"] = str(cache_root)
    os.environ["HF_HUB_CACHE"] = str(cache_root / "hub")
    os.environ["HF_HUB_OFFLINE"] = "1"
    os.environ["TRANSFORMERS_OFFLINE"] = "1"
    os.environ.pop("U2NET_HOME", None)
    os.environ["REMBG_HOME"] = str(Path.home() / ".rembg")

    from PIL import Image
    import torch
    from rembg import new_session, remove
    from hy3dgen.shapegen import Hunyuan3DDiTFlowMatchingPipeline
    from hy3dgen.shapegen.pipelines import export_to_trimesh

    jobs = []
    output_paths = set()
    for source in sources:
        output_dir = (args.output_dir or source.parent / "3D weapon assets").resolve()
        stem = source.stem
        paths = (
            output_dir / f"{stem}_input_rgba.png",
            output_dir / f"{stem}_hunyuan3d-2mini_raw.glb",
            output_dir / f"{stem}_hunyuan3d-2mini_metadata.json",
        )
        duplicate = output_paths.intersection(paths)
        if duplicate:
            parser.error("Multiple inputs resolve to the same output names: " + ", ".join(map(str, duplicate)))
        output_paths.update(paths)
        existing = [path for path in paths if path.exists()]
        if existing and not args.overwrite:
            parser.error("Output already exists; preserving it. Pass --overwrite only if replacement is intended: " + ", ".join(map(str, existing)))
        jobs.append((source, output_dir, *paths))

    if not torch.cuda.is_available():
        raise RuntimeError("CUDA is unavailable; expected the previously verified NVIDIA GPU runtime.")

    for _, output_dir, input_rgba_path, _, _ in jobs:
        output_dir.mkdir(parents=True, exist_ok=True)

    print(f"Loading cached Hunyuan3D-2mini weights from {cache_root}", flush=True)
    pipeline = Hunyuan3DDiTFlowMatchingPipeline.from_pretrained(
        "tencent/Hunyuan3D-2mini",
        subfolder="hunyuan3d-dit-v2-mini",
        use_safetensors=True,
        device="cuda",
    )

    remover = new_session("bria-rmbg")
    for index, (source, _, input_rgba_path, raw_mesh_path, metadata_path) in enumerate(jobs, start=1):
        started = time.time()
        print(f"[{index}/{len(jobs)}] Preparing {source.name} with BRIA background removal...", flush=True)
        with Image.open(source) as source_image:
            source_rgb = source_image.convert("RGB")
            rgba_image = remove(source_rgb, session=remover, bgcolor=[255, 255, 255, 0])
        if rgba_image.mode != "RGBA":
            rgba_image = rgba_image.convert("RGBA")
        rgba_image.save(input_rgba_path)
        print(f"[{index}/{len(jobs)}] Generating {source.name} on CUDA...", flush=True)
        generator = torch.Generator().manual_seed(args.seed)
        outputs = pipeline(
            image=rgba_image,
            num_inference_steps=args.steps,
            guidance_scale=args.guidance_scale,
            generator=generator,
            octree_resolution=args.octree_resolution,
            num_chunks=args.num_chunks,
            output_type="mesh",
        )
        mesh = export_to_trimesh(outputs)[0]
        mesh.export(str(raw_mesh_path))

        metadata = {
            "source_image": str(source),
            "prepared_image": str(input_rgba_path),
            "raw_mesh": str(raw_mesh_path),
            "provider": "Local Tencent Hunyuan3D-2mini",
            "subfolder": "hunyuan3d-dit-v2-mini",
            "background_removal": "BRIA RMBG via rembg",
            "settings": {
                "steps": args.steps,
                "guidance_scale": args.guidance_scale,
                "octree_resolution": args.octree_resolution,
                "num_chunks": args.num_chunks,
                "seed": args.seed,
                "device": torch.cuda.get_device_name(0),
                "precision": "pipeline default FP16",
                "batch_order": index,
                "batch_size": len(jobs),
            },
            "mesh": {
                "vertices": int(len(mesh.vertices)),
                "faces": int(len(mesh.faces)),
                "bounds": mesh.bounds.tolist(),
            },
            "elapsed_seconds": round(time.time() - started, 2),
            "stage": "raw generated geometry; not yet DCC-cleaned, Unity-imported, or runtime-verified",
            "release_terms": "pending review; do not treat as release-cleared",
        }
        metadata_path.write_text(json.dumps(metadata, indent=2), encoding="utf-8")
        print(json.dumps(metadata, indent=2), flush=True)
        del source_rgb, rgba_image, generator, outputs, mesh
        torch.cuda.empty_cache()

    del pipeline, remover
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
