# GEMINI.md — Agent Execution Guide (`games/FPS Game`)

> **You are building Vanguard Breach (`games/FPS Game`), a 4v4 Android Landscape Hero TDM FPS on Unity 6.**  
> Before editing any file, read in order:  
> 1. `../../AGENTS.md` (Studio technical & Android SDK 36 / 16 KB rules)  
> 2. `../../SOUL.md` (Creative laws & Kill Criteria)  
> 3. `./SPEC.md` (Operators, 6 Guns, Signature Mods, HUD Customizer, Bot Backfill)  
> 4. `./CONTEXT.md` (3-layer assembly topology, microgame class reuse, JSON schemas)  
> 5. `./ROADMAP.md` (Current phase scope & verification gates)

---

## 1. Execution & Handover Protocol

- Work strictly **one phase at a time** per `ROADMAP.md` (Phase 1 -> Phase 6).
- Check for `./AGENT_HANDOVER.md` on session start to see the active phase and last verified state. Update `./AGENT_HANDOVER.md` at the end of every phase.
- **Respect MVP Caps:** 4 Operators, 6 Weapons, 2 Arenas, 1 Mode (4v4 TDM with Bot Backfill). Do **not** scaffold Battle Royale, Clan Wars, lootboxes, or extra guns not listed in `SPEC.md`.

---

## 2. Non-Negotiable Architecture Rules

1. **Strict Assembly Boundaries:**
   - **`FPS.Core` (`Assets/Scripts/Core/FPS.Core.asmdef`):** `noEngineReferences: true`. **Zero** `UnityEngine`, `MonoBehaviour`, `NetworkBehaviour`, or `Vector3` dependencies. All simulation (`TdmMatchEngine`, `WeaponStatResolver`, `DamageCalculator`, `BotBackfillCoordinator`, `HudLayoutValidator`) must run deterministically in pure C#.
   - **`FPS.Net` (`Assets/Scripts/Net/FPS.Net.asmdef`):** Owns Unity Authentication, Lobby, Relay, NGO `NetworkBehaviour`s, host-authoritative hit/score validation, and Human<->Bot hot-swap.
   - **`FPS.View` (`Assets/Scripts/View/FPS.View.asmdef`):** Thin Unity presentation bridging `fps.Game`, `fps.Gameplay`, `fps.AI`, `fps.UI`, and `com.studio.core.*`.
2. **Reuse Existing Microgame Scripts Properly:**
   - Do **not** delete or break `fps.Game`, `fps.Gameplay`, `fps.AI`, or `fps.UI` needlessly. Wrap and extend `Actor` (`Affiliation`), `Health`, `Damageable`, `WeaponController`, `ProjectileStandard`, `OverheatBehavior`, `PlayerCharacterController`, `PlayerInputHandler`, `PlayerWeaponsManager`, `EnemyController`, `EnemyMobile`, and `DetectionModule`.
3. **Data-Driven Content:**
   - Define Operators, Weapons, and Mods in JSON catalogs (`Assets/StreamingAssets/Catalogs/`) deserialized into `FPS.Core` models. Never write giant `switch` tables for weapon/operator stats.
4. **Mock-First Services:**
   - Always bootstrap via `Boot.unity` -> `Studio.Core.Foundation.ServiceLocator`. Keep `MemorySaveService`, `MockAudioService`, `MockBillingService`, and `MockAdsService` working offline in the Unity Editor.

---

## 3. Gameplay & Compliance Guardrails (DO NOT VIOLATE)

- **Controls:** Must support **Android Landscape** with runtime **Auto-Fire / Manual-Fire** toggle AND the **Hold-and-Drag HUD Layout Customizer** (`0.5s` long-press drag, scale `0.6x–1.6x`, opacity `20%–100%`, safe-area clamping, persisted via `ISaveService`).
- **Signature Mods:** Every Signature Mod must alter mechanics/behavior (ricochet, cryo slow, slug, chain-arc, proximity mine, vortex, etc.)—never flat "+5% damage".
- **Bot Backfill:** Matchmaking timeout (`10s`) and mid-match disconnects must auto-fill/replace with team-aware `fps.AI` NavMesh bots (`Affiliation` 0/1) so matches stay 4v4.
- **Ethical Monetization:** Run `IAdsService.GatherConsentAsync()` at boot before any ad calls. Expose `ShowPrivacyOptionsForm()` in Settings. Rewarded ads are **optional post-match only** (2× Scrap). **Never** show mid-match interstitials or sell pay-to-win stats.
- **Android 2026+ Build Baseline:** `minSdkVersion = 26`, `targetSdkVersion = 36`, `compileSdkVersion = 36`, IL2CPP `arm64-v8a`, 16 KB ELF alignment, `.aab` output.

---

## 4. Prohibited Anti-Patterns

- Putting `UnityEngine` types inside `FPS.Core`
- Locking the mouse cursor (`Cursor.lockState = CursorLockMode.Locked`) unconditionally on Android touch builds
- Hardcoding weapon/operator values inside `MonoBehaviour` `Update()` loops instead of `FPS.Core` catalogs
- Triggering `LoseScene` / `WinScene` single-player game-over on first death during a TDM match
- Skipping `FPS.Tests.Editor` NUnit verification before moving to the next Roadmap phase

---

## 5. Verification Commands (Per Phase Gate)

1. **Check `FPS.Core` Engine Purity (must return 0 matches):**
   ```powershell
   rg -n "using UnityEngine|MonoBehaviour|NetworkBehaviour" "Assets/Scripts/Core"
   ```
2. **Run EditMode NUnit Tests (Unity CLI or Test Runner):**
   ```powershell
   Unity.exe -batchmode -nographics -projectPath "." -runTests -testPlatform EditMode -testResults "Logs/editmode-results.xml" -quit
   ```
3. **Verify `.asmdef` & Script Compilation:**
   Open Unity Test Runner -> EditMode -> Run All, and confirm zero errors in `Logs/Editor.log` and `Logs/editmode-results.xml`.
4. **Verify No Accidental Code/Scene Drift During Doc-Only Runs:**
   ```powershell
   git status --short
   ```
