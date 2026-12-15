using System;
using UnityEngine;
using Fighter.Simulation.Core;

namespace Fighter.Data
{
    [Serializable]
    public struct AssistDefinition
    {
        public AssistSlotType SlotType;
        public string AssistName;
        public MoveDataSO Move;
    }

    [CreateAssetMenu(fileName = "Fighter_New", menuName = "Fighter/Fighter Definition")]
    public class FighterDefinitionSO : ScriptableObject
    {
        public int CharacterId;
        public string DisplayName;
        public string Subtitle;
        public int MaxHealth = 1000000;
        public bool HasAirDash = true;

        [Header("HD-2D UI Portraits")]
        public Sprite SelectPortraitHD;
        public Sprite HudPortraitNormal;
        public Sprite HudPortraitHit;
        public Sprite VsSplashArt;
        public Color[] PaletteAccents = new Color[6];

        [Header("3v3 Assists (Alpha / Beta / Gamma)")]
        public AssistDefinition[] Assists = new AssistDefinition[3];

        [Header("Full Move List")]
        public MoveDataSO[] Moves;
    }
}
