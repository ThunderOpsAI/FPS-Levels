using System;
using System.Collections.Generic;
using FPS.Core.Story;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    public readonly struct BotArchetypeSpec
    {
        public string RoleLabel { get; }
        public string OperatorId { get; }
        public string WeaponId { get; }

        public BotArchetypeSpec(string roleLabel, string operatorId, string weaponId)
        {
            RoleLabel = roleLabel;
            OperatorId = operatorId;
            WeaponId = weaponId;
        }
    }

    /// <summary>
    /// Staged multi-archetype wave director for Story Level 1 ("Breach Drill").
    /// Enforces a hard cap of MaxActiveLiveBots (8) to preserve 60 FPS on mid-range Android.
    /// </summary>
    public sealed class Level1EncounterDirector
    {
        public const int MaxActiveLiveBots = 8;

        private static readonly BotArchetypeSpec[] Archetypes =
        {
            new BotArchetypeSpec("HeavyBreacher", "op_aegis", "wpn_breacher12_shotgun"),
            new BotArchetypeSpec("ReconFlanker", "op_phantom", "wpn_vectork_smg"),
            new BotArchetypeSpec("Overwatch", "op_marksman", "wpn_longbow_rail"),
            new BotArchetypeSpec("AssaultTrooper", "op_vanguard", "wpn_ar9_pulse"),
            new BotArchetypeSpec("ProxyTrooper", "op_proxy", "wpn_ar9_pulse")
        };

        private readonly HashSet<int> _spawnedSectorIndices = new HashSet<int>();
        private readonly List<int> _activeSectorPerBot = new List<int>();
        private int _totalSpawned;

        public IReadOnlyCollection<int> SpawnedSectors => _spawnedSectorIndices;
        public int TotalBotsSpawned => _totalSpawned;

        public static BotArchetypeSpec GetArchetype(int spawnIndex)
        {
            return Archetypes[Mathf.Abs(spawnIndex) % Archetypes.Length];
        }

        public int SpawnInitialWaves(
            Func<int, Vector3, BotArchetypeSpec, int> spawnCallback,
            Func<int> getLiveBotCount,
            Action recycleOldestOrDead)
        {
            int spawned = 0;
            spawned += SpawnSectorWave(0, spawnCallback, getLiveBotCount, recycleOldestOrDead);
            spawned += SpawnSectorWave(1, spawnCallback, getLiveBotCount, recycleOldestOrDead);
            return spawned;
        }

        public int SpawnSectorWave(
            int sectorIndex,
            Func<int, Vector3, BotArchetypeSpec, int> spawnCallback,
            Func<int> getLiveBotCount,
            Action recycleOldestOrDead)
        {
            IReadOnlyList<LevelSectorSpec> sectors = LevelOneLayoutBlueprint.GetSectors();
            if (sectorIndex < 0 || sectorIndex >= sectors.Count || _spawnedSectorIndices.Contains(sectorIndex))
            {
                return 0;
            }

            _spawnedSectorIndices.Add(sectorIndex);
            LevelSectorSpec sector = sectors[sectorIndex];
            Vector3 anchor = new Vector3(
                sector.AmbushSpawnPosition.X,
                sector.AmbushSpawnPosition.Y + 0.5f,
                sector.AmbushSpawnPosition.Z);

            int count = Mathf.Max(0, sector.AmbushSquadSize);
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                // Enforce hard cap of <= 8 simultaneous live bots.
                int safety = 0;
                while (getLiveBotCount != null && getLiveBotCount() >= MaxActiveLiveBots && safety < 16)
                {
                    recycleOldestOrDead?.Invoke();
                    safety++;
                }

                if (getLiveBotCount != null && getLiveBotCount() >= MaxActiveLiveBots)
                {
                    break;
                }

                float angle = i * (360f / Mathf.Max(1, count));
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 2.2f);
                BotArchetypeSpec archetype = GetArchetype(sectorIndex + i);
                spawnCallback?.Invoke(sectorIndex, anchor + offset, archetype);
                _activeSectorPerBot.Add(sectorIndex);
                _totalSpawned++;
                spawned++;
            }

            return spawned;
        }
    }
}
