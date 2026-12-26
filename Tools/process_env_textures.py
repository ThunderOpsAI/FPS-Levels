#!/usr/bin/env python3
"""Process raw 2D environment textures into 1024x1024 URP Lit maps and a 2x2 tiled contact sheet."""

from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REPO_ROOT = Path(__file__).resolve().parent.parent
RAW_DIR = REPO_ROOT / "Assets" / "Art" / "Environment" / "Textures" / "Raw"
OUT_DIR = REPO_ROOT / "Assets" / "Art" / "Environment" / "Textures"
REVIEW_DIR = OUT_DIR / "_review"

SIZE = 1024

# (metallic_base, smoothness_min, smoothness_max, normal_strength)
MATERIAL_PROFILES = {
    "tex_concrete_floor_clean": (0.0, 0.12, 0.28, 2.2),
    "tex_concrete_floor_worn": (0.0, 0.10, 0.35, 3.0),
    "tex_concrete_wall": (0.0, 0.12, 0.30, 2.8),
    "tex_steel_graphite": (0.72, 0.35, 0.58, 2.2),
    "tex_steel_titanium": (0.82, 0.42, 0.65, 2.0),
    "tex_grating": (0.85, 0.40, 0.62, 3.5),
    "tex_hazard_stripes": (0.55, 0.25, 0.52, 2.5),
    "tex_rubber_floor": (0.0, 0.18, 0.38, 2.8),
    "tex_grip_panel": (0.65, 0.35, 0.60, 2.5),
    # P1 Round 3 — present in Raw/
    "tex_cables_conduit_trim": (0.55, 0.25, 0.55, 3.2),
    "tex_dirt_gravel_ground": (0.0, 0.06, 0.18, 3.4),
    # P1 Round 3 — PENDING hooks (drop raw PNG into Raw/ and re-run)
    "tex_wood_planks_weathered": (0.0, 0.10, 0.24, 3.0),
    "tex_wood_plywood_osb": (0.0, 0.08, 0.20, 2.6),
    "tex_concrete_bunker_ribbed": (0.0, 0.12, 0.28, 3.4),
    "tex_concrete_cracked_asphalt": (0.0, 0.08, 0.22, 3.2),
    "tex_corrugated_metal_rusted": (0.68, 0.20, 0.45, 3.3),
    "tex_painted_plaster_scuffed": (0.0, 0.10, 0.25, 2.4),
    "tex_brick_industrial": (0.0, 0.08, 0.20, 3.5),
    "tex_reinforced_glass_wired": (0.15, 0.72, 0.90, 2.2),
}

ROUND3_IDS = (
    "tex_cables_conduit_trim",
    "tex_dirt_gravel_ground",
    "tex_wood_planks_weathered",
    "tex_wood_plywood_osb",
    "tex_concrete_bunker_ribbed",
    "tex_concrete_cracked_asphalt",
    "tex_corrugated_metal_rusted",
    "tex_painted_plaster_scuffed",
    "tex_brick_industrial",
    "tex_reinforced_glass_wired",
)


