# SPEC.md — Vanguard Breach (FPS Game Specification)

**Working Title:** Vanguard Breach (`games/FPS Game`)  
**Genre:** Tactical Hero Team Deathmatch (4v4) Mobile FPS  
**Platform & Orientation:** Android Landscape (Unity 6 `6000.0+`, URP, `minSdk 26`, `targetSdk 36`)  
**Session Length:** 3–5 minutes per match  
**Status:** Expanded Scope Spec Active (10 Operators, Solo Story Campaign, Character Select & Gadgets)

---

## 1. The Hook & Creative Pillars

Most mobile shooters either cram 14 tiny console buttons onto a 6-inch screen or strip away gun personality into "+3% damage" stat treadmills. **Vanguard Breach** is built around three laws from `SOUL.md`:

1. **Your Glass, Your Rig:** Every player switches freely between **Auto-Fire** and **Manual-Fire** and can **hold-and-drag any HUD button** (Aim, Fire, Reload, Ability, Jump, Crouch, Swap) anywhere on screen, resizing and fading controls to fit their exact thumb grip.
2. **Every Upgrade Changes Behavior:** Guns do not have boring flat "+5% damage" tiers. Every weapon's **Signature Mod** transforms how it behaves—ricochet bank rounds, cryo-slow bursts, bottomless heat vents, slug conversions, or chain-arc bolts.
3. **Zero Dead Lobbies (Instant Bot Backfill):** 4v4 Team Deathmatch launches in **under 10 seconds** via Unity Lobby + Relay. If fewer than 8 humans are queued, NavMesh AI Bots seamlessly fill remaining Alpha/Bravo slots and hot-swap out whenever a real player joins or backfills a disconnect.

---

## 2. Core Game Mode: 4v4 Team Deathmatch

### 2.1 Match Rules & Cadence
- **Teams:** Alpha (`Affiliation = 0`, Cobalt Blue) vs. Bravo (`Affiliation = 1`, Crimson Amber), 4 slots per team (8 total combatants).
- **Win Condition:** First team to **40 eliminations**, or highest team score when the **300-second (5:00)** match timer expires.
- **Tiebreaker:** If tied at `0:00`, enters **Sudden Death** (30s max; next elimination wins immediately; if still tied, team with higher cumulative assists/damage wins).
- **Respawn & Spawn Protection:**
  - Respawn delay: **3.0 seconds** (live kill-cam / tactical overhead camera on killer).
  - Spawn selection: Deterministic farthest-safe-spawn algorithm evaluating hostile line-of-sight and proximity.
  - Spawn shield: **1.5 seconds** of invulnerability (`Health.Invincible`), cancelled immediately if the respawned player fires or activates an ability.
- **Score & Assist Rules:**
  - Elimination = +1 Team Point, +100 Match XP, +15 Scrap.
  - Assist (dealt >=25% damage within 5s of death) = +50 Match XP, +8 Scrap.
  - Headshot / Signature Mod Kill = +25 Bonus XP.

### 2.2 Multiplayer Matchmaking & AI Bot Backfill
- **Stack:** Unity Authentication (Anonymous + optional Play Games v2 link) + **Unity Lobby** + **Unity Relay** + **Netcode for GameObjects (NGO)** (Host-authoritative simulation with client-side movement & visual projectile prediction).
- **Queue & Backfill Flow:**
  1. Player taps **Play TDM** -> searches open public Lobby matching region/MMR band.
  2. If no joinable lobby exists, client creates a host Lobby + Relay allocation and waits up to **10 seconds** (`MatchmakingTimeoutSec`).
  3. At `t = 10s` (or immediately in **Offline / Practice vs Bots** mode), Host spawns **AI Bots** (`BotAgentController`) into all unoccupied slots so teams are always **4v4**.
  4. **Mid-Match Hot-Swap:** If a human joins an active match with `< 60s` elapsed or open bot slots, the Host promotes that human into a Bot slot on the next respawn (or immediately if the bot is out of combat) and despawns the replaced Bot.
  5. **Disconnect Resilience:** If a human disconnects mid-match, a Bot immediately takes over their slot at the nearest safe spawn so the team is never stuck 3v4. If the Host disconnects, Lobby host migration promotes the lowest-ping human client (or falls back cleanly to local Bot TDM if offline).

