# MAPS_SPEC.md: FPS-Levels multiplayer maps (v3)

Dated 26 December 2026. Code notes come from reading the repo that day; nothing was run in Unity.

## 0. How agents use this file

1. Read `AGENTS.md`, `CONTEXT.md`, `docs/AGENT_PITFALLS.md`, then this file.
2. Work one phase at a time (section 9). Stop at each gate and wait for approval.
3. Coordinates and budgets are starting values. Report a problem with them; do not change them silently.
4. If something cannot be run or checked, write UNVERIFIED.

## 1. Scope and sizes

Four maps in four scenes. `MainScene` stays for Story and Training. Floor area is 60% larger than v2. Heights are unchanged.

| Map | Scene / arena ID | v2 size | Size now (X × Z) | Height range |
|---|---|---|---|---|
| City Centre | `MP_CityCentre` / `arena_city_centre` | 220 × 180 m | 280 × 228 m | −8 to +16 m |
| Relay Array | `MP_RelayArray` / `arena_relay` | 240 × 190 m | 304 × 240 m | −8 to +24 m |
| Substation Core | `MP_SubstationCore` / `arena_substation` | 170 × 160 m | 216 × 200 m | −8 to +16 m |
| Citadel Command Nexus | `MP_CitadelNexus` / `arena_citadel` | 220 × 200 m | 280 × 252 m | −8 to +20 m |

| Layout | Players | Area | Modes | Score limit and clock |
|---|---|---|---|---|
| Core | 4v4, FFA 8 | Central sector behind barriers | TDM, FFA, Domination | TDM 40 / 6 min, FFA 30 / 10 min, Dom 300 / 10 min |
| Full | 6v6, FFA 12 | Whole map | TDM, FFA, Domination | TDM 60 / 10 min, FFA 35 / 10 min, Dom 300 / 10 min |
| Warfront (stretch) | 8v8 | Whole map | TDM, Domination | TDM 80 / 12 min, Dom 400 / 12 min |

Author Warfront spawns now. Enable it only once a phone holds frame rate with 16 characters.

## 2. Code blockers to fix first

| # | Now | Required |
|---|---|---|
| B1 | All arenas load `MainScene`; `ArenaRuntimeBootstrap` always calls `ArenaLevelBuilder.Build` | A scene with `MapDefinition` supplies geometry, spawns and objectives. The builder runs only without one |
| B2 | Bots sphere-cast steer, are clamped to a ±34.5 m square, step at most 1.25 m | NavMesh agents, with links for drops, pads, ladders, ziplines |
| B3 | Grounding ignores surfaces at 13.5 m and above; spawn fallback reaches only −5.5 m | Bounds and heights come from `MapDefinition` |
| B4 | Bots target only the local player | Bots pick any hostile (team or FFA) using line of sight and last-known position |
| B5 | Only the player’s kills are recorded, so Bravo cannot score | All damage and deaths reach the match engine with attacker and victim slots |
| B6 | Domination adds 1 point per owned flag per frame (one flag reaches 300 in about 5 s at 60 fps) | +1 per owned point every 2 s on a fixed accumulator |
| B7 | Instant capture, 4 m sphere, Alpha bots cannot capture | Box volume, 8 s capture, more bodies faster (max 2×), contested pauses, everyone counts |
| B8 | `LocalPlayerInvincible = true` | `false` by default, debug toggle |
| B9 | All Bravo bot deaths are written to slot 7 | Stable slot ID on each combatant, no name parsing |
| B10 | Engines fixed at 8 slots, spawn loop at 7 bots | Slot count from the layout |
| B11 | Bots respawn at their first spawn; player at a random Alpha spawn | One scored spawn system (section 4) |
| B12 | Bot range 42 m, accuracy zero there; player hitscan 130 m | Bot range 75 m with per-weapon falloff |
| B13 | No netcode package, only `MockMatchTransport` | Out of scope. Maps ship against bots |
| B14 | No map picker found in menu code | Map and layout selection on the mode screen |

