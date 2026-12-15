using System;
using UnityEngine;

namespace Fighter.Characters
{
    public enum SignaturePropKind
    {
        ExecutiveTieAndHair = 0,
        JudoBeltAndWraps = 1,
        OrbitalDroneAndVisor = 2,
        StarMicAndCrown = 3,
        RoyalCrownAndScepter = 4,
        PlasmaKatanaAndVisor = 5
    }

    [Serializable]
    public struct ArchetypeStats
    {
        [Range(1, 10)] public int Power;
        [Range(1, 10)] public int Speed;
        [Range(1, 10)] public int Range;
        [Range(1, 10)] public int Defense;
        [Range(1, 10)] public int Chaos;
    }

    [CreateAssetMenu(fileName = "Fighter25D_New", menuName = "Fighter25D/Fighter Data")]
    public class FighterDataSO : ScriptableObject
    {
        public int CharacterId;
        public string DisplayName;
        public string ArchetypeTitle;
        [TextArea] public string SatiricalTagline;
        public SignaturePropKind PropKind;
        public ArchetypeStats Stats;

        [Header("Comic-Book Toon Palette")]
        public Color PrimaryOutfitColor = new Color(0.14f, 0.22f, 0.44f);
        public Color SecondaryOutfitColor = new Color(0.86f, 0.14f, 0.16f);
        public Color AccentMetalColor = new Color(1.00f, 0.80f, 0.20f);
        public Color RimGlowColor = new Color(1.00f, 0.86f, 0.30f);
        public Color SkinColor = new Color(0.95f, 0.72f, 0.56f);
        public Color HairColor = new Color(0.96f, 0.80f, 0.26f);
        public float BodyScale = 1.0f;
        public float ShoulderWidth = 1.0f;

        [Header("Portraits & Assists")]
        public Sprite PortraitSprite;
        public AssistDataSO[] Assists = new AssistDataSO[3];
        public string[] WinQuotes;
    }
}
