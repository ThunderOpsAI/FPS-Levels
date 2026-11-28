# ROADMAP.md — Vanguard Breach (6-Phase Implementation Plan)

> **Rule:** Complete and verify each phase gate (EditMode NUnit tests + Unity compilation) before starting the next phase. Write an `AGENT_HANDOVER.md` summary at the end of every phase.

---

## Phase 1 — Pure C# `FPS.Core` & EditMode Test Suite
**Goal:** Build 100% deterministic, engine-free combat, loadout, match, bot-backfill, and HUD-layout simulation in `FPS.Core`, proven via NUnit EditMode tests.

### Deliverables
- `Assets/Scripts/Core/FPS.Core.asmdef` (`noEngineReferences: true`)
- **Data Models & Catalogs:**
  - `OperatorDefinition`, `WeaponDefinition`, `WeaponAttachmentMod`, `PlayerProfileData`
  - `HudLayoutProfile`, `HudControlTransform`, `HudLayoutValidator` (clamping `x/y`, scale `0.6–1.6`, opacity `0.2–1.0`, grid snap)
  - JSON catalog files in `Assets/StreamingAssets/Catalogs/` (`operators.json`, `weapons.json`, `mods.json`)
- **Simulation Engines:**
  - `WeaponStatResolver`: Resolves base `WeaponDefinition` + up to 4 equipped `WeaponAttachmentMod`s into `ResolvedWeaponStats` + active `SignatureBehavior`.
  - `DamageCalculator`: Body/head multipliers, Aegis blast plating, armor absorption, spawn shield immunity, EMP shield drain, Cryo slow flags.
  - `OperatorRuntimeState`: Cooldown tracking, passive triggers (*Adrenaline Surge* heal/reload buff, *Blast Plating* CD reduction).
  - `TdmMatchEngine`: 4v4 Alpha/Bravo scoring (target 40), 300s clock, Sudden Death tiebreaker, 3.0s respawn timers, kill feed ring buffer, Match XP & Scrap payout calculator.
  - `BotBackfillCoordinator`: Slot allocation (`Slot[8]`), 10s queue backfill rule, balanced team assignment, human mid-match hot-swap selection, disconnect-to-bot takeover.
- `Assets/Tests/Editor/FPS.Tests.Editor.asmdef` + comprehensive NUnit tests covering every rule above.

### Verification Gate 1
- `FPS.Core.asmdef` has zero `UnityEngine` references.
- **100% NUnit EditMode tests passing** in Unity Test Runner (and zero compiler warnings in `FPS.Core`).

---

## Phase 2 — Studio Core Package Integration & Boot Flow
**Goal:** Wire `com.studio.core.*` packages using Mock-First Editor development and establish the `Boot.unity` -> `MainMenu` flow.

### Deliverables
- Update `Packages/manifest.json` with local `file:../../packages/com.studio.core.*` references.
- Create `Assets/FPS/Scenes/Boot.unity` (set as Build Settings index `0`) with `StudioBootstrap` (`FPS.View`).
- Register `ServiceLocator` services:
  - `ISaveService` (`MemorySaveService` in tests, JSON file save + `IPlayGamesService` cloud backup)
  - `IAudioService` (bridged to `AudioManager` volume sliders & mute state)
  - `IBillingService` (`MockBillingService` in Editor; products `iap_remove_ads`, `iap_vanguard_cosmetic_pack`)
  - `IAdsService` (`MockAdsService` in Editor; runs `await GatherConsentAsync()` on boot, exposes `ShowPrivacyOptionsForm()` in Settings)
  - `IFirebaseService` & `IPlayGamesService` (mock providers in Editor)
- Update `IntroMenu.unity` into the **Main Hub** (Play TDM, Practice vs Bots, Loadout/Gunsmith, Operators, Settings + Privacy Options, Post-Match Summary screen with optional 2× Scrap Rewarded Ad button).

### Verification Gate 2
- Entering Play Mode from `Boot.unity` initializes all services offline with zero SDK errors or null-ref exceptions.
- `PlayerProfileData` and `HudLayoutProfile` round-trip cleanly through `ISaveService`.

---

