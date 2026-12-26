using System.Collections.Generic;
using FPS.Core.Match;
using FPS.Core.Story;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Art;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Level1OverhaulTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void AllTenModularEnvironmentPrefabs_IncludingBatch3_LoadWithValidMeshesAndMaterials()
        {
            string[] allTen =
            {
                "Environment/env_cargo_container",
                "Environment/env_catwalk_4m",
                "Environment/env_cover_barrier",
                "Environment/env_pillar_structural",
                "Environment/env_wall_panel_4m",
                // Batch-3
                "Environment/env_blast_door",
                "Environment/env_floor_roof_deck",
                "Environment/env_railing_parapet",
                "Environment/env_ramp_stairs_ladder",
                "Environment/trv_tether_anchor"
            };

            foreach (string path in allTen)
            {
                GameObject prefab = Resources.Load<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing modular prefab: Resources/{path}");
                bool valid = Level1SectorDressingBuilder.IsRenderablePrefab(prefab, out int tris);
                Assert.IsTrue(valid, $"Modular prefab failed validation: Resources/{path}");
                Debug.Log($"[Modular10Check] {path}: tris={tris}");
            }
        }

        [Test]
        public void BuildLevelOne4x_IntegratesBatch3_Signage_Vista_VfxCaps_Dropship_AndLogsBudgets()
        {
            ArenaLevelBuilder.BuildOutput built = ArenaLevelBuilder.Build(LevelOneLayoutBlueprint.HalfSizeMeters, GameMode.Story, storyMissionIndex: 0);
            GameObject root = GameObject.Find("Arena_Level1_4x_Geometry");
            Assert.IsNotNull(root);

            // Preserve perimeter contracts
            foreach (string required in new[] { "L1_Floor", "L1_Wall_North", "L1_Wall_South", "L1_Wall_West", "L1_Wall_East" })
            {
                Transform t = root.transform.Find(required);
                Assert.IsNotNull(t, $"Missing required Level 1 object: {required}");
                Assert.IsNotNull(t.GetComponent<Collider>(), $"Required object must stay collidable: {required}");
            }

            // Batch-3 architectural placements
            Assert.IsNotNull(root.transform.Find("L1_Batch3Architecture/L1_Arch_EntryDoorFrame"));
            Assert.IsNotNull(root.transform.Find("L1_Batch3Architecture/L1_Arch_CargoDoorFrame"));
            Assert.IsNotNull(root.transform.Find("L1_Batch3Architecture/L1_Arch_ExtractDoorFrame"));
            Assert.IsNotNull(root.transform.Find("L1_Batch3Architecture/L1_Skin_TowerBaseDeck"));
            Assert.IsNotNull(root.transform.Find("L1_Batch3Architecture/L1_Rail_Conduit_W"));
            Assert.IsNotNull(root.transform.Find("L1_Batch3Architecture/L1_Skin_TowerRamp"));
            Assert.IsNotNull(root.transform.Find("L1_GrappleAnchor_0/TetherAnchorHousing"));

            // Exterior vista under 400 tris & non-colliding
            Transform vista = root.transform.Find("L1_ExteriorVista");
            Assert.IsNotNull(vista);
            Assert.Less(built.ExteriorVistaTriangles, 400, "Exterior vista must stay < 400 triangles.");
            foreach (Collider col in vista.GetComponentsInChildren<Collider>(true))
            {
                Assert.IsFalse(col.enabled, "Exterior vista must be non-colliding.");
            }

            // Diegetic signage S-01..S-06 + 6 HoloBarrier checkpoint arches
            for (int i = 1; i <= 6; i++)
            {
                Assert.IsNotNull(root.transform.Find($"L1_DiegeticSignage/L1_SignPlate_S0{i}"));
                Assert.IsNotNull(root.transform.Find($"L1_DiegeticSignage/StoryCheckpointArch_{i}"));
            }
            Assert.AreEqual(6, built.CheckpointArchMaterials.Count);

            // 6-sector lighting transitioner & distinct presets
            Assert.IsNotNull(root.GetComponent<Level1AtmosphereTransitioner>());
            Assert.AreEqual(Level1Sector.ClimbTower, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(2));
            Assert.AreEqual(Level1Sector.ConduitBridge, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(3));

            // Ambient VFX emitters capped at <= 24 particles each
            ParticleSystem[] emitters = root.GetComponentsInChildren<ParticleSystem>(true);
            Assert.GreaterOrEqual(emitters.Length, 4);
            foreach (ParticleSystem ps in emitters)
            {
                Assert.LessOrEqual(ps.main.maxParticles, 24, $"Emitter '{ps.name}' exceeded mobile cap of 24 particles.");
            }

            // Valkyrie-4 Dropship at Sector 6
            Assert.IsNotNull(built.DropshipProp);
            Assert.IsFalse(built.DropshipProp.IsFinaleActive);
            built.DropshipProp.ActivateExtractionFinale();
            Assert.IsTrue(built.DropshipProp.IsFinaleActive);

            // Count total triangles & unique shared materials across Level 1
            int totalTris = 0;
            var uniqueMats = new HashSet<Material>();
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null) continue;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    totalTris += (int)(mesh.GetIndexCount(s) / 3);
                }
            }
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null)
                    {
                        Assert.AreNotEqual("Hidden/InternalErrorShader", mats[m].shader?.name, $"Error shader on {renderers[i].name}");
                        uniqueMats.Add(mats[m]);
                    }
                }
            }

            Debug.Log($"[L1BudgetMetrics] totalTris={totalTris}, uniqueMats={uniqueMats.Count}, pbrZones={built.SharedMaterialCount}, vistaTris={built.ExteriorVistaTriangles}, emitters={emitters.Length}");
        }

        [Test]
        public void Level1EncounterDirector_CapsActiveBotsAtEight_AndRotatesAllArchetypes()
        {
            var director = new Level1EncounterDirector();
            int liveBots = 0;
            int recycled = 0;
            var seenOperators = new HashSet<string>();
            var seenWeapons = new HashSet<string>();

            director.SpawnInitialWaves(
                (sector, pos, arch) =>
                {
                    liveBots++;
                    seenOperators.Add(arch.OperatorId);
                    seenWeapons.Add(arch.WeaponId);
                    Assert.LessOrEqual(liveBots, Level1EncounterDirector.MaxActiveLiveBots);
                    return liveBots;
                },
                () => liveBots,
                () =>
                {
                    if (liveBots > 0)
                    {
                        liveBots--;
                        recycled++;
                    }
                });

            Assert.AreEqual(7, liveBots, "Initial waves (Sector 1: 3 + Sector 2: 4) should spawn 7 active bots.");

            for (int s = 2; s < LevelOneLayoutBlueprint.SectorCount; s++)
            {
                director.SpawnSectorWave(
                    s,
                    (sector, pos, arch) =>
                    {
                        liveBots++;
                        seenOperators.Add(arch.OperatorId);
                        seenWeapons.Add(arch.WeaponId);
                        Assert.LessOrEqual(liveBots, Level1EncounterDirector.MaxActiveLiveBots, "Must never exceed 8 simultaneous active bots.");
                        return liveBots;
                    },
                    () => liveBots,
                    () =>
                    {
                        if (liveBots > 0)
                        {
                            liveBots--;
                            recycled++;
                        }
                    });
            }

            Assert.Greater(recycled, 0, "Later waves must recycle bots to stay <= 8 active.");
            Assert.LessOrEqual(liveBots, Level1EncounterDirector.MaxActiveLiveBots);
            Assert.IsTrue(seenOperators.Contains("op_aegis"));
            Assert.IsTrue(seenOperators.Contains("op_phantom"));
            Assert.IsTrue(seenOperators.Contains("op_marksman"));
            Assert.IsTrue(seenOperators.Contains("op_vanguard"));
            Assert.IsTrue(seenOperators.Contains("op_proxy"));
            Assert.IsTrue(seenWeapons.Contains("wpn_breacher12_shotgun"));
            Assert.IsTrue(seenWeapons.Contains("wpn_vectork_smg"));
            Assert.IsTrue(seenWeapons.Contains("wpn_longbow_rail"));
            Assert.IsTrue(seenWeapons.Contains("wpn_ar9_pulse"));
        }

        [Test]
        public void SentryTurret_TakesDamageAndDestroys_AndArmorPickupRestoresHealthAndDeactivates()
        {
            var turretGo = new GameObject("TestSentryTurret");
            var turret = turretGo.AddComponent<Level1SentryTurretActor>();
            turret.Initialize(100f);

            Assert.IsFalse(turret.IsDestroyed);
            Assert.IsTrue(turret.HasLaserTelegraph);
            Assert.IsTrue(turretGo.GetComponent<BoxCollider>().enabled);

            turret.ApplyDamage(60f);
            Assert.AreEqual(40f, turret.Health, 0.01f);
            Assert.IsFalse(turret.IsDestroyed);

            turret.ApplyDamage(50f);
            Assert.AreEqual(0f, turret.Health, 0.01f);
            Assert.IsTrue(turret.IsDestroyed);
            Assert.IsFalse(turretGo.GetComponent<LineRenderer>().enabled, "Destroyed turret must disable targeting laser.");

            var runtimeGo = new GameObject("TestMatchRuntime");
            var runtime = runtimeGo.AddComponent<ArenaMatchRuntime>();
            float before = runtime.LocalHealth;

            var pickupGo = new GameObject("TestArmorPickup");
            pickupGo.transform.position = new Vector3(10f, 0f, 10f);
            var pickup = pickupGo.AddComponent<Level1ArmorPickupActor>();
            pickup.Initialize(35f, 1.6f);

            Assert.IsFalse(pickup.TryCollect(new Vector3(15f, 0f, 10f), runtime), "Out-of-range player must not collect.");
            Assert.IsTrue(pickup.TryCollect(new Vector3(10.8f, 0f, 10f), runtime), "In-range player must collect.");
            Assert.IsTrue(pickup.IsCollected);
            Assert.IsFalse(pickupGo.activeSelf);
            Assert.AreEqual(Mathf.Min(ArenaMatchRuntime.MaxAblativeHealth, before + 35f), runtime.LocalHealth, 0.01f);
        }

        [Test]
        public void Level1Bots_AlwaysStandOnCollidableSurface_AndNeverAirWalkOffLedges()
        {
            ArenaLevelBuilder.Build(LevelOneLayoutBlueprint.HalfSizeMeters, GameMode.Story, storyMissionIndex: 0);
            Physics.SyncTransforms();

            GameObject root = GameObject.Find("Arena_Level1_4x_Geometry");
            Assert.IsNotNull(root);

            // 1. Verify overhead trusses have colliders disabled
            foreach (string trussName in new[] { "L1_OverheadTruss_1", "L1_OverheadTruss_2" })
            {
                Transform truss = root.transform.Find(trussName);
                Assert.IsNotNull(truss, $"Missing {trussName}");
                Collider trussCol = truss.GetComponent<Collider>();
                Assert.IsTrue(trussCol == null || !trussCol.enabled, $"{trussName} collider must be disabled.");
            }

            // 2. Verify new Overwatch Catwalk decks & Jump Pads exist with colliders/launch velocity >= 14.5
            Transform catwalkRoot = root.transform.Find("L1_OverwatchCatwalks");
            Assert.IsNotNull(catwalkRoot, "Missing L1_OverwatchCatwalks group.");

            foreach (string deckName in new[]
            {
                "L1_Cargo_OverwatchBalcony",
                "L1_OverwatchCatwalk_BalconyLink",
                "L1_OverwatchCatwalk_CargoToTower",
                "L1_OverwatchCatwalk_TowerToConduit"
            })
            {
                Transform deck = catwalkRoot.Find(deckName);
                Assert.IsNotNull(deck, $"Missing elevated deck {deckName}");
                Collider col = deck.GetComponent<Collider>();
                Assert.IsNotNull(col, $"{deckName} must have a collider.");
                Assert.IsTrue(col.enabled, $"{deckName} collider must be enabled.");
            }

            foreach (string padName in new[] { "L1_JumpPad_CargoToOverwatch", "L1_JumpPad_MidToCatwalk" })
            {
                Transform padTr = catwalkRoot.Find(padName);
                Assert.IsNotNull(padTr, $"Missing jump pad {padName}");
                ArenaJumpPad pad = padTr.GetComponent<ArenaJumpPad>();
                Assert.IsNotNull(pad, $"{padName} missing ArenaJumpPad component.");
                Assert.GreaterOrEqual(pad.LaunchVelocity.y, 14.5f, $"{padName} must clear y = 7.8m overwatch height.");
            }

            // 3. Verify 100% of staged bots across all 6 sectors resolve to a real collidable surface within 0.4m and below y = 13.0m
            var director = new Level1EncounterDirector();
            int checkedBots = 0;
            for (int s = 0; s < LevelOneLayoutBlueprint.SectorCount; s++)
            {
                director.SpawnSectorWave(
                    s,
                    (sectorIdx, requestedPos, archetype) =>
                    {
                        Vector3 safePos = ArenaRuntimeBootstrap.ResolveSafeSpawnPosition(requestedPos);
                        Assert.Less(safePos.y, 13.0f, $"Bot {archetype.RoleLabel} in sector {sectorIdx} spawned too high ({safePos.y:F2}m).");

                        bool hasGroundBelow = Physics.Raycast(
                            safePos + Vector3.up * 0.25f,
                            Vector3.down,
                            out RaycastHit hit,
                            0.65f,
                            ~0,
                            QueryTriggerInteraction.Ignore);
                        Assert.IsTrue(hasGroundBelow, $"Bot in sector {sectorIdx} at {safePos} has no collidable surface directly below.");
                        Assert.LessOrEqual(Mathf.Abs(safePos.y - hit.point.y), 0.4f, $"Bot in sector {sectorIdx} is floating above {hit.collider.name}.");
                        checkedBots++;
                        return checkedBots;
                    },
                    () => 0,
                    null);
            }
            Assert.GreaterOrEqual(checkedBots, 20, "Expected all 6 sector waves checked.");

            // Also verify high ceiling-level spawn request clamps down to a real floor/deck, never y >= 13.0m
            Vector3 clampedFromCeiling = ArenaRuntimeBootstrap.ResolveSafeSpawnPosition(new Vector3(0f, 15.6f, -28f));
            Assert.Less(clampedFromCeiling.y, 13.0f, "Spawn requested near ceiling truss must fall back below 13m.");

            // 4. Verify ledge guard prevents stepping horizontally off the elevated Cargo Overwatch Balcony into empty air
            Vector3 onBalcony = ArenaRuntimeBootstrap.GroundBotPosition(new Vector3(-18f, 7.8f, -44f), out bool balconyFound);
            Assert.IsTrue(balconyFound, "Expected walkable surface on L1_Cargo_OverwatchBalcony.");
            Assert.AreEqual(7.8f, onBalcony.y, 0.2f);

            // Step 12m west off the balcony edge (x = -18 -> -30, far past balcony edge at x = -23)
            Vector3 offEdge = new Vector3(-30f, onBalcony.y, -44f);
            bool allowed = ArenaRuntimeBootstrap.TryStepBotOnSurface(onBalcony, offEdge, ArenaRuntimeBootstrap.MaxBotStepHeight, out Vector3 resolved);
            Assert.IsFalse(allowed, "Bot must NOT be allowed to air-walk off an elevated balcony edge.");
            Assert.AreEqual(onBalcony.y, resolved.y, 0.2f, "Bot must stay grounded on its current elevated deck when hitting a ledge.");
            Assert.AreEqual(onBalcony.x, resolved.x, 0.1f, "Bot must not advance horizontally into empty air.");
        }
    }
}