### 2.3 MVP Arena Cap (2 Arenas)
- **`arena_foundry` (Refactored `MainScene.unity`):** Symmetrical industrial foundry with central catwalk, flanking vent corridors, and high/low sightlines for sniper vs. SMG counterplay.
- **`arena_relay` (Refactored `SecondaryScene.unity`):** Multi-tier communications courtyard with open courtyard sightlines, cover pillars, and close-quarters server rooms.

---

## 3. Android Landscape Controls & Hold-and-Drag HUD Customizer

### 3.1 Dual-Thumb Touch Ergonomics
- **Left Thumb Zone (Movement):** Floating virtual thumbstick anchored in the lower-left quadrant (spawns where thumb lands inside movement zone, or fixed anchor option). Pushing past `85%` radius locks **Sprint** automatically.
- **Right Thumb Zone (Look & Aim):** Swipe-drag rotation across the right half of the screen with configurable horizontal/vertical sensitivity, optional gyro micro-aim, and subtle **magnetic aim-assist friction** (slows reticle over hostile `Actor` within effective weapon range).

### 3.2 Fire Mode Duality (Auto-Fire vs. Manual-Fire)
Players can switch Fire Mode at any time in Settings or via an optional HUD quick-toggle pill:

| Mode | Trigger Behavior | Target Acquisition & Fairness Rules |
|---|---|---|
| **Auto-Fire** *(Default for Casual)* | Automatically fires active weapon while crosshair ray/cone acquires an enemy `Actor` (`Affiliation` mismatch) within `WeaponDefinition.AutoFireRangeMeters` and clear line of sight. | Enforces a **100ms reaction delay** (`AutoFireAcquireDelaySec`) before first shot so snipers/peekers cannot be frame-1 pixel-bot sniped; manual Fire button remains available as an override for pre-firing corners or blind-firing projectiles. |
| **Manual-Fire** *(Competitive)* | Auto-fire disabled. Dedicated **Fire** button fires on press/hold (supports Charge weapons like Rail Sniper on release or continuous hold for AR/SMG). | Pairs with dedicated **ADS (Aim Down Sights)** button (configurable Tap-to-Toggle or Hold-to-ADS) and slightly crisper recoil recovery. |

### 3.3 Hold-and-Drag HUD Layout Customizer
Every combat HUD control is a customizable widget managed by `HudLayoutProfile`:
- **Customizable Controls (9 Elements):**
  1. `MoveStick` (Virtual Joystick)
  2. `AimPad` (Right-side Look/Swipe Region indicator)
  3. `FireButton` (Primary Trigger)
  4. `AdsButton` (Aim Down Sights)
  5. `ReloadButton` (Manual Reload)
  6. `AbilityButton` (Operator Tactical Skill + Cooldown Ring)
  7. `JumpButton` (Jump / Jetpack Thruster)
  8. `CrouchButton` (Crouch / Slide)
  9. `WeaponSwapButton` (Primary / Sidearm Toggle + Ammo Pill)
- **Interaction Flow:**
  - **Entry:** Open via **Main Menu -> Controls -> Customize HUD** (interactive preview arena) OR tap the **Edit HUD** lock button in the Pause Menu during a live bot/TDM match.
  - **Hold-and-Drag:** Holding any HUD button for **0.50 seconds** (`LongPressThresholdSec`) highlights it with a cyan selection ring and snaps it to finger position while dragging.
  - **Per-Element Inspector Bar:** When a button is selected, a compact top bar displays:
    - **Scale Slider:** `0.60x` to `1.60x`
    - **Opacity Slider:** `20%` to `100%`
    - **Snap-to-Grid Toggle** (16px virtual grid alignment) & **Safe Area Clamp** (prevents dragging off-screen or under Android notch/gesture bars)
  - **Presets & Persistence:** Save up to **2 layout presets** (`Preset 1`, `Preset 2`) + **Reset to Default**. Persisted locally via `ISaveService` as JSON and synced to cloud via `IPlayGamesService`.

---

