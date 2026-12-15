using UnityEngine;

namespace Fighter.Characters
{
    public struct FighterColorVariant
    {
        public byte Index;
        public string Name;
        public string ShortTag;
        public float HueShift;
        public float SatScale;
        public float ValScale;
        public Color Tint;
        public Color RimColor;
        public Color SwatchColor;
        public float Strength;
    }

    /// <summary>
    /// Arcade 4-Color Alternate Palette Catalog + Automatic Mirror-Match Anti-Clash Resolver.
    /// Every fighter supports 4 visually distinct color outfits:
    ///   0: CLASSIC     (Original iconic world-leader outfit)
    ///   1: RIVAL EX    (High-contrast rival hue swap — auto-selected on mirror matches!)
    ///   2: ROYAL GOLD  (Championship golden trim / bright prestige palette)
    ///   3: SHADOW NEON (Midnight cyber-dark rival palette with neon rim aura)
    /// </summary>
    public static class FighterPaletteCatalog
    {
        public const int PaletteCount = 4;

        private static readonly int HueShiftId = Shader.PropertyToID("_HueShift");
        private static readonly int SatScaleId = Shader.PropertyToID("_SatScale");
        private static readonly int ValScaleId = Shader.PropertyToID("_ValScale");
        private static readonly int PaletteTintId = Shader.PropertyToID("_PaletteTint");
        private static readonly int PaletteStrengthId = Shader.PropertyToID("_PaletteStrength");

        // Per-character tuned Rival EX hue offsets so each leader's P2 mirror outfit looks bold & distinct!
        private static readonly float[] RivalHueOffsets =
        {
            0.46f, // 0: The Mogul (Navy/Red -> Emerald/Violet)
            0.52f, // 1: The Bear Tactician (White/Crimson -> Steel Cyan/Cobalt)
            0.38f, // 2: The Iron Hawk (Deep Blue -> Crimson Gold)
            0.42f, // 3: La Doctora (Burgundy -> Royal Sapphire)
            0.55f, // 4: El Comandante (Crimson -> Emerald Teal)
            0.33f, // 5: The Chainsaw (Black/Gold -> Electric Cyan/Violet)
            0.44f, // 6: The Eternal Queen (Royal Blue -> Imperial Magenta/Rose)
            0.50f, // 7: King Charles (Crimson -> Sapphire Emerald)
            0.36f, // 8: The Defender (Olive -> Midnight Cobalt/Gold)
            0.48f, // 9: The Chancellor (Charcoal/Amber -> Deep Crimson/Silver)
            0.40f, // 10: Le Stratege (Navy -> Ruby Gold)
            0.54f, // 11: The Supreme Marshal (Charcoal/Red -> Arctic Steel/Cyan)
            0.35f  // 12: The Jade Dragon (Jade -> Imperial Crimson/Gold)
        };

        public static FighterColorVariant GetVariant(int charId, byte paletteIndex)
        {
            var preset = ArticulatedFighterBuilder.GetPreset(charId);
            byte pal = (byte)(paletteIndex % PaletteCount);
            float rivalHue = RivalHueOffsets[Mathf.Clamp(charId, 0, RivalHueOffsets.Length - 1)];

            switch (pal)
            {
                case 1: // RIVAL EX (High-Contrast Mirror-Match Alternate)
                    return new FighterColorVariant
                    {
                        Index = 1,
                        Name = "RIVAL EX",
                        ShortTag = "C2",
                        HueShift = rivalHue,
                        SatScale = 1.25f,
                        ValScale = 1.04f,
                        Tint = new Color(0.96f, 0.94f, 1.00f, 1f),
                        RimColor = Color.HSVToRGB((rivalHue + 0.12f) % 1f, 0.85f, 1f),
                        SwatchColor = new Color(0.95f, 0.24f, 0.42f, 1f),
                        Strength = 0.96f
                    };
                case 2: // ROYAL GOLD (Championship Prestige)
                    return new FighterColorVariant
                    {
                        Index = 2,
                        Name = "ROYAL GOLD",
                        ShortTag = "C3",
                        HueShift = 0.13f,
                        SatScale = 1.32f,
                        ValScale = 1.12f,
                        Tint = new Color(1.00f, 0.92f, 0.68f, 1f),
                        RimColor = new Color(1.00f, 0.84f, 0.18f, 1f),
                        SwatchColor = new Color(1.00f, 0.80f, 0.16f, 1f),
                        Strength = 0.88f
                    };
                case 3: // SHADOW NEON (Midnight Dark Rival)
                    return new FighterColorVariant
                    {
                        Index = 3,
                        Name = "SHADOW NEON",
                        ShortTag = "C4",
                        HueShift = 0.68f,
                        SatScale = 1.35f,
                        ValScale = 0.72f,
                        Tint = new Color(0.76f, 0.80f, 1.00f, 1f),
                        RimColor = new Color(0.78f, 0.24f, 1.00f, 1f),
                        SwatchColor = new Color(0.62f, 0.20f, 0.98f, 1f),
                        Strength = 0.98f
                    };
                default: // 0: CLASSIC
                    return new FighterColorVariant
                    {
                        Index = 0,
                        Name = "CLASSIC",
                        ShortTag = "C1",
                        HueShift = 0f,
                        SatScale = 1f,
                        ValScale = 1f,
                        Tint = Color.white,
                        RimColor = preset.Rim,
                        SwatchColor = preset.Secondary,
                        Strength = 0f
                    };
            }
        }

