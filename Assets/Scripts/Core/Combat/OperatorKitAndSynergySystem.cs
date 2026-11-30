using System;
using System.Collections.Generic;

namespace FPS.Core.Combat
{
    public enum OperatorPassiveVariant
    {
        Standard = 0,
        Alternate = 1
    }

    public enum UltimateChargeSource
    {
        ObjectiveTick = 0,
        Assist = 1,
        AllyHealOrShield = 2,
        BarrierMitigation = 3,
        Elimination = 4,
        SynergyCombo = 5
    }

    public enum OperatorUltimateKind
    {
        VanguardRallyStance = 0,
        PhantomShadowBlinkCloak = 1,
        AegisBastionTeamShield = 2,
        PulseOverchargeEmpLink = 3,
        GenericTacticalOverdrive = 4
    }

    /// <summary>
    /// Describes the Core 4 operator's selectable passive variant, alternate utility, and objective-fed ultimate.
    /// </summary>
    public sealed class OperatorKitExtension
    {
        public string OperatorId { get; }
        public string AlternatePassiveId { get; }
        public string AlternatePassiveName { get; }
        public string AlternatePassiveDescription { get; }
        public OperatorUltimateKind UltimateKind { get; }
        public string UltimateName { get; }
        public float UltimateDurationSec { get; }
        public float UltimateRadiusMeters { get; }

        public OperatorKitExtension(
            string operatorId,
            string alternatePassiveId,
            string alternatePassiveName,
            string alternatePassiveDescription,
            OperatorUltimateKind ultimateKind,
            string ultimateName,
            float ultimateDurationSec,
            float ultimateRadiusMeters)
        {
            OperatorId = operatorId ?? throw new ArgumentNullException(nameof(operatorId));
            AlternatePassiveId = alternatePassiveId ?? string.Empty;
            AlternatePassiveName = alternatePassiveName ?? string.Empty;
            AlternatePassiveDescription = alternatePassiveDescription ?? string.Empty;
            UltimateKind = ultimateKind;
            UltimateName = ultimateName ?? string.Empty;
            UltimateDurationSec = Math.Max(0.5f, ultimateDurationSec);
            UltimateRadiusMeters = Math.Max(0f, ultimateRadiusMeters);
        }
    }

    /// <summary>
    /// Canonical kit extensions for Vanguard, Phantom, Aegis, and Pulse (preserving backward compatibility with operators.json).
    /// </summary>
    public static class OperatorKitCatalog
    {
        private static readonly Dictionary<string, OperatorKitExtension> Extensions =
            new Dictionary<string, OperatorKitExtension>(StringComparer.Ordinal)
            {
                {
                    "op_vanguard",
                    new OperatorKitExtension(
                        operatorId: "op_vanguard",
                        alternatePassiveId: "passive_vanguard_dash_shield",
                        alternatePassiveName: "Kinetic Dash Shield",
                        alternatePassiveDescription: "Overdrive Dash deploys a 40 HP frontal energy shield for 2.0s and grants +15 Armor on objective capture.",
                        ultimateKind: OperatorUltimateKind.VanguardRallyStance,
                        ultimateName: "Vanguard Rally Stance",
                        ultimateDurationSec: 7.0f,
                        ultimateRadiusMeters: 10.0f)
                },
                {
                    "op_phantom",
                    new OperatorKitExtension(
                        operatorId: "op_phantom",
                        alternatePassiveId: "passive_phantom_cloak_blink",
                        alternatePassiveName: "Phase Cloak & Blink",
                        alternatePassiveDescription: "Activating tactical triggers 2.5s optical cloak fade and extends silent flank markings to 4.0s.",
                        ultimateKind: OperatorUltimateKind.PhantomShadowBlinkCloak,
                        ultimateName: "Shadow Blink Protocol",
                        ultimateDurationSec: 6.0f,
                        ultimateRadiusMeters: 8.5f)
                },
                {
                    "op_aegis",
                    new OperatorKitExtension(
                        operatorId: "op_aegis",
                        alternatePassiveId: "passive_aegis_team_shield_convert",
                        alternatePassiveName: "Aegis Shield Conduit",
                        alternatePassiveDescription: "25% of damage absorbed by Aegis Barricade converts into temporary squad overshield within 8m and triggers Taunt Aggro.",
                        ultimateKind: OperatorUltimateKind.AegisBastionTeamShield,
                        ultimateName: "Bastion Stabilize Beacon",
                        ultimateDurationSec: 8.0f,
                        ultimateRadiusMeters: 9.0f)
                },
                {
                    "op_pulse",
                    new OperatorKitExtension(
                        operatorId: "op_pulse",
                        alternatePassiveId: "passive_pulse_assist_energy",
                        alternatePassiveName: "Triage Energy Conduit",
                        alternatePassiveDescription: "Healing or scoring assists refunds 2.0s tactical cooldown and +8% Ultimate energy; Nano-Mend emits a 10m tactical scan pulse.",
                        ultimateKind: OperatorUltimateKind.PulseOverchargeEmpLink,
                        ultimateName: "Overcharge EMP Link",
                        ultimateDurationSec: 6.5f,
                        ultimateRadiusMeters: 11.0f)
                }
            };

