using UnityEngine;

namespace Fighter.Animation
{
    /// <summary>
    /// Standardized reusable Sprite Animation Bank template for every present and future fighter
    /// (modeled after Street Fighter II / Final Fight / MvC3 full animation sheets):
    /// 8-frame Full-Body Idle, Walk F/B, Crouch, Dash, Neutral/Forward/Back Directional Jumps,
    /// 6-frame Evasive Roll, 4-category Attacks (Start/Smear/Strike/Rec1/Rec2), Guard, Hitstun,
    /// Knockdown, Wakeup, and Victory.
    /// </summary>
    [CreateAssetMenu(fileName = "AnimBank_NewFighter", menuName = "Fighter25D/Universal Fighter Animation Bank")]
    public class FighterAnimationBankSO : ScriptableObject
    {
        public int CharacterId;
        public string CharacterCodeName;
        public FighterSpriteBank Bank = new FighterSpriteBank();
    }
}
