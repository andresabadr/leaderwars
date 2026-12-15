using System;

namespace Fighter.Simulation.Core
{
    public enum MoveKind : byte
    {
        None = 0,
        Light = 1,
        Medium = 2,
        Heavy = 3,
        Launcher = 4,
        CrouchLight = 5,
        CrouchMedium = 6,
        CrouchHeavy = 7,
        AirLight = 8,
        AirMedium = 9,
        AirHeavy = 10,
        AirSpike = 11,
        SpecialProjectile = 12,
        SpecialAntiAir = 13,
        SpecialRush = 14,
        SpecialCommand = 15,
        HyperLv1A = 16,
        HyperLv1B = 17,
        HyperLv3 = 18,
        Snapback = 19,
        Throw = 20
    }

    public enum HitHeightKind : byte
    {
        Mid = 0,
        Low = 1,
        Overhead = 2,
        Unblockable = 3
    }

    public enum SpritePoseKind : byte
    {
        Idle = 0,
        AttackLight = 1,
        AttackHeavy = 2,
        Launcher = 3,
        Special = 4,
        Guard = 5,
        Hitstun = 6,
        Victory = 7
    }

    [Flags]
    public enum FighterComboTrait : ushort
    {
        None = 0,
        ReverseBeat = 1 << 0,            // Can chain H -> M -> L (mixup rushdown speedsters)
        DoubleJabChain = 1 << 1,         // Can chain L -> L rapid confirm
        SpecialToSpecialCancel = 1 << 2, // Can cancel Unique SpecialCommand -> Projectile/Rush
        ArmoredHeavy = 1 << 3,           // Armored heavy & command slam
        LongReachPoker = 1 << 4,         // Extended reach sweep & thrust links
        GrapplerCancel = 1 << 5          // Can cancel SpecialRush -> Command Throw
    }

    [Serializable]
    public struct SimMoveSpec
    {
        public MoveKind Kind;
        public string Name;
        public SpritePoseKind Pose;
        public HitHeightKind Height;
        public int StartupFrames;
        public int ActiveFrames;
        public int RecoveryFrames;
        public int Damage;
        public int ChipDamage;
        public int GuardDamage;
        public int MeterGain;
        public int MeterCost;
        public int HitstunFrames;
        public int BlockstunFrames;
        public int HitstopFrames;
        public int SuperFreezeFrames;
        public FxVec2 VelocityOnStartup;
        public FxVec2 Knockback;
        public FxRect LocalHitbox; // Relative to fighter facing right (+X forward, +Y up)
        public bool Launches;
        public bool CausesWallBounce;
        public bool CausesGroundBounce;
        public bool HasSuperArmor;
        public bool SpawnsProjectile;
        public Fx32 ProjectileSpeed;
        public bool TwinProjectile;
        public bool CrossupTeleport;
        public bool ArmorBreak;
        public int StealMeter;
        public int HealSelf;
        public bool IsAssistMove;
        public bool IsSnapback;
        public bool InvulnerableStartup;

        public int TotalFrames => StartupFrames + ActiveFrames + RecoveryFrames;

        public bool IsActiveAt(int frame) =>
            frame >= StartupFrames && frame < StartupFrames + ActiveFrames;
    }

    [Serializable]
    public struct SimFighterSpec
    {
        public int CharacterId;
        public string CodeName;
        public string DisplayName;
        public int MaxHealth;
        public Fx32 WalkForwardSpeed;
        public Fx32 WalkBackSpeed;
        public Fx32 DashSpeed;
        public Fx32 JumpVelocityY;
        public bool HasAirDash;
        public FighterComboTrait ComboTraits;
        public string SignatureMoveName;
        public string SignatureMoveDesc;
        public string SecondaryHyperName;
        public string CustomComboName;
        public string CustomComboRoute;
        public MoveKind AssistAlphaMove;
        public MoveKind AssistBetaMove;
        public MoveKind AssistGammaMove;
        public SimMoveSpec[] Moves;

        public bool TryGetMove(MoveKind kind, out SimMoveSpec spec)
        {
            if (Moves != null)
            {
                for (int i = 0; i < Moves.Length; i++)
                {
                    if (Moves[i].Kind == kind)
                    {
                        spec = Moves[i];
                        return true;
                    }
                }
            }
            spec = default;
            return false;
        }
    }
}
