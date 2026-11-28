# CONTEXT.md — Vanguard Breach (Technical Architecture & Build Context)

> **Mandatory Reading Order:** `../../AGENTS.md` -> `../../SOUL.md` -> `./SPEC.md` -> `./CONTEXT.md` -> `./ROADMAP.md`  
> **Target Engine:** Unity 6 (`6000.0.85f2`), Universal Render Pipeline (`17.4.0`), Input System (`1.20.0`), AI Navigation (`2.0.15`)  
> **Target Platform:** Android Landscape (`minSdkVersion = 26`, `targetSdkVersion = 36`, `compileSdkVersion = 36`, IL2CPP `arm64-v8a`, 16 KB ELF page alignment, `.aab`)

---

## 1. Phase 0 Codebase Audit: Existing Microgame -> New 3-Layer Architecture

`games/FPS Game` currently boots from the Unity FPS Microgame template (`com.unity.template.fps@5.1.1`) across four existing assemblies (`fps.Game`, `fps.Gameplay`, `fps.AI`, `fps.UI`) and five scenes (`IntroMenu.unity`, `MainScene.unity`, `SecondaryScene.unity`, `WinScene.unity`, `LoseScene.unity`).

Per `../../AGENTS.md`, we enforce **"Pure C# Core, Thin Unity View"** with explicit networking separation (`FPS.Net`):

### 1.1 Target Assembly Topology
| New / Existing Assembly | References | Engine Allowed? | Responsibility |
|---|---|---|---|
| **`FPS.Core`** (`Assets/Scripts/Core/FPS.Core.asmdef`) | None (`noEngineReferences: true`) | **NO** (`System.*` only) | Deterministic TDM match state, kill/respawn/tiebreak rules, TTK & damage math, Operator cooldowns & passives, Gunsmith mod stat/behavior resolution, Bot backfill slot resolver, `HudLayoutProfile` validation & serialization. |
| **`FPS.Net`** (`Assets/Scripts/Net/FPS.Net.asmdef`) | `FPS.Core`, `Unity.Netcode.Runtime`, `Unity.Services.*`, `com.studio.core.foundation` | Yes (NGO + UGS) | Unity Authentication, Lobby creation/join, Relay allocation, 10s Bot Backfill timer, `NetworkMatchManager`, `NetworkCombatant` (`NetworkBehaviour`), host-authoritative hit validation, mid-match Human<->Bot hot-swap. |
| **`FPS.View`** (`Assets/Scripts/View/FPS.View.asmdef`) | `FPS.Core`, `FPS.Net`, `fps.Game`, `fps.Gameplay`, `fps.AI`, `fps.UI`, `com.studio.core.*`, `Unity.InputSystem`, `Unity.AI.Navigation`, `Unity.TextMeshPro` | Yes (Unity) | `Boot.unity` `StudioBootstrap`, `TouchInputBridge`, `AutoFireCoordinator`, `HudLayoutEditorController`, `DraggableHudWidget`, `OperatorAbilityView`, `GunsmithCatalogSO` / JSON loader, `BotAgentController`, TDM HUD/Scoreboard views. |
| **`FPS.Tests.Editor`** (`Assets/Tests/Editor/FPS.Tests.Editor.asmdef`) | `FPS.Core`, `com.studio.core.foundation`, `nunit.framework` | Editor / NUnit | 100% deterministic EditMode tests running offline with `MemorySaveService` and `MockAudioService`. |

### 1.2 Migration & Reuse Mapping of Existing Microgame Classes

We **reuse and wrap** the existing microgame foundations rather than rewriting physics/camera/NavMesh from scratch:

