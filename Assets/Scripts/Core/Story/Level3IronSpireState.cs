using System;

namespace FPS.Core.Story
{
    public enum Level3GeneratorId
    {
        Alpha = 0,
        Beta = 1
    }

    public enum Level3MissionPhase
    {
        ReachBastion = 0,
        WaveDefense = 1,
        InterRoundModWindow = 2,
        ConvoyGateOpen = 3,
        OutroCutscene = 4,
        MissionDebrief = 5,
        Level4IntroCutscene = 6,
        Completed = 7,
        Failed = 8
    }

    public readonly struct Level3CheckpointSnapshot
    {
        public string CheckpointId { get; }
        public Level3MissionPhase Phase { get; }
        public int CurrentWave { get; }
        public float GeneratorAlphaHealth { get; }
        public float GeneratorBetaHealth { get; }
        public bool SideObjectiveStillEligible { get; }
        public bool HasReachedBastion { get; }

        public Level3CheckpointSnapshot(
            string checkpointId,
            Level3MissionPhase phase,
            int currentWave,
            float generatorAlphaHealth,
            float generatorBetaHealth,
            bool sideObjectiveStillEligible,
            bool hasReachedBastion)
        {
            CheckpointId = checkpointId ?? string.Empty;
            Phase = phase;
            CurrentWave = currentWave;
            GeneratorAlphaHealth = generatorAlphaHealth;
            GeneratorBetaHealth = generatorBetaHealth;
            SideObjectiveStillEligible = sideObjectiveStillEligible;
            HasReachedBastion = hasReachedBastion;
        }
    }

    /// <summary>
    /// Pure-C# deterministic state machine for Story Level 3 ("Iron Spire: Hard Landing").
    /// Tracks progression from the Red-Dust Canyon crash site to Outpost Substation Bastion,
    /// 3 escalating wave defenses protecting 2 generators (side objective: both >= 60% HP),
    /// inter-round Mod Station windows between waves 1->2 and 2->3, Convoy Gate extraction,
    /// cutscene/debrief handoff to Level 4, and full checkpoint snapshots restoring both
    /// generators' health and side-objective eligibility.
    /// </summary>
    public sealed class Level3IronSpireState
    {
        public const int TotalWaves = 3;
        public const float GeneratorMaxHealth = 100f;
        public const float SideObjectiveMinIntegrityRatio = 0.60f;
        public const float DefaultInterRoundWindowSeconds = 20f;

        private float _generatorAlphaHealth = GeneratorMaxHealth;
        private float _generatorBetaHealth = GeneratorMaxHealth;
        private Level3CheckpointSnapshot _lastCheckpoint;

        public Level3MissionPhase Phase { get; private set; } = Level3MissionPhase.ReachBastion;
        public int CurrentWave { get; private set; }
        public bool HasReachedBastion { get; private set; }
        public bool IsBeaconInteractable => HasReachedBastion &&
                                            (Phase == Level3MissionPhase.ReachBastion ||
                                             Phase == Level3MissionPhase.InterRoundModWindow);
        public bool IsConvoyGateUnlocked => Phase == Level3MissionPhase.ConvoyGateOpen ||
                                            Phase == Level3MissionPhase.OutroCutscene ||
                                            Phase == Level3MissionPhase.MissionDebrief ||
                                            Phase == Level3MissionPhase.Level4IntroCutscene ||
                                            Phase == Level3MissionPhase.Completed;
        public float InterRoundWindowRemainingSeconds { get; private set; }
        public bool SideObjectiveStillEligible { get; private set; } = true;
        public Level3CheckpointSnapshot LastCheckpoint => _lastCheckpoint;

        public float GeneratorAlphaHealth => _generatorAlphaHealth;
        public float GeneratorBetaHealth => _generatorBetaHealth;

        public float GeneratorAlphaPercent => _generatorAlphaHealth / GeneratorMaxHealth;
        public float GeneratorBetaPercent => _generatorBetaHealth / GeneratorMaxHealth;

        public bool IsGeneratorDestroyed(Level3GeneratorId id)
        {
            return GetGeneratorHealth(id) <= 0f;
        }

        public bool AreAllGeneratorsDestroyed => _generatorAlphaHealth <= 0f && _generatorBetaHealth <= 0f;

        public bool AreBothGeneratorsAboveSideThreshold =>
            GeneratorAlphaPercent >= SideObjectiveMinIntegrityRatio &&
            GeneratorBetaPercent >= SideObjectiveMinIntegrityRatio;

        public int IntactGeneratorCount =>
            (_generatorAlphaHealth > 0f ? 1 : 0) + (_generatorBetaHealth > 0f ? 1 : 0);

        public Level3IronSpireState()
        {
            SaveCheckpoint("cp_crash_site", Level3MissionPhase.ReachBastion, 0);
        }

