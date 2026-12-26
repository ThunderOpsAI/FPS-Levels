using System;
using System.Collections.Generic;

namespace FPS.Core.Story
{
    public enum Level2ObjectiveId
    {
        DisableRelayJammer = 0,
        SabotagePowerCores = 1,
        DownloadServerIntel = 2,
        SecureCargoConvoy = 3
    }

    public enum Level2MissionPhase
    {
        OpenOrderObjectives = 0,
        ExtractionReady = 1,
        ExtractionHold = 2,
        OutroCutscene = 3,
        MissionDebrief = 4,
        Level3IntroCutscene = 5,
        Completed = 6,
        Failed = 7,
        Act2ClampOverride = 8
    }

    /// <summary>
    /// Pure-C# deterministic state machine for Story Level 2 ("Signal Blackout — Orbital Transit Dock").
    /// Act 1 supports 4 open-order major objectives completable in any sequence with per-objective
    /// Armoury Resupply Terminal unlocks; completing Act 1 unlocks the Act 2 Security Bulkhead to
    /// the AI Command Concourse where 2 Orbital Launch Clamps must be overridden to unlock the
    /// Exterior Resistance Transport Ship boarding ramp and 45-second extraction hold.
    /// </summary>
    public sealed class Level2SignalBlackoutState
    {
        public const int RequiredPowerCores = 3;
        public const int RequiredLaunchClamps = 2;
        public const float RequiredIntelUploadSeconds = 15f;
        public const float DefaultExtractionHoldSeconds = 45f;
        public const int TotalMajorObjectives = 4;

        private readonly HashSet<Level2ObjectiveId> _completedObjectives = new HashSet<Level2ObjectiveId>();
        private readonly HashSet<Level2ObjectiveId> _unlockedResupplyTerminals = new HashSet<Level2ObjectiveId>();

        public Level2MissionPhase Phase { get; private set; } = Level2MissionPhase.OpenOrderObjectives;

        public int DestroyedPowerCoreCount { get; private set; }
        public bool IsAct2BulkheadUnlocked { get; private set; }
        public int OverriddenLaunchClampCount { get; private set; }
        public bool IntelUploadStarted { get; private set; }
        public float IntelUploadElapsedSeconds { get; private set; }
        public float ExtractionRemainingSeconds { get; private set; } = DefaultExtractionHoldSeconds;
        public bool HasExtractionCheckpoint { get; private set; }

        public int CompletedObjectiveCount => _completedObjectives.Count;
        public bool AllMajorObjectivesComplete => _completedObjectives.Count >= TotalMajorObjectives;
        public bool AreLaunchClampsOverridden => OverriddenLaunchClampCount >= RequiredLaunchClamps;
        public bool ExtractionLiftInteractable => Phase == Level2MissionPhase.ExtractionReady;
        public bool IsExtractionHoldActive => Phase == Level2MissionPhase.ExtractionHold;

        public float IntelUploadRemainingSeconds => Math.Max(0f, RequiredIntelUploadSeconds - IntelUploadElapsedSeconds);

        public bool IsObjectiveComplete(Level2ObjectiveId id)
        {
            return _completedObjectives.Contains(id);
        }

        public bool IsResupplyTerminalUnlocked(Level2ObjectiveId id)
        {
            return _unlockedResupplyTerminals.Contains(id);
        }

        public int UnlockedResupplyCount => _unlockedResupplyTerminals.Count;

        public bool CompleteRelayJammer()
        {
            if (Phase != Level2MissionPhase.OpenOrderObjectives)
            {
                return false;
            }

            return MarkObjectiveComplete(Level2ObjectiveId.DisableRelayJammer);
        }

        public bool RecordPowerCoreDestroyed()
        {
            if (Phase != Level2MissionPhase.OpenOrderObjectives)
            {
                return false;
            }

            if (_completedObjectives.Contains(Level2ObjectiveId.SabotagePowerCores))
            {
                return false;
            }

            DestroyedPowerCoreCount = Math.Min(RequiredPowerCores, DestroyedPowerCoreCount + 1);
            if (DestroyedPowerCoreCount >= RequiredPowerCores)
            {
                MarkObjectiveComplete(Level2ObjectiveId.SabotagePowerCores);
            }

            return true;
        }