| Existing Assembly | Existing Class (`Assets/FPS/Scripts/...`) | Role in New Architecture (`FPS.Core` / `FPS.Net` / `FPS.View`) |
|---|---|---|
| `fps.Game` | `Actor` (`Affiliation`, `AimPoint`) | Kept on every human & bot combatant. `Affiliation` becomes dynamic (`0 = Alpha`, `1 = Bravo`), synced over NGO in `NetworkCombatant` so `DetectionModule` and `AutoFireCoordinator` distinguish allies vs. enemies. |
| `fps.Game` | `ActorsManager` | Used by `DetectionModule` and `AutoFireCoordinator` to enumerate active combatants without `FindObjectsByType` per frame. |
| `fps.Game` | `Health`, `Damageable` | Reused as the thin health/hitbox presenter on combatants. `Health.TakeDamage` is gated by `FPS.Net` host authority in multiplayer (or local host in Bot TDM) and forwards damage/death into `TdmMatchEngine` (`FPS.Core`). |
| `fps.Game` | `WeaponController`, `ProjectileBase` | Reused as weapon firing/ammo/recoil driver. Extended via `WeaponModApplier` (`FPS.View`) which reads resolved `ResolvedWeaponStats` from `FPS.Core` and applies spread, ROF, reload, projectile prefab, and Signature Mod hooks on `OnShootProcessed`. |
| `fps.Game` | `EventManager`, `Events`, `AudioManager`, `AudioUtility` | Preserved for local weapon/VFX events; global sound routing (`PlaySfx`, `PlayMusic`, mute/volume) bridges into `Studio.Core.Foundation.IAudioService` for persistent settings. |
| `fps.Game` | `GameFlowManager`, `ObjectiveManager` | Replaced in TDM scenes by `TdmFlowController` (`FPS.View`) + `TdmMatchEngine` (`FPS.Core`) so death triggers a 3.0s respawn instead of loading `LoseScene.unity`. |
| `fps.Gameplay` | `PlayerCharacterController` | Reused for grounded/air movement, crouch height, jump, and camera pitch/yaw. Reads movement/look/jump/crouch inputs from `PlayerInputHandler` (which now merges `TouchInputBridge` virtual axes on Android). |
| `fps.Gameplay` | `PlayerInputHandler` | Upgraded to support dual-source input: Unity Input System actions (Editor/Keyboard testing) + `TouchInputBridge` + `AutoFireCoordinator` virtual button injection (`GetFireInputHeld`, `GetAimInputHeld`, `GetReloadButtonDown`, etc.) without locking cursor on mobile touch screens. |
| `fps.Gameplay` | `PlayerWeaponsManager` | Reused for weapon slots, ADS FOV lerp, recoil restitution, and `IsPointingAtEnemy` raycast. `IsPointingAtEnemy` is upgraded to check `Actor.Affiliation != localPlayer.Affiliation` so Auto-Fire never shoots teammates. |
| `fps.Gameplay` | `ProjectileStandard`, `OverheatBehavior` | `ProjectileStandard` extended for Signature Mod behaviors (single wall bounce for *Ricochet Rounds*, cryo debuff, sticky proximity fuse, vortex pull). `OverheatBehavior` reused directly for the *Heat-Vent Core* magazine mod. |
| `fps.AI` | `EnemyController`, `EnemyMobile`, `DetectionModule`, `NavigationModule` | Upgraded into **Team-Aware TDM Bots** (`BotAgentController`): `DetectionModule` already checks `otherActor.Affiliation != actor.Affiliation`! We add respawn reset, waypoint/combat strafing, team-spawn awareness, and weapon mod profile support. `EnemyTurret` can optionally power Aegis/map hazard prototypes. |
| `fps.UI` | `CrosshairManager`, `WeaponHUDManager`, `AmmoCounter`, `PlayerHealthBar`, `FeedbackFlashHUD`, `Compass`, `InGameMenuManager` | Reused and anchored inside safe-area `RectTransform` containers managed by `HudLayoutEditorController` so players can hold-and-drag Fire, Aim, Reload, Ability, Jump, Crouch, and Weapon Swap anywhere on screen. |

---

## 2. Phase 0 Canonical Data Schemas (`FPS.Core`)

All catalog data lives as JSON under `Assets/StreamingAssets/Catalogs/` (or `Resources/Catalogs/`) and deserializes into pure C# `FPS.Core` structs/classes.

### 2.1 `OperatorDefinition` (10 Operators — `Assets/StreamingAssets/Catalogs/operators.json`)
```json
{
  "id": "op_vanguard",
  "displayName": "Vanguard",
  "role": "Assault / Entry",
  "unlockLevel": 1,
  "baseMaxHealth": 100,
  "baseMaxArmor": 25,
  "moveSpeedMultiplier": 1.05,
  "explosiveDamageMultiplier": 1.0,
  "passiveId": "passive_adrenaline_surge",
  "passiveName": "Adrenaline Surge",
  "passiveDescription": "Eliminations immediately restore +25 HP and grant +30% reload speed for 4.0s.",
  "tacticalAbility": {
    "id": "ability_overdrive_dash",
    "displayName": "Overdrive Dash",
    "description": "Propels forward 6.5m in movement direction and enables hipfire while sprinting for 2.0s.",
    "cooldownSeconds": 14.0,
    "durationSeconds": 2.0,
    "effectType": "DirectionalDash",
    "powerValue": 6.5,
    "radiusMeters": 0.0
  },
  "portraitPath": "Assets/Art/Characters/ConceptArt/01_Vanguard_Assault_Concept.png",
  "modelPrefabPath": "Operators/op_vanguard",
  "teamColorTrimMaterialSlot": 1,
  "teamColorTrimPropertyName": "_TeamAccent",
  "accentColorHex": "#2D9CDB",
  "isDefaultEnemyFactionLook": false,
  "isStoryCharacter": false
}
```
*`TacticalEffectType` enum (`FPS.Core`):* `DirectionalDash`, `SonarScan`, `DeployBarricade`, `HealingBeacon`, `HoloDecoy`, `BreachCharge`, `EmpDisruptor`, `CryoField`, `SmokeScreen`, `TacticalRally`.