## 4. Playable Operators (Expanded Roster: 10 Operators, Data-Driven)

> **Scope Expansion Note:** Expanded from the initial 4-operator MVP cap to a **10-operator data-driven roster** defined in `Assets/StreamingAssets/Catalogs/operators.json` and loaded into `FPS.Core.Catalog.OperatorRegistry`. Because the roster is 100% catalog-driven, it can be trimmed or extended without code changes.

Each Operator has a distinct silhouette, portrait/concept art reference, 3D model prefab path (with automatic capsule + colored trim + nameplate fallback until `.glb`/`.fbx` models are imported), team-color trim material slot (`Alpha = Cobalt Blue #2D9CDB`, `Bravo = Crimson Amber #E64039`), movement profile, **1 Mechanical Passive Trait**, and **1 Cooldown Tactical Ability** (zero flat stat bloat).

### 4.1 Core 4 Operators (Original MVP Roster)
| ID | Operator | Role | Unlock Lvl | Base HP / Armor | Speed Mult | Passive Trait | Tactical Ability (Active) |
|---|---|---|---|---|---|---|---|
| `op_vanguard` | **Vanguard** | Assault / Entry | `1` | `100 / 25` | `1.05x` | **Adrenaline Surge:** Eliminations immediately restore **+25 HP** and grant **+30% reload speed** for 4.0s. | **Overdrive Dash** *(14s CD)*: Propels forward `6.5m` in movement direction and enables hipfire while sprinting for 2.0s. |
| `op_phantom` | **Phantom** | Recon / Flanker | `3` | `90 / 15` | `1.12x` | **Ghost Step:** Crouched & ADS footsteps are silent; damaging an enemy marks them with a team-visible **2.5s wall silhouette**. | **Sonar Pulse Dart** *(18s CD)*: Emits an `18m` scan wave revealing all enemies through cover for **4.0s** and jamming enemy auto-fire lock for 1.0s. |
| `op_aegis` | **Aegis** | Heavy / Anchor | `5` | `120 / 50` | `0.92x` | **Blast Plating:** Takes **25% less explosive/splash damage**; blocking damage with shield shaves 0.5s off Tactical cooldown. | **Aegis Barricade** *(20s CD)*: Deploys a **180 HP** translucent energy barrier in front of Aegis for **10s** (allies shoot through; enemies blocked). |
| `op_pulse` | **Pulse** | Combat Medic | `1` | `100 / 20` | `1.02x` | **Triage Link:** Passive HP regen starts **1.5s earlier**; allies within `6m` gain **+15% reload speed**. | **Nano-Mend Field** *(16s CD)*: Drops a `5m` healing beacon for **6.0s** restoring **18 HP/s** to nearby allies (plus +10 Scrap per 50 HP healed). |