        public bool StartIntelUpload()
        {
            if (Phase != Level2MissionPhase.OpenOrderObjectives)
            {
                return false;
            }

            if (_completedObjectives.Contains(Level2ObjectiveId.DownloadServerIntel) || IntelUploadStarted)
            {
                return false;
            }

            IntelUploadStarted = true;
            return true;
        }

        public bool TickIntelUpload(float deltaSeconds)
        {
            if (Phase != Level2MissionPhase.OpenOrderObjectives || !IntelUploadStarted)
            {
                return false;
            }

            if (_completedObjectives.Contains(Level2ObjectiveId.DownloadServerIntel) || deltaSeconds <= 0f)
            {
                return false;
            }

            IntelUploadElapsedSeconds = Math.Min(RequiredIntelUploadSeconds, IntelUploadElapsedSeconds + deltaSeconds);
            if (IntelUploadElapsedSeconds >= RequiredIntelUploadSeconds)
            {
                MarkObjectiveComplete(Level2ObjectiveId.DownloadServerIntel);
                return true;
            }

            return false;
        }

        public bool SecureCargoConvoyBeacon()
        {
            if (Phase != Level2MissionPhase.OpenOrderObjectives)
            {
                return false;
            }

            return MarkObjectiveComplete(Level2ObjectiveId.SecureCargoConvoy);
        }

        public bool RecordLaunchClampOverridden()
        {
            if (Phase != Level2MissionPhase.Act2ClampOverride)
            {
                return false;
            }

            if (OverriddenLaunchClampCount >= RequiredLaunchClamps)
            {
                return false;
            }

            OverriddenLaunchClampCount = Math.Min(RequiredLaunchClamps, OverriddenLaunchClampCount + 1);
            if (OverriddenLaunchClampCount >= RequiredLaunchClamps)
            {
                HasExtractionCheckpoint = true;
                Phase = Level2MissionPhase.ExtractionReady;
            }

            return true;
        }

        public bool ActivateExtractionLift(float holdDurationSeconds = DefaultExtractionHoldSeconds)
        {
            if (Phase != Level2MissionPhase.ExtractionReady)
            {
                return false;
            }

            HasExtractionCheckpoint = true;
            ExtractionRemainingSeconds = Math.Max(0f, holdDurationSeconds);
            Phase = ExtractionRemainingSeconds <= 0f
                ? Level2MissionPhase.OutroCutscene
                : Level2MissionPhase.ExtractionHold;
            return true;
        }

        public bool TickExtractionHold(float deltaSeconds)
        {
            if (Phase != Level2MissionPhase.ExtractionHold || deltaSeconds <= 0f)
            {
                return false;
            }

            ExtractionRemainingSeconds = Math.Max(0f, ExtractionRemainingSeconds - deltaSeconds);
            if (ExtractionRemainingSeconds <= 0f)
            {
                Phase = Level2MissionPhase.OutroCutscene;
                return true;
            }

            return false;
        }

        public bool FinishOutroCutscene()
        {
            if (Phase != Level2MissionPhase.OutroCutscene)
            {
                return false;
            }

            Phase = Level2MissionPhase.MissionDebrief;
            return true;
        }

        public bool ContinueFromDebrief()
        {
            if (Phase != Level2MissionPhase.MissionDebrief)
            {
                return false;
            }

            Phase = Level2MissionPhase.Level3IntroCutscene;
            return true;
        }

        public bool FinishLevel3IntroCutscene()
        {
            if (Phase != Level2MissionPhase.Level3IntroCutscene)
            {
                return false;
            }

            Phase = Level2MissionPhase.Completed;
            return true;
        }

        public void Fail()
        {
            if (Phase == Level2MissionPhase.Completed || Phase == Level2MissionPhase.Failed)
            {
                return;
            }

            Phase = Level2MissionPhase.Failed;
        }

        public void RestoreFromCheckpoint()
        {
            if (HasExtractionCheckpoint || AreLaunchClampsOverridden)
            {
                ExtractionRemainingSeconds = DefaultExtractionHoldSeconds;
                Phase = Level2MissionPhase.ExtractionReady;
            }
            else if (AllMajorObjectivesComplete || IsAct2BulkheadUnlocked)
            {
                IsAct2BulkheadUnlocked = true;
                Phase = Level2MissionPhase.Act2ClampOverride;
            }
            else
            {
                if (!_completedObjectives.Contains(Level2ObjectiveId.DownloadServerIntel))
                {
                    IntelUploadStarted = false;
                    IntelUploadElapsedSeconds = 0f;
                }

                Phase = Level2MissionPhase.OpenOrderObjectives;
            }
        }

