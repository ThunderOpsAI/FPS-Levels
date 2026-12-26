using System;

namespace FPS.Core.Story
{
    public enum Level1ArmourySiegePhase
    {
        RouteToArmoury = 0,
        ArmouryCutscene = 1,
        ArmouryLoadout = 2,
        OnslaughtHold = 3,
        SealDoors = 4,
        Completed = 5,
        Failed = 6,
        OutroCutscene = 7,
        MissionDebrief = 8,
        Level2IntroCutscene = 9
    }

    /// <summary>
    /// Pure-C# deterministic state machine for redesigned Story Level 1:
    /// pistol-only insertion -> Armoury reunion cutscene -> live loadout gear-up
    /// -> 60s onslaught hold -> seal both blast doors -> outro cutscene
    /// -> mission debrief -> Level 2 intro cutscene -> mission complete.
    /// </summary>
    public sealed class Level1ArmourySiegeState
    {
        public const float DefaultOnslaughtDurationSeconds = 60f;
        public const int RequiredSealedDoors = 2;

        public Level1ArmourySiegePhase Phase { get; private set; } = Level1ArmourySiegePhase.RouteToArmoury;
        public float OnslaughtRemainingSeconds { get; private set; } = DefaultOnslaughtDurationSeconds;
        public int SealedDoorCount { get; private set; }
        public bool HasArmouryCheckpoint { get; private set; }
        public bool PistolOnlyActive => Phase == Level1ArmourySiegePhase.RouteToArmoury
                                        || Phase == Level1ArmourySiegePhase.ArmouryCutscene;
        public bool DoorsSealable => Phase == Level1ArmourySiegePhase.SealDoors;

        public bool EnterArmoury()
        {
            if (Phase != Level1ArmourySiegePhase.RouteToArmoury)
            {
                return false;
            }

            HasArmouryCheckpoint = true;
            Phase = Level1ArmourySiegePhase.ArmouryCutscene;
            return true;
        }

        public bool FinishCutscene()
        {
            if (Phase != Level1ArmourySiegePhase.ArmouryCutscene)
            {
                return false;
            }

            Phase = Level1ArmourySiegePhase.ArmouryLoadout;
            return true;
        }

        public bool ConfirmLoadoutAndStartOnslaught(float onslaughtDurationSeconds = DefaultOnslaughtDurationSeconds)
        {
            if (Phase != Level1ArmourySiegePhase.ArmouryLoadout)
            {
                return false;
            }

            OnslaughtRemainingSeconds = Math.Max(0f, onslaughtDurationSeconds);
            SealedDoorCount = 0;
            Phase = OnslaughtRemainingSeconds <= 0f
                ? Level1ArmourySiegePhase.SealDoors
                : Level1ArmourySiegePhase.OnslaughtHold;
            return true;
        }

        public bool TickOnslaught(float deltaSeconds)
        {
            if (Phase != Level1ArmourySiegePhase.OnslaughtHold)
            {
                return false;
            }

            if (deltaSeconds <= 0f)
            {
                return false;
            }

            OnslaughtRemainingSeconds = Math.Max(0f, OnslaughtRemainingSeconds - deltaSeconds);
            if (OnslaughtRemainingSeconds <= 0f)
            {
                Phase = Level1ArmourySiegePhase.SealDoors;
                return true;
            }

            return false;
        }

        public bool RecordDoorSealed()
        {
            if (Phase != Level1ArmourySiegePhase.SealDoors)
            {
                return false;
            }

            if (SealedDoorCount >= RequiredSealedDoors)
            {
                return false;
            }

            SealedDoorCount++;
            if (SealedDoorCount >= RequiredSealedDoors)
            {
                Phase = Level1ArmourySiegePhase.OutroCutscene;
            }

            return true;
        }

        public bool FinishOutroCutscene()
        {
            if (Phase != Level1ArmourySiegePhase.OutroCutscene)
            {
                return false;
            }

            Phase = Level1ArmourySiegePhase.MissionDebrief;
            return true;
        }

        public bool ContinueFromDebrief()
        {
            if (Phase != Level1ArmourySiegePhase.MissionDebrief)
            {
                return false;
            }

            Phase = Level1ArmourySiegePhase.Level2IntroCutscene;
            return true;
        }

        public bool FinishLevel2IntroCutscene()
        {
            if (Phase != Level1ArmourySiegePhase.Level2IntroCutscene)
            {
                return false;
            }

            Phase = Level1ArmourySiegePhase.Completed;
            return true;
        }

        public void Fail()
        {
            if (Phase == Level1ArmourySiegePhase.Completed || Phase == Level1ArmourySiegePhase.Failed)
            {
                return;
            }

            Phase = Level1ArmourySiegePhase.Failed;
        }

        public void RestoreFromCheckpoint()
        {
            SealedDoorCount = 0;
            OnslaughtRemainingSeconds = DefaultOnslaughtDurationSeconds;
            Phase = HasArmouryCheckpoint
                ? Level1ArmourySiegePhase.ArmouryLoadout
                : Level1ArmourySiegePhase.RouteToArmoury;
        }

        public string GetObjectiveLabel()
        {
            switch (Phase)
            {
                case Level1ArmourySiegePhase.RouteToArmoury:
                    return "REACH ARMOURY BUNKER (PISTOL ONLY)";
                case Level1ArmourySiegePhase.ArmouryCutscene:
                    return "ARMOURY REUNION";
                case Level1ArmourySiegePhase.ArmouryLoadout:
                    return "GEAR UP & DEPLOY";
                case Level1ArmourySiegePhase.OnslaughtHold:
                    return $"HOLD THE ARMOURY ({Math.Ceiling(OnslaughtRemainingSeconds):0}s)";
                case Level1ArmourySiegePhase.SealDoors:
                    return $"SEAL BOTH ARMOURY BLAST DOORS [{SealedDoorCount}/{RequiredSealedDoors}]";
                case Level1ArmourySiegePhase.OutroCutscene:
                    return "DOORS SEALED // EXTRACTING SIGNAL";
                case Level1ArmourySiegePhase.MissionDebrief:
                    return "MISSION 01 DEBRIEF";
                case Level1ArmourySiegePhase.Level2IntroCutscene:
                    return "INCOMING TRANSMISSION // MISSION 02";
                case Level1ArmourySiegePhase.Completed:
                    return "DOORS SEALED // REGROUP & RETREAT";
                case Level1ArmourySiegePhase.Failed:
                    return "ARMOURY BREACHED";
                default:
                    return string.Empty;
            }
        }
    }
}