        public float GetGeneratorHealth(Level3GeneratorId id)
        {
            return id == Level3GeneratorId.Alpha ? _generatorAlphaHealth : _generatorBetaHealth;
        }

        public float GetGeneratorHealthPercent(Level3GeneratorId id)
        {
            return GetGeneratorHealth(id) / GeneratorMaxHealth;
        }

        public bool ReachBastion()
        {
            if (Phase != Level3MissionPhase.ReachBastion || HasReachedBastion)
            {
                return false;
            }

            HasReachedBastion = true;
            SaveCheckpoint("cp_wave_1_prep", Level3MissionPhase.ReachBastion, 0);
            return true;
        }

        public bool StartDefenseWave1()
        {
            if (Phase != Level3MissionPhase.ReachBastion)
            {
                return false;
            }

            if (!HasReachedBastion)
            {
                HasReachedBastion = true;
            }

            CurrentWave = 1;
            Phase = Level3MissionPhase.WaveDefense;
            InterRoundWindowRemainingSeconds = 0f;
            SaveCheckpoint("cp_wave_1_prep", Level3MissionPhase.WaveDefense, 1);
            return true;
        }

        public bool ApplyGeneratorDamage(Level3GeneratorId id, float damage)
        {
            if (damage <= 0f || Phase != Level3MissionPhase.WaveDefense)
            {
                return false;
            }

            if (id == Level3GeneratorId.Alpha)
            {
                if (_generatorAlphaHealth <= 0f) return false;
                _generatorAlphaHealth = Math.Max(0f, _generatorAlphaHealth - damage);
            }
            else
            {
                if (_generatorBetaHealth <= 0f) return false;
                _generatorBetaHealth = Math.Max(0f, _generatorBetaHealth - damage);
            }

            if (!AreBothGeneratorsAboveSideThreshold)
            {
                SideObjectiveStillEligible = false;
            }

            if (AreAllGeneratorsDestroyed)
            {
                Phase = Level3MissionPhase.Failed;
            }

            return true;
        }

        public void SetGeneratorHealthForSync(Level3GeneratorId id, float health)
        {
            float clamped = Math.Max(0f, Math.Min(GeneratorMaxHealth, health));
            if (id == Level3GeneratorId.Alpha)
            {
                _generatorAlphaHealth = clamped;
            }
            else
            {
                _generatorBetaHealth = clamped;
            }

            if (!AreBothGeneratorsAboveSideThreshold)
            {
                SideObjectiveStillEligible = false;
            }
        }

        public bool CompleteCurrentWave()
        {
            if (Phase != Level3MissionPhase.WaveDefense)
            {
                return false;
            }

            if (AreAllGeneratorsDestroyed)
            {
                Phase = Level3MissionPhase.Failed;
                return false;
            }

            if (CurrentWave < TotalWaves)
            {
                int nextWave = CurrentWave + 1;
                Phase = Level3MissionPhase.InterRoundModWindow;
                InterRoundWindowRemainingSeconds = DefaultInterRoundWindowSeconds;
                string cpId = nextWave == 2 ? "cp_wave_2_mod_window" : "cp_wave_3_mod_window";
                SaveCheckpoint(cpId, Level3MissionPhase.InterRoundModWindow, CurrentWave);
                return true;
            }

            Phase = Level3MissionPhase.ConvoyGateOpen;
            InterRoundWindowRemainingSeconds = 0f;
            SaveCheckpoint("cp_convoy_gate", Level3MissionPhase.ConvoyGateOpen, TotalWaves);
            return true;
        }

        public bool TickInterRoundWindow(float deltaSeconds)
        {
            if (Phase != Level3MissionPhase.InterRoundModWindow || deltaSeconds <= 0f)
            {
                return false;
            }

            InterRoundWindowRemainingSeconds = Math.Max(0f, InterRoundWindowRemainingSeconds - deltaSeconds);
            if (InterRoundWindowRemainingSeconds <= 0f)
            {
                StartNextWaveFromModWindow();
                return true;
            }

            return false;
        }

        public bool SkipInterRoundWindow()
        {
            if (Phase != Level3MissionPhase.InterRoundModWindow)
            {
                return false;
            }

            StartNextWaveFromModWindow();
            return true;
        }

        public bool TriggerConvoyGateExit()
        {
            if (Phase != Level3MissionPhase.ConvoyGateOpen)
            {
                return false;
            }

            Phase = Level3MissionPhase.OutroCutscene;
            return true;
        }

        public bool FinishOutroCutscene()
        {
            if (Phase != Level3MissionPhase.OutroCutscene)
            {
                return false;
            }

            Phase = Level3MissionPhase.MissionDebrief;
            return true;
        }

