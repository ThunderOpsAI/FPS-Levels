using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.Tests.Editor.Art
{
    [TestFixture]
    public class OperatorAppearanceTests
    {
        private readonly List<Object> m_CreatedObjects = new List<Object>();
        private GameObject m_TempRoot;
        private MeshRenderer m_TempRenderer;
        private Material m_SharedMaterial;

        [SetUp]
        public void SetUp()
        {
            m_TempRoot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            m_TempRoot.name = "TempOperatorAppearanceTarget";
            m_CreatedObjects.Add(m_TempRoot);

            m_TempRenderer = m_TempRoot.GetComponent<MeshRenderer>();
            Shader shader = TacticalShaderIds.FindUrpLitShader();
            Assert.IsNotNull(shader, "Expected URP Lit shader to be available.");

            m_SharedMaterial = new Material(shader)
            {
                name = "TempSharedOperatorMaterial"
            };
            m_CreatedObjects.Add(m_SharedMaterial);

            m_TempRenderer.sharedMaterial = m_SharedMaterial;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = m_CreatedObjects.Count - 1; i >= 0; i--)
            {
                Object obj = m_CreatedObjects[i];
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }

            m_CreatedObjects.Clear();
            m_TempRoot = null;
            m_TempRenderer = null;
            m_SharedMaterial = null;
        }

        [Test]
        public void BuildForOperator_IsDeterministicAcrossIdenticalSeeds()
        {
            int[] seeds = { 0, 17, 1024, -42, 99999 };

            foreach (string operatorId in OperatorAppearanceProfile.AllOperatorIds)
            {
                foreach (int seed in seeds)
                {
                    OperatorAppearanceProfile friendlyA = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly: true);
                    OperatorAppearanceProfile friendlyB = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly: true);
                    Assert.AreEqual(friendlyA, friendlyB, $"Expected identical friendly profiles for {operatorId} seed {seed}.");
                    Assert.AreEqual(friendlyA.VisualSignatureHash, friendlyB.VisualSignatureHash);

                    OperatorAppearanceProfile hostileA = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly: false);
                    OperatorAppearanceProfile hostileB = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly: false);
                    Assert.AreEqual(hostileA, hostileB, $"Expected identical hostile profiles for {operatorId} seed {seed}.");
                    Assert.AreNotEqual(friendlyA.TrimAccent, hostileA.TrimAccent, $"Friendly and hostile trims should differ for {operatorId}.");
                }
            }
        }

        [Test]
        public void BuildForOperator_CoversAllTenOperatorSlots()
        {
            string[] expectedIds =
            {
                "op_vanguard",
                "op_phantom",
                "op_aegis",
                "op_marksman",
                "op_proxy",
                "op_pulse",
                "op_arctic",
                "op_commander",
                "op_breacher",
                "op_infiltrator"
            };

            Assert.AreEqual(10, OperatorAppearanceProfile.AllOperatorIds.Length);
            var uniqueHashes = new HashSet<int>();

            foreach (string id in expectedIds)
            {
                Assert.AreEqual(id, OperatorAppearanceProfile.GetCanonicalOperatorId(id));
                OperatorAppearanceProfile profile = OperatorAppearanceProfile.BuildForOperator(id, 42, isFriendly: true);
                Assert.AreEqual(id, profile.OperatorId);
                Assert.IsTrue(profile.IsWithinCompetitiveBounds(), $"Operator {id} produced out-of-bounds profile.");
                uniqueHashes.Add(profile.VisualSignatureHash);
            }

            Assert.AreEqual(10, uniqueHashes.Count, "All 10 operator slots should produce distinct appearance signatures.");
            Assert.AreEqual("op_proxy", OperatorAppearanceProfile.GetCanonicalOperatorId("op_mercenary"),
                "Legacy op_mercenary alias should normalize cleanly to op_proxy.");
        }

        [Test]
        public void BuildForOperator_GeneratesHighUniquenessAcross250BotSeeds()
        {
            const int seedsPerOperator = 25;
            int totalGenerated = 0;
            var signatures = new HashSet<int>();

            foreach (string operatorId in OperatorAppearanceProfile.AllOperatorIds)
            {
                for (int seed = 1; seed <= seedsPerOperator; seed++)
                {
                    bool isFriendly = (seed % 2) == 0;
                    OperatorAppearanceProfile profile = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly);
                    signatures.Add(profile.VisualSignatureHash);
                    totalGenerated++;
                }
            }

            Assert.GreaterOrEqual(totalGenerated, 200);
            float uniqueRatio = signatures.Count / (float)totalGenerated;
            Assert.GreaterOrEqual(uniqueRatio, 0.98f,
                $"Expected >=98% uniqueness across {totalGenerated} bot seeds, got {signatures.Count}/{totalGenerated} ({uniqueRatio:P1}).");
        }

        [Test]
        public void BuildForOperator_ClampsCompetitiveSilhouetteBounds()
        {
            int[] extremeSeeds = { int.MinValue, -999999, -1, 0, 1, 777, 12345678, int.MaxValue };

            foreach (string operatorId in OperatorAppearanceProfile.AllOperatorIds)
            {
                foreach (int seed in extremeSeeds)
                {
                    OperatorAppearanceProfile profile = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly: (seed & 1) == 0);

                    Assert.IsTrue(profile.IsWithinCompetitiveBounds(),
                        $"Bounds violation for {operatorId} seed {seed}.");
                    Assert.GreaterOrEqual(profile.SilhouetteScale, OperatorAppearanceProfile.MinSilhouetteScale);
                    Assert.LessOrEqual(profile.SilhouetteScale, OperatorAppearanceProfile.MaxSilhouetteScale);
                    Assert.GreaterOrEqual(profile.ShoulderWidthScale, OperatorAppearanceProfile.MinShoulderWidthScale);
                    Assert.LessOrEqual(profile.ShoulderWidthScale, OperatorAppearanceProfile.MaxShoulderWidthScale);
                    Assert.GreaterOrEqual(profile.PostureTiltDegrees, OperatorAppearanceProfile.MinPostureTiltDegrees);
                    Assert.LessOrEqual(profile.PostureTiltDegrees, OperatorAppearanceProfile.MaxPostureTiltDegrees);
                }
            }
        }

        [Test]
        public void BuildForOperator_UsesGroundedNearFuturePalettes()
        {
            foreach (string operatorId in OperatorAppearanceProfile.AllOperatorIds)
            {
                for (int seed = 0; seed < 20; seed++)
                {
                    OperatorAppearanceProfile profile = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly: seed < 10);

                    AssertGroundedColor(profile.ChassisTint, operatorId, "ChassisTint", minLum: 0.08f, maxLum: 0.80f, maxSat: 0.45f);
                    AssertGroundedColor(profile.VisorTint, operatorId, "VisorTint", minLum: 0.10f, maxLum: 0.60f, maxSat: 0.65f);
                    AssertGroundedColor(profile.IdentityAccent, operatorId, "IdentityAccent", minLum: 0.16f, maxLum: 0.72f, maxSat: 0.72f);
                    AssertGroundedColor(profile.TrimAccent, operatorId, "TrimAccent", minLum: 0.18f, maxLum: 0.78f, maxSat: 0.88f);
                }
            }
        }

        [Test]
        public void ApplyToHierarchy_UsesMaterialPropertyBlockWithoutCloningMaterials()
        {
            Material originalMat = m_TempRenderer.sharedMaterial;
            int originalInstanceId = originalMat.GetInstanceID();

            OperatorAppearanceApplier applier = m_TempRoot.AddComponent<OperatorAppearanceApplier>();
            OperatorAppearanceProfile friendly = OperatorAppearanceProfile.BuildForOperator("op_vanguard", 101, isFriendly: true);

            int updated = applier.ApplyProfile(in friendly);
            Assert.AreEqual(1, updated);
            Assert.IsTrue(applier.HasProfile);
            Assert.AreSame(originalMat, m_TempRenderer.sharedMaterial, "Applier must not clone sharedMaterial.");
            Assert.AreEqual(originalInstanceId, m_TempRenderer.sharedMaterial.GetInstanceID());

            var readBlock = new MaterialPropertyBlock();
            m_TempRenderer.GetPropertyBlock(readBlock, 0);

            Color expectedFriendlyTrim = OperatorAppearanceApplier.ResolveReadableTrimColor(in friendly, applier.TeamReadabilityStrength);
            AssertColorsClose(expectedFriendlyTrim, readBlock.GetColor(TacticalShaderIds.TeamAccent), 0.005f, "Friendly _TeamAccent");
            AssertColorsClose(friendly.VisorTint, readBlock.GetColor(OperatorAppearanceApplier.VisorTintPropertyId), 0.005f, "_VisorTint");
            Assert.AreEqual(friendly.WearAmount, readBlock.GetFloat(OperatorAppearanceApplier.WearAmountPropertyId), 0.001f);

            // Switch to hostile and confirm MaterialPropertyBlock updates cleanly while keeping same sharedMaterial.
            OperatorAppearanceProfile hostile = OperatorAppearanceProfile.BuildForOperator("op_breacher", 202, isFriendly: false);
            int updatedHostile = OperatorAppearanceApplier.ApplyToHierarchy(m_TempRoot, in hostile);
            Assert.AreEqual(1, updatedHostile);
            Assert.AreSame(originalMat, m_TempRenderer.sharedMaterial, "Hostile apply must not clone sharedMaterial.");

            m_TempRenderer.GetPropertyBlock(readBlock, 0);
            Color expectedHostileTrim = OperatorAppearanceApplier.ResolveReadableTrimColor(in hostile);
            AssertColorsClose(expectedHostileTrim, readBlock.GetColor(TacticalShaderIds.TeamAccent), 0.005f, "Hostile _TeamAccent");

            // Verify TeamColorTrimApplier clamps out-of-range slot indices safely.
            int clampedSlot = TeamColorTrimApplier.ApplyToRenderer(
                m_TempRenderer,
                TeamColorTrimApplier.GetTeamTrimColor(isFriendly: false),
                materialSlotIndex: 99);
            Assert.AreEqual(0, clampedSlot);
            Assert.AreSame(originalMat, m_TempRenderer.sharedMaterial);

            int cleared = OperatorAppearanceApplier.ClearFromHierarchy(m_TempRoot);
            Assert.AreEqual(1, cleared);
        }

        private static void AssertGroundedColor(
            Color color,
            string operatorId,
            string label,
            float minLum,
            float maxLum,
            float maxSat)
        {
            Assert.IsFalse(float.IsNaN(color.r) || float.IsNaN(color.g) || float.IsNaN(color.b), $"{operatorId}.{label} contains NaN.");
            Assert.AreEqual(1.0f, color.a, 0.0001f, $"{operatorId}.{label} alpha must be 1.0.");

            float lum = OperatorAppearanceProfile.GetLuminance(color);
            Assert.GreaterOrEqual(lum, minLum, $"{operatorId}.{label} luminance too dark: {lum:F3}");
            Assert.LessOrEqual(lum, maxLum, $"{operatorId}.{label} luminance too bright: {lum:F3}");

            Color.RGBToHSV(color, out _, out float sat, out _);
            Assert.LessOrEqual(sat, maxSat, $"{operatorId}.{label} saturation too neon: {sat:F3}");
        }

        private static void AssertColorsClose(Color expected, Color actual, float tolerance, string label)
        {
            Assert.AreEqual(expected.r, actual.r, tolerance, $"{label}.r mismatch");
            Assert.AreEqual(expected.g, actual.g, tolerance, $"{label}.g mismatch");
            Assert.AreEqual(expected.b, actual.b, tolerance, $"{label}.b mismatch");
        }
    }
}
