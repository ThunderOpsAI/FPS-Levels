# AGENT_HANDOVER.md — Vanguard Breach (`games/FPS Game`)

## Active Phase & Status
- **Active Phase:** Expansion Phase 1 — Character Roster (10 Operators, JSON Catalog, `OperatorRegistry`, Thin `FPS.View` Loader & Team-Color Trim)
- **Phase 1 Status:** Implementation complete; awaiting Unity 6 Editor EditMode Test Runner execution on local workstation (Unity CLI not installed in this Linux container).
- **Next Phase (Do NOT start until Phase 1 compiles with 0 errors in Unity Editor):** Expansion Phase 2 — Menu Flow & Character Select.

---

## Last Verified State (Expansion Phase 1)
1. **Scope Docs Updated Before Coding:**
   - `SPEC.md`: Expanded Section 4 to the 10-operator data-driven roster (Core 4 + Extra 6), documented team-color trim & placeholder rig pipeline, updated progression levels (`1–15`) and expanded feature modes.
   - `ROADMAP.md`: Added Expanded Scope Phases 1–5 (Character Roster, Menu Flow & Character Select, Solo/Offline Story Mode, Tactical Equipment & Gadgets, Integration/Balance/Polish).
   - `CONTEXT.md`: Updated Section 2.1 `OperatorDefinition` canonical JSON schema and `TacticalEffectType` enum.
2. **Data-Driven Operator Catalog (`Assets/StreamingAssets/Catalogs/operators.json`):**
   - Contains all 10 operators (`op_vanguard`, `op_phantom`, `op_aegis`, `op_pulse`, `op_marksman`, `op_breacher`, `op_infiltrator`, `op_arctic`, `op_mercenary`, `op_commander`).
   - Verified valid JSON with 10 unique IDs, 10 unique `passiveId`s, 10 unique `tacticalAbility.id`s, 10 unique `TacticalEffectType`s (all behavioral/mechanical, zero flat stat bonuses), portrait paths, model prefab paths, and `teamColorTrimMaterialSlot` (`1`) / `teamColorTrimPropertyName` (`"_TeamAccent"`).
   - `op_mercenary` flagged `isDefaultEnemyFactionLook: true`; `op_commander` flagged `isStoryCharacter: true`.
3. **Pure C# `FPS.Core` (`Assets/Scripts/Core`, `noEngineReferences: true`):**
   - Engine purity check (`grep -rnE "using UnityEngine|MonoBehaviour|NetworkBehaviour" Assets/Scripts/Core`) returned **0 matches**.
   - Added `SimpleJsonParser.cs` (zero-dependency, IL2CPP-safe JSON parser) and `OperatorRegistry.cs` (`FromJson`, `LoadFromFile`, `CreateDefault`, role/unlock/enemy-faction/story queries).
   - Extended `OperatorDefinition.cs` (`TacticalEffectType`, portrait/prefab/trim-slot fields), `DefaultCatalogRegistry.cs` (delegates to `OperatorRegistry`), and `OperatorRuntimeState.cs` (mechanical passive hooks for all 10 operators).
4. **Online Progression & Thin `FPS.View`:**
   - Updated `PlayerProgressionService.cs` unlock levels for all 10 operators (preserving Core 4 levels: 1, 1, 3, 5).
   - Added `TeamColorTrimApplier.cs` & `TeamColorTrimController` (`FPS.View.Art`) driving Alpha Cobalt Blue (`#2D9CDB`) and Bravo Crimson Amber (`#E8502C`) via `MaterialPropertyBlock` on the designated trim slot so one model works for both teams.
   - Updated `WeaponMasteryMaterialBuilder.cs` with 10 distinct operator PBR presets.
   - Added `OperatorCatalogLoader.cs` and `OperatorViewLoader.cs` (`FPS.View.Integration`) spawning prefabs from `modelPrefabPath` or falling back to a tactical placeholder capsule + team-colored visor trim + floating world-space nameplate.
   - Updated `VanguardTdmDirector.cs` to load operators via `OperatorCatalogLoader.LoadOrDefault()`.
5. **EditMode NUnit Tests Added/Updated:**
   - `Assets/Scripts/Tests/Editor/Core/OperatorRegistryTests.cs` (new)
   - `Assets/Scripts/Tests/Editor/Core/DefaultCatalogRegistryTests.cs` (updated for 10 ops)
   - `Assets/Scripts/Tests/Editor/Core/OperatorRuntimeStateTests.cs` (6 new passive tests)
   - `Assets/Scripts/Tests/Editor/Art/ArtBuilderSmokeTests.cs` (10-op PBR presets + `TeamColorTrimApplier` test)
   - `Assets/Scripts/Tests/Editor/Integration/IntegrationSmokeTests.cs` (10 ops + `OperatorViewLoader` placeholder & custom prefab dual-team tests)

---

## Known Issues / Pending External Assets
- **Concept Art Missing for 3 Extra Operators:** `Assets/Art/Characters/ConceptArt/` currently has 7 PNGs (`00`, `01`, `02`, `03`, `04`, `07`, `09`); `05_Breacher_Demolitions_Concept.png`, `06_Cyber_Infiltrator_Concept.png`, and `08_Urban_Mercenary_Concept.png` are referenced by path in `operators.json` and will resolve automatically once added.
- **3D Models Pending Tripo Export:** Prefabs under `Assets/Resources/Operators/op_*.prefab` do not exist yet; `OperatorViewLoader` cleanly spawns the placeholder capsule + team trim + nameplate rig until imported.
- **Unity CLI Verification:** This environment does not have `Unity.exe` / `dotnet` installed, so EditMode tests must be run in the Unity 6 Editor Test Runner before proceeding to Phase 2.