def make_seamless(arr: np.ndarray, margin: int = 32, threshold: float = 12.0) -> tuple[np.ndarray, float]:
    """Check edge seam delta; if above threshold, apply symmetric toroidal cosine blend."""
    top_bot_diff = np.mean(np.abs(arr[0].astype(np.float32) - arr[-1].astype(np.float32)))
    left_right_diff = np.mean(np.abs(arr[:, 0].astype(np.float32) - arr[:, -1].astype(np.float32)))
    seam_score = float(max(top_bot_diff, left_right_diff))
    if seam_score <= threshold:
        return arr, seam_score

    h, w, _ = arr.shape
    rolled = np.roll(np.roll(arr, h // 2, axis=0), w // 2, axis=1).astype(np.float32)
    orig = arr.astype(np.float32)

    y = np.linspace(-1.0, 1.0, h)[:, None]
    x = np.linspace(-1.0, 1.0, w)[None, :]
    # Smooth weight: 1 near center, 0 near borders
    wy = np.clip((1.0 - np.abs(y)) * (h / (2.0 * margin)), 0.0, 1.0)
    wx = np.clip((1.0 - np.abs(x)) * (w / (2.0 * margin)), 0.0, 1.0)
    w_center = (0.5 - 0.5 * np.cos(np.pi * np.minimum(wy, wx)))[..., None]

    blended = orig * w_center + rolled * (1.0 - w_center)
    return np.clip(blended, 0, 255).astype(np.uint8), seam_score


def compute_normal_map(lum: np.ndarray, strength: float) -> np.ndarray:
    """Derive tangent-space OpenGL (+Y) normal map from luminance with wrap-around Sobel-like gradients."""
    h = lum.astype(np.float32) / 255.0
    # Wrap-around finite differences for seamless normals
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5 * strength

    nx = -dx
    ny = dy  # OpenGL +Y up
    nz = np.ones_like(h)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6

    r = np.clip((nx / norm * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    g = np.clip((ny / norm * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    b = np.clip((nz / norm * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    return np.stack([r, g, b], axis=-1)


def compute_metallic_smoothness(lum: np.ndarray, profile: tuple[float, float, float, float]) -> np.ndarray:
    """Pack URP Lit MetallicSmoothness: R = metallic, G/B = 0, A = smoothness."""
    metallic_val, s_min, s_max, _ = profile
    lum_norm = lum.astype(np.float32) / 255.0
    smoothness = s_min + (s_max - s_min) * lum_norm

    r = np.full(lum.shape, int(np.clip(metallic_val * 255.0, 0, 255)), dtype=np.uint8)
    g = np.zeros(lum.shape, dtype=np.uint8)
    b = np.zeros(lum.shape, dtype=np.uint8)
    a = np.clip(smoothness * 255.0, 0, 255).astype(np.uint8)
    return np.stack([r, g, b, a], axis=-1)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    REVIEW_DIR.mkdir(parents=True, exist_ok=True)

    raw_files = sorted(RAW_DIR.glob("tex_*.png"))
    if not raw_files:
        raise FileNotFoundError(f"No raw textures found in {RAW_DIR}")

    tiles = []
    for raw_path in raw_files:
        tex_id = raw_path.stem
        profile = MATERIAL_PROFILES.get(tex_id, (0.0, 0.15, 0.35, 2.5))

        img = Image.open(raw_path).convert("RGB")
        if img.size != (SIZE, SIZE):
            img = img.resize((SIZE, SIZE), Image.Resampling.LANCZOS)

        arr = np.array(img, dtype=np.uint8)
        arr_seamless, seam_score = make_seamless(arr)

        base_path = OUT_DIR / f"{tex_id}_BaseMap.png"
        Image.fromarray(arr_seamless, mode="RGB").save(base_path, optimize=True)

        lum = np.array(Image.fromarray(arr_seamless, mode="RGB").convert("L"), dtype=np.uint8)
        normal_arr = compute_normal_map(lum, profile[3])
        normal_path = OUT_DIR / f"{tex_id}_Normal.png"
        Image.fromarray(normal_arr, mode="RGB").save(normal_path, optimize=True)

        ms_arr = compute_metallic_smoothness(lum, profile)
        ms_path = OUT_DIR / f"{tex_id}_MetallicSmoothness.png"
        Image.fromarray(ms_arr, mode="RGBA").save(ms_path, optimize=True)

        # Build 2x2 tiled preview (512x512 cell)
        small = Image.fromarray(arr_seamless, mode="RGB").resize((256, 256), Image.Resampling.BILINEAR)
        cell = Image.new("RGB", (512, 512))
        cell.paste(small, (0, 0))
        cell.paste(small, (256, 0))
        cell.paste(small, (0, 256))
        cell.paste(small, (256, 256))
        draw = ImageDraw.Draw(cell)
        draw.rectangle([0, 0, 512, 24], fill=(15, 18, 24))
        draw.text((8, 6), f"{tex_id} (seam={seam_score:.1f})", fill=(0, 230, 255))
        tiles.append(cell)
        print(f"Processed {tex_id}: seam={seam_score:.1f} -> {base_path.name}, {normal_path.name}, {ms_path.name}")

    # 3x3 grid of 2x2 tiled cells = 1536x1536 contact sheet
    sheet = Image.new("RGB", (1536, 1536), (12, 14, 18))
    for idx, tile in enumerate(tiles[:9]):
        gx = (idx % 3) * 512
        gy = (idx // 3) * 512
        sheet.paste(tile, (gx, gy))

    # Save round 3 tiling sheet for the new textures (leave original 9-texture sheet intact)
    round3_tiles = []
    for rid in ROUND3_IDS:
        bp = OUT_DIR / f"{rid}_BaseMap.png"
        if not bp.is_file():
            print(f"PENDING  {rid} (raw PNG missing)")
            continue
        small = Image.open(bp).convert("RGB").resize((256, 256), Image.Resampling.BILINEAR)
        cell = Image.new("RGB", (512, 512))
        cell.paste(small, (0, 0))
        cell.paste(small, (256, 0))
        cell.paste(small, (0, 256))
        cell.paste(small, (256, 256))
        draw = ImageDraw.Draw(cell)
        draw.rectangle([0, 0, 512, 24], fill=(15, 18, 24))
        draw.text((8, 6), f"{rid} (2x2 seamless)", fill=(0, 230, 255))
        round3_tiles.append(cell)
    if round3_tiles:
        cols = min(2, len(round3_tiles))
        rows = (len(round3_tiles) + cols - 1) // cols
        r3_sheet = Image.new("RGB", (cols * 512, rows * 512), (12, 14, 18))
        for idx, tile in enumerate(round3_tiles):
            r3_sheet.paste(tile, ((idx % cols) * 512, (idx // cols) * 512))
        r3_path = REVIEW_DIR / "env_textures_round3_tiling.png"
        r3_sheet.save(r3_path, optimize=True)
        print(f"Round 3 tiling sheet saved: {r3_path} ({len(round3_tiles)} processed)")


if __name__ == "__main__":
    main()