        public string GetObjectiveLabel()
        {
            switch (Phase)
            {
                case Level2MissionPhase.OpenOrderObjectives:
                    return $"ORBITAL DOCK OBJECTIVES [{CompletedObjectiveCount}/{TotalMajorObjectives}]";
                case Level2MissionPhase.Act2ClampOverride:
                    return $"OVERRIDE LAUNCH CLAMPS [{OverriddenLaunchClampCount}/{RequiredLaunchClamps}]";
                case Level2MissionPhase.ExtractionReady:
                    return "BOARD RESISTANCE TRANSPORT [F]";
                case Level2MissionPhase.ExtractionHold:
                    return $"HOLD TRANSPORT RAMP ({Math.Ceiling(ExtractionRemainingSeconds):0}s)";
                case Level2MissionPhase.OutroCutscene:
                    return "RESISTANCE TRANSPORT DEPARTING";
                case Level2MissionPhase.MissionDebrief:
                    return "MISSION 02 DEBRIEF";
                case Level2MissionPhase.Level3IntroCutscene:
                    return "INCOMING TRANSMISSION // MISSION 03";
                case Level2MissionPhase.Completed:
                    return "SIGNAL BLACKOUT COMPLETE";
                case Level2MissionPhase.Failed:
                    return "EXTRACTION COMPROMISED";
                default:
                    return string.Empty;
            }
        }

        public string BuildAct2ChecklistText()
        {
            string bulkhead = IsAct2BulkheadUnlocked ? "[x]" : "[ ]";
            string clamps = AreLaunchClampsOverridden
                ? "[x]"
                : $"[{OverriddenLaunchClampCount}/{RequiredLaunchClamps}]";
            string transport = Phase == Level2MissionPhase.ExtractionHold ||
                               Phase == Level2MissionPhase.OutroCutscene ||
                               Phase == Level2MissionPhase.MissionDebrief ||
                               Phase == Level2MissionPhase.Level3IntroCutscene ||
                               Phase == Level2MissionPhase.Completed
                ? "[x]"
                : (Phase == Level2MissionPhase.ExtractionReady ? "[!]" : "[ ]");

            return
                $"{bulkhead} Breach Act 2 Security Bulkhead (North Wall)\n" +
                $"{clamps} Override Orbital Launch Clamps (Command Concourse)\n" +
                $"{transport} Board Resistance Transport (Exterior Landing Pad)";
        }

        public string BuildOpenOrderChecklistText()
        {
            string relay = IsObjectiveComplete(Level2ObjectiveId.DisableRelayJammer) ? "[x]" : "[ ]";
            string cores = IsObjectiveComplete(Level2ObjectiveId.SabotagePowerCores)
                ? "[x]"
                : $"[{DestroyedPowerCoreCount}/{RequiredPowerCores}]";
            string intel;
            if (IsObjectiveComplete(Level2ObjectiveId.DownloadServerIntel))
            {
                intel = "[x]";
            }
            else if (IntelUploadStarted)
            {
                intel = $"[{Math.Ceiling(IntelUploadRemainingSeconds):0}s]";
            }
            else
            {
                intel = "[ ]";
            }

            string convoy = IsObjectiveComplete(Level2ObjectiveId.SecureCargoConvoy) ? "[x]" : "[ ]";

            return
                $"{relay} Disable Relay Jammer (West Yard)\n" +
                $"{cores} Sabotage Power Cores (South Substation)\n" +
                $"{intel} Upload Server Intel (North Blockhouse)\n" +
                $"{convoy} Secure Cargo Convoy (East Dock)";
        }

        private bool MarkObjectiveComplete(Level2ObjectiveId id)
        {
            if (!_completedObjectives.Add(id))
            {
                return false;
            }

            _unlockedResupplyTerminals.Add(id);

            if (_completedObjectives.Count >= TotalMajorObjectives)
            {
                IsAct2BulkheadUnlocked = true;
                Phase = Level2MissionPhase.Act2ClampOverride;
            }

            return true;
        }
    }
}
