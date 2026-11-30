using System;
using System.Collections.Generic;
using FPS.Core.Match;

namespace FPS.Core.Combat
{
    public enum CombatHitCategory
    {
        Body = 0,
        Headshot = 1,
        ArmorHit = 2,
        ArmorBreak = 3,
        ShieldBarrierHit = 4,
        RicochetHit = 5,
        Elimination = 6
    }

    public enum CombatStatusEffectType
    {
        CryoSlow = 0,
        Burn = 1,
        EmpDisrupted = 2,
        SonarMarked = 3,
        Cloaked = 4,
        Overcharged = 5,
        Suppressed = 6,
        RallyBoosted = 7
    }

    public enum AbilityFeedbackKind
    {
        TacticalActivated = 0,
        CooldownRebated = 1,
        SynergyTriggered = 2,
        UltimateReady = 3,
        UltimateActivated = 4,
        PassiveTriggered = 5
    }

    public enum TeamPingCategory
    {
        EnemySpotted = 0,
        MoveLocation = 1,
        SupplyPickup = 2,
        AbilityReady = 3,
        DangerHazard = 4,
        NeedAssist = 5
    }

    public readonly struct HitFeedbackEvent
    {
        public int AttackerSlot { get; }
        public int VictimSlot { get; }
        public CombatHitCategory Category { get; }
        public float ArmorDamage { get; }
        public float HealthDamage { get; }
        public bool WasHeadshot { get; }
        public bool WasRicochet { get; }
        public bool WasLethal { get; }
        public CoreVector3 ImpactPoint { get; }

        public HitFeedbackEvent(
            int attackerSlot,
            int victimSlot,
            CombatHitCategory category,
            float armorDamage,
            float healthDamage,
            bool wasHeadshot,
            bool wasRicochet,
            bool wasLethal,
            CoreVector3 impactPoint)
        {
            AttackerSlot = attackerSlot;
            VictimSlot = victimSlot;
            Category = category;
            ArmorDamage = armorDamage;
            HealthDamage = healthDamage;
            WasHeadshot = wasHeadshot;
            WasRicochet = wasRicochet;
            WasLethal = wasLethal;
            ImpactPoint = impactPoint;
        }
    }

    public readonly struct StatusFeedbackEvent
    {
        public int TargetSlot { get; }
        public CombatStatusEffectType EffectType { get; }
        public float DurationSeconds { get; }
        public float Intensity { get; }

        public StatusFeedbackEvent(
            int targetSlot,
            CombatStatusEffectType effectType,
            float durationSeconds,
            float intensity = 1.0f)
        {
            TargetSlot = targetSlot;
            EffectType = effectType;
            DurationSeconds = durationSeconds;
            Intensity = intensity;
        }
    }

    public readonly struct AbilityFeedbackEvent
    {
        public int SourceSlot { get; }
        public string OperatorId { get; }
        public string AbilityOrSynergyId { get; }
        public AbilityFeedbackKind Kind { get; }
        public float Magnitude { get; }

        public AbilityFeedbackEvent(
            int sourceSlot,
            string operatorId,
            string abilityOrSynergyId,
            AbilityFeedbackKind kind,
            float magnitude = 0f)
        {
            SourceSlot = sourceSlot;
            OperatorId = operatorId ?? string.Empty;
            AbilityOrSynergyId = abilityOrSynergyId ?? string.Empty;
            Kind = kind;
            Magnitude = magnitude;
        }
    }

    public readonly struct TeamPingEvent
    {
        public int SenderSlot { get; }
        public TeamId Team { get; }
        public TeamPingCategory Category { get; }
        public CoreVector3 WorldPosition { get; }
        public string Label { get; }
        public float TimestampSec { get; }

        public TeamPingEvent(
            int senderSlot,
            TeamId team,
            TeamPingCategory category,
            CoreVector3 worldPosition,
            string label,
            float timestampSec)
        {
            SenderSlot = senderSlot;
            Team = team;
            Category = category;
            WorldPosition = worldPosition;
            Label = label ?? string.Empty;
            TimestampSec = timestampSec;
        }
    }

