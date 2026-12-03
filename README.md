> **This README describes the separate Three.js web prototype ("FPS Levels"), not the Unity game.**
> The Unity game docs are `AGENTS.md`, `CONTEXT.md` and `docs/ASSET_SPEC.md`.

# FPS Levels

A Call of Duty-inspired 3D first-person tactical campaign game built with React, TypeScript, Tailwind CSS, and Three.js with 100% procedural PBR textures, geometry, weather, and Web Audio synthesis.

## Story Campaign — 3 Tactical Operations

### Mission 01: Operation Iron Corridor (Korsak City · STANDARD · 248m × 264m)
An urban waterfront assault across four interconnected city districts with rich street-level storytelling (staging canopy, glowing road flares, Corner Café neon fascia & sidewalk seating, overhead utility cables, plaza stone courtyard with downed recon drone & urban trees, Station Rd highway gantry & overhead pipe bridge, sodium-lit Freight Warehouse with forklift, and towering waterfront container gantry crane with moored coastal cargo barge):
1. **District 1 — Korsak Boulevard & Market Junction**: Breach the forward checkpoint using the Corner Café and alley flanks.
2. **District 2 — Market Street & Civic Plaza**: Fight East past the Auto-Shop district and destroy the armored Civic Plaza Defense Relay (420 HP).
3. **District 3 — Station Road & Industrial Quarter**: Cross the Station Overpass, clear the Freight Warehouse, and sweep Harbor Drive.
4. **District 4 — Waterfront Helipad LZ**: Hold the coastal port helipad for extraction.

### Mission 02: Operation Whiteout (Severny-9 Siberian Outpost · VETERAN · 480m × 480m)
A massive sub-arctic infiltration across frozen river valleys, blizzards, and fortified bunkers with snow-depth guide poles, glacial boulders, frozen Soviet icebreaker tugboat wreck, glowing guardhouse radar console, heated cryo-conduits, overhead-crane Armored Tank Hangar, missile silo perimeter strobes, parked Arctic twin-prop cargo plane, and lit glacier runway approach:
1. **Sector 1 — Frost Road & Timber Checkpoint**: Advance through the blizzard past outpost bunkers and clear the Timber Gate.
2. **Sector 2 — Frozen Yenisei Bridge & Severny-9 Relay**: Cross the frozen river bridge and destroy the hardened Cryo-Comms Relay (720 HP).
3. **Sector 3 — Tank Hangar, Cryo-Fuel Yard & Missile Silo**: Clear the heavy armored garrison across the dual-bay hangar and silo complex.
4. **Sector 4 — Glacier Runway Helipad LZ**: Reach the illuminated northern runway extraction pad.

### Mission 03: Operation Sunbreaker (Al-Qasr Hydroelectric Dam & Canyon Citadel · ELITE · 600m × 600m)
A huge arid canyon & dam fortress assault featuring dynamic desert heat-haze / haboob sandstorm cycles, E Phrygian Dominant adaptive combat music, 64 elite hostiles (25 Shock Troopers, 10 Shield Guards, 9 Elite Snipers, 12 Canyon Drones, 8 Heavy Turrets), and multi-route elevation combat across four grand landmarks:
1. **Sector 1 — Oasis Canyon Pass & Bazaar Gate**: Navigate the Twin Sandstone Arch using the elevated West Cliff Trail or enterable 2-story Sandstone Caravanserai, then breach the Bazaar Market Gate.
2. **Sector 2 — Al-Qasr Hydroelectric Dam & Solar Array**: Traverse the elevated Dam Crest roadway or flank through the Lower Dry Spillway Basin, breach the enterable 2-story Hydro Turbine Hall, and destroy the fortified Solar Power Relay Core (980 HP).
3. **Sector 3 — Steel Rail Viaduct, Vehicle Foundry & Citadel Gate**: Push across the 5.6m elevated Rail Viaduct with armored railcars, flank via the enterable Armored Vehicle Foundry or East Cliff Trench, and storm the Citadel Gatehouse.
4. **Sector 4 — Satellite Uplink & Sunbreaker Summit LZ**: Fight down the Citadel Causeway past the colossal parabolic Satellite Dish and parked assault rotorcraft to extract at the Summit Helipad.

## Realistic Arsenal & Modular Armory (6 Weapons)
Customize unlocked weapons between missions with **Suppressors, Compensators, Reflex Sights, Tactical Optics, and Extended/Fast Magazines** (persisted via `localStorage`):
1. **M4A1 Carbine** (`1`) — 5.56mm full-auto assault rifle with holographic sight ADS.
2. **M9 Tactical** (`2`) — 9mm semi-auto tactical sidearm with rapid handling.
3. **MP7A1 SMG** (`3`) — High-rate-of-fire CQB submachine gun.
4. **M870 Breacher** (`4`) — 12-gauge pump-action tactical shotgun with 7-pellet buckshot spread.
5. **M24 Marksman** (`5`) — 7.62mm bolt-action sniper rifle with 3.4x tactical scope zoom.
6. **M32 MGL** (`6`) — 40mm rotary grenade launcher firing arcing high-explosive rounds.

## Tactical Systems & Enemies
- **Tactical Backpack & Gear (`G` / `H` / `Y`)**: Swap between Flashbangs, Smoke Grenades, Frag Grenades, and Recon Pulses on the fly.
- **Killstreaks (`7` / `8` / `9` or `B`)**: Earn UAV Radar Sweep, Tactical Ammo Restock, and Combat Overdrive Surge on streak kills.
- **Grappling Hook (`E`) & Jetpack (`Space` double-tap)**: Multi-level vertical mobility onto rooftops, catwalks, dam crests, and viaducts.
- **Enemy Archetypes**: Urban/Arctic/Syndicate Troopers, ballistic **Shield Guards** (flank or flashbang/frag), laser-locking **Elite Snipers** (use smoke/cover), quad-rotor **Combat Drones**, and automated **Sentry Turrets**.
- **Global Weather & Dynamic Skybox (`U` / `T`)**: Real-time day/dusk/night cycles and weather states (Clear, Coastal Fog, Arctic Snow, Siberian Blizzard, Canyon Heat Haze, Haboob Sandstorm) with dynamic visibility adaptation.
- **Adaptive Audio**: Procedural layered combat music tailored to Urban (D minor), Arctic (C minor), and Desert (E Phrygian Dominant) theaters.

## Controls
- **Move / Sprint / Crouch**: `W A S D` / `Shift` / `C` or `Ctrl`
- **Jump / Jetpack**: `Space` (double-tap & hold in mid-air once Jetpack is collected)
- **Fire / ADS Zoom**: `Left Click` / `Right Click`
- **Reload / Inspect**: `R` / `I`
- **Grappling Hook**: `E` (or `F` / Middle Mouse)
- **Tactical Gear / Backpack Swap / Quick Throw**: `G` / `H` / `Y`
- **Squad Ping / Killstreak**: `V` / `7 8 9` or `B`
- **Weather / Time of Day**: `U` / `T`
- **Switch Weapons**: `1`–`6`, Mouse Wheel, or `Q`
- **Pause**: `Esc` or `P`

## Running Locally
```bash
npm install
npm run dev
```