### 2.2 `WeaponDefinition` & `WeaponAttachmentMod` (6 Guns × 4 Mod Slots)
```json
{
  "id": "wpn_ar9_pulse",
  "displayName": "AR-9 Pulse Rifle",
  "slotType": "Primary",
  "shootType": "Automatic",
  "baseDamageBody": 22.0,
  "baseDamageHead": 36.0,
  "delayBetweenShots": 0.10,
  "bulletSpreadAngle": 1.8,
  "bulletsPerShot": 1,
  "clipSize": 30,
  "reloadDurationSec": 1.7,
  "aimZoomRatio": 0.78,
  "recoilForce": 0.45,
  "autoFireMaxRangeMeters": 38.0,
  "autoFireAllowed": true,
  "projectileSpeed": 95.0,
  "splashRadiusMeters": 0.0,
  "availableModIds": [
    "optic_holo_reflex",
    "optic_recon_25x",
    "barrel_suppressor",
    "barrel_accelerator",
    "mag_speed_pull",
    "mag_heat_vent",
    "sig_ar9_cryo_lock",
    "sig_ar9_ricochet"
  ]
}
```

```json
{
  "id": "sig_ar9_ricochet",
  "weaponId": "wpn_ar9_pulse",
  "slot": "Signature",
  "displayName": "Tactical Ricochet Rounds",
  "scrapCost": 180,
  "description": "Rounds bounce once off hard surfaces at 1.25x damage.",
  "spreadDelta": 0.0,
  "delayBetweenShotsMultiplier": 1.0,
  "aimZoomDelta": 0.0,
  "clipSizeDelta": 0,
  "reloadSpeedMultiplier": 1.0,
  "projectileSpeedMultiplier": 1.0,
  "suppressRadarBlip": false,
  "useHeatVentOverload": false,
  "signatureBehavior": "RicochetOnce",
  "signatureParamA": 1.25,
  "signatureParamB": 0.0
}
```
*`SignatureBehavior` enum (`FPS.Core`):* `None`, `CryoSlowOnStack`, `RicochetOnce`, `RampFireRate`, `KillRefundAmmo`, `SlugConversion`, `BurnIncendiary`, `ChainArcLightning`, `ShieldPiercerEmp`, `QuickDrawBurst`, `TrackerPing`, `StickyProximityMine`, `VortexPull`.

### 2.3 `HudLayoutProfile` (Android Landscape + Hold-and-Drag Editor)
```json
{
  "profileId": "preset_1",
  "profileName": "Default Claw-Free",
  "fireMode": "AutoFire",
  "adsInputMode": "Toggle",
  "lookSensitivity": 1.15,
  "aimAssistStrength": 0.65,
  "autoFireAcquireDelaySec": 0.10,
  "snapToGrid": true,
  "controls": [
    {
      "controlId": "MoveStick",
      "normalizedX": 0.14,
      "normalizedY": 0.28,
      "scale": 1.0,
      "opacity": 0.75,
      "visible": true
    },
    {
      "controlId": "FireButton",
      "normalizedX": 0.86,
      "normalizedY": 0.30,
      "scale": 1.15,
      "opacity": 0.85,
      "visible": true
    },
    {
      "controlId": "AdsButton",
      "normalizedX": 0.88,
      "normalizedY": 0.56,
      "scale": 0.95,
      "opacity": 0.80,
      "visible": true
    },
    {
      "controlId": "ReloadButton",
      "normalizedX": 0.76,
      "normalizedY": 0.22,
      "scale": 0.90,
      "opacity": 0.80,
      "visible": true
    },
    {
      "controlId": "AbilityButton",
      "normalizedX": 0.76,
      "normalizedY": 0.44,
      "scale": 1.0,
      "opacity": 0.90,
      "visible": true
    },
    {
      "controlId": "JumpButton",
      "normalizedX": 0.90,
      "normalizedY": 0.74,
      "scale": 0.95,
      "opacity": 0.75,
      "visible": true
    },
    {
      "controlId": "CrouchButton",
      "normalizedX": 0.78,
      "normalizedY": 0.66,
      "scale": 0.90,
      "opacity": 0.75,
      "visible": true
    },
    {
      "controlId": "WeaponSwapButton",
      "normalizedX": 0.50,
      "normalizedY": 0.12,
      "scale": 1.0,
      "opacity": 0.85,
      "visible": true
    }
  ]
}
```
*Invariant enforced in `FPS.Core.HudLayoutValidator`:* Every control's `(normalizedX, normalizedY)` is clamped within `[0.06, 0.94]` (x) and `[0.08, 0.92]` (y) after safe-area padding, `scale` in `[0.60, 1.60]`, and `opacity` in `[0.20, 1.00]`.

