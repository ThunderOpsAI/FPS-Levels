#!/usr/bin/env python3
"""Process raw 2D VFX sprites into 512x512 RGBA mobile-ready textures + contact sheet."""

from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

REPO_ROOT = Path(__file__).resolve().parent.parent
RAW_DIR = REPO_ROOT / "Assets" / "Art" / "VFX" / "Raw"
OUT_DIR = REPO_ROOT / "Assets" / "Art" / "VFX" / "Textures"
REVIEW_DIR = REPO_ROOT / "Assets" / "Art" / "VFX" / "_review"
TARGET_SIZE = 512


def radial_fade_mask(size: int, inner: float = 0.72, outer: float = 0.98) -> np.ndarray:
    """Return a [size, size] float32 mask in [0, 1] that fades smoothly to 0 at borders."""
    coords = np.linspace(-1.0, 1.0, size, dtype=np.float32)
    yy, xx = np.meshgrid(coords, coords, indexing="ij")
    dist = np.sqrt(xx * xx + yy * yy)
    t = np.clip((dist - inner) / (outer - inner), 0.0, 1.0)
    # Smoothstep
    fade = 1.0 - (t * t * (3.0 - 2.0 * t))
    return fade


def load_resized_rgb(path: Path, size: int = TARGET_SIZE) -> np.ndarray:
    img = Image.open(path).convert("RGB").resize((size, size), Image.Resampling.LANCZOS)
    return np.asarray(img, dtype=np.float32) / 255.0


def luminance(rgb: np.ndarray) -> np.ndarray:
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def process_additive(rgb: np.ndarray, fade: np.ndarray) -> np.ndarray:
    """Crush near-black noise to (0,0,0), apply radial fade, set alpha from luminance."""
    lum = luminance(rgb)
    # Smoothly crush noise below 0.04
    noise_gate = np.clip((lum - 0.03) / (0.10 - 0.03), 0.0, 1.0)
    rgb_clean = rgb * noise_gate[..., None] * fade[..., None]
    alpha = np.clip(luminance(rgb_clean) * 1.15, 0.0, 1.0) * fade
    rgba = np.dstack([rgb_clean, alpha])
    return (np.clip(rgba, 0.0, 1.0) * 255.0).astype(np.uint8)


def process_smoke(rgb: np.ndarray, fade: np.ndarray) -> np.ndarray:
    """Extract soft alpha from luminance on black bg, keep neutral grey/white RGB for tinting."""
    lum = luminance(rgb)
    alpha = np.clip((lum - 0.03) / (0.85 - 0.03), 0.0, 1.0) * fade
    # Neutral off-white RGB so Unity ParticleSystem vertex color tints cleanly without dark fringes
    neutral_rgb = np.full_like(rgb, 235.0 / 255.0)
    rgba = np.dstack([neutral_rgb, alpha])
    return (np.clip(rgba, 0.0, 1.0) * 255.0).astype(np.uint8)


def process_scorch_decal(rgb: np.ndarray, fade: np.ndarray) -> np.ndarray:
    """Invert white background to alpha=0, black scorch to opaque dark charcoal RGB."""
    lum = luminance(rgb)
    # White (>0.92) -> 0, dark (<0.25) -> 1
    alpha = np.clip((0.92 - lum) / (0.92 - 0.25), 0.0, 1.0) * fade
    charcoal_rgb = np.zeros_like(rgb)
    charcoal_rgb[..., 0] = 20.0 / 255.0
    charcoal_rgb[..., 1] = 20.0 / 255.0
    charcoal_rgb[..., 2] = 22.0 / 255.0
    rgba = np.dstack([charcoal_rgb, alpha])
    return (np.clip(rgba, 0.0, 1.0) * 255.0).astype(np.uint8)


def make_checkerboard(width: int, height: int, tile: int = 16) -> Image.Image:
    yy, xx = np.mgrid[0:height, 0:width]
    board = ((xx // tile) + (yy // tile)) % 2
    arr = np.where(board[..., None] == 0, 185, 125).astype(np.uint8)
    arr = np.repeat(arr, 3, axis=2)
    return Image.fromarray(arr, mode="RGB")


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    REVIEW_DIR.mkdir(parents=True, exist_ok=True)

    fade = radial_fade_mask(TARGET_SIZE)
    specs = [
        ("vfx_muzzle_flash", process_additive),
        ("vfx_smoke_puff", process_smoke),
        ("vfx_spark", process_additive),
        ("vfx_scorch_decal", process_scorch_decal),
    ]

    processed_images: list[tuple[str, Image.Image]] = []
    for name, fn in specs:
        raw_path = RAW_DIR / f"{name}.png"
        out_path = OUT_DIR / f"{name}.png"
        rgb = load_resized_rgb(raw_path, TARGET_SIZE)
        rgba = fn(rgb, fade)
        out_img = Image.fromarray(rgba, mode="RGBA")
        out_img.save(out_path, format="PNG")
        processed_images.append((name, out_img))
        print(f"Processed {out_path} ({out_img.size[0]}x{out_img.size[1]} {out_img.mode})")

    # Build 2x2 contact sheet on checkerboard
    thumb = 256
    pad = 16
    label_h = 24
    cell_w = thumb
    cell_h = thumb + label_h
    sheet_w = pad * 3 + cell_w * 2
    sheet_h = pad * 3 + cell_h * 2

    sheet = make_checkerboard(sheet_w, sheet_h, tile=16).convert("RGBA")
    draw = ImageDraw.Draw(sheet)

    for idx, (name, img) in enumerate(processed_images):
        col = idx % 2
        row = idx // 2
        x = pad + col * (cell_w + pad)
        y = pad + row * (cell_h + pad)
        thumb_img = img.resize((thumb, thumb), Image.Resampling.LANCZOS)
        sheet.alpha_composite(thumb_img, dest=(x, y))
        draw.rectangle([x, y + thumb, x + thumb, y + thumb + label_h], fill=(24, 24, 28, 230))
        draw.text((x + 8, y + thumb + 5), name, fill=(240, 240, 240, 255))

    contact_path = REVIEW_DIR / "vfx_contact_sheet.png"
    sheet.convert("RGB").save(contact_path, format="PNG")
    print(f"Saved contact sheet: {contact_path}")


if __name__ == "__main__":
    main()
