using System;
using System.Collections.Generic;
using System.IO;
using FPS.Core.Models;

namespace FPS.Core.Catalog
{
    /// <summary>
    /// Pure C# data-driven registry for Vanguard Breach playable and faction operators.
    /// Loads from Assets/StreamingAssets/Catalogs/operators.json via <see cref="FromJson"/> or
    /// <see cref="LoadFromFile"/>, with a built-in fallback roster for headless EditMode tests.
    /// </summary>
    public sealed class OperatorRegistry
    {
        public const string DefaultCatalogRelativePath = "Catalogs/operators.json";

        private readonly Dictionary<string, OperatorDefinition> _byId;
        private readonly List<OperatorDefinition> _orderedOperators;

        public int Count => _orderedOperators.Count;

        public OperatorRegistry(IEnumerable<OperatorDefinition> operators)
        {
            if (operators == null)
            {
                throw new ArgumentNullException(nameof(operators));
            }

            _orderedOperators = new List<OperatorDefinition>();
            _byId = new Dictionary<string, OperatorDefinition>(StringComparer.Ordinal);

            foreach (OperatorDefinition op in operators)
            {
                if (op == null)
                {
                    throw new ArgumentException("Operator list cannot contain null entries.", nameof(operators));
                }

                if (string.IsNullOrWhiteSpace(op.Id))
                {
                    throw new ArgumentException("Operator Id cannot be empty.", nameof(operators));
                }

                if (_byId.ContainsKey(op.Id))
                {
                    throw new ArgumentException($"Duplicate operator id '{op.Id}' in catalog.", nameof(operators));
                }

                _byId.Add(op.Id, op);
                _orderedOperators.Add(op);
            }
        }

        public static OperatorRegistry LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("Catalog file path cannot be empty.", nameof(filePath));
            }