## 3. Level metrics

| Metric | Value |
|---|---|
| Grid | 4 m, matching the `env_*_4m` kit |
| Tiers | 4 m each: L−2 = −8, L−1 = −4, L0 = 0, L1 = +4, L2 = +8, L3 = +12, L4 = +16 |
| Walk / sprint | 7 / 9.5 m/s (sprint is new: auto on full forward stick, ends on fire or aim) |
| Doorway | at least 2.4 × 2.8 m |
| Corridor | at least 3 m, 5 m on main routes |
| Main lane | 8 to 14 m wide, cover every 6 to 10 m |
| Low / full cover | 1.0 / 2.2 m |
| Ramp slope | 35° maximum |
| Sightline | 40 m normal; up to 75 m in no more than two named power positions per map |
| Open ground | no run over 25 m without full cover or an enterable space |
| Jetpack / jump pad | 4.2 m / 9 m lift |
| Tether Drone anchor | 22 m reach |
| First contact | about 6 s Core, 8 to 12 s Full, measured along walked routes |
| Fairness | team path times to each objective within 8% |

**Size rule:** kit pieces and doors keep real-world size. Fill extra floor area with rooms, routes and cover. Never scale geometry up to fill it.

Traversal uses **Tether Drone** (replaces grapple) and **Vector Dash** (replaces blink). Every upper floor has at least two walking routes.

## 4. Shared rules

### Spawns
- Per layout: 12 points per home zone, 12 flip-zone points per side, 40 FFA points.
- Score candidates on nearest enemy distance, enemy line of sight, deaths nearby in the last 10 s, and teammates nearby. Reject any point an enemy sees or is within 15 m of (25 m in FFA).
- Home zones have at least three exits; no position watches more than one.
- TDM flips sides when three or more enemies hold a home zone. Domination weights spawns toward owned points.
- 1.5 s spawn protection, ending on fire.

### Structure
- Three main lanes, at least two cross-links, one low or high bypass of the middle.
- Each home has two fast routes (zipline or jump pad) toward the front.
- No dead end over 8 m without a reward.
- Every power position has two ways in and one way to be shot from outside.
- Zone names are the HUD and minimap callouts.
- Kill volume below the lowest floor; soft boundary with 5 s return warning; no invisible walls in open air.
- Pickups on contested ground, 45 to 90 s respawn: two ablative plates, plus operator-matched gear boosts (one in Core, three in Full).
- One timed event per map, warned by audio and light at least 5 s ahead, with a counter.

### Scene hierarchy
`_Map` (holds `MapDefinition`), `_Geo/<zone>`, `_Props/<zone>`, `_Lighting`, `_Traversal`, `_Gameplay/Spawns/<layout>`, `_Gameplay/Objectives/<layout>`, `_Gameplay/Boundaries`, `_Nav`, `_Audio`.

## 5. Maps

Metres from map centre, +X east, +Z north.

### 5.1 City Centre
Evacuated 2046 downtown, overcast late afternoon, wet asphalt and neon. Alpha south, Bravo north. Build first.

