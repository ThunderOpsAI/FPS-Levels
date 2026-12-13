---
name: nba-jersey
description: Create production-quality retro or modern NBA jerseys for GTA V (MP Male/Female) and 3D clothing pipelines. Use when user asks to create an NBA jersey (e.g. "/NBA_Jersey.md Shaq Magic Jersey", "create Michael Jordan Bulls jersey", "make a basketball jersey"), provides a reference photo, or wants procedural PBR jersey generation with clean UV unwrapping and FiveM export.
---

# NBA Jersey Skill

Generate production-grade NBA jerseys for 3D and GTA V / FiveM modding. Ensures zero aspect distortion, identical horizontal/vertical texel densities, authentic procedural eyelet weave normal maps, satin roughness on printed twill, and automated resource packaging.

## Invocation

```bash
/NBA_Jersey.md [Player Name] [Team] [Year / Style]
# Example:
/NBA_Jersey.md Shaq Magic Jersey
```
The user will drop in a reference photo of the jersey.

---

## Pipeline Principles

### 1. Single Source of Truth
Never create UVs independently of texture coordinates. Both `generate_jersey_mesh.py` and `generate_jersey_textures.py` must import a unified `jersey_layout.py`.

Key coordinate rules:
- **Texel Density:** `PX_PER_M = 2000.0` for both horizontal and vertical axes to prevent squashing/stretching.
- **Front Island ($+Y$ facing):** Viewer's right maps to $-X$:
  ```python
  px = FRONT_CX - x * PX_PER_M
  py = TOP_MARGIN_PX + (Z_TOP - z) * PX_PER_M
  ```
- **Back Island ($-Y$ facing):** Viewer's right maps to $+X$:
  ```python
  px = BACK_CX + x * PX_PER_M
  py = TOP_MARGIN_PX + (Z_TOP - z) * PX_PER_M
  ```
- **Trim:** Armhole and neck ribbing follow real 3D seam curves (`trim_polylines`), never straight atlas bars.

### 2. Texture & PBR Shader Behavior
- **Base Fabric:** Breathable eyelet mesh with procedural normal pore depression. Roughness $\approx 175$ ($0.68$).
- **Printed Graphics (Wordmark, Numbers, Logos):** Flatten the normal map porosity under artwork alpha (`h *= (1.0 - art_alpha)`). Satin twill sheen roughness $\approx 65$ ($0.25$).

### 3. Procedural Number Smoothing
Avoid paid commercial number fonts. Extract digit masks from reference images, upscale $6\times$, apply Gaussian softening + thresholding (SDF), and dilate for clean keyline borders (`build_number.py`).

---

## Standard Execution Steps

1. **Setup Workspace:** Create `models/streetwear/[name]/` and `textures/streetwear/[name]/`.
2. **Setup Layout & Mesh:** Run `scripts/generate_jersey_mesh.py` linking `jersey_layout.py` with 3mm cloth solidify and subsurf.
3. **Generate Textures:** Run `scripts/generate_jersey_textures.py` to produce diffuse, normal, and roughness maps.
4. **Render Verification:** Run `scripts/render_jersey_preview.py` to produce studio previews (`front_closeup.png`, `back_closeup.png`, `showcase_preview.png`).
5. **Package FiveM:** Run `python3 scripts/package_resource.py --name [name] --author "Studio"`.
