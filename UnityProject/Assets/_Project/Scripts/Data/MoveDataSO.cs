using System;
using UnityEngine;
using Fighter.Simulation.Core;

namespace Fighter.Data
{
    public enum MoveCategory
    {
        Normal,
        CommandNormal,
        Launcher,
        Special,
        HyperLevel1,
        HyperLevel3,
        Throw
    }

    public enum HitHeight
    {
        Mid,
        Low,
        Overhead,
        Unblockable
    }

    [Serializable]
    public struct FrameBoxData
    {
        public Vector2 Center;
        public Vector2 Size;
    }

    [Serializable]
    public struct MoveFrameData
    {
        public Sprite Sprite;
        public int HoldFrames;
        public FrameBoxData[] Hurtboxes;
        public FrameBoxData[] Hitboxes;
        public Vector2 VfxAnchorOffset;
        public string SfxEventId;
    }

    [CreateAssetMenu(fileName = "Move_New", menuName = "Fighter/Move Data")]
    public class MoveDataSO : ScriptableObject
    {
        public int MoveId;
        public string DisplayName;
        public MoveCategory Category;
        public MotionCommand RequiredMotion;
        public InputButtons RequiredButton;

        [Header("Frame & Combat Properties")]
        public HitHeight Height = HitHeight.Mid;
        public int Damage = 45000;
        public int ChipDamage = 5000;
        public int GuardDamage = 80;
        public int MeterGain = 60;
        public int MeterCost = 0;
        public int HitstunFrames = 14;
        public int BlockstunFrames = 10;
        public int HitstopFrames = 6;
        public bool CausesWallBounce;
        public bool CausesGroundBounce;
        public bool HasSuperArmor;

        [Header("HD-2D Sprite Timeline")]
        public MoveFrameData[] Frames;
    }
}