| Zone | X | Z | Levels | Contents |
|---|---|---|---|---|
| South Boulevard (Alpha home) | −76 to 76 | −114 to −86 | L0 | Stalled buses, three exits |
| Med-Hub | −140 to −48 | −86 to −38 | L0–L2 | Ward, pharmacy, ambulance bay, roof garden |
| Market Street | −48 to 48 | −86 to −38 | L0–L1 | Stalls, arcade balconies |
| Freight Yard | 48 to 140 | −86 to −38 | L0–L1 | Containers, warehouse with mezzanine, gantry |
| West Arcade | −140 to −48 | −38 to 38 | L0–L2 | Shopfronts, service alleys, walkable roof |
| Transit Plaza | −48 to 48 | −38 to 38 | L−1–L0 | Sunken square, obelisk, metro stairs |
| Construction Atrium | 48 to 140 | −38 to 38 | L0–L4 | Girders, scaffold ramps, crane load |
| Civic Tower | −140 to −48 | 38 to 86 | L0–L4 | Lobby, mezzanine, roof overlook |
| Civic Avenue | −48 to 48 | 38 to 86 | L0–L1 | Kiosks, tram shelters, collapsed overpass |
| Parking Deck | 48 to 140 | 38 to 86 | L0–L2 | Ramps, pillar lanes, wrecked cars |
| Tram Depot (Bravo home) | −76 to 76 | 86 to 114 | L0 | Parked trams, three exits |
| Metro Concourse | −96 to 96 | −26 to 26 | L−2 | Platforms, dead train corridor, ticket hall |

Corners beside the homes are service alleys forming the outer flank loop.

- **Lanes:** West (Med-Hub, Arcade, Tower), Mid (Market, Plaza, Avenue), East (Freight, Atrium, Parking). Metro under; monorail at L2 along Z = 10 plus two skybridges over.
- **Full:** spawns Z ±100. A (−92, 0, 0), B (0, −4, 0), C (92, 0, 0).
- **Core:** X ±96, Z ±60; spawns Z ±56. A and C move to X ∓76.
- **Traversal:** ziplines Parking roof → Tower roof → monorail; tether anchors on scaffold and piers; jump pads in the metro light well.
- **Power positions:** Tower roof (counter: parking L2 and zipline). Crane platform (counter: exposed from monorail).
- **Event:** monorail car crosses every 90 s: moving cover, knocks players off the track.

### 5.2 Relay Array
Ridge-top uplink station, cold blue hour, snow dust and cyan conduits. Alpha west, Bravo east. Objectives sit on the north–south centre line.

| Zone | X | Z | Levels | Contents |
|---|---|---|---|---|
| Alpha Compound | −152 to −88 | −52 to 52 | L0–L1 | Gatehouse, garage, helipad |
| Bravo Compound | 88 to 152 | −52 to 52 | L1–L2 | Barracks, maintenance bay |
| West Approach | −88 to −44 | −52 to 52 | L0–L2 | Hangar, fuel depot, terraces |
| East Approach | 44 to 88 | −52 to 52 | L1–L2 | Solar canopy yard, server huts |
| Dish Basin | −44 to 44 | −44 to 44 | L2–L3 | 48 m dish, rim walk, central pit |
| North Slope | −88 to 88 | 52 to 68 | L2–L3 | Switchback paths, rock cover |
| North Ridge | −88 to 88 | 68 to 120 | L3–L4 | Radio shack, cable car station, tower to +24 m |
| Switchback Road | −88 to 88 | −88 to −52 | L0–L1 | Trucks, cargo depot |
| Ravine | −152 to 152 | −120 to −88 | L−2–L1 | Steel bridge, ledges, service cave, fog |
| Fibre Vault | −100 to 100 | −20 to 20 | L−1 | Cable tunnels, cooling racks |
| West / East Domes | ∓(100 to 152) | 68 to 120 | L2 | Relay domes, cliff catwalks |

- **Balance:** Alpha starts 4 m lower, so give it shorter approach ramps. Must pass the 8% test.
- **Full:** spawns X ±108. A Radio shack (0, 16, 88), B Dish pit (0, 8, 0), C Bridge depot (0, 4, −80).
- **Core:** X ±88, Z ±56; spawns X ±60. A West hangar (−48, 0, 0), B Dish pit, C East solar yard (48, 4, 0).
- **Traversal:** ziplines Ridge → dish rim and Domes → compound roofs; tether anchors on shear walls; jump pads ravine floor → bridge.
- **Power positions:** Watch tower, 75 m lane (counter: smoke, vault route, zipline behind). Dish gantry (counter: exposed to both approaches).
- **Event:** dish rotates every 120 s, moving cover and opening a different long sightline.