        /// <summary>
        /// Automatic Mirror-Match Anti-Clash Resolver:
        /// Guarantees that whenever BOTH teams select the same fighter, Team 2's duplicate character
        /// is automatically shifted to a distinct non-clashing color palette (e.g., CLASSIC -> RIVAL EX).
        /// Returns true if any mirror clash was automatically corrected.
        /// </summary>
        public static bool ResolveMirrorPalettes(int[] team1Ids, byte[] team1Palettes, int[] team2Ids, byte[] team2Palettes)
        {
            if (team1Ids == null || team1Palettes == null || team2Ids == null || team2Palettes == null)
                return false;

            bool adjusted = false;
            int len1 = Mathf.Min(team1Ids.Length, team1Palettes.Length);
            int len2 = Mathf.Min(team2Ids.Length, team2Palettes.Length);

            for (int i = 0; i < len1; i++)
                team1Palettes[i] = (byte)(team1Palettes[i] % PaletteCount);
            for (int j = 0; j < len2; j++)
                team2Palettes[j] = (byte)(team2Palettes[j] % PaletteCount);

            for (int j = 0; j < len2; j++)
            {
                int id2 = team2Ids[j];
                if (id2 < 0) continue;

                bool clashes = false;
                for (int i = 0; i < len1; i++)
                {
                    if (team1Ids[i] == id2 && team1Palettes[i] == team2Palettes[j])
                    {
                        clashes = true;
                        break;
                    }
                }

                if (!clashes) continue;

                // Pick the next palette (0..3) not used by Team 1 for this exact fighter!
                for (int step = 1; step < PaletteCount; step++)
                {
                    byte cand = (byte)((team2Palettes[j] + step) % PaletteCount);
                    bool usedByT1 = false;
                    for (int i = 0; i < len1; i++)
                    {
                        if (team1Ids[i] == id2 && team1Palettes[i] == cand)
                        {
                            usedByT1 = true;
                            break;
                        }
                    }
                    if (!usedByT1)
                    {
                        team2Palettes[j] = cand;
                        adjusted = true;
                        break;
                    }
                }
            }

            return adjusted;
        }

        public static void ApplyToPropertyBlock(MaterialPropertyBlock mpb, int charId, byte paletteIndex)
        {
            if (mpb == null) return;
            var v = GetVariant(charId, paletteIndex);
            mpb.SetFloat(HueShiftId, v.HueShift);
            mpb.SetFloat(SatScaleId, v.SatScale);
            mpb.SetFloat(ValScaleId, v.ValScale);
            mpb.SetColor(PaletteTintId, v.Tint);
            mpb.SetFloat(PaletteStrengthId, v.Strength);
        }

        public static void ApplyToMaterial(Material mat, int charId, byte paletteIndex)
        {
            if (mat == null) return;
            var v = GetVariant(charId, paletteIndex);
            if (mat.HasProperty(HueShiftId)) mat.SetFloat(HueShiftId, v.HueShift);
            if (mat.HasProperty(SatScaleId)) mat.SetFloat(SatScaleId, v.SatScale);
            if (mat.HasProperty(ValScaleId)) mat.SetFloat(ValScaleId, v.ValScale);
            if (mat.HasProperty(PaletteTintId)) mat.SetColor(PaletteTintId, v.Tint);
            if (mat.HasProperty(PaletteStrengthId)) mat.SetFloat(PaletteStrengthId, v.Strength);
        }
    }
}