        public static OperatorKitExtension GetForOperator(string operatorId)
        {
            if (!string.IsNullOrEmpty(operatorId) && Extensions.TryGetValue(operatorId, out OperatorKitExtension ext))
            {
                return ext;
            }

            return new OperatorKitExtension(
                operatorId ?? "op_generic",
                "passive_generic_tactical_focus",
                "Tactical Focus",
                "Objective participation grants +15% faster tactical cooldown recovery.",
                OperatorUltimateKind.GenericTacticalOverdrive,
                "Tactical Overdrive",
                6.0f,
                8.0f);
        }

        public static float GetUltimateChargeAmount(UltimateChargeSource source)
        {
            switch (source)
            {
                case UltimateChargeSource.ObjectiveTick:
                    return 6.0f;
                case UltimateChargeSource.Assist:
                    return 10.0f;
                case UltimateChargeSource.AllyHealOrShield:
                    return 8.0f;
                case UltimateChargeSource.BarrierMitigation:
                    return 7.5f;
                case UltimateChargeSource.SynergyCombo:
                    return 12.0f;
                case UltimateChargeSource.Elimination:
                    return 9.0f;
                default:
                    return 5.0f;
            }
        }
    }

    public enum AbilitySynergyKind
    {
        None = 0,
        MarkAndBreach = 1,       // Phantom mark + Vanguard elimination -> tactical rebate & ult charge
        BastionTriage = 2,       // Aegis barricade + Pulse heal -> squad overshield conversion boost
        RallyOvercharge = 3,     // Vanguard rally + Pulse overcharge -> reload + cooldown acceleration
        ScanAndSuppress = 4      // Phantom scan + Aegis taunt -> extended mark + shield rebate
    }

    public readonly struct AbilitySynergyOutcome
    {
        public AbilitySynergyKind Kind { get; }
        public float CooldownRebateSec { get; }
        public float UltimateChargeBonus { get; }
        public float BonusSquadOvershield { get; }

        public AbilitySynergyOutcome(
            AbilitySynergyKind kind,
            float cooldownRebateSec,
            float ultimateChargeBonus,
            float bonusSquadOvershield)
        {
            Kind = kind;
            CooldownRebateSec = cooldownRebateSec;
            UltimateChargeBonus = ultimateChargeBonus;
            BonusSquadOvershield = bonusSquadOvershield;
        }

        public static AbilitySynergyOutcome None => new AbilitySynergyOutcome(AbilitySynergyKind.None, 0f, 0f, 0f);
    }