### 5.3 Substation Core
Fusion-capacitor plant, rain outside, teal arcs and amber beacons. Alpha south, Bravo north. Close-quarters map: indoor sightlines under 40 m.

| Zone | X | Z | Levels | Contents |
|---|---|---|---|---|
| Intake Gatehouse (Alpha home) | −52 to 52 | −100 to −76 | L0 | Three blast doors |
| Switchgear Wing | −56 to 56 | −76 to −36 | L0–L1 | Breaker maze, control gallery |
| Turbine Hall | −44 to 44 | −36 to 36 | L0–L4 | Twin reactor columns, two turbine units, catwalk rings, crane |
| Freight Loading | −108 to −44 | −52 to 52 | L0–L1 | Containers, roll-up doors |
| Control Atrium | 44 to 108 | −52 to 52 | L−1–L2 | Glass control room over battery vault |
| Capacitor Yard | −76 to 76 | 36 to 76 | L−1–L1 | Insulator banks, transformers, cable trenches |
| North Gatehouse (Bravo home) | −52 to 52 | 76 to 100 | L0 | Three exits |
| Pump House / Coolant Tanks | ∓(56 to 108) | −100 to −52 | L−1–L1 | South flank loop |
| Cooling Towers | ∓(76 to 108) | 52 to 100 | L0–L3 | North flank, climbable galleries |
| Cooling Tunnels | ring, radius 52 | centred | L−2 | Flooded floor, four shafts up |

- **Balance:** south is indoor, north outdoor. Mirror route lengths and exit angles.
- **Full:** spawns Z ±88. A (−76, 0, 0), B (0, 0, 0), C (76, −4, 0).
- **Core:** X ±76, Z ±64; spawns Z ±56. A and C move to X ∓60.
- **Traversal:** jump pads tunnel shafts → L1 ring; ziplines between gantries; tether anchors on reactor columns.
- **Power positions:** Bridge crane L4 (counter: no cover from below, two ladders). Control room (counter: breakable glass).
- **Event:** capacitor discharge floods tunnels every 90 s after a 5 s klaxon; damages; shafts are the way out.

### 5.4 Citadel Command Nexus
Military-corporate headquarters, golden hour, pale concrete, dark titanium, holograms. Alpha south, Bravo north. A ground arch runs through the spire so both sides arrive equally.

| Zone | X | Z | Levels | Contents |
|---|---|---|---|---|
| South Rear Court (Alpha home) | −64 to 64 | −126 to −98 | L0 | Drop pods, three exits |
| Arrival Court and Gate | −64 to 64 | −98 to −44 | L0–L1 | Guardhouses, APC cover, colonnades |
| Grand Atrium | −52 to 52 | −44 to 44 | L−1–L0 | Two terrace rings, pillars, holo pavilion |
| West Command Wing | −116 to −52 | −56 to 56 | L0–L3 | War room, archive, tight sightlines |
| East Command Wing | 52 to 116 | −56 to 56 | L0–L3 | Med wing, hangar, open bays |
| Spire Gatehouse | −64 to 64 | 44 to 98 | L0–L3, +20 | Arch, twin stairs, overlook |
| North Rear Court (Bravo home) | −64 to 64 | 98 to 126 | L0 | Command vehicles, three exits |
| West / East Colonnade | ∓(116 to 140) | −100 to 100 | L0–L1 | Outer flank loops |
| Four Gardens | ±(64 to 116) | ±(56 to 100) | L0–L1 | Hedge walls, barracks, mess hall, links |
| Motorpool | −76 to 76 | −38 to 38 | L−2 | Vehicle bays, ramps into both wings |

