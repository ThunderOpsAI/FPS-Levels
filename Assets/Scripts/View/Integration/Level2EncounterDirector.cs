using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Encounter & wave escalation director for Story Level 2 ("Signal Blackout").
    /// Enforces a hard cap of MaxActiveLiveBots (8) for 60 FPS Android performance across
    /// Act 1 (Orbital Transit Dock), Act 2 (AI Command Concourse), and the Exterior Transport Ship Hold.
    /// </summary>
    public sealed class Level2EncounterDirector
    {
        public const int MaxActiveLiveBots = 8;
        public const float MinSpawnX = -84f;
        public const float MaxSpawnX = 84f;
        public const float MinSpawnZ = -64f;
        public const float MaxSpawnZ = 224f;

        private static readonly BotArchetypeSpec[] Archetypes =
        {
            new BotArchetypeSpec("DockEnforcer", "op_aegis", "wpn_breacher12_shotgun"),
            new BotArchetypeSpec("RelayInfiltrator", "op_phantom", "wpn_vectork_smg"),
            new BotArchetypeSpec("SubstationSniper", "op_marksman", "wpn_longbow_rail"),
            new BotArchetypeSpec("OrbitalTrooper", "op_vanguard", "wpn_ar9_pulse"),
            new BotArchetypeSpec("ProxyGuard", "op_proxy", "wpn_ar9_pulse")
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

        public int SpawnWaveAroundAnchor(
            Vector3 anchor,
            int desiredCount,
            int waveIndex,
            int currentLiveEnemies,
            Action<Vector3, BotArchetypeSpec> spawnEnemyCallback)
        {
            int budget = Mathf.Clamp(desiredCount, 0, Mathf.Max(0, MaxActiveLiveBots - Mathf.Max(0, currentLiveEnemies)));
            if (budget <= 0)
            {
                return 0;
            }

            for (int i = 0; i < budget; i++)
            {
                float angle = i * (360f / Mathf.Max(1, budget));
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 4.5f);
                Vector3 spawnPos = ClampSpawnPosition(new Vector3(
                    anchor.x + offset.x,
                    anchor.y + 0.5f,
                    anchor.z + offset.z));
                spawnEnemyCallback?.Invoke(spawnPos, GetArchetype(waveIndex + i));
                _totalSpawned++;
            }

            return budget;
        }

        /// <summary>
        /// Spawns an Act 2 Command Concourse interception squad (leading with a Heavy Enforcer archetype)
        /// around the Launch Clamps and upper perimeter flanks while strictly honoring MaxActiveLiveBots.
        /// </summary>
        public int SpawnAct2ConcourseWave(
            Vector3 concourseCenter,
            int waveIndex,
            int currentLiveEnemies,
            Action<Vector3, BotArchetypeSpec> spawnEnemyCallback)
        {
            int budget = Mathf.Clamp(4, 0, Mathf.Max(0, MaxActiveLiveBots - Mathf.Max(0, currentLiveEnemies)));
            if (budget <= 0)
            {
                return 0;
            }

            Vector3[] concourseAnchors =
            {
                new Vector3(concourseCenter.x - 36f, 0.5f, concourseCenter.z + 10f),
                new Vector3(concourseCenter.x + 36f, 0.5f, concourseCenter.z + 10f),
                new Vector3(concourseCenter.x - 18f, 0.5f, concourseCenter.z - 14f),
                new Vector3(concourseCenter.x + 18f, 0.5f, concourseCenter.z - 14f),
                new Vector3(concourseCenter.x, 6.6f, 117.5f),
                new Vector3(concourseCenter.x, 0.5f, 152f)
            };

            for (int i = 0; i < budget; i++)
            {
                Vector3 anchor = concourseAnchors[(waveIndex + i) % concourseAnchors.Length];
                Vector3 spawnPos = ClampSpawnPosition(new Vector3(
                    anchor.x + ((i % 3) - 1) * 2.5f,
                    anchor.y,
                    anchor.z));
                // Lead slot guarantees a Heavy Enforcer (DockEnforcer / op_aegis).
                BotArchetypeSpec spec = (i == 0) ? Archetypes[0] : GetArchetype(waveIndex + i);
                spawnEnemyCallback?.Invoke(spawnPos, spec);
                _totalSpawned++;
            }

            return budget;
        }

        public int SpawnExtractionHoldWave(
            Vector3 extractionPadPos,
            int waveIndex,
            int currentLiveEnemies,
            Action<Vector3, BotArchetypeSpec> spawnEnemyCallback)
        {
            int budget = Mathf.Max(0, MaxActiveLiveBots - Mathf.Max(0, currentLiveEnemies));
            if (budget <= 0)
            {
                return 0;
            }

            Vector3[] convergeAnchors =
            {
                extractionPadPos + new Vector3(-30f, 0f, -14f),
                extractionPadPos + new Vector3(30f, 0f, -14f),
                extractionPadPos + new Vector3(-32f, 0f, 12f),
                extractionPadPos + new Vector3(32f, 0f, 12f),
                extractionPadPos + new Vector3(0f, 0f, -22f)
            };

            for (int i = 0; i < budget; i++)
            {
                Vector3 anchor = convergeAnchors[(waveIndex + i) % convergeAnchors.Length];
                Vector3 spawnPos = ClampSpawnPosition(new Vector3(
                    anchor.x + ((i % 3) - 1) * 2.5f,
                    0.5f,
                    anchor.z));
                spawnEnemyCallback?.Invoke(spawnPos, GetArchetype(waveIndex + i));
                _totalSpawned++;
            }

            return budget;
        }

        public int SpawnInitialDockPatrols(
            IReadOnlyList<Vector3> ambushPositions,
            int currentLiveEnemies,
            Action<Vector3, BotArchetypeSpec> spawnEnemyCallback)
        {
            if (ambushPositions == null || ambushPositions.Count == 0)
            {
                return 0;
            }

            int budget = Mathf.Max(0, MaxActiveLiveBots - Mathf.Max(0, currentLiveEnemies));
            int toSpawn = Mathf.Min(budget, ambushPositions.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                spawnEnemyCallback?.Invoke(ClampSpawnPosition(ambushPositions[i]), GetArchetype(i));
                _totalSpawned++;
            }

            return toSpawn;
        }
    }
}
