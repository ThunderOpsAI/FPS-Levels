using System;

namespace FPS.Core.Story
{
    /// <summary>
    /// Immutable snapshot of real tracked player combat stats displayed on the Mission Debrief overlay.
    /// </summary>
    public readonly struct MissionDebriefStats
    {
        public int Kills { get; }
        public int ShotsFired { get; }
        public int ShotsHit { get; }
        public int Headshots { get; }
        public float MissionTimeSeconds { get; }

        public float AccuracyPercent => ShotsFired > 0
            ? Math.Min(100f, (float)ShotsHit / ShotsFired * 100f)
            : 0f;

        public float HeadshotPercent => ShotsHit > 0
            ? Math.Min(100f, (float)Headshots / ShotsHit * 100f)
            : 0f;

        public MissionDebriefStats(
            int kills,
            int shotsFired,
            int shotsHit,
            int headshots,
            float missionTimeSeconds)
        {
            Kills = Math.Max(0, kills);
            ShotsFired = Math.Max(0, shotsFired);
            ShotsHit = Math.Max(0, shotsHit);
            Headshots = Math.Max(0, headshots);
            MissionTimeSeconds = Math.Max(0f, missionTimeSeconds);
        }

        public string FormatMissionTime()
        {
            int totalSec = (int)Math.Floor(MissionTimeSeconds);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            return $"{mins:00}:{secs:00}";
        }

        public string FormatAccuracy()
        {
            return $"{AccuracyPercent:0.0}%";
        }

        public string FormatHeadshotRate()
        {
            return $"{HeadshotPercent:0.0}%";
        }
    }

    /// <summary>
    /// Lightweight runtime accumulator for real player combat metrics during a mission.
    /// </summary>
    public sealed class MatchCombatStatsTracker
    {
        public int Kills { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public int Headshots { get; private set; }

        public void RecordShotFired(int count = 1)
        {
            if (count > 0)
            {
                ShotsFired += count;
            }
        }

        public void RecordShotHit(bool isHeadshot)
        {
            ShotsHit++;
            if (isHeadshot)
            {
                Headshots++;
            }
        }

        public void RecordKill()
        {
            Kills++;
        }

        public void Reset()
        {
            Kills = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            Headshots = 0;
        }

        public MissionDebriefStats BuildSnapshot(float missionTimeSeconds)
        {
            return new MissionDebriefStats(
                Kills,
                ShotsFired,
                ShotsHit,
                Headshots,
                missionTimeSeconds);
        }
    }
}