            string json = File.ReadAllText(filePath);
            return FromJson(json);
        }

        public static OperatorRegistry FromJson(string json)
        {
            Dictionary<string, object> root = SimpleJsonParser.ParseObject(json);
            if (!root.TryGetValue("operators", out object rawOperators) || !(rawOperators is List<object> operatorEntries))
            {
                throw new FormatException("Operators catalog JSON must contain an 'operators' array.");
            }

            var parsed = new List<OperatorDefinition>(operatorEntries.Count);
            for (int i = 0; i < operatorEntries.Count; i++)
            {
                if (!(operatorEntries[i] is Dictionary<string, object> entry))
                {
                    throw new FormatException($"Operator entry at index {i} must be a JSON object.");
                }

                parsed.Add(ParseOperator(entry, i));
            }

            return new OperatorRegistry(parsed);
        }

        public IReadOnlyList<OperatorDefinition> GetAll() => _orderedOperators;

        public static TraversalGadgetType GetSignatureGadget(string operatorId)
        {
            switch (operatorId)
            {
                case "op_vanguard": return TraversalGadgetType.Jetpack;
                case "op_phantom": return TraversalGadgetType.GrapplingHook;
                case "op_aegis": return TraversalGadgetType.JumpPad;
                case "op_pulse": return TraversalGadgetType.PhaseBlink;
                default: return TraversalGadgetType.None;
            }
        }

        public bool Contains(string operatorId)
        {
            return !string.IsNullOrEmpty(operatorId) && _byId.ContainsKey(operatorId);
        }

        public bool TryGet(string operatorId, out OperatorDefinition definition)
        {
            if (string.IsNullOrEmpty(operatorId))
            {
                definition = null;
                return false;
            }

            return _byId.TryGetValue(operatorId, out definition);
        }

        public OperatorDefinition GetRequired(string operatorId)
        {
            if (!TryGet(operatorId, out OperatorDefinition definition))
            {
                throw new KeyNotFoundException($"Operator '{operatorId}' was not found in OperatorRegistry.");
            }

            return definition;
        }

        public IReadOnlyList<OperatorDefinition> GetUnlockedAtLevel(int accountLevel)
        {
            var result = new List<OperatorDefinition>();
            for (int i = 0; i < _orderedOperators.Count; i++)
            {
                if (_orderedOperators[i].UnlockLevel <= accountLevel)
                {
                    result.Add(_orderedOperators[i]);
                }
            }

            return result;
        }

        public IReadOnlyList<OperatorDefinition> GetByRoleContains(string roleKeyword)
        {
            var result = new List<OperatorDefinition>();
            if (string.IsNullOrWhiteSpace(roleKeyword))
            {
                return result;
            }

            for (int i = 0; i < _orderedOperators.Count; i++)
            {
                if (_orderedOperators[i].Role.IndexOf(roleKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    result.Add(_orderedOperators[i]);
                }
            }

            return result;
        }

        public OperatorDefinition GetDefaultEnemyFactionOperator()
        {
            for (int i = 0; i < _orderedOperators.Count; i++)
            {
                if (_orderedOperators[i].IsDefaultEnemyFactionLook)
                {
                    return _orderedOperators[i];
                }
            }

            return _orderedOperators.Count > 0 ? _orderedOperators[0] : null;
        }

        public IReadOnlyList<OperatorDefinition> GetStoryOperators()
        {
            var result = new List<OperatorDefinition>();
            for (int i = 0; i < _orderedOperators.Count; i++)
            {
                if (_orderedOperators[i].IsStoryCharacter)
                {
                    result.Add(_orderedOperators[i]);
                }
            }

            return result;
        }

        /// <summary>
        /// Builds the canonical 10-operator default roster matching Assets/StreamingAssets/Catalogs/operators.json.
        /// Used as an offline/headless fallback when StreamingAssets cannot be read from disk.
        /// </summary>
        public static OperatorRegistry CreateDefault()
        {
            return new OperatorRegistry(new[]
            {
                new OperatorDefinition(
                    id: "op_vanguard",
                    displayName: "Vanguard",
                    role: "Assault / Entry",
                    unlockLevel: 1,
                    baseMaxHealth: 100f,
                    baseMaxArmor: 25f,
                    moveSpeedMultiplier: 1.05f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_adrenaline_surge",
                    passiveName: "Adrenaline Surge",
                    passiveDescription: "Eliminations immediately restore +25 HP and grant +30% reload speed for 4.0s.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_overdrive_dash",
                        displayName: "Overdrive Dash",
                        cooldownSeconds: 14.0f,
                        durationSeconds: 2.0f,
                        effectType: TacticalEffectType.DirectionalDash,
                        powerValue: 6.5f,
                        radiusMeters: 0.0f,
                        description: "Propels forward 6.5m in movement direction and enables hipfire while sprinting for 2.0s."),
                    accentColorHex: "#2D9CDB",
                    portraitPath: "Assets/Art/Characters/ConceptArt/01_Vanguard_Assault_Concept.png",
                    modelPrefabPath: "Operators/op_vanguard",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_phantom",
                    displayName: "Phantom",
                    role: "Recon / Flanker",
                    unlockLevel: 3,
                    baseMaxHealth: 90f,
                    baseMaxArmor: 15f,
                    moveSpeedMultiplier: 1.12f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_ghost_step",
                    passiveName: "Ghost Step",
                    passiveDescription: "Crouched & ADS footsteps are silent; damaging an enemy marks them with a team-visible 2.5s wall silhouette.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_sonar_pulse_dart",
                        displayName: "Sonar Pulse Dart",
                        cooldownSeconds: 18.0f,
                        durationSeconds: 4.0f,
                        effectType: TacticalEffectType.SonarScan,
                        powerValue: 1.0f,
                        radiusMeters: 18.0f,
                        description: "Emits an 18m scan wave revealing all enemies through cover for 4.0s and jamming enemy auto-fire lock for 1.0s."),
                    accentColorHex: "#8B5CF6",
                    portraitPath: "Assets/Art/Characters/ConceptArt/00_Recon_Phantom_Concept.png",
                    modelPrefabPath: "Operators/op_phantom",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_aegis",
                    displayName: "Aegis",
                    role: "Heavy / Anchor",
                    unlockLevel: 5,
                    baseMaxHealth: 120f,
                    baseMaxArmor: 50f,
                    moveSpeedMultiplier: 0.92f,
                    explosiveDamageMultiplier: 0.75f,
                    passiveId: "passive_blast_plating",
                    passiveName: "Blast Plating",
                    passiveDescription: "Takes 25% less explosive/splash damage; blocking damage with shield shaves 0.5s off Tactical cooldown.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_aegis_barricade",
                        displayName: "Aegis Barricade",
                        cooldownSeconds: 20.0f,
                        durationSeconds: 10.0f,
                        effectType: TacticalEffectType.DeployBarricade,
                        powerValue: 180.0f,
                        radiusMeters: 0.0f,
                        description: "Deploys a 180 HP translucent energy barrier in front of Aegis for 10s (allies shoot through; enemies blocked)."),
                    accentColorHex: "#F59E0B",
                    portraitPath: "Assets/Art/Characters/ConceptArt/02_Aegis_Heavy_Concept.png",
                    modelPrefabPath: "Operators/op_aegis",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_pulse",
                    displayName: "Pulse",
                    role: "Combat Medic",
                    unlockLevel: 1,
                    baseMaxHealth: 100f,
                    baseMaxArmor: 20f,
                    moveSpeedMultiplier: 1.02f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_triage_link",
                    passiveName: "Triage Link",
                    passiveDescription: "Passive HP regen starts 1.5s earlier; allies within 6m gain +15% reload speed.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_nano_mend_field",
                        displayName: "Nano-Mend Field",
                        cooldownSeconds: 16.0f,
                        durationSeconds: 6.0f,
                        effectType: TacticalEffectType.HealingBeacon,
                        powerValue: 18.0f,
                        radiusMeters: 5.0f,
                        description: "Drops a 5m healing beacon for 6.0s restoring 18 HP/s to nearby allies (+10 Scrap per 50 HP healed)."),
                    accentColorHex: "#10B981",
                    portraitPath: "Assets/Art/Characters/ConceptArt/03_Pulse_Medic_Concept.png",
                    modelPrefabPath: "Operators/op_pulse",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_marksman",
                    displayName: "Marksman Sniper",
                    role: "Marksman / Overwatch",
                    unlockLevel: 7,
                    baseMaxHealth: 90f,
                    baseMaxArmor: 15f,
                    moveSpeedMultiplier: 1.0f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_ballistic_focus",
                    passiveName: "Ballistic Focus",
                    passiveDescription: "Holding ADS for 1.0s locks reticle sway to zero; headshot eliminations mark nearby hostiles for 3.0s and refund 1 round into the magazine.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_overwatch_decoy",
                        displayName: "Overwatch Decoy Beacon",
                        cooldownSeconds: 18.0f,
                        durationSeconds: 8.0f,
                        effectType: TacticalEffectType.HoloDecoy,
                        powerValue: 4.0f,
                        radiusMeters: 14.0f,
                        description: "Projects a holographic sniper glint decoy for 8.0s; enemies who shoot or aim into its 14m arc are laser-painted through cover for 4.0s."),
                    accentColorHex: "#38BDF8",
                    portraitPath: "Assets/Art/Characters/ConceptArt/04_Marksman_Sniper_Concept.png",
                    modelPrefabPath: "Operators/op_marksman",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_breacher",
                    displayName: "Breacher",
                    role: "Demolitions / Entry Breaker",
                    unlockLevel: 9,
                    baseMaxHealth: 110f,
                    baseMaxArmor: 35f,
                    moveSpeedMultiplier: 0.98f,
                    explosiveDamageMultiplier: 0.80f,
                    passiveId: "passive_shrapnel_salvage",
                    passiveName: "Shrapnel Salvage",
                    passiveDescription: "Takes 20% less blast damage; destroying enemy deployables triggers a 3.5m concussive wave and refunds 35% of Tactical cooldown.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_thermite_breach_charge",
                        displayName: "Thermite Breach Charge",
                        cooldownSeconds: 16.0f,
                        durationSeconds: 3.0f,
                        effectType: TacticalEffectType.BreachCharge,
                        powerValue: 95.0f,
                        radiusMeters: 5.5f,
                        description: "Detonates a directional shaped charge in a 5.5m cone that shatters energy barriers instantly and disorients enemies behind cover for 2.0s."),
                    accentColorHex: "#F97316",
                    portraitPath: "Assets/Art/Characters/ConceptArt/05_Breacher_Demolitions_Concept.png",
                    modelPrefabPath: "Operators/op_breacher",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_infiltrator",
                    displayName: "Cyber Infiltrator",
                    role: "Electronic Warfare / Flanker",
                    unlockLevel: 11,
                    baseMaxHealth: 95f,
                    baseMaxArmor: 20f,
                    moveSpeedMultiplier: 1.10f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_signal_spoof",
                    passiveName: "Signal Spoof",
                    passiveDescription: "Immune to enemy Sonar Scans and radar pings while crouched or sprinting; eliminations scramble hostile minimaps within 10m for 2.5s.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_emp_disruptor_spike",
                        displayName: "EMP Disruptor Spike",
                        cooldownSeconds: 20.0f,
                        durationSeconds: 5.0f,
                        effectType: TacticalEffectType.EmpDisruptor,
                        powerValue: 3.0f,
                        radiusMeters: 9.0f,
                        description: "Deploys a 9.0m hack-spike that disables enemy deployables, forces enemy Auto-Fire offline, and silences tactical abilities for 3.0s."),
                    accentColorHex: "#06B6D4",
                    portraitPath: "Assets/Art/Characters/ConceptArt/06_Cyber_Infiltrator_Concept.png",
                    modelPrefabPath: "Operators/op_infiltrator",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_arctic",
                    displayName: "Arctic Operator",
                    role: "Cryo Specialist / Area Denial",
                    unlockLevel: 13,
                    baseMaxHealth: 105f,
                    baseMaxArmor: 30f,
                    moveSpeedMultiplier: 1.0f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_thermal_sink",
                    passiveName: "Thermal Sink",
                    passiveDescription: "Immune to Cryo slow debuffs and thermal-optic highlights; overheating weapons vent 40% faster while standing in frost zones.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_cryo_mist_canister",
                        displayName: "Cryo-Mist Canister",
                        cooldownSeconds: 18.0f,
                        durationSeconds: 6.0f,
                        effectType: TacticalEffectType.CryoField,
                        powerValue: 0.35f,
                        radiusMeters: 6.5f,
                        description: "Releases a 6.5m liquid-nitrogen cloud for 6.0s that slows enemies by 35%, extinguishes burn effects, and blocks thermal optics."),
                    accentColorHex: "#67E8F9",
                    portraitPath: "Assets/Art/Characters/ConceptArt/07_Arctic_Operator_Concept.png",
                    modelPrefabPath: "Operators/op_arctic",
                    teamColorTrimMaterialSlot: 1),

                new OperatorDefinition(
                    id: "op_mercenary",
                    displayName: "Urban Mercenary",
                    role: "Skirmisher / Opposition",
                    unlockLevel: 6,
                    baseMaxHealth: 100f,
                    baseMaxArmor: 25f,
                    moveSpeedMultiplier: 1.06f,
                    explosiveDamageMultiplier: 1.0f,
                    passiveId: "passive_scavenger_rig",
                    passiveName: "Scavenger Rig",
                    passiveDescription: "Crossing an eliminated combatant auto-siphons +15 Armor and reloads the stowed weapon automatically without switching.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_smoke_curtain",
                        displayName: "Tactical Smoke Curtain",
                        cooldownSeconds: 15.0f,
                        durationSeconds: 7.0f,
                        effectType: TacticalEffectType.SmokeScreen,
                        powerValue: 1.0f,
                        radiusMeters: 7.0f,
                        description: "Launches a 7.0m twin-canister smoke wall for 7.0s that breaks enemy Auto-Fire acquisition and obscures sightlines."),
                    accentColorHex: "#EF4444",
                    portraitPath: "Assets/Art/Characters/ConceptArt/08_Urban_Mercenary_Concept.png",
                    modelPrefabPath: "Operators/op_mercenary",
                    teamColorTrimMaterialSlot: 1,
                    isDefaultEnemyFactionLook: true),

                new OperatorDefinition(
                    id: "op_commander",
                    displayName: "Spec-Ops Commander",
                    role: "Tactical Lead / Story",
                    unlockLevel: 15,
                    baseMaxHealth: 105f,
                    baseMaxArmor: 30f,
                    moveSpeedMultiplier: 1.03f,
                    explosiveDamageMultiplier: 0.90f,
                    passiveId: "passive_field_command",
                    passiveName: "Field Command",
                    passiveDescription: "Damaging or pinging a hostile shares a 2.5s target-lock marker with allies within 10m; every team assist shaves 1.5s off Tactical cooldown.",
                    tacticalAbility: new OperatorTacticalAbility(
                        id: "ability_tactical_uplink_rally",
                        displayName: "Tactical Uplink Rally",
                        cooldownSeconds: 22.0f,
                        durationSeconds: 6.0f,
                        effectType: TacticalEffectType.TacticalRally,
                        powerValue: 0.25f,
                        radiusMeters: 12.0f,
                        description: "Broadcasts a 12.0m command pulse restoring +15 temporary Armor to allies, cleansing EMP/Cryo debuffs, and accelerating allied tactical cooldowns by 25% for 6.0s."),
                    accentColorHex: "#EAB308",
                    portraitPath: "Assets/Art/Characters/ConceptArt/09_SpecOps_Commander_Concept.png",
                    modelPrefabPath: "Operators/op_commander",
                    teamColorTrimMaterialSlot: 1,
                    isStoryCharacter: true)
            });
        }

        private static OperatorDefinition ParseOperator(Dictionary<string, object> obj, int index)
        {
            string id = ReadRequiredString(obj, "id", index);
            string displayName = ReadRequiredString(obj, "displayName", index);
            string role = ReadRequiredString(obj, "role", index);
            int unlockLevel = ReadInt(obj, "unlockLevel", 1);
            float baseMaxHealth = ReadFloat(obj, "baseMaxHealth", 100f);
            float baseMaxArmor = ReadFloat(obj, "baseMaxArmor", 0f);
            float moveSpeedMultiplier = ReadFloat(obj, "moveSpeedMultiplier", 1.0f);
            float explosiveDamageMultiplier = ReadFloat(obj, "explosiveDamageMultiplier", 1.0f);
            string passiveId = ReadRequiredString(obj, "passiveId", index);
            string passiveName = ReadOptionalString(obj, "passiveName", passiveId);
            string passiveDescription = ReadOptionalString(obj, "passiveDescription", string.Empty);
            string portraitPath = ReadOptionalString(obj, "portraitPath", string.Empty);
            string modelPrefabPath = ReadOptionalString(obj, "modelPrefabPath", string.Empty);
            int teamColorTrimMaterialSlot = ReadInt(obj, "teamColorTrimMaterialSlot", OperatorDefinition.DefaultTeamColorTrimMaterialSlot);
            string teamColorTrimPropertyName = ReadOptionalString(
                obj,
                "teamColorTrimPropertyName",
                OperatorDefinition.DefaultTeamColorTrimPropertyName);
            string accentColorHex = ReadOptionalString(obj, "accentColorHex", "#FFFFFF");
            bool isDefaultEnemyFactionLook = ReadBool(obj, "isDefaultEnemyFactionLook", false);
            bool isStoryCharacter = ReadBool(obj, "isStoryCharacter", false);

            if (baseMaxHealth <= 0f)
            {
                throw new FormatException($"Operator '{id}' must have positive baseMaxHealth.");
            }

            if (moveSpeedMultiplier <= 0f)
            {
                throw new FormatException($"Operator '{id}' must have positive moveSpeedMultiplier.");
            }

            if (!obj.TryGetValue("tacticalAbility", out object rawAbility) || !(rawAbility is Dictionary<string, object> abilityObj))
            {
                throw new FormatException($"Operator '{id}' is missing a valid 'tacticalAbility' object.");
            }

            OperatorTacticalAbility ability = ParseAbility(abilityObj, id);

            return new OperatorDefinition(
                id: id,
                displayName: displayName,
                role: role,
                unlockLevel: unlockLevel,
                baseMaxHealth: baseMaxHealth,
                baseMaxArmor: baseMaxArmor,
                moveSpeedMultiplier: moveSpeedMultiplier,
                explosiveDamageMultiplier: explosiveDamageMultiplier,
                passiveId: passiveId,
                passiveName: passiveName,
                passiveDescription: passiveDescription,
                tacticalAbility: ability,
                accentColorHex: accentColorHex,
                portraitPath: portraitPath,
                modelPrefabPath: modelPrefabPath,
                teamColorTrimMaterialSlot: teamColorTrimMaterialSlot,
                teamColorTrimPropertyName: teamColorTrimPropertyName,
                isDefaultEnemyFactionLook: isDefaultEnemyFactionLook,
                isStoryCharacter: isStoryCharacter);
        }

        private static OperatorTacticalAbility ParseAbility(Dictionary<string, object> obj, string operatorId)
        {
            string id = ReadRequiredString(obj, "id", -1, operatorId);
            string displayName = ReadRequiredString(obj, "displayName", -1, operatorId);
            string description = ReadOptionalString(obj, "description", string.Empty);
            float cooldownSeconds = ReadFloat(obj, "cooldownSeconds", 15f);
            float durationSeconds = ReadFloat(obj, "durationSeconds", 1f);
            float powerValue = ReadFloat(obj, "powerValue", 0f);
            float radiusMeters = ReadFloat(obj, "radiusMeters", 0f);

            string effectTypeStr = ReadRequiredString(obj, "effectType", -1, operatorId);
            if (!Enum.TryParse(effectTypeStr, ignoreCase: true, out TacticalEffectType effectType))
            {
                throw new FormatException($"Operator '{operatorId}' has unknown TacticalEffectType '{effectTypeStr}'.");
            }

            if (cooldownSeconds <= 0f)
            {
                throw new FormatException($"Operator '{operatorId}' tactical ability '{id}' must have positive cooldownSeconds.");
            }

            return new OperatorTacticalAbility(
                id: id,
                displayName: displayName,
                cooldownSeconds: cooldownSeconds,
                durationSeconds: durationSeconds,
                effectType: effectType,
                powerValue: powerValue,
                radiusMeters: radiusMeters,
                description: description);
        }

        private static string ReadRequiredString(
            Dictionary<string, object> obj,
            string key,
            int index,
            string contextId = null)
        {
            if (obj.TryGetValue(key, out object value) && value is string str && !string.IsNullOrWhiteSpace(str))
            {
                return str;
            }

            string ctx = !string.IsNullOrEmpty(contextId) ? $"operator '{contextId}'" : $"entry index {index}";
            throw new FormatException($"Missing or empty required string field '{key}' on {ctx}.");
        }

        private static string ReadOptionalString(Dictionary<string, object> obj, string key, string defaultValue)
        {
            return obj.TryGetValue(key, out object value) && value is string str
                ? str
                : defaultValue;
        }

        private static float ReadFloat(Dictionary<string, object> obj, string key, float defaultValue)
        {
            if (obj.TryGetValue(key, out object value) && value is double number)
            {
                return (float)number;
            }

            return defaultValue;
        }

        private static int ReadInt(Dictionary<string, object> obj, string key, int defaultValue)
        {
            if (obj.TryGetValue(key, out object value) && value is double number)
            {
                return (int)Math.Round(number);
            }

            return defaultValue;
        }

        private static bool ReadBool(Dictionary<string, object> obj, string key, bool defaultValue)
        {
            if (obj.TryGetValue(key, out object value) && value is bool flag)
            {
                return flag;
            }

            return defaultValue;
        }
    }
}
