using System;
using UnityEngine;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Generates procedural 256x256 tactical textures for URP weapons, shields, and operator camo.
    /// Owns created Texture2D instances and destroys them deterministically on Dispose().
    /// </summary>
    public sealed class ProceduralTacticalTextures : IDisposable
    {
        public const int DefaultResolution = 256;
        public const int MinResolution = 32;
        public const int MaxResolution = 1024;

        public Texture2D HexGridTexture { get; private set; }
        public Texture2D BrushedGunmetalNormalMap { get; private set; }
        public Texture2D BrushedGunmetalSmoothnessMap { get; private set; }
        public Texture2D CircuitCamoTexture { get; private set; }
        public Texture2D LadderRungGripTexture { get; private set; }
        public Texture2D VaultBarricadeChevronTexture { get; private set; }
        public Texture2D HazardStripeTexture { get; private set; }
        public bool IsDisposed { get; private set; }

        public ProceduralTacticalTextures(int seed = 2026)
        {
            HexGridTexture = GenerateHexGridTexture(DefaultResolution);
            BrushedGunmetalNormalMap = GenerateBrushedGunmetalNormalMap(DefaultResolution, seed);
            BrushedGunmetalSmoothnessMap = GenerateBrushedGunmetalSmoothnessMap(DefaultResolution, seed);
            CircuitCamoTexture = GenerateCircuitCamoTexture(DefaultResolution, seed);
            LadderRungGripTexture = GenerateLadderRungGripTexture(DefaultResolution);
            VaultBarricadeChevronTexture = GenerateVaultBarricadeChevronTexture(DefaultResolution, seed);
            HazardStripeTexture = GenerateHazardStripeTexture(DefaultResolution);
        }

        public static int ClampResolution(int size)
        {
            return Mathf.Clamp(size, MinResolution, MaxResolution);
        }

        public static Texture2D GenerateHexGridTexture(int size = DefaultResolution)
        {
            int resolution = ClampResolution(size);
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: true)
            {
                name = "Proc_TacticalHexGrid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            const float cellsX = 6.0f;
            const float sqrt3 = 1.7320508f;

            for (int y = 0; y < resolution; y++)
            {
                float v = (float)y / resolution;
                for (int x = 0; x < resolution; x++)
                {
                    float u = (float)x / resolution;

                    float px = u * cellsX;
                    float py = v * cellsX * sqrt3;

                    float rx = 1.0f;
                    float ry = sqrt3;
                    float hx = rx * 0.5f;
                    float hy = ry * 0.5f;

                    float ax = PositiveMod(px, rx) - hx;
                    float ay = PositiveMod(py, ry) - hy;

                    float bx = PositiveMod(px - hx, rx) - hx;
                    float by = PositiveMod(py - hy, ry) - hy;

                    float gx, gy;
                    if (ax * ax + ay * ay < bx * bx + by * by)
                    {
                        gx = ax;
                        gy = ay;
                    }
                    else
                    {
                        gx = bx;
                        gy = by;
                    }

                    float d1 = Mathf.Abs(gx);
                    float d2 = Mathf.Abs(gx * 0.5f + gy * (sqrt3 * 0.5f));
                    float d3 = Mathf.Abs(gx * 0.5f - gy * (sqrt3 * 0.5f));
                    float hexDist = Mathf.Max(d1, Mathf.Max(d2, d3));

                    // Bright cell interior (~0.85), crisp dark hex border (~0.08) so 1-texHex reads as glowing grid
                    float edge = SmoothStep(0.41f, 0.48f, hexDist);
                    float centerShade = Mathf.Clamp01(1.0f - hexDist * 0.35f);
                    float value = Mathf.Lerp(centerShade, 0.06f, edge);

                    byte c = (byte)Mathf.RoundToInt(value * 255f);
                    byte edgeByte = (byte)Mathf.RoundToInt(edge * 255f);
                    pixels[y * resolution + x] = new Color32(c, edgeByte, c, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public static Texture2D GenerateBrushedGunmetalNormalMap(int size = DefaultResolution, int seed = 2026)
        {
            int resolution = ClampResolution(size);
            float[] heights = BuildBrushedMetalHeightField(resolution, seed);

            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: true)
            {
                name = "Proc_BrushedGunmetalNormal",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            const float strength = 2.4f;

            for (int y = 0; y < resolution; y++)
            {
                int ym = (y - 1 + resolution) % resolution;
                int yp = (y + 1) % resolution;

                for (int x = 0; x < resolution; x++)
                {
                    int xm = (x - 1 + resolution) % resolution;
                    int xp = (x + 1) % resolution;

                    float dX = (heights[y * resolution + xp] - heights[y * resolution + xm]) * strength;
                    float dY = (heights[yp * resolution + x] - heights[ym * resolution + x]) * strength;

                    Vector3 n = new Vector3(-dX, -dY, 1.0f).normalized;
                    byte r = (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f);
                    byte g = (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f);
                    byte b = (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f);

                    pixels[y * resolution + x] = new Color32(r, g, b, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public static Texture2D GenerateBrushedGunmetalSmoothnessMap(int size = DefaultResolution, int seed = 2026)
        {
            int resolution = ClampResolution(size);
            float[] heights = BuildBrushedMetalHeightField(resolution, seed);

            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: true)
            {
                name = "Proc_BrushedGunmetalSmoothness",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            for (int i = 0; i < pixels.Length; i++)
            {
                float smooth = Mathf.Clamp01(0.45f + heights[i] * 0.45f);
                byte val = (byte)Mathf.RoundToInt(smooth * 255f);
                pixels[i] = new Color32(val, val, val, val);
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public static Texture2D GenerateCircuitCamoTexture(int size = DefaultResolution, int seed = 2026)
        {
            int resolution = ClampResolution(size);
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: true)
            {
                name = "Proc_TacticalCircuitCamo",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            const int grid = 16;
            int cellSize = Mathf.Max(1, resolution / grid);

            for (int y = 0; y < resolution; y++)
            {
                int cy = y / cellSize;
                int ly = y % cellSize;
                for (int x = 0; x < resolution; x++)
                {
                    int cx = x / cellSize;
                    int lx = x % cellSize;

                    uint cellHash = Hash2D(cx, cy, seed);
                    bool hasHTrace = (cellHash & 1u) != 0u && Mathf.Abs(ly - cellSize / 2) <= 1;
                    bool hasVTrace = (cellHash & 2u) != 0u && Mathf.Abs(lx - cellSize / 2) <= 1;
                    bool hasNode = (cellHash & 4u) != 0u &&
                                   (lx - cellSize / 2) * (lx - cellSize / 2) +
                                   (ly - cellSize / 2) * (ly - cellSize / 2) <= 9;

                    float circuit = (hasHTrace || hasVTrace || hasNode) ? 1.0f : 0.0f;
                    bool isPanelBorder = lx == 0 || ly == 0;
                    float panelShade = isPanelBorder ? 0.12f : (((cellHash >> 3) & 3u) / 3.0f);

                    // Heat-vent louver bands along lower-third of UV space
                    bool inVentZone = y >= resolution / 8 && y <= (resolution * 3) / 8;
                    bool isVentSlot = inVentZone && ((y % 8) < 3) && ((x % 32) > 4) && ((x % 32) < 28);
                    float ventMask = isVentSlot ? 1.0f : 0.0f;

                    byte r = (byte)Mathf.RoundToInt(circuit * 255f);
                    byte g = (byte)Mathf.RoundToInt(panelShade * 255f);
                    byte b = (byte)Mathf.RoundToInt(ventMask * 255f);
                    pixels[y * resolution + x] = new Color32(r, g, b, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public static Texture2D GenerateLadderRungGripTexture(int size = DefaultResolution)
        {
            int resolution = ClampResolution(size);
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: false)
            {
                name = "Proc_LadderRungGrip",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            var steelDark = new Color32(28, 34, 42, 255);
            var railEdge = new Color32(72, 84, 98, 255);
            var railGroove = new Color32(16, 20, 26, 255);
            var safetyYellow = new Color32(244, 186, 8, 255);
            var rungWearHighlight = new Color32(255, 224, 112, 255);
            var rungUnderShadow = new Color32(158, 116, 12, 255);
            var cyanGrip = new Color32(24, 220, 244, 255);

            const float rungBands = 4.0f;

            for (int y = 0; y < resolution; y++)
            {
                float v = (float)y / resolution;
                float bandV = PositiveMod(v * rungBands, 1.0f);
                bool inRung = bandV >= 0.28f && bandV <= 0.72f;
                bool isRungTopWear = inRung && bandV > 0.67f;
                bool isRungBottomShadow = inRung && bandV < 0.33f;
                bool isRungBorder = isRungTopWear || isRungBottomShadow;

                for (int x = 0; x < resolution; x++)
                {
                    float u = (float)x / resolution;
                    bool isSideRail = u < 0.12f || u > 0.88f;

                    if (isSideRail)
                    {
                        if (u < 0.035f || u > 0.965f)
                        {
                            pixels[y * resolution + x] = railEdge;
                        }
                        else if (u > 0.095f && u < 0.12f || u < 0.905f && u > 0.88f)
                        {
                            pixels[y * resolution + x] = railGroove;
                        }
                        else
                        {
                            pixels[y * resolution + x] = steelDark;
                        }
                        continue;
                    }

                    if (!inRung)
                    {
                        pixels[y * resolution + x] = steelDark;
                        continue;
                    }

                    // Center knurled cyan grip zone inside safety-yellow rung
                    bool inCyanZone = u >= 0.28f && u <= 0.72f && !isRungBorder;
                    bool knurlCheck = ((x / 4) + (y / 4)) % 2 == 0;
                    if (inCyanZone && knurlCheck)
                    {
                        pixels[y * resolution + x] = cyanGrip;
                    }
                    else if (isRungTopWear)
                    {
                        pixels[y * resolution + x] = rungWearHighlight;
                    }
                    else if (isRungBottomShadow)
                    {
                        pixels[y * resolution + x] = rungUnderShadow;
                    }
                    else
                    {
                        pixels[y * resolution + x] = safetyYellow;
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public static Texture2D GenerateVaultBarricadeChevronTexture(int size = DefaultResolution, int seed = 2026)
        {
            int resolution = ClampResolution(size);
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: false)
            {
                name = "Proc_VaultBarricadeChevron",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            var chevronGold = new Color32(236, 160, 38, 255);
            var chevronDark = new Color32(24, 28, 34, 255);
            var wearHighlight = new Color32(138, 150, 166, 255);

            for (int y = 0; y < resolution; y++)
            {
                float v = (float)y / resolution;
                bool inTopTrim = v >= 0.74f && v <= 0.94f;
                bool isSeam = Mathf.Abs(v - 0.72f) < 0.015f || Mathf.Abs(v - 0.35f) < 0.012f;
                bool isEdgeWearBand = Mathf.Abs(v - 0.695f) < 0.010f || v > 0.955f;
                float baseGrime = 1.0f - SmoothStep(0.0f, 0.28f, 0.28f - v) * 0.24f;

                for (int x = 0; x < resolution; x++)
                {
                    float u = (float)x / resolution;
                    bool isVerticalSeam = Mathf.Abs(PositiveMod(u * 2.0f, 1.0f) - 0.5f) < 0.012f;

                    if (inTopTrim)
                    {
                        // Symmetric tactical chevron pattern pointing upward for mantle/vault readability
                        float tri = Mathf.Abs(PositiveMod(u * 6.0f, 1.0f) - 0.5f) * 2.0f;
                        float chevronCoord = PositiveMod((v - 0.74f) * 10.0f - tri * 0.85f, 1.0f);
                        pixels[y * resolution + x] = chevronCoord < 0.5f ? chevronGold : chevronDark;
                        continue;
                    }

                    uint h = Hash2D(x / 2, y / 2, seed + 91);
                    float grain = ((h & 0x1F) / 31.0f - 0.5f) * 0.08f;

                    if (isEdgeWearBand && ((h & 7u) != 0u))
                    {
                        pixels[y * resolution + x] = wearHighlight;
                        continue;
                    }

                    float baseLum;
                    if (isSeam || isVerticalSeam)
                    {
                        baseLum = 0.13f;
                    }
                    else
                    {
                        baseLum = Mathf.Clamp01((0.31f + grain) * baseGrime);
                    }

                    byte r = (byte)Mathf.RoundToInt(Mathf.Clamp01(baseLum * 0.95f) * 255f);
                    byte g = (byte)Mathf.RoundToInt(Mathf.Clamp01(baseLum * 1.00f) * 255f);
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(baseLum * 1.08f) * 255f);
                    pixels[y * resolution + x] = new Color32(r, g, b, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public static Texture2D GenerateHazardStripeTexture(int size = DefaultResolution)
        {
            int resolution = ClampResolution(size);
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true, linear: false)
            {
                name = "Proc_HazardStripe",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[resolution * resolution];
            var hazardAmber = new Color32(255, 134, 22, 255);
            var hazardCore = new Color32(255, 58, 36, 255);
            var darkCharcoal = new Color32(18, 21, 26, 255);
            var innerSeam = new Color32(10, 12, 15, 255);

            const float stripeCount = 6.0f;

            for (int y = 0; y < resolution; y++)
            {
                float v = (float)y / resolution;
                bool isEdgeRail = v < 0.08f || v > 0.92f;
                bool isInnerSeam = (v >= 0.08f && v < 0.11f) || (v <= 0.92f && v > 0.89f);

                for (int x = 0; x < resolution; x++)
                {
                    float u = (float)x / resolution;

                    if (isEdgeRail)
                    {
                        pixels[y * resolution + x] = hazardCore;
                        continue;
                    }

                    if (isInnerSeam)
                    {
                        pixels[y * resolution + x] = innerSeam;
                        continue;
                    }

                    float diag = PositiveMod((u + v) * stripeCount, 1.0f);
                    if (diag < 0.48f)
                    {
                        // Subtle deterministic micro-wear variation across amber stripes
                        uint h = Hash2D(x / 4, y / 4, 4099);
                        float wear = ((h & 0x0F) / 15.0f - 0.5f) * 0.08f;
                        byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(hazardAmber.r * (1f + wear)), 0, 255);
                        byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(hazardAmber.g * (1f + wear)), 0, 255);
                        byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(hazardAmber.b * (1f + wear)), 0, 255);
                        pixels[y * resolution + x] = new Color32(r, g, b, 255);
                    }
                    else
                    {
                        pixels[y * resolution + x] = darkCharcoal;
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            return texture;
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            IsDisposed = true;
            DestroyTexture(HexGridTexture);
            DestroyTexture(BrushedGunmetalNormalMap);
            DestroyTexture(BrushedGunmetalSmoothnessMap);
            DestroyTexture(CircuitCamoTexture);
            DestroyTexture(LadderRungGripTexture);
            DestroyTexture(VaultBarricadeChevronTexture);
            DestroyTexture(HazardStripeTexture);

            HexGridTexture = null;
            BrushedGunmetalNormalMap = null;
            BrushedGunmetalSmoothnessMap = null;
            CircuitCamoTexture = null;
            LadderRungGripTexture = null;
            VaultBarricadeChevronTexture = null;
            HazardStripeTexture = null;
        }

        private static float[] BuildBrushedMetalHeightField(int resolution, int seed)
        {
            var heights = new float[resolution * resolution];
            var rowOffsets = new float[resolution];

            for (int y = 0; y < resolution; y++)
            {
                uint h = Hash2D(0, y, seed);
                rowOffsets[y] = (h & 0xFF) / 255.0f;
            }

            for (int y = 0; y < resolution; y++)
            {
                float streak = rowOffsets[y];
                for (int x = 0; x < resolution; x++)
                {
                    float fine = (Hash2D(x, y, seed + 17) & 0xFF) / 255.0f;
                    float wave = 0.5f + 0.5f * Mathf.Sin((x / (float)resolution) * Mathf.PI * 6.0f + streak * 6.28318f);
                    heights[y * resolution + x] = Mathf.Clamp01(streak * 0.55f + wave * 0.30f + fine * 0.15f);
                }
            }

            return heights;
        }

        private static uint Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h ^= (uint)x * 374761393u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 668265263u;
                h *= 1274126177u;
                return h ^ (h >> 16);
            }
        }

        private static float PositiveMod(float value, float divisor)
        {
            float m = value % divisor;
            return m < 0f ? m + divisor : m;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3.0f - 2.0f * t);
        }

        private static void DestroyTexture(Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