        public bool ContinueFromDebrief()
        {
            if (Phase != Level3MissionPhase.MissionDebrief)
            {
                return false;
            }

            Phase = Level3MissionPhase.Level4IntroCutscene;
            return true;
        }

        public bool FinishLevel4IntroCutscene()
        {
            if (Phase != Level3MissionPhase.Level4IntroCutscene)
            {
                return false;
            }

            Phase = Level3MissionPhase.Completed;
            return true;
        }

        public void Fail()
        {
            if (Phase == Level3MissionPhase.Completed || Phase == Level3MissionPhase.Failed)
            {
                return;
            }

            Phase = Level3MissionPhase.Failed;
        }

        public void RestoreFromCheckpoint()
        {
            _generatorAlphaHealth = _lastCheckpoint.GeneratorAlphaHealth;
            _generatorBetaHealth = _lastCheckpoint.GeneratorBetaHealth;
            SideObjectiveStillEligible = _lastCheckpoint.SideObjectiveStillEligible;
            HasReachedBastion = _lastCheckpoint.HasReachedBastion;
            CurrentWave = _lastCheckpoint.CurrentWave;
            Phase = _lastCheckpoint.Phase;

            if (Phase == Level3MissionPhase.InterRoundModWindow)
            {
                InterRoundWindowRemainingSeconds = DefaultInterRoundWindowSeconds;
            }
            else
            {
                InterRoundWindowRemainingSeconds = 0f;
            }
        }

        public string GetObjectiveLabel()
        {
            switch (Phase)
            {
                case Level3MissionPhase.ReachBastion:
                    return HasReachedBastion
                        ? "ACTIVATE REINFORCEMENT BEACON [F]"
                        : "REACH OUTPOST SUBSTATION BASTION";
                case Level3MissionPhase.WaveDefense:
                    return $"DEFEND SUBSTATION — WAVE {CurrentWave}/{TotalWaves}";
                case Level3MissionPhase.InterRoundModWindow:
                    return $"MOD WINDOW [F] — WAVE {CurrentWave + 1} IN {Math.Ceiling(InterRoundWindowRemainingSeconds):0}s";
                case Level3MissionPhase.ConvoyGateOpen:
                    return "BREACH CONVOY TUNNEL GATE";
                case Level3MissionPhase.OutroCutscene:
                    return "EXTRACTION // CONVOY TUNNEL";
                case Level3MissionPhase.MissionDebrief:
                    return "MISSION 03 DEBRIEF";
                case Level3MissionPhase.Level4IntroCutscene:
                    return "TRACKING ALLIED SIGNALS // MISSION 04";
                case Level3MissionPhase.Completed:
                    return "IRON SPIRE COMPLETE";
                case Level3MissionPhase.Failed:
                    return "SUBSTATION LOST";
                default:
                    return string.Empty;
            }
        }

        public string BuildChecklistText()
        {
            string reach = HasReachedBastion ? "[x]" : "[ ]";
            string alphaText = $"{Math.Round(GeneratorAlphaPercent * 100f):0}%";
            string betaText = $"{Math.Round(GeneratorBetaPercent * 100f):0}%";
            string waves = IsConvoyGateUnlocked
                ? "[x]"
                : $"[{Math.Min(CurrentWave, TotalWaves)}/{TotalWaves}]";
            string sideMark = SideObjectiveStillEligible ? "[*]" : "[!]";
            string gate = Phase == Level3MissionPhase.OutroCutscene ||
                          Phase == Level3MissionPhase.MissionDebrief ||
                          Phase == Level3MissionPhase.Level4IntroCutscene ||
                          Phase == Level3MissionPhase.Completed
                ? "[x]"
                : (Phase == Level3MissionPhase.ConvoyGateOpen ? "[!]" : "[ ]");

            return
                $"{reach} Reach Outpost Substation Bastion\n" +
                $"{waves} Defend Generators (A: {alphaText} | B: {betaText})\n" +
                $"{sideMark} Side: Keep both generators >= 60%\n" +
                $"{gate} Extract through Convoy Tunnel Gate";
        }

        private void StartNextWaveFromModWindow()
        {
            CurrentWave = Math.Min(TotalWaves, CurrentWave + 1);
            InterRoundWindowRemainingSeconds = 0f;
            Phase = Level3MissionPhase.WaveDefense;
            SaveCheckpoint($"cp_wave_{CurrentWave}_start", Level3MissionPhase.WaveDefense, CurrentWave);
        }

        private void SaveCheckpoint(string checkpointId, Level3MissionPhase phase, int wave)
        {
            _lastCheckpoint = new Level3CheckpointSnapshot(
                checkpointId,
                phase,
                wave,
                _generatorAlphaHealth,
                _generatorBetaHealth,
                SideObjectiveStillEligible,
                HasReachedBastion);
        }
    }
}