### 2.4 `TdmMatchState` (4v4 + Bot Backfill Slot Table)
```json
{
  "matchId": "match_9f41a",
  "arenaId": "arena_foundry",
  "phase": "Active",
  "scoreLimit": 40,
  "alphaScore": 14,
  "bravoScore": 12,
  "remainingSeconds": 184.5,
  "isOfflineBotMatch": false,
  "slots": [
    {
      "slotIndex": 0,
      "team": 0,
      "occupantType": "Human",
      "playerId": "ugs_p1",
      "displayName": "Ace_01",
      "operatorId": "op_vanguard",
      "primaryWeaponId": "wpn_ar9_pulse",
      "kills": 6,
      "deaths": 3,
      "assists": 2,
      "isAlive": true,
      "respawnTimerSec": 0.0
    },
    {
      "slotIndex": 4,
      "team": 1,
      "occupantType": "Bot",
      "playerId": "bot_bravo_01",
      "displayName": "[BOT] Rook",
      "operatorId": "op_aegis",
      "primaryWeaponId": "wpn_breacher12_shotgun",
      "kills": 3,
      "deaths": 5,
      "assists": 1,
      "isAlive": false,
      "respawnTimerSec": 1.8
    }
  ],
  "recentKillFeed": [
    {
      "timestampSec": 115.2,
      "killerSlot": 0,
      "victimSlot": 4,
      "weaponId": "wpn_ar9_pulse",
      "isHeadshot": true,
      "isSignatureKill": false
    }
  ]
}
```

---

## 3. Studio Core Services & Package Wiring

`Packages/manifest.json` must add:
1. **Local Studio Core Packages (`file:../../../packages/...`):**
   - `"com.studio.core.foundation": "file:../../../packages/com.studio.core.foundation"`
   - `"com.studio.core.billing": "file:../../../packages/com.studio.core.billing"`
   - `"com.studio.core.ads": "file:../../../packages/com.studio.core.ads"`
   - `"com.studio.core.firebase": "file:../../../packages/com.studio.core.firebase"`
   - `"com.studio.core.playgames": "file:../../../packages/com.studio.core.playgames"`
2. **Unity 6 Multiplayer Packages (Phase 5):**
   - `com.unity.netcode.gameobjects`
   - `com.unity.services.authentication`
   - `com.unity.services.lobby`
   - `com.unity.services.relay`
   - `com.unity.transport`

### Boot Flow (`Assets/FPS/Scenes/Boot.unity`)
1. `StudioBootstrap` initializes and registers services into `Studio.Core.Foundation.ServiceLocator`:
   - `ISaveService` -> `JsonFileSaveService` on Android / `MemorySaveService` in Editor tests
   - `IAudioService` -> `UnityAudioService` bridging `AudioManager` / `MockAudioService` in tests
   - `IBillingService` -> `GooglePlayBillingService` on device / `MockBillingService` in Editor
   - `IAdsService` -> `AdMobAdsService` on device / `MockAdsService` in Editor (**must run `await ads.GatherConsentAsync()` before any ad request**)
   - `IFirebaseService` & `IPlayGamesService` -> live on Android, mock providers in Editor
2. Load `PlayerProfileData` + `HudLayoutProfile` from `ISaveService`.
3. Load `MainMenu` (or refactored `IntroMenu.unity`) with Lobby/Loadout/Gunsmith/HUD Editor ready.

---

## 4. Vibe & Feel Targets

- **Target Frame Rate:** Locked **60 FPS** on mid-tier Android (Snapdragon 7xx / Tensor G2 class) in URP.
- **Audio Clarity + Mute Playability:** Every kill, hitmarker, headshot ping, shield crack, Sonar Pulse, and reload completion has both crisp SFX (`IAudioService`) and clear visual feedback (hitmarker ticks, directional damage arcs, floating health/armor bars on spotted enemies).
- **Network Responsiveness:** Client-predicted movement & instant local muzzle flash/tracer feedback, reconciled smoothly against host-authoritative hit confirmation.