    public readonly struct DeathRecapEvent
    {
        public int VictimSlot { get; }
        public int KillerSlot { get; }
        public string KillerOperatorId { get; }
        public string KillerWeaponId { get; }
        public string KillerSignatureModId { get; }
        public bool WasHeadshot { get; }
        public float TotalArmorDamageTaken { get; }
        public float TotalHealthDamageTaken { get; }
        public int AssistCount { get; }

        public DeathRecapEvent(
            int victimSlot,
            int killerSlot,
            string killerOperatorId,
            string killerWeaponId,
            string killerSignatureModId,
            bool wasHeadshot,
            float totalArmorDamageTaken,
            float totalHealthDamageTaken,
            int assistCount)
        {
            VictimSlot = victimSlot;
            KillerSlot = killerSlot;
            KillerOperatorId = killerOperatorId ?? string.Empty;
            KillerWeaponId = killerWeaponId ?? string.Empty;
            KillerSignatureModId = killerSignatureModId ?? string.Empty;
            WasHeadshot = wasHeadshot;
            TotalArmorDamageTaken = totalArmorDamageTaken;
            TotalHealthDamageTaken = totalHealthDamageTaken;
            AssistCount = assistCount;
        }
    }

    /// <summary>
    /// Engine-independent combat feedback event bus decoupling FPS.Core combat state
    /// from HUD hitmarkers, haptics, VFX/SFX, team pings, and death-cam recap UI.
    /// </summary>
    public sealed class CombatFeedbackBus
    {
        private readonly List<HitFeedbackEvent> _hitQueue = new List<HitFeedbackEvent>(32);
        private readonly List<StatusFeedbackEvent> _statusQueue = new List<StatusFeedbackEvent>(16);
        private readonly List<AbilityFeedbackEvent> _abilityQueue = new List<AbilityFeedbackEvent>(16);
        private readonly List<TeamPingEvent> _pingQueue = new List<TeamPingEvent>(16);
        private readonly List<DeathRecapEvent> _deathRecapQueue = new List<DeathRecapEvent>(8);

        public event Action<HitFeedbackEvent> HitPublished;
        public event Action<StatusFeedbackEvent> StatusPublished;
        public event Action<AbilityFeedbackEvent> AbilityPublished;
        public event Action<TeamPingEvent> PingPublished;
        public event Action<DeathRecapEvent> DeathRecapPublished;

        public int PendingHitCount => _hitQueue.Count;
        public int PendingStatusCount => _statusQueue.Count;
        public int PendingAbilityCount => _abilityQueue.Count;
        public int PendingPingCount => _pingQueue.Count;
        public int PendingDeathRecapCount => _deathRecapQueue.Count;

        public void PublishHit(in HitFeedbackEvent evt)
        {
            _hitQueue.Add(evt);
            HitPublished?.Invoke(evt);
        }

        public void PublishStatus(in StatusFeedbackEvent evt)
        {
            _statusQueue.Add(evt);
            StatusPublished?.Invoke(evt);
        }

        public void PublishAbility(in AbilityFeedbackEvent evt)
        {
            _abilityQueue.Add(evt);
            AbilityPublished?.Invoke(evt);
        }

        public void PublishPing(in TeamPingEvent evt)
        {
            _pingQueue.Add(evt);
            PingPublished?.Invoke(evt);
        }

        public void PublishDeathRecap(in DeathRecapEvent evt)
        {
            _deathRecapQueue.Add(evt);
            DeathRecapPublished?.Invoke(evt);
        }

        public void DrainHits(List<HitFeedbackEvent> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.AddRange(_hitQueue);
            _hitQueue.Clear();
        }

        public void DrainStatuses(List<StatusFeedbackEvent> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.AddRange(_statusQueue);
            _statusQueue.Clear();
        }

        public void DrainAbilities(List<AbilityFeedbackEvent> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.AddRange(_abilityQueue);
            _abilityQueue.Clear();
        }

        public void DrainPings(List<TeamPingEvent> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.AddRange(_pingQueue);
            _pingQueue.Clear();
        }

        public void DrainDeathRecaps(List<DeathRecapEvent> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.AddRange(_deathRecapQueue);
            _deathRecapQueue.Clear();
        }

        public void ClearAll()
        {
            _hitQueue.Clear();
            _statusQueue.Clear();
            _abilityQueue.Clear();
            _pingQueue.Clear();
            _deathRecapQueue.Clear();
        }
    }
}
