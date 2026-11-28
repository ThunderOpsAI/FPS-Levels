using System;
using System.Collections.Generic;

namespace FPS.Online.Meta
{
    public sealed class TelemetryEventRecord
    {
        public long SequenceId { get; }
        public string EventName { get; }
        public double TimestampSec { get; }
        public IReadOnlyDictionary<string, object> Parameters { get; }

        public TelemetryEventRecord(
            long sequenceId,
            string eventName,
            double timestampSec,
            IReadOnlyDictionary<string, object> parameters)
        {
            SequenceId = sequenceId;
            EventName = eventName;
            TimestampSec = timestampSec;
            Parameters = parameters;
        }
    }

    public sealed class LeaderboardSubmissionRecord
    {
        public long SequenceId { get; }
        public string LeaderboardId { get; }
        public long Score { get; }
        public double TimestampSec { get; }

        public LeaderboardSubmissionRecord(
            long sequenceId,
            string leaderboardId,
            long score,
            double timestampSec)
        {
            SequenceId = sequenceId;
            LeaderboardId = leaderboardId;
            Score = score;
            TimestampSec = timestampSec;
        }
    }

    /// <summary>
    /// Pure C# telemetry & Play Games submission buffer that queues events cleanly
    /// for IFirebaseService / IPlayGamesService flush without taking engine/SDK dependencies.
    /// </summary>
    public sealed class MatchTelemetryBuffer
    {
        public const string EventMatchStart = "match_start";
        public const string EventMatchEnd = "match_end";
        public const string EventBotBackfillTriggered = "bot_backfill_triggered";
        public const string EventHudCustomized = "hud_customized";
        public const string EventFireModeToggled = "fire_mode_toggled";

        public const string LeaderboardTdmWins = "tdm_wins";
        public const string LeaderboardCareerEliminations = "career_eliminations";
        public const string LeaderboardBestMatchKdScaled = "best_match_kd";

        private readonly List<TelemetryEventRecord> _pendingEvents = new List<TelemetryEventRecord>();
        private readonly List<LeaderboardSubmissionRecord> _pendingScores = new List<LeaderboardSubmissionRecord>();
        private readonly int _maxBufferedEvents;
        private long _nextSequenceId = 1;

        public int PendingEventCount => _pendingEvents.Count;
        public int PendingLeaderboardCount => _pendingScores.Count;

        public IReadOnlyList<TelemetryEventRecord> PendingEvents => _pendingEvents;
        public IReadOnlyList<LeaderboardSubmissionRecord> PendingScores => _pendingScores;

        public MatchTelemetryBuffer(int maxBufferedEvents = 256)
        {
            if (maxBufferedEvents <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBufferedEvents));
            }

