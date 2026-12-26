using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Encounter & 3-wave Bastion assault director for Story Level 3 ("Iron Spire: Hard Landing").
    /// Strictly enforces MaxActiveLiveBots = 8 for mid-range Android 60 FPS performance.
    /// Clamps all spawns within the 260m x 200m canyon basin (X in [-126, 126], Z in [-96, 96]).
    /// </summary>
    public sealed class Level3EncounterDirector
    {
        public const int MaxActiveLiveBots = 8;
        public const float MinSpawnX = -126f;
        public const float MaxSpawnX = 126f;
        public const float MinSpawnZ = -96f;
        public const float MaxSpawnZ = 96f;

        private static readonly BotArchetypeSpec[] Archetypes =
        {
            new BotArchetypeSpec("CanyonRaider", "op_vanguard", "wpn_ar9_pulse"),
            new BotArchetypeSpec("GorgeBreacher", "op_aegis", "wpn_breacher12_shotgun"),
            new BotArchetypeSpec("ViaductMarksman", "op_marksman", "wpn_longbow_rail"),
            new BotArchetypeSpec("ConduitSkirmisher", "op_phantom", "wpn_vectork_smg"),
            new BotArchetypeSpec("SpireEnforcer", "op_mercenary", "wpn_thumper_plasma")
        };

        private int _totalSpawned;

        public int TotalBotsSpawned => _totalSpawned;

        public static BotArchetypeSpec GetArchetype(int index)
        {
            return Archetypes[Mathf.Abs(index) % Archetypes.Length];
        }

        public static Vector3 ClampSpawnPosition(Vector3 pos)
        {
            return new Vector3(
                Mathf.Clamp(pos.x, MinSpawnX, MaxSpawnX),
                pos.y,
                Mathf.Clamp(pos.z, MinSpawnZ, MaxSpawnZ));
        }

        public int SpawnZoneSkirmish(
            IReadOnlyList<Vector3> ambushPositions,
            int desiredCount,
            int currentLiveEnemies,
            Action<Vector3, BotArchetypeSpec> spawnEnemyCallback)
        {
            if (ambushPositions == null || ambushPositions.Count == 0 || desiredCount <= 0)
            {
                return 0;
            }

            int budget = Mathf.Clamp(desiredCount, 0, Mathf.Max(0, MaxActiveLiveBots - Mathf.Max(0, currentLiveEnemies)));
            int toSpawn = Mathf.Min(budget, ambushPositions.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                spawnEnemyCallback?.Invoke(ClampSpawnPosition(ambushPositions[i]), GetArchetype(i));
                _totalSpawned++;
            }

            return toSpawn;
        }

        /// <summary>
        /// Spawns an escalating Bastion assault wave (Wave 1: 4, Wave 2: 6, Wave 3: 8)
        /// converging on Generator Alpha (North Bay), Generator Beta (South Bay), and player flanks
        /// while strictly capping total live bots at MaxActiveLiveBots (8).
        /// </summary>
        public int SpawnBastionWave(
            int waveNumber,
            Vector3 genAlphaPos,
            Vector3 genBetaPos,
            int currentLiveEnemies,
            Action<Vector3, BotArchetypeSpec> spawnEnemyCallback)
        {
            int waveTarget = waveNumber <= 1 ? 4 : (waveNumber == 2 ? 6 : MaxActiveLiveBots);
            int budget = Mathf.Clamp(waveTarget, 0, Mathf.Max(0, MaxActiveLiveBots - Mathf.Max(0, currentLiveEnemies)));
            if (budget <= 0)
            {
                return 0;
            }

            Vector3[] assaultAnchors =
            {
                new Vector3(44f, 0.5f, 44f),                        // West-North flank toward Alpha
                new Vector3(44f, 0.5f, -44f),                       // West-South flank toward Beta
                new Vector3(genAlphaPos.x - 16f, 0.5f, genAlphaPos.z - 8f), // Alpha courtyard lane
                new Vector3(genBetaPos.x - 16f, 0.5f, genBetaPos.z + 8f),   // Beta courtyard lane
                new Vector3(96f, 0.5f, 48f),                        // East-North alley
                new Vector3(96f, 0.5f, -48f),                       // East-South alley
                new Vector3(68f, 4.9f, 58f),                        // North perimeter catwalk
                new Vector3(68f, 4.9f, -58f)                        // South perimeter catwalk
            };

            for (int i = 0; i < budget; i++)
            {
                Vector3 anchor = assaultAnchors[(waveNumber + i) % assaultAnchors.Length];
                float lateral = ((i % 3) - 1) * 2.2f;
                Vector3 spawnPos = ClampSpawnPosition(new Vector3(anchor.x + lateral, anchor.y, anchor.z));

                // Wave 3 guarantees a heavy breacher + marksman mix
                BotArchetypeSpec spec = (waveNumber >= 3 && i == 0)
                    ? Archetypes[4]
                    : GetArchetype(waveNumber + i);

                spawnEnemyCallback?.Invoke(spawnPos, spec);
                _totalSpawned++;
            }

            return budget;
        }
    }
}