    /// <summary>
    /// Resolves mechanical cross-operator synergies & cooldown rebates without flat stat inflation.
    /// </summary>
    public static class AbilitySynergyResolver
    {
        public static AbilitySynergyOutcome EvaluatePair(string sourceOperatorId, string partnerOperatorId)
        {
            if (string.IsNullOrEmpty(sourceOperatorId) || string.IsNullOrEmpty(partnerOperatorId))
            {
                return AbilitySynergyOutcome.None;
            }

            bool hasVanguard = IsOp(sourceOperatorId, "op_vanguard") || IsOp(partnerOperatorId, "op_vanguard");
            bool hasPhantom = IsOp(sourceOperatorId, "op_phantom") || IsOp(partnerOperatorId, "op_phantom");
            bool hasAegis = IsOp(sourceOperatorId, "op_aegis") || IsOp(partnerOperatorId, "op_aegis");
            bool hasPulse = IsOp(sourceOperatorId, "op_pulse") || IsOp(partnerOperatorId, "op_pulse");

            if (hasPhantom && hasVanguard)
            {
                return new AbilitySynergyOutcome(AbilitySynergyKind.MarkAndBreach, 2.5f, 10f, 0f);
            }

            if (hasAegis && hasPulse)
            {
                return new AbilitySynergyOutcome(AbilitySynergyKind.BastionTriage, 2.0f, 10f, 20f);
            }

            if (hasVanguard && hasPulse)
            {
                return new AbilitySynergyOutcome(AbilitySynergyKind.RallyOvercharge, 2.0f, 8f, 10f);
            }

            if (hasPhantom && hasAegis)
            {
                return new AbilitySynergyOutcome(AbilitySynergyKind.ScanAndSuppress, 2.0f, 8f, 15f);
            }

            return AbilitySynergyOutcome.None;
        }

        private static bool IsOp(string id, string target)
        {
            return string.Equals(id, target, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Utility-focused squad composition bonuses rewarding balanced 4-operator teams.
    /// </summary>
    public readonly struct SquadCompositionBonus
    {
        public int DistinctCoreRoles { get; }
        public float ObjectiveUltimateBonusMultiplier { get; }
        public float StabilizeAndBeaconRadiusBonus { get; }
        public float MarkDurationBonusSec { get; }
        public bool IsFullCoreSquad { get; }

        public SquadCompositionBonus(
            int distinctCoreRoles,
            float objectiveUltimateBonusMultiplier,
            float stabilizeAndBeaconRadiusBonus,
            float markDurationBonusSec,
            bool isFullCoreSquad)
        {
            DistinctCoreRoles = distinctCoreRoles;
            ObjectiveUltimateBonusMultiplier = objectiveUltimateBonusMultiplier;
            StabilizeAndBeaconRadiusBonus = stabilizeAndBeaconRadiusBonus;
            MarkDurationBonusSec = markDurationBonusSec;
            IsFullCoreSquad = isFullCoreSquad;
        }
    }

    public static class SquadCompositionEvaluator
    {
        public static SquadCompositionBonus EvaluateTeam(IReadOnlyList<string> operatorIds)
        {
            if (operatorIds == null || operatorIds.Count == 0)
            {
                return new SquadCompositionBonus(0, 1.0f, 0f, 0f, false);
            }

            bool hasVanguard = false;
            bool hasPhantom = false;
            bool hasAegis = false;
            bool hasPulse = false;
            var distinct = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < operatorIds.Count; i++)
            {
                string id = operatorIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                distinct.Add(id);

                if (id == "op_vanguard") hasVanguard = true;
                else if (id == "op_phantom") hasPhantom = true;
                else if (id == "op_aegis") hasAegis = true;
                else if (id == "op_pulse") hasPulse = true;
            }

            bool fullCore = hasVanguard && hasPhantom && hasAegis && hasPulse;
            float ultMult = fullCore ? 1.15f : (distinct.Count >= 3 ? 1.08f : 1.0f);
            float beaconBonus = (hasAegis && hasPulse) ? 0.15f : 0f;
            float markBonus = (hasPhantom && hasVanguard) ? 1.0f : 0f;

            return new SquadCompositionBonus(distinct.Count, ultMult, beaconBonus, markBonus, fullCore);
        }
    }
}