            _maxBufferedEvents = maxBufferedEvents;
        }

        public TelemetryEventRecord TrackMatchStart(
            string matchId,
            string arenaId,
            bool isOfflineBotMatch,
            int humanCount,
            int botCount,
            double timestampSec = 0.0)
        {
            return EnqueueEvent(
                EventMatchStart,
                timestampSec,
                new Dictionary<string, object>
                {
                    { "match_id", matchId ?? string.Empty },
                    { "arena_id", arenaId ?? string.Empty },
                    { "is_offline", isOfflineBotMatch },
                    { "human_count", humanCount },
                    { "bot_count", botCount }
                });
        }

        public TelemetryEventRecord TrackMatchEnd(
            string matchId,
            int winningTeam,
            int alphaScore,
            int bravoScore,
            double durationSec,
            int localKills,
            int localDeaths,
            int scrapEarned,
            double timestampSec = 0.0)
        {
            return EnqueueEvent(
                EventMatchEnd,
                timestampSec,
                new Dictionary<string, object>
                {
                    { "match_id", matchId ?? string.Empty },
                    { "winning_team", winningTeam },
                    { "alpha_score", alphaScore },
                    { "bravo_score", bravoScore },
                    { "duration_sec", durationSec },
                    { "local_kills", localKills },
                    { "local_deaths", localDeaths },
                    { "scrap_earned", scrapEarned }
                });
        }

        public TelemetryEventRecord TrackBotBackfillTriggered(
            string matchId,
            int botsAdded,
            double queueElapsedSec,
            string reason,
            double timestampSec = 0.0)
        {
            return EnqueueEvent(
                EventBotBackfillTriggered,
                timestampSec,
                new Dictionary<string, object>
                {
                    { "match_id", matchId ?? string.Empty },
                    { "bots_added", botsAdded },
                    { "queue_elapsed_sec", queueElapsedSec },
                    { "reason", reason ?? "queue_timeout" }
                });
        }

        public TelemetryEventRecord TrackHudCustomized(
            string profileId,
            int modifiedControlsCount,
            bool snapToGrid,
            double timestampSec = 0.0)
        {
            return EnqueueEvent(
                EventHudCustomized,
                timestampSec,
                new Dictionary<string, object>
                {
                    { "profile_id", profileId ?? string.Empty },
                    { "modified_controls", modifiedControlsCount },
                    { "snap_to_grid", snapToGrid }
                });
        }

        public TelemetryEventRecord TrackFireModeToggled(
            string previousMode,
            string newMode,
            bool inMatch,
            double timestampSec = 0.0)
        {
            return EnqueueEvent(
                EventFireModeToggled,
                timestampSec,
                new Dictionary<string, object>
                {
                    { "previous_mode", previousMode ?? string.Empty },
                    { "new_mode", newMode ?? string.Empty },
                    { "in_match", inMatch }
                });
        }

        public TelemetryEventRecord EnqueueEvent(
            string eventName,
            double timestampSec,
            IDictionary<string, object> parameters = null)
        {
            if (string.IsNullOrWhiteSpace(eventName))
            {
                throw new ArgumentException("Event name cannot be null or empty.", nameof(eventName));
            }

            var copiedParams = parameters != null
                ? new Dictionary<string, object>(parameters, StringComparer.Ordinal)
                : new Dictionary<string, object>(StringComparer.Ordinal);

            var record = new TelemetryEventRecord(_nextSequenceId++, eventName, timestampSec, copiedParams);
            if (_pendingEvents.Count >= _maxBufferedEvents)
            {
                _pendingEvents.RemoveAt(0);
            }

            _pendingEvents.Add(record);
            return record;
        }

        public LeaderboardSubmissionRecord QueueLeaderboardScore(
            string leaderboardId,
            long score,
            double timestampSec = 0.0)
        {
            if (string.IsNullOrWhiteSpace(leaderboardId))
            {
                throw new ArgumentException("Leaderboard ID cannot be null or empty.", nameof(leaderboardId));
            }

            var record = new LeaderboardSubmissionRecord(_nextSequenceId++, leaderboardId, score, timestampSec);
            _pendingScores.Add(record);
            return record;
        }

        /// <summary>
        /// Flushes buffered analytics events to a Firebase adapter callback.
        /// Events where the callback returns false stay queued for retry.
        /// </summary>
        public int FlushAnalytics(Func<string, IReadOnlyDictionary<string, object>, bool> sink)
        {
            if (sink == null)
            {
                throw new ArgumentNullException(nameof(sink));
            }

            int flushed = 0;
            int idx = 0;
            while (idx < _pendingEvents.Count)
            {
                TelemetryEventRecord evt = _pendingEvents[idx];
                if (sink(evt.EventName, evt.Parameters))
                {
                    _pendingEvents.RemoveAt(idx);
                    flushed++;
                }
                else
                {
                    idx++;
                }
            }

            return flushed;
        }

        /// <summary>
        /// Flushes buffered leaderboard scores to a Play Games Services adapter callback.
        /// Submissions where the callback returns false stay queued for retry.
        /// </summary>
        public int FlushLeaderboards(Func<string, long, bool> sink)
        {
            if (sink == null)
            {
                throw new ArgumentNullException(nameof(sink));
            }

            int flushed = 0;
            int idx = 0;
            while (idx < _pendingScores.Count)
            {
                LeaderboardSubmissionRecord record = _pendingScores[idx];
                if (sink(record.LeaderboardId, record.Score))
                {
                    _pendingScores.RemoveAt(idx);
                    flushed++;
                }
                else
                {
                    idx++;
                }
            }

            return flushed;
        }
    }
}
