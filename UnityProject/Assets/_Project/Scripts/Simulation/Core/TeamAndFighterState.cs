using System;

namespace Fighter.Simulation.Core
{
    public enum FighterActionState : byte
    {
        Idle = 0,
        WalkForward,
        WalkBack,
        Crouch,
        JumpStartup,
        Airborne,
        DashForward,
        DashBack,
        RollForward,
        RollBack,
        Attack,
        GuardStand,
        GuardCrouch,
        GuardAir,
        GuardCrush,
        Hitstun,
        Launched,
        Knockdown,
        Wakeup,
        AssistEntry,
        AssistActive,
        AssistExit,
        TagOut,
        TagIn,
        Victory,
        KO
    }

    public enum AssistSlotType : byte
    {
        Alpha = 0,
        Beta = 1,
        Gamma = 2
    }

    public enum MatchOutcome : byte
    {
        Ongoing = 0,
        Team1Wins = 1,
        Team2Wins = 2,
        Draw = 3
    }

    public enum SimEventKind : byte
    {
        None = 0,
        HitLight,
        HitHeavy,
        Block,
        Pushblock,
        GuardCrush,
        Launcher,
        WallBounce,
        GroundBounce,
        SuperFlash,
        FactorViral,
        AssistCall,
        HardTag,
        Snapback,
        ProjectileSpawn,
        ProjectileClash,
        FirstAttack,
        DelayedHyperCombo,
        TeamHyperCombo,
        DodgeRoll,
        CharacterKO,
        MatchEnd
    }

    [Serializable]
    public struct SimEvent
    {
        public SimEventKind Kind;
        public byte TeamIndex; // 0 = Team1, 1 = Team2
        public FxVec2 WorldPos;
        public int Value; // Damage, combo count, or move id
    }

    [Serializable]
    public struct ProjectileState
    {
        public bool Active;
        public byte OwnerTeam; // 0 or 1
        public int OwnerCharId;
        public FxVec2 Position;
        public Fx32 VelocityX;
        public int RemainingFrames;
        public int Damage;
        public int ChipDamage;
        public int GuardDamage;
        public int HitstunFrames;
        public int BlockstunFrames;
        public bool IsHyper;

        public FxRect GetWorldHitbox()
        {
            Fx32 halfW = IsHyper ? Fx32.FromMilli(950) : Fx32.FromMilli(550);
            Fx32 halfH = IsHyper ? Fx32.FromMilli(750) : Fx32.FromMilli(450);
            return new FxRect(Position.X - halfW, Position.Y - halfH, Position.X + halfW, Position.Y + halfH);
        }
    }

    [Serializable]
    public struct FighterMemberState
    {
        public int CharacterId;
        public byte PaletteIndex;
        public AssistSlotType SelectedAssist;
        public int MaxHealth;
        public int CurrentHealth;
        public int RedRecoverableHealth;
        public int GuardGauge; // 0..1000 (SFA3 Guard Break)
        public bool IsAlive;

        public FxVec2 Position;
        public FxVec2 Velocity;
        public int FacingSign; // +1 right, -1 left
        public FighterActionState ActionState;
        public MoveKind ActiveMoveKind;
        public SpritePoseKind VisualPose;
        public bool MoveHasConnected;
        public bool AirDashUsed;
        public sbyte JumpDir; // -1 Back Flip, 0 Neutral Jump, +1 Forward Somersault
        public int StateFrame;
        public int HitstunFrames;
        public int BlockstunFrames;
        public int HitstopFrames;
        public int InvulnFrames;
        public int FlashFrames;
        public bool HasUsedWallBounce;
        public bool HasUsedGroundBounce;
        public int AssistCooldownFrames;

        public FxRect GetWorldHurtbox()
        {
            Fx32 halfW = Fx32.FromMilli(620);
            Fx32 height = (ActionState == FighterActionState.Crouch || ActionState == FighterActionState.GuardCrouch)
                ? Fx32.FromMilli(1550)
                : Fx32.FromMilli(2400);
            return new FxRect(Position.X - halfW, Position.Y, Position.X + halfW, Position.Y + height);
        }
    }

    [Serializable]
    public struct TeamState
    {
        public const int TeamSize = 3;

        public FighterMemberState Slot0;
        public FighterMemberState Slot1;
        public FighterMemberState Slot2;