## Phase 3 — Android Landscape Touch Controls & Hold-and-Drag HUD Customizer
**Goal:** Deliver responsive mobile-first landscape controls, Auto-Fire vs. Manual-Fire parity, and the live Hold-and-Drag HUD Layout Editor.

### Deliverables
- Lock project orientation to Android Landscape (`LandscapeLeft` / `LandscapeRight`) with Safe Area handling (`Screen.safeArea`).
- `TouchInputBridge` (`FPS.View`):
  - Left-zone floating/fixed virtual thumbstick (with `>85%` radius sprint lock).
  - Right-zone swipe look with sensitivity curve and optional subtle aim-assist slow-down when reticle crosses hostile `Actor`.
  - Clean integration into `PlayerInputHandler` (preserving keyboard/mouse fallback in Unity Editor for rapid testing).
- `AutoFireCoordinator` (`FPS.View`):
  - Checks `PlayerWeaponsManager.IsPointingAtEnemy` (upgraded to verify `hitActor.Affiliation != localActor.Affiliation` and `distance <= AutoFireRangeMeters`).
  - Enforces `AutoFireAcquireDelaySec` (100ms) and respects Manual-Fire mode override.
- **Hold-and-Drag HUD Layout Customizer (`HudLayoutEditorController` + `DraggableHudWidget`):**
  - Long-press (`0.5s`) on any of the 9 HUD controls enters drag-reposition mode with visual grid & safe-area bounds.
  - Top selection bar adjusts **Scale (`0.6x–1.6x`)**, **Opacity (`0.2–1.0`)**, **Snap-to-Grid**, **Preset 1 / Preset 2**, and **Reset to Default**.
  - Accessible both from Main Menu ("Customize Controls") and live Pause Menu (`InGameMenuManager` mobile adaptation).

### Verification Gate 3
- Playable in Unity Editor Simulator (e.g., Pixel / Galaxy landscape presets) in both **Auto-Fire** and **Manual-Fire** modes.
- Moving, scaling, fading, saving, and reloading all 9 HUD widgets persists across scene reloads via `ISaveService`.
- **Kill Criteria Check #1:** Verify movement thumbstick and right-side look/buttons never hijack each other during multi-touch.

---

## Phase 4 — 4 Operators, 6-Weapon Arsenal & Behavior-Changing Gunsmith
**Goal:** Bring all 4 Operators, 6 Guns, and all 12 Signature Mods into playable 3D combat using `WeaponController`, `ProjectileStandard`, and `OverheatBehavior`.

### Deliverables
- **Gunsmith & Armory UI:** Select Operator, equip Primary + Sidearm, inspect and unlock Optic / Barrel / Magazine / Signature Mods with Scrap, preview Mastery Skins.
- **`WeaponModApplier` & `SignatureProjectileHooks` (`FPS.View`):**
  - Dynamically configures `WeaponController` (`DelayBetweenShots`, `BulletSpreadAngle`, `ClipSize`, `AmmoReloadRate`, `AimZoomRatio`, `OverheatBehavior` toggle for *Heat-Vent Core*).
  - Extends `ProjectileStandard` for Signature Mods: *RicochetOnce* (wall reflection + 1.25× dmg), *CryoSlowOnStack*, *SlugConversion*, *BurnIncendiary*, *ChainArcLightning*, *ShieldPiercerEmp*, *StickyProximityMine*, *VortexPull*.
- **Operator Kits (`OperatorController`):**
  - Implements *Adrenaline Surge* + *Overdrive Dash* (Vanguard), *Ghost Step* + *Sonar Pulse Dart* (Phantom), *Blast Plating* + *Aegis Barricade* prefab (Aegis), *Triage Link* + *Nano-Mend Field* beacon prefab (Pulse).
- **Kill Criteria Check #2 & #4:** Test Auto-Fire Sniper balance (tune acquire delay or enforce manual/charge release) and verify every Signature Mod feels unmistakably distinct in the firing arena.

### Verification Gate 4
- All 4 Operators and 6 Weapons (with all Signature Mods) are functional in a local 4v4 Bot TDM match.
- EditMode tests verify all 6×4 mod combinations resolve without invalid stats (`clipSize > 0`, `delay > 0`).

---

## Phase 5 — NGO Multiplayer (Lobby + Relay) & Seamless AI Bot Backfill
**Goal:** Enable real 4v4 online multiplayer with automatic 10s AI Bot Backfill and mid-match Human<->Bot hot-swapping.