### 4.2 Expanded 6 Operators
| ID | Operator | Role | Unlock Lvl | Base HP / Armor | Speed Mult | Passive Trait | Tactical Ability (Active) |
|---|---|---|---|---|---|---|---|
| `op_marksman` | **Marksman Sniper** | Marksman / Overwatch | `7` | `90 / 15` | `1.00x` | **Ballistic Focus:** Holding ADS for `1.0s` locks reticle sway to zero; headshot eliminations mark nearby foes for `3.0s` and refund 1 round into the magazine. | **Overwatch Decoy Beacon** *(18s CD)*: Projects a holo sniper glint decoy for `8.0s`; enemies who shoot or aim into its `14m` arc are laser-painted through cover for `4.0s`. |
| `op_breacher` | **Breacher** | Demolitions / Entry Breaker | `9` | `110 / 35` | `0.98x` | **Shrapnel Salvage:** Takes `20%` less blast damage; destroying enemy deployables triggers a `3.5m` concussive shockwave and refunds `35%` of Tactical cooldown. | **Thermite Breach Charge** *(16s CD)*: Detonates a directional shaped charge (`5.5m` cone) that shatters energy barriers instantly and disorients enemies behind cover for `2.0s`. |
| `op_infiltrator` | **Cyber Infiltrator** | Electronic Warfare / Flanker | `11` | `95 / 20` | `1.10x` | **Signal Spoof:** Immune to enemy Sonar Scans and radar pings while crouched or sprinting; eliminations scramble hostile minimaps within `10m` for `2.5s`. | **EMP Disruptor Spike** *(20s CD)*: Deploys a `9.0m` hack-spike that disables enemy deployables, forces enemy Auto-Fire offline, and silences tactical abilities for `3.0s`. |
| `op_arctic` | **Arctic Operator** | Cryo Specialist / Area Denial | `13` | `105 / 30` | `1.00x` | **Thermal Sink:** Immune to Cryo slow debuffs and thermal-optic highlights; overheating weapons vent `40%` faster while inside frost zones. | **Cryo-Mist Canister** *(18s CD)*: Releases a `6.5m` liquid-nitrogen cloud for `6.0s` that slows enemies by `35%`, extinguishes burn effects, and blocks thermal optics. |
| `op_mercenary` | **Urban Mercenary** *(Default Enemy-Faction Look)* | Skirmisher / Opposition | `6` | `100 / 25` | `1.06x` | **Scavenger Rig:** Crossing an eliminated enemy auto-siphons **+15 Armor** and reloads the stowed weapon automatically without swapping. | **Tactical Smoke Curtain** *(15s CD)*: Launches a `7.0m` twin-canister smoke wall for `7.0s` that breaks enemy Auto-Fire acquisition and masks rotations. |
| `op_commander` | **Spec-Ops Commander** *(Story Character)* | Tactical Lead / Story | `15` | `105 / 30` | `1.03x` | **Field Command:** Damaging or pinging a hostile shares a `2.5s` target-lock marker with allies within `10m`; every team assist shaves `1.5s` off Tactical cooldown. | **Tactical Uplink Rally** *(22s CD)*: Broadcasts a `12.0m` command pulse restoring `+15` temporary Armor to allies, cleansing EMP/Cryo debuffs, and accelerating allied tactical cooldowns by `25%` for `6.0s`. |

### 4.3 Team-Color Trim & 3D Asset Fallback Pipeline
- **Single-Model Dual-Team Trim:** Every operator mesh exposes a designated trim material slot (`teamColorTrimMaterialSlot`, default `1`) driven via `MaterialPropertyBlock` (`_TeamAccent` / `_TeamColor`). Alpha renders **Cobalt Blue (`#2D9CDB`)** and Bravo renders **Crimson Amber (`#E64039`)** so a single imported Tripo `.glb`/`.fbx` model works cleanly for both teams.
- **Placeholder Runtime Rig:** Until an operator's 3D prefab exists at `modelPrefabPath`, `OperatorViewLoader` spawns a readable tactical capsule with a team-colored trim ring/visor and floating world-space nameplate (`DisplayName` + role) so all 10 operators are playable immediately.

---

## 5. Arsenal & Behavior-Changing Gunsmith (Strict MVP Cap: 6 Guns)

Players enter every match with a **Primary Weapon**, **Sidearm**, and can pick up ammo/health nodes in the arena. All 6 weapons map onto `WeaponController` + `ProjectileStandard` / `OverheatBehavior`.

### 5.1 Base Weapon Roster
| ID | Name | Slot | Fire Type | Base Damage (Body / Head) | Mag / Reload | Tactical Niche |
|---|---|---|---|---|---|---|
| `wpn_ar9_pulse` | **AR-9 Pulse Rifle** | Primary | Automatic (600 RPM) | `22 / 36` | `30 / 1.7s` | Reliable mid-range workhorse; crisp burst accuracy. |
| `wpn_vectork_smg` | **Vector-K SMG** | Primary | Automatic (900 RPM) | `15 / 24` | `36 / 1.4s` | Close-quarters shredder; high hipfire strafe speed. |
| `wpn_breacher12_shotgun` | **Breacher-12** | Primary | Manual (90 RPM, 8 pellets) | `13×8 / 18×8` | `6 / 0.45s shell` | Lethal `<10m` corner clearer; individual shell reload. |
| `wpn_longbow_rail` | **Longbow Railgun** | Primary | Charge / Manual | `68 / 125` | `4 / 2.2s` | High-velocity precision; tap for quick-shot (50% dmg) or charge 0.6s for full rail pierce. |
| `wpn_magnum_sidearm` | **Kestrel .44** | Sidearm | Manual (220 RPM) | `34 / 62` | `6 / 1.3s` | Fast-draw finisher when primary mag runs dry. |
| `wpn_thumper_plasma` | **Thumper GL** | Primary | Manual Arcing Projectile | `65 Splash (3.5m)` | `3 / 2.4s` | Flushes cover & shatters Aegis barricades; bounces off walls once by default. |

