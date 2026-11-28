using System;
using System.Collections.Generic;
using System.IO;
using FPS.Core.Catalog;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class OperatorRegistryTests
    {
        private const string OperatorsCatalogDiskPath = "Assets/StreamingAssets/Catalogs/operators.json";

        [Test]
        public void LoadFromFile_OperatorsJson_LoadsAllTenOperatorsWithCompleteMetadata()
        {
            Assert.IsTrue(File.Exists(OperatorsCatalogDiskPath), $"Expected catalog file at '{OperatorsCatalogDiskPath}'.");

            OperatorRegistry registry = OperatorRegistry.LoadFromFile(OperatorsCatalogDiskPath);
            IReadOnlyList<OperatorDefinition> operators = registry.GetAll();

            Assert.AreEqual(10, registry.Count);
            Assert.AreEqual(10, operators.Count);

            string[] expectedIds =
            {
                "op_vanguard",
                "op_phantom",
                "op_aegis",
                "op_pulse",
                "op_marksman",
                "op_breacher",
                "op_infiltrator",
                "op_arctic",
                "op_mercenary",
                "op_commander"
            };

            var passiveIds = new HashSet<string>(StringComparer.Ordinal);
            var abilityIds = new HashSet<string>(StringComparer.Ordinal);
            var effectTypes = new HashSet<TacticalEffectType>();

            foreach (string id in expectedIds)
            {
                Assert.IsTrue(registry.TryGet(id, out OperatorDefinition op), $"Missing operator '{id}'.");
                Assert.IsNotEmpty(op.DisplayName);
                Assert.IsNotEmpty(op.Role);
                Assert.Greater(op.BaseMaxHealth, 0f);
                Assert.GreaterOrEqual(op.BaseMaxArmor, 0f);
                Assert.Greater(op.MoveSpeedMultiplier, 0f);
                Assert.GreaterOrEqual(op.UnlockLevel, 1);
                Assert.IsNotEmpty(op.PortraitPath, $"Operator '{id}' must specify a portraitPath.");
                Assert.IsNotEmpty(op.ModelPrefabPath, $"Operator '{id}' must specify a modelPrefabPath.");
                Assert.GreaterOrEqual(op.TeamColorTrimMaterialSlot, 0);
                Assert.IsNotEmpty(op.TeamColorTrimPropertyName);
                Assert.IsNotEmpty(op.PassiveId);
                Assert.IsNotEmpty(op.PassiveName);
                Assert.IsNotEmpty(op.PassiveDescription);
                Assert.IsNotNull(op.TacticalAbility);
                Assert.IsNotEmpty(op.TacticalAbility.Id);
                Assert.IsNotEmpty(op.TacticalAbility.DisplayName);
                Assert.IsNotEmpty(op.TacticalAbility.Description);
                Assert.Greater(op.TacticalAbility.CooldownSeconds, 0f);

                Assert.IsTrue(passiveIds.Add(op.PassiveId), $"Duplicate PassiveId '{op.PassiveId}'.");
                Assert.IsTrue(abilityIds.Add(op.TacticalAbility.Id), $"Duplicate TacticalAbility.Id '{op.TacticalAbility.Id}'.");
                Assert.IsTrue(effectTypes.Add(op.TacticalAbility.EffectType), $"Duplicate TacticalEffectType '{op.TacticalAbility.EffectType}'.");
            }

            Assert.AreEqual(10, passiveIds.Count);
            Assert.AreEqual(10, abilityIds.Count);
            Assert.AreEqual(10, effectTypes.Count);
        }

        [Test]
        public void OperatorsJson_MatchesCreateDefaultFallbackExactly()
        {
            OperatorRegistry diskRegistry = OperatorRegistry.LoadFromFile(OperatorsCatalogDiskPath);
            OperatorRegistry defaultRegistry = OperatorRegistry.CreateDefault();

            Assert.AreEqual(defaultRegistry.Count, diskRegistry.Count);
            foreach (OperatorDefinition expected in defaultRegistry.GetAll())
            {
                Assert.IsTrue(diskRegistry.TryGet(expected.Id, out OperatorDefinition actual), $"Disk catalog missing '{expected.Id}'.");
                Assert.AreEqual(expected.DisplayName, actual.DisplayName);
                Assert.AreEqual(expected.Role, actual.Role);
                Assert.AreEqual(expected.UnlockLevel, actual.UnlockLevel);
                Assert.AreEqual(expected.BaseMaxHealth, actual.BaseMaxHealth, 0.001f);
                Assert.AreEqual(expected.BaseMaxArmor, actual.BaseMaxArmor, 0.001f);
                Assert.AreEqual(expected.MoveSpeedMultiplier, actual.MoveSpeedMultiplier, 0.001f);
                Assert.AreEqual(expected.ExplosiveDamageMultiplier, actual.ExplosiveDamageMultiplier, 0.001f);
                Assert.AreEqual(expected.PassiveId, actual.PassiveId);
                Assert.AreEqual(expected.TacticalAbility.Id, actual.TacticalAbility.Id);
                Assert.AreEqual(expected.TacticalAbility.EffectType, actual.TacticalAbility.EffectType);
                Assert.AreEqual(expected.TacticalAbility.CooldownSeconds, actual.TacticalAbility.CooldownSeconds, 0.001f);
                Assert.AreEqual(expected.PortraitPath, actual.PortraitPath);
                Assert.AreEqual(expected.ModelPrefabPath, actual.ModelPrefabPath);
                Assert.AreEqual(expected.TeamColorTrimMaterialSlot, actual.TeamColorTrimMaterialSlot);
                Assert.AreEqual(expected.IsDefaultEnemyFactionLook, actual.IsDefaultEnemyFactionLook);
                Assert.AreEqual(expected.IsStoryCharacter, actual.IsStoryCharacter);
            }
        }

        [Test]
        public void SpecialFactionAndStoryQueries_ReturnUrbanMercenaryAndSpecOpsCommander()
        {
            OperatorRegistry registry = OperatorRegistry.LoadFromFile(OperatorsCatalogDiskPath);

            OperatorDefinition defaultEnemy = registry.GetDefaultEnemyFactionOperator();
            Assert.IsNotNull(defaultEnemy);
            Assert.AreEqual("op_mercenary", defaultEnemy.Id);
            Assert.IsTrue(defaultEnemy.IsDefaultEnemyFactionLook);

            IReadOnlyList<OperatorDefinition> storyOps = registry.GetStoryOperators();
            Assert.AreEqual(1, storyOps.Count);
            Assert.AreEqual("op_commander", storyOps[0].Id);
            Assert.IsTrue(storyOps[0].IsStoryCharacter);
        }

        [Test]
        public void GetUnlockedAtLevel_FollowsExpandedProgressionCurve()
        {
            OperatorRegistry registry = OperatorRegistry.LoadFromFile(OperatorsCatalogDiskPath);

            Assert.AreEqual(2, registry.GetUnlockedAtLevel(1).Count);   // Vanguard, Pulse
            Assert.AreEqual(3, registry.GetUnlockedAtLevel(3).Count);   // + Phantom
            Assert.AreEqual(4, registry.GetUnlockedAtLevel(5).Count);   // + Aegis
            Assert.AreEqual(5, registry.GetUnlockedAtLevel(6).Count);   // + Urban Mercenary
            Assert.AreEqual(10, registry.GetUnlockedAtLevel(15).Count); // All 10
        }

        [Test]
        public void FromJson_SupportsTrimmedCatalogForDataDrivenScopeReduction()
        {
            const string trimmedJson = @"{
                ""schemaVersion"": 1,
                ""operators"": [
                    {
                        ""id"": ""op_vanguard"",
                        ""displayName"": ""Vanguard"",
                        ""role"": ""Assault / Entry"",
                        ""unlockLevel"": 1,
                        ""baseMaxHealth"": 100,
                        ""baseMaxArmor"": 25,
                        ""moveSpeedMultiplier"": 1.05,
                        ""explosiveDamageMultiplier"": 1.0,
                        ""passiveId"": ""passive_adrenaline_surge"",
                        ""passiveName"": ""Adrenaline Surge"",
                        ""passiveDescription"": ""Heal on kill."",
                        ""tacticalAbility"": {
                            ""id"": ""ability_overdrive_dash"",
                            ""displayName"": ""Overdrive Dash"",
                            ""cooldownSeconds"": 14.0,
                            ""durationSeconds"": 2.0,
                            ""effectType"": ""DirectionalDash"",
                            ""powerValue"": 6.5,
                            ""radiusMeters"": 0.0
                        },
                        ""portraitPath"": ""Assets/Art/Characters/ConceptArt/01_Vanguard_Assault_Concept.png"",
                        ""modelPrefabPath"": ""Operators/op_vanguard"",
                        ""teamColorTrimMaterialSlot"": 1
                    }
                ]
            }";

            OperatorRegistry trimmed = OperatorRegistry.FromJson(trimmedJson);
            Assert.AreEqual(1, trimmed.Count);
            Assert.IsTrue(trimmed.Contains("op_vanguard"));
            Assert.IsFalse(trimmed.Contains("op_commander"));
        }

        [Test]
        public void FromJson_RejectsMalformedJsonAndDuplicateIds()
        {
            Assert.Throws<FormatException>(() => OperatorRegistry.FromJson(""));
            Assert.Throws<FormatException>(() => OperatorRegistry.FromJson("{}"));

            const string duplicateIdJson = @"{
                ""operators"": [
                    {
                        ""id"": ""op_dup"",
                        ""displayName"": ""One"",
                        ""role"": ""Assault"",
                        ""passiveId"": ""p1"",
                        ""tacticalAbility"": { ""id"": ""a1"", ""displayName"": ""A1"", ""cooldownSeconds"": 10, ""durationSeconds"": 2, ""effectType"": ""DirectionalDash"" }
                    },
                    {
                        ""id"": ""op_dup"",
                        ""displayName"": ""Two"",
                        ""role"": ""Recon"",
                        ""passiveId"": ""p2"",
                        ""tacticalAbility"": { ""id"": ""a2"", ""displayName"": ""A2"", ""cooldownSeconds"": 10, ""durationSeconds"": 2, ""effectType"": ""SonarScan"" }
                    }
                ]
            }";

            Assert.Throws<ArgumentException>(() => OperatorRegistry.FromJson(duplicateIdJson));
        }
    }
}