### Deliverables
- Add `com.unity.netcode.gameobjects`, `com.unity.services.authentication`, `com.unity.services.lobby`, `com.unity.services.relay`, `com.unity.transport`.
- **`FPS.Net` Implementation:**
  - `MatchmakingService`: Quick-join public Lobby -> fallback create Lobby + Relay -> 10s countdown -> launch arena with Bots filling empty slots.
  - `NetworkCombatant`: Syncs position/rotation, `Affiliation` (`0`/`1`), active `OperatorId`, active `WeaponId` + mods, `Health`/Armor, and tactical ability VFX triggers.
  - `NetworkTdmManager`: Host-authoritative hit & damage verification feeding `TdmMatchEngine` (`FPS.Core`), syncing scoreboard, match timer, kill feed, and 3.0s respawns.
  - **Team-Aware AI Bots (`BotAgentController` upgrading `fps.AI`):**
    - Uses `DetectionModule` (`otherActor.Affiliation != actor.Affiliation`) + `NavigationModule` + `EnemyMobile` strafing/cover-seeking.
    - Respawns cleanly on death using `TdmMatchEngine` spawn points instead of destroying permanently.
    - Hot-swaps seamlessly when a human joins or disconnects.
- **Offline Bot TDM Mode:** Bypasses Lobby/Relay completely when offline and runs `NetworkTdmManager` in local host mode.

### Verification Gate 5
- Two-instance ParrelSync / MPPM (Multiplayer Play Mode) test: 2 humans + 6 AI bots complete a full 4v4 TDM match to 40 kills, including simulated mid-match join (bot replaced) and disconnect (bot takes over).
- **Kill Criteria Check #3:** Audit 5 minutes of Bot TDM on both `arena_foundry` and `arena_relay` for zero stuck NavMesh agents and competitive pacing.

---

## Phase 6 — Android SDK 36, 16 KB Alignment, Performance & Polish
**Goal:** Ship-ready Android `.aab` build meeting all 2026 Google Play & 60 FPS mobile performance standards.

### Deliverables
- Update `ProjectSettings/ProjectSettings.asset` & Gradle templates:
  - `compileSdkVersion = 36`, `targetSdkVersion = 36`, `minSdkVersion = 26`.
  - Scripting backend = **IL2CPP**, Target Architecture = **ARM64 (`arm64-v8a`)**.
  - Verify **16 KB ELF page alignment (`0x4000`)** across all native `.so` libraries in the built `.aab`.
- **URP Mobile 60 FPS Pass:**
  - Static batching / GPU instancing on arena geometry, shadow cascade & distance tuning, particle pool caps on projectile impacts, shader variant stripping.
- **Polish & Telemetry:**
  - Hitmarkers (normal vs. crit/headshot vs. armor break), directional damage indicator arcs, kill-feed banners, MVP/Match Summary screen with XP/Scrap breakdown and optional Rewarded Ad 2× Scrap trigger.
  - Verify `IFirebaseService` analytics events & `IPlayGamesService` leaderboard submissions.

### Verification Gate 6
- Clean `.aab` build succeeds with `targetSdk 36`, `minSdk 26`, `arm64-v8a`, and passes 16 KB alignment check.
- Sustained 55–60 FPS on target Android device/profiler during 4v4 firefight.
- Full EditMode NUnit suite passes (`0` failures).

---

## Expanded Scope Roadmap (Data-Driven Content & Modes)

> **Scope Expansion:** Deliberately expands beyond the original 4-operator MVP cap into a full data-driven 10-operator roster, landscape Menu & Character Select flow, Solo/Offline Story Mode campaign, and Gadgets/Loadout system. Every catalog lives under `Assets/StreamingAssets/Catalogs/` so content can be trimmed cleanly without code changes.

### Expansion Phase 1 — Character Roster (10 Operators, JSON Catalog & Team-Color Trim)
**Goal:** Move the operator roster to a data-driven `Assets/StreamingAssets/Catalogs/operators.json` catalog covering all 10 operators (Core 4 + 6 Expanded), add `OperatorRegistry` in `FPS.Core`, build a thin `FPS.View` prefab loader with automatic placeholder capsule + colored trim + nameplate fallback, and implement a single-model dual-team color trim system (Alpha Cobalt Blue / Bravo Crimson Amber).

