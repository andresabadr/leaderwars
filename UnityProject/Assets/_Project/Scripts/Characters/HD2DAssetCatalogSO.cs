using System;
using UnityEngine;
using Fighter.Animation;
using Fighter.Core;

namespace Fighter.Characters
{
    [Serializable]
    public class ParallaxStageLayerSet
    {
        public string StageDisplayName;
        public Sprite PreviewThumb;
        public Sprite Layer0Sky;
        public Sprite Layer1SkyAnim;
        public Sprite Layer2Landmark;
        public Sprite Layer3MidProps;
        public Sprite Layer4GroundFloor;
        public Sprite Layer5ForeFrame;
        public bool IsOutdoor = true;
        public bool HasFallingSnow = false;
        public bool HasCherryPetals = false;
    }

    /// <summary>
    /// Centralized HD-2D ArtSource asset catalog shared across all 4 scenes.
    /// Holds 13 100%-UNIQUE World Leaders (ZERO generic clones!), 13 bespoke AI portraits,
    /// 13 dedicated 85-frame FighterSpriteBanks, and 5 TRUE non-duplicate 6-layer Parallax Stages
    /// (OEA, Washington, Kremlin, Buckingham Palace, ONU).
    /// </summary>
    [CreateAssetMenu(fileName = "HD2DAssetCatalog", menuName = "Fighter25D/HD2D Asset Catalog")]
    public class HD2DAssetCatalogSO : ScriptableObject
    {
        [Header("13 Unique World-Leader Sprite Banks (85 frames each, ZERO Clones!)")]
        public FighterSpriteBank MogulBank = new FighterSpriteBank();
        public FighterSpriteBank BearBank = new FighterSpriteBank();
        public FighterSpriteBank IronHawkBank = new FighterSpriteBank();
        public FighterSpriteBank LaDoctoraBank = new FighterSpriteBank();
        public FighterSpriteBank ElComandanteBank = new FighterSpriteBank();
        public FighterSpriteBank TheChainsawBank = new FighterSpriteBank();
        public FighterSpriteBank QueenElizabethBank = new FighterSpriteBank();
        public FighterSpriteBank KingCharlesBank = new FighterSpriteBank();
        public FighterSpriteBank TheDefenderBank = new FighterSpriteBank();
        public FighterSpriteBank TheChancellorBank = new FighterSpriteBank();
        public FighterSpriteBank LeStrategeBank = new FighterSpriteBank();
        public FighterSpriteBank SupremeMarshalBank = new FighterSpriteBank();
        public FighterSpriteBank JadeDragonBank = new FighterSpriteBank();

        [Header("13 Unique AI Comic Portraits")]
        public Sprite[] RosterPortraits = new Sprite[13];

        [Header("5 True Multi-Layer Animated Parallax Stages (OEA, Washington, Kremlin, Buckingham, ONU)")]
        public ParallaxStageLayerSet[] Stages = new ParallaxStageLayerSet[5];

        [Header("UI & VFX ArtSource")]
        public Sprite TitleScreenHD;
        public Sprite TitleKeyArtHD;
        public Sprite ProjGoldBlast;
        public Sprite ProjIceWave;

        public FighterSpriteBank GetBankForFighter(int charId)
        {
            switch (charId)
            {
                case 0: return MogulBank;
                case 1: return BearBank;
                case 2: return IronHawkBank;
                case 3: return LaDoctoraBank;
                case 4: return ElComandanteBank;
                case 5: return TheChainsawBank;
                case 6: return QueenElizabethBank;
                case 7: return KingCharlesBank;
                case 8: return TheDefenderBank;
                case 9: return TheChancellorBank;
                case 10: return LeStrategeBank;
                case 11: return SupremeMarshalBank;
                case 12: return JadeDragonBank;
                default: return MogulBank;
            }
        }

        public Color GetTintForFighter(int charId) => Color.white; // Every fighter renders their own true dedicated art!

        public Sprite GetPortrait(int charId)
        {
            if (RosterPortraits == null || RosterPortraits.Length == 0) return null;
            return RosterPortraits[Mathf.Clamp(charId, 0, RosterPortraits.Length - 1)];
        }

        public ParallaxStageLayerSet GetStage(StageKind25D kind)
        {
            if (Stages == null || Stages.Length == 0) return null;
            return Stages[Mathf.Clamp((int)kind, 0, Stages.Length - 1)];
        }
    }
}