### 5.2 Four Upgrade Slots & Behavior-Changing Signature Mods
Each weapon supports **4 Mod Slots** unlocked with **Scrap**:
1. **Optic** *(2–3 options)*: Changes ADS zoom ratio, reticle clarity, or thermal/outline target acquisition (`Holo Reflex`, `2.5x Recon Scope`, `Thermal Threat Optic`).
2. **Barrel** *(2–3 options)*: Alters ballistic geometry & stealth (`Suppressor` hides radar/compass fire blip; `Rifled Choke` tightens pellet/burst cone; `Accelerator Coil` increases projectile speed +40%).
3. **Magazine** *(2–3 options)*: Changes reload/heat loop (`Speed-Pull Mag`, `Extended Drum` with slight move penalty, `Heat-Vent Core` converting reload into passive `OverheatBehavior` cooling).
4. **Signature Mod** *(2 mutually exclusive behavior-changing perks per weapon — NO flat stat bloat)*:

| Weapon | Signature Mod A | Signature Mod B |
|---|---|---|
| **AR-9 Pulse Rifle** | **Cryo-Lock Receiver:** Every 4th consecutive hit chills the target, slowing move speed by **30% for 1.5s**. | **Tactical Ricochet Rounds:** Rounds bounce once off hard surfaces at **1.25× damage** to hit behind cover. |
| **Vector-K SMG** | **Kinetic Ramp Core:** Holding fire ramps ROF from `750 -> 1100 RPM` over 1.2s while tightening hipfire cone. | **Vampiric Siphon Mag:** Eliminations with the final 10 rounds refund **12 rounds** instantly into the mag. |
| **Breacher-12** | **Tungsten Slug Chamber:** Replaces 8 pellets with **1 heavy slug** (`82 / 128` dmg) extending lethal range to `22m`. | **Dragon's Breath Shells:** Ignites targets for **18 burn damage over 2s** and illuminates them through smoke/cover. |
| **Longbow Railgun** | **Chain-Arc Capacitor:** Fully charged hits arc lightning to 1 enemy within `4.5m` for **40 damage**. | **EMP Shield-Piercer:** Fully charged shots pierce **Aegis Barricades** and drain 100% of active Armor/Shield. |
| **Kestrel .44** | **Quick-Draw Fan:** Firing within `1.2s` of swapping from an empty primary fires a **2-round burst** with zero recoil. | **Tracker Dart Cylinder:** Hits tag the target on team compass & mini-radar for **4.0s**. |
| **Thumper GL** | **Sticky Proximity Mine:** Grenades stick to walls/floors and detonate when an enemy enters `2.8m` (max 3 active). | **Vortex Implosion Cell:** Detonation pulls enemies within `4.5m` toward the center before dealing splash damage. |

### 5.3 Cosmetic Mastery
- **Weapon Mastery Skins (3 Tiers per gun):** *Carbon Matte* (25 kills), *Cobalt Circuit* (75 kills), *Godfall Gold* (200 kills) — purely visual, zero stats.

---

## 6. Progression, Economy & Studio Core Monetization

- **Currencies:**
  - **Match XP:** Account rank (`1 -> 20`) unlocking Operators across Levels `1–15` (Vanguard & Pulse at Lvl 1, Phantom at Lvl 3, Aegis at Lvl 5, Urban Mercenary at Lvl 6, Marksman Sniper at Lvl 7, Breacher at Lvl 9, Cyber Infiltrator at Lvl 11, Arctic Operator at Lvl 13, Spec-Ops Commander at Lvl 15) and cosmetic emblems.
  - **Scrap:** Soft currency earned from TDM matches and Solo Story Missions (`~40–120 Scrap/match`), used to unlock Weapon Attachment Mods (`80–250 Scrap`) and tactical gadgets. Cannot be bought as raw power bundles that bypass play milestones.
