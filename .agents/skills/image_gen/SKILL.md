---
name: image_gen
description: Produce the standard 8-image marketplace gallery (eBay, Amazon, own site) for a printed cloth-top / natural-rubber mousepad from ONE source photo of the pad. Use whenever asked to make listing images, product photos, packshots, lifestyle shots, infographics or macro shots for any mousepad or desk mat design, including new anime designs. Artwork must never be redrawn by a generative model - it is rectified from the source photo and composited; generative tools only make scenes.
---

# Mousepad listing images

Deliver exactly these 8 images per design: cutout, base_reveal, edge_macro, fabric_macro, floating_packshot, infographic, lifestyle, split_showcase. Reference gold set: the "Fiery Goku & Bardock" set
(see `references/shot-specs.md`). Match its look, not its exact pixels.

## The one rule that matters

**Never let a generative model redraw the artwork.** Every earlier failure came from
image models re-inventing faces, poses, colours or text on the pad. Instead:

1. Rectify the pad from the source photo into a flat, straight-on artwork file.
2. Build deterministic shots with `scripts/padtools.py` (no AI).
3. For scene shots, generate the scene with a **blank / neutral-print pad**, then
   composite the real artwork in with `padtools.py composite`.
4. Run the fidelity gate on every shot that contains the artwork. No pass, no ship.

If a shot cannot be made to pass in 2 attempts, mark it `NEEDS_HUMAN`, move on, and report.

## Inputs (per design)

- `SRC`: one photo of the pad on a light plain background (may be angled).
- `NAME`: design name, used in filenames: `<NAME>_<shot>.jpg`.
- `ASPECT`: width/height of the physical pad. **Do not trust the photo's aspect if the
  photo is angled** (perspective distorts it). The stock pad is 240x200x3 mm (aspect 1.2),
  but some designs are wider. If `padtools.py rectify` prints a `measured_aspect` more than
  ~8% away from the aspect you used, STOP and ask the owner for the real dimensions.
- Never invent specs. Size text on the infographic must match the real pad.

## Workflow

### 0. Setup
```bash
python scripts/padtools.py rectify SRC out/<NAME>_flat.png --aspect <ASPECT>
```
Open `<NAME>_flat.png`. Confirm: straight edges, no background visible except the four
rounded corners, no glare. If the source is too low-res (<1000 px on the long side),
run Real-ESRGAN x2/x4 on the flat file (never on the scene), then re-check.
If faces look soft, GFPGAN may be used on the flat file only, at low strength (<=0.4), and
the fidelity gate must still pass against the un-restored flat.

### 1. Deterministic shots (no AI, always reproducible)
| Shot | Command |
|---|---|
| `cutout` (transparent PNG) | `padtools.py cutout flat.png out/<NAME>_cutout.png` |
| `cutout` white version (use as the marketplace main image, image 1 on eBay/Amazon) | `padtools.py packshot cutout.png out/<NAME>_cutout_white.jpg` |
| `infographic` | `padtools.py infographic cutout.png out/<NAME>_infographic.jpg --line "Micro-weave cloth\|Smooth, low-friction glide tuned for precision tracking" --line "3mm natural rubber base\|Heavy-duty textured grip eliminates desk slippage" --line "Compact gaming size\|<W>mm x <H>mm x 3mm"` |
| `split_showcase` | `padtools.py split top.jpg bottom.jpg out/<NAME>_split_showcase.jpg` (top = crop of flat art / fabric detail, bottom = edge macro) |

All text on images is drawn by PIL. Never ask a diffusion model to render text.

### 2. Scene shots (ComfyUI + composite)
Shots: `base_reveal`, `edge_macro`, `fabric_macro`, `floating_packshot`, `lifestyle`.

For each:
1. Generate the scene with ComfyUI using the prompt template in `references/shot-specs.md`,
   with the pad described as **"a plain mid-grey mousepad, no print, no logos, no text"**.
2. Find the pad's 4 corners in the generated scene (visually or with the same edge-line
   method as `find_pad_quad`).
3. `padtools.py composite scene.jpg flat.png out/<NAME>_<shot>.jpg --quad x1,y1,...`
4. For `base_reveal`, composite onto the visible top surface only; the folded-over rubber
   underside stays as generated (it is meant to be plain black woven rubber).
5. For `fabric_macro` and `edge_macro`: the crop of the real flat artwork with a shallow
   depth-of-field blur and a subtle weave texture overlay is acceptable and preferred over
   generating it. Edge macro: the printed surface must be a real crop of the flat art
   pasted onto the generated edge/thickness render.

### 3. QA gate (every shot containing artwork)
```bash
python scripts/padtools.py fidelity out/<NAME>_<shot>.jpg out/<NAME>_flat.png
```
Exit code 0 = pass. Non-zero = artwork not found or drifted. Calibrate the SSIM threshold
on the gold set (the original Goku & Bardock lifestyle shot FAILS the gate because the
model changed Bardock's expression; its floating packshot passes at ~0.67).
Also visually check each image for:
- no invented brand logos (no ASUS, Logitech, Razer, etc.; scenes must be brand-free)
- no extra or missing characters, no altered text or logos in the artwork
- pad proportions match the real pad, rounded corners, ~3 mm thickness visible on edges
- no floating artefacts, no melted hands/keyboard keys in lifestyle shots

## Output contract

```
out/<NAME>/
  <NAME>_flat.png                (working file, not for upload)
  <NAME>_cutout.png              transparent PNG (site / editing)
  <NAME>_cutout_white.jpg        2048x2048 white background = marketplace main image
  <NAME>_lifestyle.jpg
  <NAME>_infographic.jpg
  <NAME>_base_reveal.jpg
  <NAME>_floating_packshot.jpg
  <NAME>_fabric_macro.jpg
  <NAME>_edge_macro.jpg
  <NAME>_split_showcase.jpg
  report.json                    per shot: method, fidelity score, pass/fail, notes
```
Marketplace rules: image 1 on eBay/Amazon should be the plain white-background version
(`cutout_white`) with the product filling most of the frame and no text or badges.
Longest side 1600 px or more. JPEG quality 92 to 95.

## Do not

- Do not run Real-ESRGAN, GFPGAN or any generative model over a finished shot that contains
  the artwork. Restoration only ever runs on the flat file.
- Do not add watermarks, badges, "SALE" text or claims (waterproof, RGB, etc.) that the product doesn't have.
- Do not change the gold-set look (light grey backdrop, same three infographic blocks).
- Do not proceed to the next design until this design's `report.json` is complete.
- Do not guess dimensions, materials or the design's character names in on-image text.

## Report format

End every run with a short table: shot, method (deterministic / composite), fidelity score,
status, and anything that needs a human decision.