#### Deliverables
- `Assets/StreamingAssets/Catalogs/operators.json`: 10 `OperatorDefinition` entries (`op_vanguard`, `op_phantom`, `op_aegis`, `op_pulse`, `op_marksman`, `op_breacher`, `op_infiltrator`, `op_arctic`, `op_mercenary`, `op_commander`) with id, display name, role, HP/armor, speed multiplier, mechanical passive trait, mechanical tactical ability, unlock level, portrait path, model prefab path, and team-color trim material slot.
- `FPS.Core` (`noEngineReferences: true`): `SimpleJsonParser`, `OperatorRegistry` (JSON/file loader + default fallback), expanded `OperatorDefinition` / `TacticalEffectType` / `OperatorRuntimeState`, and `DefaultCatalogRegistry` delegation.
- `FPS.View`: `TeamColorTrimApplier` (material property block trim driver for Alpha/Bravo), `OperatorCatalogLoader`, and `OperatorViewLoader` (spawns prefab from `modelPrefabPath` or falls back to placeholder capsule + team-colored trim + floating nameplate).
- `FPS.Tests.Editor`: NUnit tests covering JSON parsing, all 10 operators, mechanical passives/abilities, data-driven trimming, team-color trim material properties, and placeholder fallback loading.

#### Verification Gate E1
- `rg -n "using UnityEngine|MonoBehaviour|NetworkBehaviour" "Assets/Scripts/Core"` returns `0` matches.
- Zero compilation errors and 100% EditMode NUnit tests passing across Core, Art, Online, and Integration suites.

### Expansion Phase 2 — Menu Flow & Character Select
**Goal:** Build the complete Android landscape Main Menu (`Story`, `Multiplayer`, `Practice vs Bots`, `Loadout/Characters`, `Controls / Customize HUD`, `Settings + ShowPrivacyOptionsForm`, `Quit`) and touch-friendly safe-area-aware Character Select & Loadout screen (carousel/swipe, rotating 3D preview or portrait fallback, stat bars, unlock gates, Equip saved via `ISaveService`, Primary/Sidearm/2 Gadget slots).

### Expansion Phase 3 — Game Modes (Solo/Offline Story Campaign & Multiplayer Integration)
**Goal:** Build the data-driven Solo/Offline Story Mode (`Assets/StreamingAssets/Catalogs/missions.json`, 5 initial missions across `arena_foundry` and `arena_relay`, Spec-Ops Commander briefing cards, `fps.AI` enemy wave configs, Eliminate/Defend/Extraction/Timed Sabotage objectives, star ratings, Scrap/XP rewards, offline save) without altering TDM respawn rules.

### Expansion Phase 4 — Tactical Equipment & Gadgets (Data-Driven)
**Goal:** Add 2 gadget slots per operator (`1 Lethal/Throwable` + `1 Utility`) driven by `Assets/StreamingAssets/Catalogs/gadgets.json` with stateless rules/math in `FPS.Core` + NUnit tests, `IGadgetBehaviour` factory in `FPS.View`/`FPS.Net`, object pooling, placeholder VFX/SFX via `IAudioService`, default & restricted operator loadouts, and 2 new `HudLayoutProfile` gadget buttons with cooldown rings.
- **Lethal / Throwables (7):** Frag Grenade, Flashbang, Smoke Grenade, Concussion/Stun, Incendiary, EMP Pulse, Sticky Proximity Mine.
- **Utility Gadgets (6):** Grappling Hook (range limit, cooldown, LOS & surface-tag validation, brief rope visual, attach SFX, cancel on damage/jump, host-validated pull, anti-clipping, touch & HUD customizer support), Deployable Cover, Recon Drone, Motion Sensor, Med Pack Drop, Decoy Hologram.

### Expansion Phase 5 — Integration, Balance & Polish
**Goal:** Upgrade bot AI to deploy grenades/gadgets sensibly (frag on clusters, smoke under fire), add gadget kill feed & grenade directional damage indicators, document intent comments in `gadgets.json` balance table, and execute a 60 FPS mid-range Android performance pass with 8 combatants and active grenade effects.