        public int ActivePointIndex;   // 0, 1, or 2
        public int ActiveAssistIndex;  // -1 if no assist on screen
        public int SuperMeter;         // 0..5000 (1000 = 1 level, max Lv 5)
        public bool FactorViralUsed;
        public int FactorViralFramesRemaining;
        public int ComboHitCount;
        public int ComboTotalDamage;
        public int MaxComboAchieved;
        public int TotalDamageDealt;
        public int TagHoldFramesA1;
        public int TagHoldFramesA2;
        public InputButtons PrevButtons;
        public InputButtons BufferedPressed;
        public int BufferFramesRemaining;

        public static ref FighterMemberState GetSlot(ref TeamState team, int index)
        {
            switch (index)
            {
                case 0: return ref team.Slot0;
                case 1: return ref team.Slot1;
                default: return ref team.Slot2;
            }
        }

        public static ref FighterMemberState GetActivePoint(ref TeamState team) =>
            ref GetSlot(ref team, team.ActivePointIndex);

        public FighterMemberState GetSlotCopy(int index)
        {
            switch (index)
            {
                case 0: return Slot0;
                case 1: return Slot1;
                default: return Slot2;
            }
        }

        public FighterMemberState GetActivePointCopy() => GetSlotCopy(ActivePointIndex);

        public int AliveCount =>
            (Slot0.IsAlive ? 1 : 0) + (Slot1.IsAlive ? 1 : 0) + (Slot2.IsAlive ? 1 : 0);

        public int FindNextAliveIndex(int excludeIndex)
        {
            for (int offset = 1; offset <= TeamSize; offset++)
            {
                int idx = (excludeIndex + offset) % TeamSize;
                if (GetSlotCopy(idx).IsAlive) return idx;
            }
            return -1;
        }
    }

    [Serializable]
    public struct MatchSnapshot
    {
        public int Frame;
        public int RoundTimerFrames; // 99s * 60 = 5940
        public int GlobalHitstopFrames;
        public int SuperFreezeFrames;
        public byte SuperFreezeTeam;
        public bool FirstAttackAwarded;
        public MatchOutcome Outcome;
        public TeamState Team1;
        public TeamState Team2;

        // Fixed 4 projectile slots (zero GC allocations for instant rollback SaveState/LoadState)
        public ProjectileState Proj0;
        public ProjectileState Proj1;
        public ProjectileState Proj2;
        public ProjectileState Proj3;

        public static ref ProjectileState GetProjectile(ref MatchSnapshot snap, int index)
        {
            switch (index)
            {
                case 0: return ref snap.Proj0;
                case 1: return ref snap.Proj1;
                case 2: return ref snap.Proj2;
                default: return ref snap.Proj3;
            }
        }

        public ProjectileState GetProjectileCopy(int index)
        {
            switch (index)
            {
                case 0: return Proj0;
                case 1: return Proj1;
                case 2: return Proj2;
                default: return Proj3;
            }
        }

        /// <summary>
        /// Deterministic FNV-1a 64-bit hash for online rollback desync detection.
        /// </summary>
        public ulong ComputeChecksum()
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                void Mix(int v) { h ^= (uint)v; h *= 1099511628211UL; }

                Mix(Frame);
                Mix(RoundTimerFrames);
                Mix((int)Outcome);
                Mix(Team1.ActivePointIndex);
                Mix(Team1.SuperMeter);
                Mix(Team1.ComboHitCount);
                for (int i = 0; i < TeamState.TeamSize; i++)
                {
                    var f = Team1.GetSlotCopy(i);
                    Mix(f.CurrentHealth);
                    Mix(f.GuardGauge);
                    Mix(f.Position.X.Raw);
                    Mix(f.Position.Y.Raw);
                    Mix((int)f.ActionState);
                }

                Mix(Team2.ActivePointIndex);
                Mix(Team2.SuperMeter);
                Mix(Team2.ComboHitCount);
                for (int i = 0; i < TeamState.TeamSize; i++)
                {
                    var f = Team2.GetSlotCopy(i);
                    Mix(f.CurrentHealth);
                    Mix(f.GuardGauge);
                    Mix(f.Position.X.Raw);
                    Mix(f.Position.Y.Raw);
                    Mix((int)f.ActionState);
                }

                for (int p = 0; p < 4; p++)
                {
                    var pr = GetProjectileCopy(p);
                    Mix(pr.Active ? 1 : 0);
                    Mix(pr.Position.X.Raw);
                    Mix(pr.Position.Y.Raw);
                }

                return h;
            }
        }
    }
}
