# FPS Levels

A Call of Duty-inspired 3D first-person tactical campaign game built with React, TypeScript, Tailwind CSS, and Three.js.

## Story Mode — Mission 01: Operation Iron Corridor
Advance through a linear, multi-sector military-industrial compound across four sequential tactical objectives with mid-mission checkpoints and commander radio briefings:

1. **Sector 1 — Convoy Road & Outer Checkpoint**: Breach the barricaded checkpoint defended by forward HoverBot patrols and a defense Turret. Acquire the Jetpack Rig and MP7A1 SMG from the forward supply drop.
2. **Sector 2 — Freight Yard**: Navigate shipping container lanes, grapple onto elevated catwalks, acquire the M870 Breacher and M24 Marksman sniper rifle, and destroy the armored Defense Relay Core.
3. **Sector 3 — Overpass & Command Depot**: Cross the industrial overpass via ramps, Grappling Hook anchors, or Jetpack thrust, pick up the M32 Grenade Launcher, and clear the Command Yard garrison.
4. **Sector 4 — Extraction Helipad**: Fight through to the lit Extraction LZ to complete the mission.

## Realistic Arsenal (6 Weapons)
1. **M4A1 Carbine** (`1`) — 5.56mm full-auto assault rifle with holographic sight ADS.
2. **M9 Tactical** (`2`) — 9mm semi-auto tactical sidearm with rapid handling.
3. **MP7A1 SMG** (`3`) — High-rate-of-fire CQB submachine gun.
4. **M870 Breacher** (`4`) — 12-gauge pump-action tactical shotgun with 7-pellet buckshot spread.
5. **M24 Marksman** (`5`) — 7.62mm bolt-action sniper rifle with 3.4x tactical scope zoom.
6. **M32 MGL** (`6`) — 40mm rotary grenade launcher firing arcing high-explosive rounds.

## Tactical Equipment & Enemies
- **Grappling Hook (`E` or Middle Click)**: Aim at walls, container roofs, catwalks, or amber anchor pylons within 36m to zip across cover and gain high ground. Press `Space` mid-pull to vault.
- **Jetpack (`Space` twice & hold in mid-air)**: Unlockable thruster rig with automatic fuel regeneration.
- **HoverBots & Defense Turrets**: Sector-aware patrol, chase, strafe, gimbal-tracking, and suppressive fire AI.
- **Procedural Audio & PBR Textures**: Synthesized realistic weapon cracks, reload mechanics, grapple cable SFX, and weathered industrial textures with zero external asset dependencies.

## Controls
- **Move / Sprint / Crouch**: `W A S D` / `Shift` / `C` or `Ctrl`
- **Jump / Jetpack**: `Space` (double-tap & hold in mid-air once Jetpack is collected)
- **Fire / ADS Zoom**: `Left Click` / `Right Click`
- **Reload**: `R`
- **Grappling Hook**: `E` (or `F` / Middle Mouse)
- **Switch Weapons**: `1`–`6`, Mouse Wheel, or `Q`
- **Pause**: `Esc` or `P`

## Running Locally
```bash
npm install
npm run dev
```