- **Studio Core Hooks:**
  - `com.studio.core.billing` (`IBillingService`):
    - `iap_remove_ads` ($2.99 non-consumable): Removes optional post-match banner/interstitial prompts permanently.
    - `iap_vanguard_cosmetic_pack` ($4.99): Unlocks 4 Operator tactical skins + 6 weapon camo wraps.
  - `com.studio.core.ads` (`IAdsService`):
    - **UMP Consent First:** Always calls `GatherConsentAsync()` at boot before requesting any ad; exposes `ShowPrivacyOptionsForm()` in Settings.
    - **Ethical Placement:** Optional **Post-Match Rewarded Ad** ("Watch Ad for 2× Match Scrap") on the Victory/Defeat summary screen. **Zero mid-match or pre-respawn interstitials. Ever.**
  - `com.studio.core.playgames` (`IPlayGamesService`):
    - Silent sign-in on boot; Cloud Save backup of `PlayerProfileData` (unlocks, XP, Scrap, `HudLayoutProfile`); 3 Leaderboards (*TDM Wins*, *Career Eliminations*, *Best Match K/D*).
  - `com.studio.core.firebase` (`IFirebaseService`):
    - Events: `match_start`, `match_end`, `bot_backfill_activated`, `hud_layout_saved`, `fire_mode_changed`, `signature_mod_equipped`.
    - Remote Config: `matchmaking_bot_fill_timeout_sec` (default `10`), `autofire_acquire_delay_ms` (default `100`), `tdm_score_limit` (default `40`).

---

## 7. Explicit Kill Criteria (Phase Gate Guardrails)

During greybox and playtesting, if any of the following occur, **stop adding content and fix the rule immediately**:

1. **Touch Control Frustration:** If test players miss >30% of close-range engagements because thumb look-drag collides with Fire/Jump buttons, expand the default deadzone separation and auto-enable Hold-and-Drag layout onboarding after Match 1.
2. **Auto-Fire Sniper Dominance:** If Auto-Fire + Longbow Railgun lets players passively sweep corners for instant kills, enforce **Manual-Fire-only or full charge-release requirement** on Sniper/Launcher weapons while keeping Auto-Fire crisp on AR/SMG/Sidearm.
3. **Bot Backfill Stupidity:** If AI bots get stuck on geometry, ignore team affiliations, or feed kills >2× faster than humans, tighten NavMesh path validation, enforce cover-strafe states in `EnemyMobile`, and add dynamic bot skill clamping.
4. **Flat Upgrade Boredom:** If players cannot tell the difference between two Signature Mods in a 10-second firing-range test, increase the mechanical/VFX contrast of the mod before shipping any new guns.

---

## 8. Expanded Feature Modes & Explicitly Out-of-Scope Items

### 8.1 Expanded Feature Scope (Data-Driven, Trimmable)
- **Main Menu & Character Select:** Full Android landscape menu (`Story`, `Multiplayer`, `Practice vs Bots`, `Loadout/Characters`, `Controls / Customize HUD`, `Settings + Privacy Options`, `Quit`) and swipeable Character Select with rotating 3D preview / concept portrait fallback, stat bars, unlock gates, and Loadout (Primary, Sidearm, 2 Gadget slots).
- **Solo / Offline Story Mode:** Data-driven campaign (`Assets/StreamingAssets/Catalogs/missions.json`, 5 initial missions across `arena_foundry` and `arena_relay`) featuring Spec-Ops Commander briefing cards, `fps.AI` wave configs, objective modes (Eliminate, Defend, Reach Extraction, Timed Sabotage), star ratings, and offline progress persistence.

### 8.2 Explicitly Out of Scope
- Battle Royale / 100-player maps
- Ranked / ELO seasons or Clan Wars
- Voice chat or text chat toxicity surfaces
- 30+ guns or lootbox / gacha weapon crates
- Dedicated bare-metal game servers (Unity Relay + Host-authoritative NGO only)
- Portrait orientation (strictly Android Landscape)