- **Full:** spawns Z ±108. A (−84, 0, 0), B (0, −4, 0), C (84, 0, 0).
- **Core:** X ±88, Z ±64; spawns Z ±60. A and C move to X ∓72.
- **Traversal:** tether anchors atrium columns → wing balconies; ziplines spire deck → wing roofs; jump pads motorpool vents → court flanks.
- **Power positions:** Spire overlook (counter: both wing roofs see it). War room balcony (counter: rear stair, East balcony).
- **Event:** atrium blast shutters close for 20 s, forcing wings or motorpool.

## 6. Build method

Do not hand-edit scene files. Each map is data plus a generator.

- `MapBlueprint` per map: zones, floors, walls, ramps, cover, traversal links, spawns, objectives, boundaries.
- Menu `Tools > Vanguard > Maps > Build <map>` creates the scene, bakes NavMesh (`com.unity.ai.navigation` is installed) and saves.
- Art swaps by prefab ID in the blueprint.
- The generator never deletes `_Props/Manual`.

### Map tests
1. Every spawn and objective is on the NavMesh.
2. Every objective is reachable from both homes, path times within 8%.
3. No home spawn sees an enemy home spawn.
4. Every walkable tier above L0 has two walking routes.
5. Sightlines over 40 m occur only in named power positions.
6. First-contact path time is inside the section 3 range for each layout.
7. PlayMode: a bot match of each mode on each layout finishes with both sides scoring and no bot stuck over 5 s.

## 7. Performance budgets

Starting targets for a mid-range Android at 60 fps. Unmeasured.

| Item | Budget |
|---|---|
| Visible triangles | 500k |
| Draw calls / SetPass | 300 / 100 |
| Lights | One realtime sun, rest baked |
| Texture memory per map | 400 MB, ASTC, lightmaps included |
| Camera far clip | 220 m, with fog and a skyline backdrop |
| Load time | under 10 s |

- Bake occlusion per zone; LODs on props over 500 triangles.
- Core layout disables renderers that cannot be seen from the open sector.
- Characters need LODs before 12 or 16 players: 8k near, 3k far.
- Distant bots think at 5 Hz.
- Check Android build size after map two; Play Asset Delivery or Addressables may be needed.

## 8. Assets

Reuse `env_*`, `bld_*`, `trv_*` first. Script flat hard-surface pieces in Blender; keep generated meshes for hero shapes.

| Map | Scripted kit | Hero pieces |
|---|---|---|
| Shared | Stairs, rails, doors, windows, roof edges, barriers, ladders, pads | Ziplines, anchors |
| City Centre | Storefronts, track, metro stairs, parking ramps, street furniture | Monorail car, obelisk, tram |
| Relay Array | Cliff slabs, catwalks, solar canopies, server racks | Dish, watch tower, cable car |
| Substation | Pipes, switchgear, gratings, insulators | Reactor columns, turbines, crane |
| Citadel | Colonnades, grand stairs, consoles, shutters | Spire, holo pavilion |

## 9. Phases and gates

| Phase | Work | Gate |
|---|---|---|
| 0 | B1–B12, B14, sprint, tests, on the current arena | All four modes behave, both teams score, EditMode tests pass |
| 1 | `MapDefinition`, blueprint, generator, map tests, NavMesh bots | A small test map builds from data and passes |
| 2 | City Centre graybox, Core and Full | Owner plays both on a phone and signs off contact times |
| 3 | Relay, Substation, Citadel grayboxes, one at a time | Each passes tests and owner playtest |
| 4 | Kits and hero pieces, City Centre first | Within budget with art in |
| 5 | Lighting, sky, fog, audio, events, minimap | Each map reads differently in one screenshot |
| 6 | Profiling, LODs, occlusion, Warfront trial | 60 fps in Full; Warfront only if it holds too |

## 10. Do not

- Edit `MainScene` or Story missions.
- Remove `arena_foundry`. Keep it as Training and add `arena_city_centre` beside it.
- Change weapon stats, abilities or operator data.
- Start art on a map before its graybox passes.
- Shrink a footprint to fix performance or pacing without asking.
- Call anything done without compile output, test results and a screenshot.
