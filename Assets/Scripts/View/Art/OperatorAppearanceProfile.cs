using System;
using UnityEngine;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Grounded near-future (2046) deterministic appearance profile for an operator or bot instance.
    /// Pure value type with zero runtime allocations and strictly clamped silhouette bounds so
    /// competitive hitboxes remain fair across all generated variants.
    /// </summary>
    [Serializable]
    public readonly struct OperatorAppearanceProfile : IEquatable<OperatorAppearanceProfile>
    {
        public const string VanguardId = "op_vanguard";
        public const string PhantomId = "op_phantom";
        public const string AegisId = "op_aegis";
        public const string MarksmanId = "op_marksman";
        public const string ProxyId = "op_proxy";
        public const string PulseId = "op_pulse";
        public const string ArcticId = "op_arctic";
        public const string CommanderId = "op_commander";
        public const string BreacherId = "op_breacher";
        public const string InfiltratorId = "op_infiltrator";

        // Tight competitive bounds keep silhouette variety legible without altering hitbox fairness.
        public const float MinSilhouetteScale = 0.97f;
        public const float MaxSilhouetteScale = 1.03f;
        public const float MinShoulderWidthScale = 0.96f;
        public const float MaxShoulderWidthScale = 1.04f;
        public const float MinPostureTiltDegrees = -2.5f;
        public const float MaxPostureTiltDegrees = 2.5f;
        public const float MinWearAmount = 0.05f;
        public const float MaxWearAmount = 0.85f;
        public const float MinMetallic = 0.20f;
        public const float MaxMetallic = 0.90f;
        public const float MinSmoothness = 0.22f;
        public const float MaxSmoothness = 0.78f;

        public const int ShoulderVariantCount = 4;
        public const int BadgeVariantCount = 6;
        public const int HelmetTrimVariantCount = 3;

        /// <summary>Canonical list of all 10 supported operator appearance slots.</summary>
        public static readonly string[] AllOperatorIds =
        {
            VanguardId,
            PhantomId,
            AegisId,
            MarksmanId,
            ProxyId,
            PulseId,
            ArcticId,
            CommanderId,
            BreacherId,
            InfiltratorId
        };

        private readonly struct OperatorPaletteSeed
        {
            public readonly Color ChassisBase;
            public readonly Color VisorBase;
            public readonly Color IdentityAccent;
            public readonly float BaseMetallic;
            public readonly float BaseSmoothness;
            public readonly float BaseWear;

            public OperatorPaletteSeed(
                Color chassisBase,
                Color visorBase,
                Color identityAccent,
                float baseMetallic,
                float baseSmoothness,
                float baseWear)
            {
                ChassisBase = chassisBase;
                VisorBase = visorBase;
                IdentityAccent = identityAccent;
                BaseMetallic = baseMetallic;
                BaseSmoothness = baseSmoothness;
                BaseWear = baseWear;
            }
        }

        // Grounded 2046 tactical palette: muted ballistic polymers, gunmetal, ceramic grey,
        // oxidized olive, tundra slate, carbon composite, and desaturated metallic/optic accents.
        private static readonly OperatorPaletteSeed VanguardPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.22f, 0.25f, 0.29f, 1.0f),    // Tactical gunmetal slate
            visorBase: new Color(0.18f, 0.34f, 0.44f, 1.0f),      // Smoked steel-blue optic
            identityAccent: new Color(0.24f, 0.50f, 0.66f, 1.0f), // Muted cobalt anodized trim
            baseMetallic: 0.70f,
            baseSmoothness: 0.54f,
            baseWear: 0.34f);

        private static readonly OperatorPaletteSeed PhantomPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.15f, 0.16f, 0.19f, 1.0f),    // Low-reflectance carbon weave
            visorBase: new Color(0.28f, 0.22f, 0.36f, 1.0f),      // Polarized graphite-violet glass
            identityAccent: new Color(0.42f, 0.31f, 0.54f, 1.0f), // Desaturated tactical plum
            baseMetallic: 0.58f,
            baseSmoothness: 0.64f,
            baseWear: 0.24f);

        private static readonly OperatorPaletteSeed AegisPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.30f, 0.31f, 0.27f, 1.0f),    // Ballistic olive ceramic
            visorBase: new Color(0.40f, 0.33f, 0.20f, 1.0f),      // Gold-tinted ballistic shield visor
            identityAccent: new Color(0.68f, 0.49f, 0.22f, 1.0f), // Weathered brass-amber trim
            baseMetallic: 0.80f,
            baseSmoothness: 0.42f,
            baseWear: 0.46f);

        private static readonly OperatorPaletteSeed MarksmanPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.25f, 0.29f, 0.24f, 1.0f),    // Field drab composite
            visorBase: new Color(0.22f, 0.36f, 0.38f, 1.0f),      // Anti-glare rangefinder teal
            identityAccent: new Color(0.29f, 0.51f, 0.57f, 1.0f), // Muted slate-cyan marking
            baseMetallic: 0.50f,
            baseSmoothness: 0.44f,
            baseWear: 0.40f);

        private static readonly OperatorPaletteSeed ProxyPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.29f, 0.26f, 0.24f, 1.0f),    // Weathered urban taupe-steel
            visorBase: new Color(0.38f, 0.26f, 0.22f, 1.0f),      // Amber-smoke sensor array
            identityAccent: new Color(0.63f, 0.36f, 0.27f, 1.0f), // Oxidized copper-rust stripe
            baseMetallic: 0.66f,
            baseSmoothness: 0.46f,
            baseWear: 0.48f);

        private static readonly OperatorPaletteSeed PulsePalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.58f, 0.61f, 0.63f, 1.0f),    // Medical ceramic light grey
            visorBase: new Color(0.20f, 0.39f, 0.36f, 1.0f),      // Clean sea-glass optic
            identityAccent: new Color(0.25f, 0.56f, 0.49f, 1.0f), // Desaturated field-medic teal
            baseMetallic: 0.40f,
            baseSmoothness: 0.60f,
            baseWear: 0.22f);

        private static readonly OperatorPaletteSeed ArcticPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.62f, 0.67f, 0.71f, 1.0f),    // Alpine overcast polymer
            visorBase: new Color(0.24f, 0.37f, 0.45f, 1.0f),      // Polarized glacier lens
            identityAccent: new Color(0.32f, 0.54f, 0.64f, 1.0f), // Muted ice-steel stripe
            baseMetallic: 0.34f,
            baseSmoothness: 0.56f,
            baseWear: 0.30f);

        private static readonly OperatorPaletteSeed CommanderPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.19f, 0.22f, 0.28f, 1.0f),    // Dress-tactical navy charcoal
            visorBase: new Color(0.36f, 0.33f, 0.23f, 1.0f),      // Polarized bronze visor
            identityAccent: new Color(0.64f, 0.53f, 0.26f, 1.0f), // Brushed command-gold inlay
            baseMetallic: 0.78f,
            baseSmoothness: 0.58f,
            baseWear: 0.20f);

        private static readonly OperatorPaletteSeed BreacherPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.32f, 0.24f, 0.20f, 1.0f),    // Reinforced iron-oxide alloy
            visorBase: new Color(0.41f, 0.29f, 0.19f, 1.0f),      // Blast-shield amber tint
            identityAccent: new Color(0.67f, 0.39f, 0.20f, 1.0f), // Industrial burnt-ochre trim
            baseMetallic: 0.76f,
            baseSmoothness: 0.36f,
            baseWear: 0.56f);

        private static readonly OperatorPaletteSeed InfiltratorPalette = new OperatorPaletteSeed(
            chassisBase: new Color(0.14f, 0.19f, 0.22f, 1.0f),    // Maritime night slate
            visorBase: new Color(0.16f, 0.31f, 0.35f, 1.0f),      // Deep recon-cyan lens
            identityAccent: new Color(0.20f, 0.48f, 0.55f, 1.0f), // Subdued maritime teal
            baseMetallic: 0.62f,
            baseSmoothness: 0.66f,
            baseWear: 0.28f);

        public readonly string OperatorId;
        public readonly int Seed;
        public readonly bool IsFriendly;
        public readonly Color ChassisTint;
        public readonly Color VisorTint;
        public readonly Color IdentityAccent;
        public readonly Color TrimAccent;
        public readonly int ShoulderVariantIndex;
        public readonly int BadgeVariantIndex;
        public readonly int HelmetTrimVariantIndex;
        public readonly float SilhouetteScale;
        public readonly float ShoulderWidthScale;
        public readonly float PostureTiltDegrees;
        public readonly float WearAmount;
        public readonly float Metallic;
        public readonly float Smoothness;
        public readonly int VisualSignatureHash;

        public OperatorAppearanceProfile(
            string operatorId,
            int seed,
            bool isFriendly,
            Color chassisTint,
            Color visorTint,
            Color identityAccent,
            Color trimAccent,
            int shoulderVariantIndex,
            int badgeVariantIndex,
            int helmetTrimVariantIndex,
            float silhouetteScale,
            float shoulderWidthScale,
            float postureTiltDegrees,
            float wearAmount,
            float metallic,
            float smoothness,
            int visualSignatureHash)
        {
            OperatorId = operatorId;
            Seed = seed;
            IsFriendly = isFriendly;
            ChassisTint = chassisTint;
            VisorTint = visorTint;
            IdentityAccent = identityAccent;
            TrimAccent = trimAccent;
            ShoulderVariantIndex = shoulderVariantIndex;
            BadgeVariantIndex = badgeVariantIndex;
            HelmetTrimVariantIndex = helmetTrimVariantIndex;
            SilhouetteScale = silhouetteScale;
            ShoulderWidthScale = shoulderWidthScale;
            PostureTiltDegrees = postureTiltDegrees;
            WearAmount = wearAmount;
            Metallic = metallic;
            Smoothness = smoothness;
            VisualSignatureHash = visualSignatureHash;
        }

        /// <summary>
        /// Deterministically generates an operator appearance profile from an operator ID, integer seed,
        /// and team affiliation. Uses FNV-1a + SplitMix32 mixing so results are identical across runs,
        /// devices, and platforms (no UnityEngine.Random, System.Random, or DateTime).
        /// </summary>
        public static OperatorAppearanceProfile BuildForOperator(string operatorId, int seed, bool isFriendly)
        {
            string canonicalId = GetCanonicalOperatorId(operatorId);
            OperatorPaletteSeed palette = GetPaletteSeed(canonicalId);

            uint state = ComputeDeterministicStringHash(canonicalId);
            state ^= Mix32(unchecked((uint)seed));
            state = Mix32(state ^ (isFriendly ? 0xA5A51F3Du : 0x5A5AE0C3u));

            // Derive independent deterministic channels via SplitMix32 progression.
            float chassisValueJitter = NextRange(ref state, -0.055f, 0.055f);
            float chassisWarmthJitter = NextRange(ref state, -0.028f, 0.028f);
            float visorHueShift = NextRange(ref state, -0.045f, 0.045f);
            float visorValueJitter = NextRange(ref state, -0.050f, 0.060f);
            float accentHueShift = NextRange(ref state, -0.035f, 0.035f);
            float accentSatScale = NextRange(ref state, 0.80f, 1.05f);

            int shoulderVariant = NextInt(ref state, ShoulderVariantCount);
            int badgeVariant = NextInt(ref state, BadgeVariantCount);
            int helmetTrimVariant = NextInt(ref state, HelmetTrimVariantCount);

            float silhouetteScale = Mathf.Clamp(
                NextRange(ref state, MinSilhouetteScale, MaxSilhouetteScale),
                MinSilhouetteScale,
                MaxSilhouetteScale);

            float shoulderWidthScale = Mathf.Clamp(
                NextRange(ref state, MinShoulderWidthScale, MaxShoulderWidthScale),
                MinShoulderWidthScale,
                MaxShoulderWidthScale);

            float postureTilt = Mathf.Clamp(
                NextRange(ref state, MinPostureTiltDegrees, MaxPostureTiltDegrees),
                MinPostureTiltDegrees,
                MaxPostureTiltDegrees);

            float wearAmount = Mathf.Clamp(
                palette.BaseWear + NextRange(ref state, -0.18f, 0.24f),
                MinWearAmount,
                MaxWearAmount);

            float metallic = Mathf.Clamp(
                palette.BaseMetallic + NextRange(ref state, -0.10f, 0.10f),
                MinMetallic,
                MaxMetallic);

            float smoothness = Mathf.Clamp(
                palette.BaseSmoothness + NextRange(ref state, -0.11f, 0.11f),
                MinSmoothness,
                MaxSmoothness);

            // Grounded chassis & visor variations (no neon saturation spikes).
            Color chassisTint = ApplyGroundedChassisShift(palette.ChassisBase, chassisValueJitter, chassisWarmthJitter);
            Color visorTint = ApplyGroundedColorShift(palette.VisorBase, visorHueShift, 0.96f, visorValueJitter, maxSaturation: 0.62f, minVal: 0.16f, maxVal: 0.54f);
            Color identityAccent = ApplyGroundedColorShift(palette.IdentityAccent, accentHueShift, accentSatScale, 0.0f, maxSaturation: 0.68f, minVal: 0.26f, maxVal: 0.72f);

            // Keep team readability unmistakable while retaining subtle per-operator/seed nuance.
            Color teamTrim = TeamColorTrimApplier.GetTeamTrimColor(isFriendly);
            Color trimAccent = Color.Lerp(identityAccent, teamTrim, 0.72f);
            trimAccent.a = 1.0f;

            int signatureHash = ComputeSignatureHash(
                canonicalId,
                isFriendly,
                chassisTint,
                visorTint,
                trimAccent,
                shoulderVariant,
                badgeVariant,
                helmetTrimVariant,
                silhouetteScale,
                shoulderWidthScale,
                postureTilt,
                wearAmount,
                metallic,
                smoothness);

            return new OperatorAppearanceProfile(
                canonicalId,
                seed,
                isFriendly,
                chassisTint,
                visorTint,
                identityAccent,
                trimAccent,
                shoulderVariant,
                badgeVariant,
                helmetTrimVariant,
                silhouetteScale,
                shoulderWidthScale,
                postureTilt,
                wearAmount,
                metallic,
                smoothness,
                signatureHash);
        }

        /// <summary>
        /// Normalizes incoming operator IDs (case-insensitive, maps legacy op_mercenary alias to op_proxy).
        /// </summary>
        public static string GetCanonicalOperatorId(string operatorId)
        {
            if (string.IsNullOrWhiteSpace(operatorId))
            {
                return VanguardId;
            }

            string normalized = operatorId.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case VanguardId: return VanguardId;
                case PhantomId: return PhantomId;
                case AegisId: return AegisId;
                case MarksmanId: return MarksmanId;
                case ProxyId:
                case "op_mercenary":
                    return ProxyId;
                case PulseId: return PulseId;
                case ArcticId: return ArcticId;
                case CommanderId: return CommanderId;
                case BreacherId: return BreacherId;
                case InfiltratorId: return InfiltratorId;
                default: return VanguardId;
            }
        }

        /// <summary>Computes ITU-R BT.709 relative luminance for palette readability audits.</summary>
        public static float GetLuminance(Color color)
        {
            return 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
        }

        /// <summary>Returns true when all posture/scale/surface values sit within competitive bounds.</summary>
        public bool IsWithinCompetitiveBounds()
        {
            return SilhouetteScale >= MinSilhouetteScale && SilhouetteScale <= MaxSilhouetteScale
                && ShoulderWidthScale >= MinShoulderWidthScale && ShoulderWidthScale <= MaxShoulderWidthScale
                && PostureTiltDegrees >= MinPostureTiltDegrees && PostureTiltDegrees <= MaxPostureTiltDegrees
                && WearAmount >= MinWearAmount && WearAmount <= MaxWearAmount
                && Metallic >= MinMetallic && Metallic <= MaxMetallic
                && Smoothness >= MinSmoothness && Smoothness <= MaxSmoothness
                && ShoulderVariantIndex >= 0 && ShoulderVariantIndex < ShoulderVariantCount
                && BadgeVariantIndex >= 0 && BadgeVariantIndex < BadgeVariantCount
                && HelmetTrimVariantIndex >= 0 && HelmetTrimVariantIndex < HelmetTrimVariantCount;
        }

        public bool Equals(OperatorAppearanceProfile other)
        {
            return VisualSignatureHash == other.VisualSignatureHash
                && Seed == other.Seed
                && IsFriendly == other.IsFriendly
                && string.Equals(OperatorId, other.OperatorId, StringComparison.Ordinal)
                && ShoulderVariantIndex == other.ShoulderVariantIndex
                && BadgeVariantIndex == other.BadgeVariantIndex
                && HelmetTrimVariantIndex == other.HelmetTrimVariantIndex
                && ChassisTint.Equals(other.ChassisTint)
                && VisorTint.Equals(other.VisorTint)
                && IdentityAccent.Equals(other.IdentityAccent)
                && TrimAccent.Equals(other.TrimAccent)
                && SilhouetteScale.Equals(other.SilhouetteScale)
                && ShoulderWidthScale.Equals(other.ShoulderWidthScale)
                && PostureTiltDegrees.Equals(other.PostureTiltDegrees)
                && WearAmount.Equals(other.WearAmount)
                && Metallic.Equals(other.Metallic)
                && Smoothness.Equals(other.Smoothness);
        }

        public override bool Equals(object obj)
        {
            return obj is OperatorAppearanceProfile other && Equals(other);
        }

        public override int GetHashCode()
        {
            return VisualSignatureHash;
        }

        public static bool operator ==(OperatorAppearanceProfile left, OperatorAppearanceProfile right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(OperatorAppearanceProfile left, OperatorAppearanceProfile right)
        {
            return !left.Equals(right);
        }

        private static OperatorPaletteSeed GetPaletteSeed(string canonicalId)
        {
            switch (canonicalId)
            {
                case PhantomId: return PhantomPalette;
                case AegisId: return AegisPalette;
                case MarksmanId: return MarksmanPalette;
                case ProxyId: return ProxyPalette;
                case PulseId: return PulsePalette;
                case ArcticId: return ArcticPalette;
                case CommanderId: return CommanderPalette;
                case BreacherId: return BreacherPalette;
                case InfiltratorId: return InfiltratorPalette;
                case VanguardId:
                default:
                    return VanguardPalette;
            }
        }

        private static Color ApplyGroundedChassisShift(Color baseColor, float valueJitter, float warmthJitter)
        {
            float r = Mathf.Clamp(baseColor.r + valueJitter + warmthJitter, 0.08f, 0.78f);
            float g = Mathf.Clamp(baseColor.g + valueJitter, 0.08f, 0.78f);
            float b = Mathf.Clamp(baseColor.b + valueJitter - warmthJitter, 0.08f, 0.78f);
            Color shifted = new Color(r, g, b, 1.0f);
            Color.RGBToHSV(shifted, out float h, out float s, out float v);
            if (s > 0.40f)
            {
                shifted = Color.HSVToRGB(h, 0.40f, v);
                shifted.a = 1.0f;
            }
            return shifted;
        }

        private static Color ApplyGroundedColorShift(
            Color baseColor,
            float hueShift,
            float saturationScale,
            float valueJitter,
            float maxSaturation,
            float minVal,
            float maxVal)
        {
            Color.RGBToHSV(baseColor, out float h, out float s, out float v);
            h = Mathf.Repeat(h + hueShift, 1.0f);
            s = Mathf.Clamp(s * saturationScale, 0.08f, maxSaturation);
            v = Mathf.Clamp(v + valueJitter, minVal, maxVal);
            Color shifted = Color.HSVToRGB(h, s, v);
            shifted.a = 1.0f;
            return shifted;
        }

        // FNV-1a 32-bit string hash (platform- and process-independent).
        private static uint ComputeDeterministicStringHash(string value)
        {
            const uint FnvOffset = 2166136261u;
            const uint FnvPrime = 16777619u;

            uint hash = FnvOffset;
            if (!string.IsNullOrEmpty(value))
            {
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= FnvPrime;
                }
            }

            return hash;
        }

        // Murmur3 / SplitMix-style 32-bit avalanche mixer.
        private static uint Mix32(uint x)
        {
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            x ^= x >> 16;
            return x;
        }

        private static float NextUnit(ref uint state)
        {
            state = unchecked(state + 0x9E3779B9u);
            uint mixed = Mix32(state);
            return (mixed & 0x00FFFFFFu) / 16777216.0f;
        }

        private static float NextRange(ref uint state, float minInclusive, float maxInclusive)
        {
            return minInclusive + (maxInclusive - minInclusive) * NextUnit(ref state);
        }

        private static int NextInt(ref uint state, int count)
        {
            if (count <= 1)
            {
                return 0;
            }

            state = unchecked(state + 0x9E3779B9u);
            uint mixed = Mix32(state);
            return (int)(mixed % (uint)count);
        }

        private static int ComputeSignatureHash(
            string operatorId,
            bool isFriendly,
            Color chassisTint,
            Color visorTint,
            Color trimAccent,
            int shoulderVariant,
            int badgeVariant,
            int helmetTrimVariant,
            float silhouetteScale,
            float shoulderWidthScale,
            float postureTilt,
            float wearAmount,
            float metallic,
            float smoothness)
        {
            uint h = ComputeDeterministicStringHash(operatorId);
            h = Mix32(h ^ (isFriendly ? 1u : 2u));
            h = Mix32(h ^ PackColor24(chassisTint));
            h = Mix32(h ^ PackColor24(visorTint));
            h = Mix32(h ^ PackColor24(trimAccent));
            h = Mix32(h ^ (uint)(shoulderVariant | (badgeVariant << 4) | (helmetTrimVariant << 8)));
            h = Mix32(h ^ Quantize(silhouetteScale, 10000f));
            h = Mix32(h ^ Quantize(shoulderWidthScale, 10000f));
            h = Mix32(h ^ Quantize(postureTilt + 10f, 1000f));
            h = Mix32(h ^ Quantize(wearAmount, 10000f));
            h = Mix32(h ^ Quantize(metallic, 10000f));
            h = Mix32(h ^ Quantize(smoothness, 10000f));
            return unchecked((int)h);
        }

        private static uint PackColor24(Color c)
        {
            uint r = (uint)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f);
            uint g = (uint)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f);
            uint b = (uint)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f);
            return (r << 16) | (g << 8) | b;
        }

        private static uint Quantize(float value, float scale)
        {
            return unchecked((uint)Mathf.RoundToInt(value * scale));
        }
    }
}
