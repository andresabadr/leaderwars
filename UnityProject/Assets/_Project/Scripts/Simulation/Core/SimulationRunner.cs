using System;
using System.Collections.Generic;

namespace Fighter.Simulation.Core
{
    /// <summary>
    /// Pure deterministic 60fps 3v3 Tag-Team fighting game simulation engine.
    /// Zero UnityEngine dependencies; supports instant value-type SaveState/LoadState for GGPO Rollback.
    /// </summary>
    public sealed class SimulationRunner
    {
        public const int FixedFps = 60;
        public const int MaxRoundSeconds = 99;
        public const int TagHoldThresholdFrames = 14;
        public const int BenchRedHealthRegenPerFrame = 240;
        public const int GuardGaugeMax = 1000;
        public const int MaxSuperMeter = 5000;

        public static readonly Fx32 StageHalfWidth = Fx32.FromMilli(8600);
        public static readonly Fx32 Gravity = Fx32.FromMilli(-28);
        public static readonly Fx32 PushboxHalfWidth = Fx32.FromMilli(620);

        private static readonly byte[] SeqQcf = { 2, 3, 6 };
        private static readonly byte[] SeqQcb = { 2, 1, 4 };
        private static readonly byte[] SeqDp = { 6, 2, 3 };
        private static readonly byte[] SeqDownDown = { 2, 5, 2 };

        public MatchSnapshot State;
        public readonly InputRingBuffer InputHistoryP1 = new InputRingBuffer();
        public readonly InputRingBuffer InputHistoryP2 = new InputRingBuffer();
        public readonly List<SimEvent> FrameEvents = new List<SimEvent>(16);

        public static MatchSnapshot CreateDefault3v3Match(
            int[] team1CharIds, AssistSlotType[] team1Assists, byte[] team1Palettes,
            int[] team2CharIds, AssistSlotType[] team2Assists, byte[] team2Palettes)
        {
            var snap = new MatchSnapshot
            {
                Frame = 0,
                RoundTimerFrames = MaxRoundSeconds * FixedFps,
                Outcome = MatchOutcome.Ongoing,
                Team1 = new TeamState
                {
                    ActivePointIndex = 0,
                    ActiveAssistIndex = -1,
                    SuperMeter = 1000, // Start with 1 Super bar for immediate MvC3/SFA action
                    Slot0 = CreateMember(team1CharIds[0], team1Assists[0], team1Palettes[0], Fx32.FromMilli(-3200), 1),
                    Slot1 = CreateMember(team1CharIds[1], team1Assists[1], team1Palettes[1], Fx32.FromMilli(-12000), 1),
                    Slot2 = CreateMember(team1CharIds[2], team1Assists[2], team1Palettes[2], Fx32.FromMilli(-12000), 1)
                },
                Team2 = new TeamState
                {
                    ActivePointIndex = 0,
                    ActiveAssistIndex = -1,
                    SuperMeter = 1000,
                    Slot0 = CreateMember(team2CharIds[0], team2Assists[0], team2Palettes[0], Fx32.FromMilli(3200), -1),
                    Slot1 = CreateMember(team2CharIds[1], team2Assists[1], team2Palettes[1], Fx32.FromMilli(12000), -1),
                    Slot2 = CreateMember(team2CharIds[2], team2Assists[2], team2Palettes[2], Fx32.FromMilli(12000), -1)
                }
            };
            return snap;
        }

        private static FighterMemberState CreateMember(int charId, AssistSlotType assist, byte palette, Fx32 startX, int facing)
        {
            ref readonly var spec = ref FighterRosterCatalog.Get(charId);
            return new FighterMemberState
            {
                CharacterId = spec.CharacterId,
                PaletteIndex = palette,
                SelectedAssist = assist,
                MaxHealth = spec.MaxHealth,
                CurrentHealth = spec.MaxHealth,
                RedRecoverableHealth = spec.MaxHealth,
                GuardGauge = GuardGaugeMax,
                IsAlive = true,
                Position = new FxVec2(startX, Fx32.Zero),
                Velocity = FxVec2.Zero,
                FacingSign = facing,
                ActionState = FighterActionState.Idle,
                VisualPose = SpritePoseKind.Idle
            };
        }

        public void InitializeMatch(in MatchSnapshot initialState)
        {
            State = initialState;
            FrameEvents.Clear();
        }

        public MatchSnapshot SaveState() => State;
        public void LoadState(in MatchSnapshot snapshot) => State = snapshot;

        public void StepFrame(in PlayerFrameInput p1Input, in PlayerFrameInput p2Input)
        {
            FrameEvents.Clear();
            State.Frame++;

            if (State.Outcome != MatchOutcome.Ongoing)
                return;

            if (State.SuperFreezeFrames > 0)
            {
                CaptureBufferedInput(ref State.Team1, p1Input, InputHistoryP1);
                CaptureBufferedInput(ref State.Team2, p2Input, InputHistoryP2);
                State.SuperFreezeFrames--;
                return;
            }

            if (State.GlobalHitstopFrames > 0)
            {
                CaptureBufferedInput(ref State.Team1, p1Input, InputHistoryP1);
                CaptureBufferedInput(ref State.Team2, p2Input, InputHistoryP2);
                State.GlobalHitstopFrames--;
                return;
            }

            if (State.RoundTimerFrames > 0)
            {
                State.RoundTimerFrames--;
                if (State.RoundTimerFrames == 0)
                {
                    ResolveTimeOver();
                    return;
                }
            }

            UpdateTeam(0, ref State.Team1, ref State.Team2, p1Input, InputHistoryP1);
            UpdateTeam(1, ref State.Team2, ref State.Team1, p2Input, InputHistoryP2);

            UpdateProjectiles();
            ResolveCombatCollisions();
            ResolvePushboxesAndBounds(ref TeamState.GetActivePoint(ref State.Team1), ref TeamState.GetActivePoint(ref State.Team2));
            UpdateFacing(ref TeamState.GetActivePoint(ref State.Team1), ref TeamState.GetActivePoint(ref State.Team2));

            CheckMatchOutcome();
        }

        private static void CaptureBufferedInput(ref TeamState team, in PlayerFrameInput input, InputRingBuffer history)
        {
            ref FighterMemberState point = ref TeamState.GetActivePoint(ref team);
            history.Push(input.ToNumpad(point.FacingSign));
            InputButtons newlyPressed = input.Buttons & ~team.PrevButtons;
            team.PrevButtons = input.Buttons;
            if (newlyPressed != InputButtons.None)
            {
                team.BufferedPressed |= newlyPressed;
                team.BufferFramesRemaining = 8;
            }
        }

        private void UpdateTeam(
            byte teamIdx,
            ref TeamState team,
            ref TeamState oppTeam,
            in PlayerFrameInput input,
            InputRingBuffer history)
        {
            ref FighterMemberState point = ref TeamState.GetActivePoint(ref team);
            InputButtons newlyPressed = input.Buttons & ~team.PrevButtons;
            team.PrevButtons = input.Buttons;

            if (newlyPressed != InputButtons.None)
            {
                team.BufferedPressed |= newlyPressed;
                team.BufferFramesRemaining = 7;
            }
            else if (team.BufferFramesRemaining > 0)
            {
                team.BufferFramesRemaining--;
                if (team.BufferFramesRemaining == 0)
                    team.BufferedPressed = InputButtons.None;
            }

            InputButtons pressed = newlyPressed | team.BufferedPressed;

            history.Push(input.ToNumpad(point.FacingSign));

            // 1. Bench regeneration & cooldowns
            for (int i = 0; i < TeamState.TeamSize; i++)
            {
                if (i == team.ActivePointIndex) continue;
                ref FighterMemberState bench = ref TeamState.GetSlot(ref team, i);
                if (bench.IsAlive && bench.CurrentHealth < bench.RedRecoverableHealth)
                {
                    bench.CurrentHealth += BenchRedHealthRegenPerFrame;
                    if (bench.CurrentHealth > bench.RedRecoverableHealth)
                        bench.CurrentHealth = bench.RedRecoverableHealth;
                }
                if (bench.AssistCooldownFrames > 0)
                    bench.AssistCooldownFrames--;
                if (bench.FlashFrames > 0)
                    bench.FlashFrames--;
            }

            // 2. Factor Viral (X-Factor) timer & activation
            if (team.FactorViralFramesRemaining > 0)
                team.FactorViralFramesRemaining--;

            if (!team.FactorViralUsed &&
                input.Has(InputButtons.L | InputButtons.M | InputButtons.H | InputButtons.S) &&
                pressed != InputButtons.None)
            {
                team.FactorViralUsed = true;
                int fallen = TeamState.TeamSize - team.AliveCount;
                team.FactorViralFramesRemaining = (10 + fallen * 5) * FixedFps;
                point.ActionState = FighterActionState.Idle;
                point.ActiveMoveKind = MoveKind.None;
                point.HitstopFrames = 0;
                State.GlobalHitstopFrames = 14;
                Emit(SimEventKind.FactorViral, teamIdx, point.Position, fallen + 1);
            }

            // 3. Tag / Assist
            HandleTagAndAssist(teamIdx, ref team, input, pressed);
            point = ref TeamState.GetActivePoint(ref team);

            // 4. Update active assist character if on screen
            if (team.ActiveAssistIndex >= 0)
                UpdateAssistMember(teamIdx, ref team);

            // 5. Update point character
            UpdatePointMember(teamIdx, ref team, ref oppTeam, input, pressed, history);
        }

        private void UpdatePointMember(
            byte teamIdx,
            ref TeamState team,
            ref TeamState oppTeam,
            in PlayerFrameInput input,
            InputButtons pressed,
            InputRingBuffer history)
        {
            ref FighterMemberState point = ref TeamState.GetActivePoint(ref team);
            ref readonly var spec = ref FighterRosterCatalog.Get(point.CharacterId);

            if (point.InvulnFrames > 0) point.InvulnFrames--;
            if (point.FlashFrames > 0) point.FlashFrames--;

            if (point.HitstopFrames > 0)
            {
                point.HitstopFrames--;
                return;
            }

            point.StateFrame++;

            // Guard Gauge slow regen when not blocking
            if (point.ActionState != FighterActionState.GuardStand &&
                point.ActionState != FighterActionState.GuardCrouch &&
                point.ActionState != FighterActionState.GuardAir &&
                point.ActionState != FighterActionState.GuardCrush &&
                point.GuardGauge < GuardGaugeMax)
            {
                point.GuardGauge = Math.Min(GuardGaugeMax, point.GuardGauge + 2);
            }

            // Handle stun / knockdown / hitstun states
            if (point.ActionState == FighterActionState.KO)
            {
                ApplyPhysics(ref point, ref oppTeam, teamIdx);
                return;
            }

            if (point.ActionState == FighterActionState.GuardCrush)
            {
                point.VisualPose = SpritePoseKind.Hitstun;
                if (point.StateFrame >= 32)
                {
                    point.GuardGauge = GuardGaugeMax;
                    point.ActionState = FighterActionState.Idle;
                    point.VisualPose = SpritePoseKind.Idle;
                    point.StateFrame = 0;
                }
                return;
            }

            if (point.ActionState == FighterActionState.GuardStand ||
                point.ActionState == FighterActionState.GuardCrouch ||
                point.ActionState == FighterActionState.GuardAir)
            {
                point.VisualPose = SpritePoseKind.Guard;
                // Advancing Guard (Pushblock) with L+M during blockstun
                if (input.Has(InputButtons.L | InputButtons.M) &&
                    ((pressed & (InputButtons.L | InputButtons.M)) != 0))
                {
                    ref FighterMemberState opp = ref TeamState.GetActivePoint(ref oppTeam);
                    opp.Position.X += Fx32.FromInt(point.FacingSign) * Fx32.FromMilli(1600);
                    Emit(SimEventKind.Pushblock, teamIdx, point.Position, 0);
                }

                point.BlockstunFrames--;
                ApplyPhysics(ref point, ref oppTeam, teamIdx);
                if (point.BlockstunFrames <= 0)
                {
                    point.ActionState = point.Position.Y > Fx32.Zero ? FighterActionState.Airborne : FighterActionState.Idle;
                    point.VisualPose = SpritePoseKind.Idle;
                    point.StateFrame = 0;
                }
                return;
            }

            if (point.ActionState == FighterActionState.Hitstun || point.ActionState == FighterActionState.Launched)
            {
                bool wasLaunched = point.ActionState == FighterActionState.Launched;
                point.VisualPose = SpritePoseKind.Hitstun;
                point.HitstunFrames--;
                ApplyPhysics(ref point, ref oppTeam, teamIdx);

                if (point.Position.Y == Fx32.Zero && point.HitstunFrames <= 0)
                {
                    point.HasUsedWallBounce = false;
                    point.HasUsedGroundBounce = false;
                    oppTeam.ComboHitCount = 0;
                    oppTeam.ComboTotalDamage = 0;
                    if (wasLaunched)
                    {
                        point.ActionState = FighterActionState.Knockdown;
                        point.StateFrame = 0;
                        point.InvulnFrames = 14;
                    }
                    else
                    {
                        point.ActionState = FighterActionState.Idle;
                        point.VisualPose = SpritePoseKind.Idle;
                        point.StateFrame = 0;
                    }
                }
                return;
            }

            if (point.ActionState == FighterActionState.Knockdown)
            {
                point.VisualPose = SpritePoseKind.Hitstun;
                point.Velocity = FxVec2.Zero;
                if (point.StateFrame >= 14)
                {
                    point.ActionState = FighterActionState.Wakeup;
                    point.StateFrame = 0;
                    point.InvulnFrames = 10;
                }
                return;
            }

            if (point.ActionState == FighterActionState.Wakeup)
            {
                point.VisualPose = SpritePoseKind.Idle;
                point.Velocity = FxVec2.Zero;
                if (point.StateFrame >= 10)
                {
                    point.ActionState = FighterActionState.Idle;
                    point.StateFrame = 0;
                }
                return;
            }

            if (point.ActionState == FighterActionState.RollForward || point.ActionState == FighterActionState.RollBack)
            {
                Fx32 rollBoost = team.FactorViralFramesRemaining > 0 ? Fx32.FromMilli(1250) : Fx32.One;
                int dir = point.ActionState == FighterActionState.RollForward ? point.FacingSign : -point.FacingSign;
                if (point.StateFrame <= 15)
                {
                    point.Position.X += Fx32.FromInt(dir) * spec.DashSpeed * rollBoost * Fx32.FromMilli(920);
                    point.Position.X = Fx32.Clamp(point.Position.X, -StageHalfWidth, StageHalfWidth);
                }
                point.VisualPose = SpritePoseKind.Guard;
                if (point.StateFrame >= 18)
                {
                    point.ActionState = FighterActionState.Idle;
                    point.VisualPose = SpritePoseKind.Idle;
                    point.StateFrame = 0;
                }
                return;
            }

            if (point.ActionState == FighterActionState.TagIn)
            {
                point.VisualPose = SpritePoseKind.Idle;
                if (point.StateFrame >= 10)
                {
                    point.ActionState = FighterActionState.Idle;
                    point.StateFrame = 0;
                }
                return;
            }

            // Handle active Attack + Magic Series / Special / Hyper Cancel windows
            if (point.ActionState == FighterActionState.Attack)
            {
                if (spec.TryGetMove(point.ActiveMoveKind, out SimMoveSpec move))
                {
                    point.VisualPose = move.Pose;

                    // Crossup Teleport blink behind opponent on unique teleport moves (Le Stratege, The Chainsaw)!
                    if (move.CrossupTeleport && point.StateFrame == Math.Max(1, move.StartupFrames - 2))
                    {
                        ref FighterMemberState opp = ref TeamState.GetActivePoint(ref oppTeam);
                        Fx32 behindX = opp.Position.X - Fx32.FromInt(opp.FacingSign) * Fx32.FromMilli(1350);
                        point.Position.X = Fx32.Clamp(behindX, -StageHalfWidth, StageHalfWidth);
                        point.FacingSign = opp.Position.X >= point.Position.X ? 1 : -1;
                    }

                    // Spawn primary projectile at first active frame (+ optional Twin staggered volley!)
                    if (move.SpawnsProjectile && point.StateFrame == move.StartupFrames)
                    {
                        SpawnProjectile(teamIdx, point.CharacterId, point.Position, point.FacingSign, move);
                    }
                    if (move.SpawnsProjectile && move.TwinProjectile && point.StateFrame == move.StartupFrames + 4)
                    {
                        var elevated = new FxVec2(point.Position.X, point.Position.Y + Fx32.FromMilli(420));
                        SpawnProjectile(teamIdx, point.CharacterId, elevated, point.FacingSign, move);
                    }

                    // Apply forward rush velocity during startup/active
                    if (move.VelocityOnStartup.X.Raw != 0 && point.StateFrame <= move.StartupFrames + move.ActiveFrames)
                    {
                        Fx32 speedScale = team.FactorViralFramesRemaining > 0 ? Fx32.FromMilli(1250) : Fx32.One;
                        point.Position.X += (Fx32.FromInt(point.FacingSign) * move.VelocityOnStartup.X) * speedScale;
                    }

                    if (point.Position.Y > Fx32.Zero || point.Velocity.Y.Raw != 0)
                        ApplyPhysics(ref point, ref oppTeam, teamIdx);

                    // Cancel chain on connect: L -> M -> H -> S -> Special -> Hyper
                    if (point.MoveHasConnected && TryStartAttack(teamIdx, ref team, ref point, spec, input, pressed, history, point.ActiveMoveKind))
                        return;

                    // MvC Delayed Hyper Combo (DHC): press A1 or A2 during Lv.1A/Lv.1B Hyper with >= 1000 meter to tag in partner directly into their Lv.1 Hyper!
                    if ((point.ActiveMoveKind == MoveKind.HyperLv1A || point.ActiveMoveKind == MoveKind.HyperLv1B) && team.SuperMeter >= 1000 &&
                        point.StateFrame >= move.StartupFrames &&
                        (pressed.HasFlag(InputButtons.A1) || pressed.HasFlag(InputButtons.A2)))
                    {
                        int nextSlot = team.FindNextAliveIndex(team.ActivePointIndex);
                        if (nextSlot >= 0)
                        {
                            ExecuteDelayedHyperCombo(teamIdx, ref team, nextSlot);
                            return;
                        }
                    }

                    // Super Jump cancel after Launcher hit!
                    if (point.MoveHasConnected && point.ActiveMoveKind == MoveKind.Launcher && input.Has(InputButtons.Up))
                    {
                        point.ActionState = FighterActionState.Airborne;
                        point.ActiveMoveKind = MoveKind.None;
                        point.VisualPose = SpritePoseKind.Idle;
                        point.JumpDir = 1;
                        point.Velocity = new FxVec2(Fx32.FromInt(point.FacingSign) * Fx32.FromMilli(120), Fx32.FromMilli(510));
                        point.StateFrame = 0;
                        return;
                    }

                    if (point.StateFrame >= move.TotalFrames)
                    {
                        point.ActionState = point.Position.Y > Fx32.Zero ? FighterActionState.Airborne : FighterActionState.Idle;
                        point.ActiveMoveKind = MoveKind.None;
                        point.VisualPose = SpritePoseKind.Idle;
                        point.StateFrame = 0;
                    }
                    return;
                }
            }

            // Neutral / Movement -> Check attack initiation first
            if (TryStartAttack(teamIdx, ref team, ref point, spec, input, pressed, history, MoveKind.None))
                return;

            // Air locomotion & Air Dash
            bool inAir = point.Position.Y > Fx32.Zero || point.Velocity.Y > Fx32.Zero;
            if (inAir)
            {
                if (spec.HasAirDash && !point.AirDashUsed &&
                    input.Has(InputButtons.L | InputButtons.M) && ((pressed & (InputButtons.L | InputButtons.M)) != 0))
                {
                    int dir = input.Has(InputButtons.Left) ? -1 : (input.Has(InputButtons.Right) ? 1 : point.FacingSign);
                    point.Velocity = new FxVec2(Fx32.FromInt(dir) * spec.DashSpeed, Fx32.Zero);
                    point.AirDashUsed = true;
                }
                ApplyPhysics(ref point, ref oppTeam, teamIdx);
                point.VisualPose = SpritePoseKind.Idle;
                return;
            }

            // Ground locomotion
            point.AirDashUsed = false;
            Fx32 boost = team.FactorViralFramesRemaining > 0 ? Fx32.FromMilli(1250) : Fx32.One;
            int moveX = (input.Has(InputButtons.Right) ? 1 : 0) - (input.Has(InputButtons.Left) ? 1 : 0);

            // Evasive Ground Roll (Roll button OR KOF-style Down + L + M): strike-invuln & rolls through opponent!
            bool rollTrigger = pressed.HasFlag(InputButtons.Roll) ||
                               (input.Has(InputButtons.Down | InputButtons.L | InputButtons.M) && ((pressed & (InputButtons.L | InputButtons.M)) != 0));
            if (rollTrigger)
            {
                int rollDir = moveX != 0 ? moveX : point.FacingSign;
                point.ActionState = rollDir == point.FacingSign ? FighterActionState.RollForward : FighterActionState.RollBack;
                point.StateFrame = 0;
                point.InvulnFrames = 14;
                point.Velocity = FxVec2.Zero;
                Emit(SimEventKind.DodgeRoll, teamIdx, point.Position, rollDir == point.FacingSign ? 1 : -1);
                return;
            }

            // Instant Ground Dash (L+M)
            if (input.Has(InputButtons.L | InputButtons.M) && ((pressed & (InputButtons.L | InputButtons.M)) != 0))
            {
                int dashDir = moveX != 0 ? moveX : point.FacingSign;
                point.Position.X += Fx32.FromInt(dashDir) * spec.DashSpeed * boost * Fx32.FromInt(2);
                point.ActionState = dashDir == point.FacingSign ? FighterActionState.DashForward : FighterActionState.DashBack;
                point.VisualPose = SpritePoseKind.Idle;
                return;
            }

            if (input.Has(InputButtons.Up))
            {
                point.JumpDir = (sbyte)(moveX * point.FacingSign); // -1 Backflip, 0 Neutral, +1 Forward Somersault
                point.Velocity = new FxVec2(Fx32.FromInt(moveX) * spec.WalkForwardSpeed * boost, spec.JumpVelocityY);
                point.Position.Y += point.Velocity.Y;
                point.ActionState = FighterActionState.Airborne;
                point.VisualPose = SpritePoseKind.Idle;
                point.StateFrame = 0;
            }
            else if (input.Has(InputButtons.Down))
            {
                point.Velocity = FxVec2.Zero;
                point.ActionState = FighterActionState.Crouch;
                point.VisualPose = SpritePoseKind.Guard; // Low profile stance
            }
            else if (moveX != 0)
            {
                Fx32 spd = (moveX == point.FacingSign ? spec.WalkForwardSpeed : spec.WalkBackSpeed) * boost;
                point.Velocity = new FxVec2(Fx32.FromInt(moveX) * spd, Fx32.Zero);
                point.Position.X += point.Velocity.X;
                point.ActionState = (moveX == point.FacingSign) ? FighterActionState.WalkForward : FighterActionState.WalkBack;
                point.VisualPose = SpritePoseKind.Idle;
            }
            else
            {
                point.Velocity = FxVec2.Zero;
                point.ActionState = FighterActionState.Idle;
                point.VisualPose = SpritePoseKind.Idle;
            }
        }

        private bool TryStartAttack(
            byte teamIdx,
            ref TeamState team,
            ref FighterMemberState point,
            in SimFighterSpec spec,
            in PlayerFrameInput input,
            InputButtons pressed,
            InputRingBuffer history,
            MoveKind currentMove)
        {
            if (pressed == InputButtons.None) return false;

            bool inAir = point.Position.Y > Fx32.Zero;
            bool crouching = !inAir && input.Has(InputButtons.Down);
            int atkPressedCount =
                (pressed.HasFlag(InputButtons.L) ? 1 : 0) +
                (pressed.HasFlag(InputButtons.M) ? 1 : 0) +
                (pressed.HasFlag(InputButtons.H) ? 1 : 0);
            int atkHeldCount =
                (input.Has(InputButtons.L) ? 1 : 0) +
                (input.Has(InputButtons.M) ? 1 : 0) +
                (input.Has(InputButtons.H) ? 1 : 0);

            MoveKind chosen = MoveKind.None;

            // 0. 3-Character Synchronized Team Hyper Combo (A1 + A2 simultaneously at >= 3000 meter!)
            if (chosen == MoveKind.None && !inAir && team.SuperMeter >= 3000 &&
                input.Has(InputButtons.A1 | InputButtons.A2) &&
                (pressed.HasFlag(InputButtons.A1) || pressed.HasFlag(InputButtons.A2)))
            {
                chosen = MoveKind.HyperLv3;
                // Also summon an alive partner visually as an active assist during the Team Hyper!
                int partner = team.FindNextAliveIndex(team.ActivePointIndex);
                if (partner >= 0 && team.ActiveAssistIndex == -1)
                    TryCallAssist(teamIdx, ref team, partner);
                Emit(SimEventKind.TeamHyperCombo, teamIdx, point.Position, team.AliveCount);
            }

            // 1. Hyper Combos (Lv3: 623+2Atk or Down+S+2Atk; Lv1B: 214+2Atk or Back+M+H; Lv1A: 236+2Atk or M+H)
            if (!inAir && (atkPressedCount >= 1 && atkHeldCount >= 2 || (pressed.HasFlag(InputButtons.M) && pressed.HasFlag(InputButtons.H))))
            {
                bool holdingBackDir = (point.FacingSign > 0 && input.Has(InputButtons.Left)) || (point.FacingSign < 0 && input.Has(InputButtons.Right));
                if (team.SuperMeter >= 3000 && ((input.Has(InputButtons.Down) && input.Has(InputButtons.S)) || history.MatchStrictDp(9)))
                    chosen = MoveKind.HyperLv3;
                else if (team.SuperMeter >= 1000 && (history.MatchSequence(SeqQcb) || (holdingBackDir && ((input.Has(InputButtons.M) && input.Has(InputButtons.H)) || (pressed.HasFlag(InputButtons.M) && pressed.HasFlag(InputButtons.H))))))
                    chosen = MoveKind.HyperLv1B;
                else if (team.SuperMeter >= 1000 && (history.MatchSequence(SeqQcf) || (input.Has(InputButtons.M) && input.Has(InputButtons.H)) || (pressed.HasFlag(InputButtons.M) && pressed.HasFlag(InputButtons.H))))
                    chosen = MoveKind.HyperLv1A;
            }

            // 2. Snapback (236 + A1/A2, 1 bar)
            if (chosen == MoveKind.None && !inAir && team.SuperMeter >= 1000 &&
                (pressed.HasFlag(InputButtons.A1) || pressed.HasFlag(InputButtons.A2)) &&
                history.MatchSequence(SeqQcf))
            {
                chosen = MoveKind.Snapback;
            }

            // 3. Specials & Unique Character Signature Command Move (22+Atk OR Down+S)
            if (chosen == MoveKind.None && !inAir && (atkPressedCount > 0 || pressed.HasFlag(InputButtons.S)))
            {
                if (history.MatchStrictDp(9))
                    chosen = MoveKind.SpecialAntiAir;
                else if (history.MatchSequence(SeqQcf, 12))
                    chosen = MoveKind.SpecialProjectile;
                else if (history.MatchSequence(SeqDownDown, 12))
                    chosen = MoveKind.SpecialCommand;
                else if (history.MatchSequence(SeqQcb, 12))
                    chosen = MoveKind.SpecialRush;
                else if (pressed.HasFlag(InputButtons.S))
                {
                    bool forward = (point.FacingSign > 0 && input.Has(InputButtons.Right)) || (point.FacingSign < 0 && input.Has(InputButtons.Left));
                    bool back = (point.FacingSign > 0 && input.Has(InputButtons.Left)) || (point.FacingSign < 0 && input.Has(InputButtons.Right));
                    if (input.Has(InputButtons.Down)) chosen = MoveKind.SpecialCommand;
                    else if (forward) chosen = MoveKind.SpecialProjectile;
                    else if (back) chosen = MoveKind.SpecialRush;
                    else chosen = MoveKind.Launcher;
                }
            }

            // 4. Normals (Air / Crouch / Stand)
            if (chosen == MoveKind.None)
            {
                if (inAir)
                {
                    if (pressed.HasFlag(InputButtons.S)) chosen = MoveKind.AirSpike;
                    else if (pressed.HasFlag(InputButtons.H)) chosen = MoveKind.AirHeavy;
                    else if (pressed.HasFlag(InputButtons.M)) chosen = MoveKind.AirMedium;
                    else if (pressed.HasFlag(InputButtons.L)) chosen = MoveKind.AirLight;
                }
                else if (crouching)
                {
                    if (pressed.HasFlag(InputButtons.H)) chosen = MoveKind.CrouchHeavy;
                    else if (pressed.HasFlag(InputButtons.M)) chosen = MoveKind.CrouchMedium;
                    else if (pressed.HasFlag(InputButtons.L)) chosen = MoveKind.CrouchLight;
                }
                else
                {
                    if (pressed.HasFlag(InputButtons.H)) chosen = MoveKind.Heavy;
                    else if (pressed.HasFlag(InputButtons.M)) chosen = MoveKind.Medium;
                    else if (pressed.HasFlag(InputButtons.L)) chosen = MoveKind.Light;
                }
            }

            if (chosen == MoveKind.None) return false;
            if (currentMove != MoveKind.None && !CanCancel(spec, currentMove, chosen, team.ComboHitCount)) return false;
            if (!spec.TryGetMove(chosen, out SimMoveSpec move)) return false;
            if (team.SuperMeter < move.MeterCost) return false;

            // Commit attack & consume buffered input
            team.BufferedPressed = InputButtons.None;
            team.BufferFramesRemaining = 0;
            team.SuperMeter -= move.MeterCost;
            point.ActionState = FighterActionState.Attack;
            point.ActiveMoveKind = chosen;
            point.VisualPose = move.Pose;
            point.MoveHasConnected = false;
            point.StateFrame = 0;

            if (move.InvulnerableStartup)
                point.InvulnFrames = move.StartupFrames + 2;

            if (move.SuperFreezeFrames > 0)
            {
                State.SuperFreezeFrames = move.SuperFreezeFrames;
                State.SuperFreezeTeam = teamIdx;
                Emit(SimEventKind.SuperFlash, teamIdx, point.Position, (int)chosen);
            }

            return true;
        }

        private static int GetCancelPriority(MoveKind kind)
        {
            switch (kind)
            {
                case MoveKind.Light:
                case MoveKind.CrouchLight:
                case MoveKind.AirLight: return 1;
                case MoveKind.Medium:
                case MoveKind.CrouchMedium:
                case MoveKind.AirMedium: return 2;
                case MoveKind.Heavy:
                case MoveKind.CrouchHeavy:
                case MoveKind.AirHeavy: return 3;
                case MoveKind.Launcher:
                case MoveKind.AirSpike: return 4;
                case MoveKind.SpecialProjectile:
                case MoveKind.SpecialAntiAir:
                case MoveKind.SpecialRush:
                case MoveKind.SpecialCommand: return 5;
                case MoveKind.HyperLv1A:
                case MoveKind.HyperLv1B:
                case MoveKind.HyperLv3: return 6;
                default: return 0;
            }
        }

        private static bool CanCancel(in SimFighterSpec spec, MoveKind from, MoveKind to, int comboHits)
        {
            int pFrom = GetCancelPriority(from);
            int pTo = GetCancelPriority(to);
            // Allow strict upward Magic Series (L->M->H->S->Special->Hyper) and Super Cancel (Lv1 -> Lv3)
            if (pTo > pFrom) return true;
            if ((from == MoveKind.HyperLv1A || from == MoveKind.HyperLv1B) && to == MoveKind.HyperLv3) return true;

            // Character-specific custom combo cancel traits!
            if ((spec.ComboTraits & FighterComboTrait.ReverseBeat) != 0 && pFrom >= 2 && pFrom <= 3 && pTo >= 1 && pTo < pFrom)
                return true;
            if ((spec.ComboTraits & FighterComboTrait.DoubleJabChain) != 0 && comboHits < 3 && pFrom == 1 && pTo == 1)
                return true;
            if ((spec.ComboTraits & FighterComboTrait.SpecialToSpecialCancel) != 0 &&
                from == MoveKind.SpecialCommand && (to == MoveKind.SpecialProjectile || to == MoveKind.SpecialRush || to == MoveKind.SpecialAntiAir))
                return true;
            if ((spec.ComboTraits & FighterComboTrait.GrapplerCancel) != 0 &&
                from == MoveKind.SpecialRush && to == MoveKind.SpecialCommand)
                return true;
            if ((spec.ComboTraits & FighterComboTrait.LongReachPoker) != 0 &&
                (from == MoveKind.CrouchHeavy || from == MoveKind.Heavy) && to == MoveKind.SpecialCommand)
                return true;

            return false;
        }

        private void HandleTagAndAssist(byte teamIdx, ref TeamState team, in PlayerFrameInput input, InputButtons pressed)
        {
            int partner1 = (team.ActivePointIndex + 1) % TeamState.TeamSize;
            int partner2 = (team.ActivePointIndex + 2) % TeamState.TeamSize;

            if (input.Has(InputButtons.A1))
            {
                team.TagHoldFramesA1++;
                if (team.TagHoldFramesA1 == TagHoldThresholdFrames && TeamState.GetSlot(ref team, partner1).IsAlive)
                {
                    ExecuteHardTag(teamIdx, ref team, partner1);
                    team.TagHoldFramesA1 = 0;
                }
            }
            else
            {
                if (team.TagHoldFramesA1 > 0 && team.TagHoldFramesA1 < TagHoldThresholdFrames)
                    TryCallAssist(teamIdx, ref team, partner1);
                team.TagHoldFramesA1 = 0;
            }

            if (input.Has(InputButtons.A2))
            {
                team.TagHoldFramesA2++;
                if (team.TagHoldFramesA2 == TagHoldThresholdFrames && TeamState.GetSlot(ref team, partner2).IsAlive)
                {
                    ExecuteHardTag(teamIdx, ref team, partner2);
                    team.TagHoldFramesA2 = 0;
                }
            }
            else
            {
                if (team.TagHoldFramesA2 > 0 && team.TagHoldFramesA2 < TagHoldThresholdFrames)
                    TryCallAssist(teamIdx, ref team, partner2);
                team.TagHoldFramesA2 = 0;
            }
        }

        private void TryCallAssist(byte teamIdx, ref TeamState team, int assistIndex)
        {
            if (team.ActiveAssistIndex != -1) return;
            ref FighterMemberState assist = ref TeamState.GetSlot(ref team, assistIndex);
            if (!assist.IsAlive || assist.AssistCooldownFrames > 0) return;

            ref FighterMemberState point = ref TeamState.GetActivePoint(ref team);
            ref readonly var spec = ref FighterRosterCatalog.Get(assist.CharacterId);

            team.ActiveAssistIndex = assistIndex;
            assist.FacingSign = point.FacingSign;
            assist.Position = new FxVec2(
                Fx32.Clamp(point.Position.X - Fx32.FromInt(point.FacingSign) * Fx32.FromMilli(1900), -StageHalfWidth, StageHalfWidth),
                Fx32.Zero);
            assist.ActionState = FighterActionState.AssistEntry;
            assist.ActiveMoveKind = assist.SelectedAssist == AssistSlotType.Alpha ? spec.AssistAlphaMove
                : (assist.SelectedAssist == AssistSlotType.Beta ? spec.AssistBetaMove : spec.AssistGammaMove);
            assist.MoveHasConnected = false;
            assist.StateFrame = 0;
            assist.AssistCooldownFrames = 210; // 3.5s cooldown
            Emit(SimEventKind.AssistCall, teamIdx, assist.Position, assistIndex);
        }

        private void UpdateAssistMember(byte teamIdx, ref TeamState team)
        {
            ref FighterMemberState assist = ref TeamState.GetSlot(ref team, team.ActiveAssistIndex);
            ref readonly var spec = ref FighterRosterCatalog.Get(assist.CharacterId);
            assist.StateFrame++;

            if (assist.ActionState == FighterActionState.AssistEntry)
            {
                assist.VisualPose = SpritePoseKind.Idle;
                if (assist.StateFrame >= 8)
                {
                    assist.ActionState = FighterActionState.AssistActive;
                    assist.StateFrame = 0;
                }
            }
            else if (assist.ActionState == FighterActionState.AssistActive)
            {
                if (spec.TryGetMove(assist.ActiveMoveKind, out SimMoveSpec move))
                {
                    assist.VisualPose = move.Pose;
                    if (move.SpawnsProjectile && assist.StateFrame == move.StartupFrames)
                        SpawnProjectile(teamIdx, assist.CharacterId, assist.Position, assist.FacingSign, move);

                    if (assist.StateFrame >= move.TotalFrames)
                    {
                        assist.ActionState = FighterActionState.AssistExit;
                        assist.StateFrame = 0;
                    }
                }
                else
                {
                    assist.ActionState = FighterActionState.AssistExit;
                    assist.StateFrame = 0;
                }
            }
            else if (assist.ActionState == FighterActionState.AssistExit)
            {
                assist.VisualPose = SpritePoseKind.Idle;
                if (assist.StateFrame >= 10)
                {
                    assist.ActionState = FighterActionState.Idle;
                    assist.Position = new FxVec2(Fx32.FromInt(teamIdx == 0 ? -12 : 12), Fx32.Zero);
                    team.ActiveAssistIndex = -1;
                }
            }
        }

        private void ExecuteDelayedHyperCombo(byte teamIdx, ref TeamState team, int targetIndex)
        {
            ref FighterMemberState outgoing = ref TeamState.GetActivePoint(ref team);
            FxVec2 pos = outgoing.Position;
            int facing = outgoing.FacingSign;

            outgoing.ActionState = FighterActionState.TagOut;
            outgoing.ActiveMoveKind = MoveKind.None;
            outgoing.Position = new FxVec2(Fx32.FromInt(teamIdx == 0 ? -12 : 12), Fx32.Zero);

            team.ActivePointIndex = targetIndex;
            team.SuperMeter -= 1000;

            ref FighterMemberState incoming = ref TeamState.GetActivePoint(ref team);
            incoming.Position = new FxVec2(pos.X, Fx32.Zero);
            incoming.Velocity = FxVec2.Zero;
            incoming.FacingSign = facing;
            incoming.ActionState = FighterActionState.Attack;
            incoming.ActiveMoveKind = MoveKind.HyperLv1A;
            incoming.VisualPose = SpritePoseKind.Special;
            incoming.MoveHasConnected = false;
            incoming.StateFrame = 0;
            incoming.InvulnFrames = 14;

            State.SuperFreezeFrames = 24;
            State.SuperFreezeTeam = teamIdx;
            Emit(SimEventKind.DelayedHyperCombo, teamIdx, incoming.Position, incoming.CharacterId);
        }

        private void ExecuteHardTag(byte teamIdx, ref TeamState team, int targetIndex)
        {
            ref FighterMemberState outgoing = ref TeamState.GetActivePoint(ref team);
            if (outgoing.ActionState == FighterActionState.Hitstun || outgoing.ActionState == FighterActionState.Launched)
                return;

            FxVec2 currentPos = outgoing.Position;
            int facing = outgoing.FacingSign;

            outgoing.ActionState = FighterActionState.TagOut;
            outgoing.Position = new FxVec2(Fx32.FromInt(teamIdx == 0 ? -12 : 12), Fx32.Zero);
            team.ActivePointIndex = targetIndex;

            ref FighterMemberState incoming = ref TeamState.GetActivePoint(ref team);
            incoming.Position = new FxVec2(currentPos.X, Fx32.Zero);
            incoming.Velocity = FxVec2.Zero;
            incoming.FacingSign = facing;
            incoming.ActionState = FighterActionState.TagIn;
            incoming.VisualPose = SpritePoseKind.Idle;
            incoming.StateFrame = 0;
            incoming.InvulnFrames = 10;
            Emit(SimEventKind.HardTag, teamIdx, incoming.Position, targetIndex);
        }

        private void SpawnProjectile(byte ownerTeam, int charId, FxVec2 origin, int facing, in SimMoveSpec move)
        {
            for (int i = 0; i < 4; i++)
            {
                ref ProjectileState proj = ref MatchSnapshot.GetProjectile(ref State, i);
                if (!proj.Active)
                {
                    proj = new ProjectileState
                    {
                        Active = true,
                        OwnerTeam = ownerTeam,
                        OwnerCharId = charId,
                        Position = new FxVec2(origin.X + Fx32.FromInt(facing) * Fx32.FromMilli(1250), origin.Y + Fx32.FromMilli(1350)),
                        VelocityX = Fx32.FromInt(facing) * move.ProjectileSpeed,
                        RemainingFrames = 110,
                        Damage = move.Damage,
                        ChipDamage = move.ChipDamage,
                        GuardDamage = move.GuardDamage,
                        HitstunFrames = move.HitstunFrames,
                        BlockstunFrames = move.BlockstunFrames,
                        IsHyper = move.MeterCost >= 1000
                    };
                    Emit(SimEventKind.ProjectileSpawn, ownerTeam, proj.Position, charId);
                    return;
                }
            }
        }

        private void UpdateProjectiles()
        {
            for (int i = 0; i < 4; i++)
            {
                ref ProjectileState p = ref MatchSnapshot.GetProjectile(ref State, i);
                if (!p.Active) continue;

                p.Position.X += p.VelocityX;
                p.RemainingFrames--;
                if (p.RemainingFrames <= 0 || Fx32.Abs(p.Position.X) > StageHalfWidth + Fx32.FromInt(2))
                    p.Active = false;
            }

            // Projectile-vs-Projectile Clash!
            for (int i = 0; i < 4; i++)
            {
                ref ProjectileState a = ref MatchSnapshot.GetProjectile(ref State, i);
                if (!a.Active) continue;
                for (int j = i + 1; j < 4; j++)
                {
                    ref ProjectileState b = ref MatchSnapshot.GetProjectile(ref State, j);
                    if (!b.Active || a.OwnerTeam == b.OwnerTeam) continue;
                    if (a.GetWorldHitbox().Overlaps(b.GetWorldHitbox()))
                    {
                        FxVec2 mid = new FxVec2((a.Position.X + b.Position.X) / Fx32.FromInt(2), (a.Position.Y + b.Position.Y) / Fx32.FromInt(2));
                        if (!a.IsHyper) a.Active = false;
                        if (!b.IsHyper) b.Active = false;
                        Emit(SimEventKind.ProjectileClash, 0, mid, 0);
                    }
                }
            }
        }

        private void ResolveCombatCollisions()
        {
            // Point vs Point attacks
            TryResolveMemberAttack(0, ref State.Team1, ref TeamState.GetActivePoint(ref State.Team1), 1, ref State.Team2, ref TeamState.GetActivePoint(ref State.Team2));
            TryResolveMemberAttack(1, ref State.Team2, ref TeamState.GetActivePoint(ref State.Team2), 0, ref State.Team1, ref TeamState.GetActivePoint(ref State.Team1));

            // Assist vs Opponent Point attacks
            if (State.Team1.ActiveAssistIndex >= 0)
            {
                ref FighterMemberState a1 = ref TeamState.GetSlot(ref State.Team1, State.Team1.ActiveAssistIndex);
                if (a1.ActionState == FighterActionState.AssistActive)
                    TryResolveMemberAttack(0, ref State.Team1, ref a1, 1, ref State.Team2, ref TeamState.GetActivePoint(ref State.Team2));
            }
            if (State.Team2.ActiveAssistIndex >= 0)
            {
                ref FighterMemberState a2 = ref TeamState.GetSlot(ref State.Team2, State.Team2.ActiveAssistIndex);
                if (a2.ActionState == FighterActionState.AssistActive)
                    TryResolveMemberAttack(1, ref State.Team2, ref a2, 0, ref State.Team1, ref TeamState.GetActivePoint(ref State.Team1));
            }

            // Projectile collisions
            for (int i = 0; i < 4; i++)
            {
                ref ProjectileState p = ref MatchSnapshot.GetProjectile(ref State, i);
                if (!p.Active) continue;

                byte defTeamIdx = p.OwnerTeam == 0 ? (byte)1 : (byte)0;
                ref TeamState atkTeam = ref (p.OwnerTeam == 0 ? ref State.Team1 : ref State.Team2);
                ref TeamState defTeam = ref (defTeamIdx == 0 ? ref State.Team1 : ref State.Team2);
                ref FighterMemberState def = ref TeamState.GetActivePoint(ref defTeam);

                if (!def.IsAlive || def.InvulnFrames > 0) continue;

                if (p.GetWorldHitbox().Overlaps(def.GetWorldHurtbox()))
                {
                    var synthMove = new SimMoveSpec
                    {
                        Height = HitHeightKind.Mid,
                        Damage = p.Damage,
                        ChipDamage = p.ChipDamage,
                        GuardDamage = p.GuardDamage,
                        MeterGain = 45,
                        HitstunFrames = p.HitstunFrames,
                        BlockstunFrames = p.BlockstunFrames,
                        HitstopFrames = p.IsHyper ? 8 : 4,
                        Knockback = new FxVec2(Fx32.FromMilli(p.VelocityX.Raw > 0 ? 180 : -180), Fx32.FromMilli(p.IsHyper ? 200 : 0)),
                        Launches = p.IsHyper
                    };
                    ApplyHitOrBlock(p.OwnerTeam, ref atkTeam, defTeamIdx, ref defTeam, ref def, synthMove, p.VelocityX.Raw >= 0 ? 1 : -1, p.Position);
                    p.Active = false;
                }
            }
        }

        private void TryResolveMemberAttack(
            byte atkTeamIdx, ref TeamState atkTeam, ref FighterMemberState atk,
            byte defTeamIdx, ref TeamState defTeam, ref FighterMemberState def)
        {
            if (atk.MoveHasConnected || !def.IsAlive || def.InvulnFrames > 0) return;
            if (atk.ActionState != FighterActionState.Attack && atk.ActionState != FighterActionState.AssistActive) return;

            ref readonly var spec = ref FighterRosterCatalog.Get(atk.CharacterId);
            if (!spec.TryGetMove(atk.ActiveMoveKind, out SimMoveSpec move)) return;
            if (!move.IsActiveAt(atk.StateFrame)) return;

            FxRect worldHitbox = ToWorldBox(atk.Position, atk.FacingSign, move.LocalHitbox);
            FxRect worldHurtbox = def.GetWorldHurtbox();
            if (!worldHitbox.Overlaps(worldHurtbox)) return;

            atk.MoveHasConnected = true;
            FxVec2 impactPos = new FxVec2((worldHitbox.MinX + worldHitbox.MaxX) / Fx32.FromInt(2), (worldHitbox.MinY + worldHitbox.MaxY) / Fx32.FromInt(2));
            ApplyHitOrBlock(atkTeamIdx, ref atkTeam, defTeamIdx, ref defTeam, ref def, move, atk.FacingSign, impactPos);
        }

        private void ApplyHitOrBlock(
            byte atkTeamIdx, ref TeamState atkTeam,
            byte defTeamIdx, ref TeamState defTeam, ref FighterMemberState def,
            in SimMoveSpec move, int atkFacing, FxVec2 impactPos)
        {
            bool holdingBack = (def.FacingSign > 0 && defTeam.PrevButtons.HasFlag(InputButtons.Left)) ||
                               (def.FacingSign < 0 && defTeam.PrevButtons.HasFlag(InputButtons.Right));
            bool holdingDown = defTeam.PrevButtons.HasFlag(InputButtons.Down);
            bool canDefend = def.ActionState == FighterActionState.Idle ||
                             def.ActionState == FighterActionState.WalkBack ||
                             def.ActionState == FighterActionState.Crouch ||
                             def.ActionState == FighterActionState.Airborne ||
                             def.ActionState == FighterActionState.GuardStand ||
                             def.ActionState == FighterActionState.GuardCrouch ||
                             def.ActionState == FighterActionState.GuardAir;

            bool blocked = holdingBack && canDefend && move.Height != HitHeightKind.Unblockable;
            if (blocked && def.Position.Y == Fx32.Zero)
            {
                if (move.Height == HitHeightKind.Low && !holdingDown) blocked = false;
                if (move.Height == HitHeightKind.Overhead && holdingDown) blocked = false;
            }

            atkTeam.SuperMeter = Math.Min(MaxSuperMeter, atkTeam.SuperMeter + move.MeterGain);
            defTeam.SuperMeter = Math.Min(MaxSuperMeter, defTeam.SuperMeter + move.MeterGain / 2);
            State.GlobalHitstopFrames = Math.Max(State.GlobalHitstopFrames, move.HitstopFrames);

            if (blocked)
            {
                def.CurrentHealth = Math.Max(1, def.CurrentHealth - move.ChipDamage);
                int guardHit = move.ArmorBreak ? move.GuardDamage * 2 : move.GuardDamage;
                def.GuardGauge -= guardHit;
                def.BlockstunFrames = move.BlockstunFrames;
                def.Position.X = Fx32.Clamp(def.Position.X + Fx32.FromInt(atkFacing) * Fx32.FromMilli(320), -StageHalfWidth, StageHalfWidth);

                if (def.GuardGauge <= 0)
                {
                    def.GuardGauge = 0;
                    def.ActionState = FighterActionState.GuardCrush;
                    def.VisualPose = SpritePoseKind.Hitstun;
                    def.StateFrame = 0;
                    Emit(SimEventKind.GuardCrush, defTeamIdx, impactPos, 0);
                }
                else
                {
                    def.ActionState = def.Position.Y > Fx32.Zero
                        ? FighterActionState.GuardAir
                        : (holdingDown ? FighterActionState.GuardCrouch : FighterActionState.GuardStand);
                    def.VisualPose = SpritePoseKind.Guard;
                    Emit(SimEventKind.Block, defTeamIdx, impactPos, move.ChipDamage);
                }
                return;
            }

            // First Attack arcade bonus (+250 Super Meter & kinetic banner)
            if (!State.FirstAttackAwarded)
            {
                State.FirstAttackAwarded = true;
                atkTeam.SuperMeter = Math.Min(MaxSuperMeter, atkTeam.SuperMeter + 250);
                Emit(SimEventKind.FirstAttack, atkTeamIdx, impactPos, 250);
            }

            // Clean Hit! Apply MvC3 Combo Damage Scaling + Factor Viral boost
            atkTeam.ComboHitCount++;
            if (atkTeam.ComboHitCount > atkTeam.MaxComboAchieved)
                atkTeam.MaxComboAchieved = atkTeam.ComboHitCount;
            int scalePct = Math.Max(25, 100 - (atkTeam.ComboHitCount - 1) * 9);
            int fvPct = atkTeam.FactorViralFramesRemaining > 0 ? 130 : 100;
            int finalDmg = (int)((long)move.Damage * scalePct * fvPct / 10000L);

            def.CurrentHealth = Math.Max(0, def.CurrentHealth - finalDmg);
            // 30% of lost health remains recoverable red health while on bench
            int permDmg = (finalDmg * 70) / 100;
            def.RedRecoverableHealth = Math.Max(def.CurrentHealth, def.RedRecoverableHealth - permDmg);
            atkTeam.ComboTotalDamage += finalDmg;
            atkTeam.TotalDamageDealt += finalDmg;
            def.FlashFrames = 6;

            // Character-specific Signature Move bonuses: Meter Steal & Self Heal
            if (move.StealMeter > 0)
            {
                int stolen = Math.Min(defTeam.SuperMeter, move.StealMeter);
                defTeam.SuperMeter -= stolen;
                atkTeam.SuperMeter = Math.Min(MaxSuperMeter, atkTeam.SuperMeter + stolen);
            }
            if (move.HealSelf > 0)
            {
                ref FighterMemberState attackerPt = ref TeamState.GetActivePoint(ref atkTeam);
                attackerPt.CurrentHealth = Math.Min(attackerPt.MaxHealth, attackerPt.CurrentHealth + move.HealSelf);
                attackerPt.RedRecoverableHealth = Math.Max(attackerPt.RedRecoverableHealth, attackerPt.CurrentHealth);
            }

            // Snapback forced switch
            if (move.IsSnapback && defTeam.AliveCount > 1)
            {
                int nextIdx = defTeam.FindNextAliveIndex(defTeam.ActivePointIndex);
                if (nextIdx >= 0)
                {
                    def.ActionState = FighterActionState.TagOut;
                    def.Position = new FxVec2(Fx32.FromInt(defTeamIdx == 0 ? -12 : 12), Fx32.Zero);
                    defTeam.ActivePointIndex = nextIdx;
                    ref FighterMemberState forced = ref TeamState.GetActivePoint(ref defTeam);
                    forced.Position = new FxVec2(Fx32.FromInt(defTeamIdx == 0 ? -6 : 6), Fx32.FromMilli(2200));
                    forced.Velocity = new FxVec2(Fx32.FromInt(defTeamIdx == 0 ? 160 : -160), Fx32.Zero);
                    forced.ActionState = FighterActionState.Airborne;
                    forced.InvulnFrames = 18;
                    Emit(SimEventKind.Snapback, defTeamIdx, impactPos, nextIdx);
                    return;
                }
            }

            if (def.CurrentHealth <= 0)
            {
                def.IsAlive = false;
                def.ActionState = FighterActionState.KO;
                def.VisualPose = SpritePoseKind.Hitstun;
                def.Velocity = new FxVec2(Fx32.FromInt(atkFacing) * Fx32.FromMilli(280), Fx32.FromMilli(320));
                Emit(SimEventKind.CharacterKO, defTeamIdx, impactPos, def.CharacterId);

                // Auto-tag next alive teammate in 3v3!
                int nextAlive = defTeam.FindNextAliveIndex(defTeam.ActivePointIndex);
                if (nextAlive >= 0)
                {
                    defTeam.ActivePointIndex = nextAlive;
                    ref FighterMemberState incoming = ref TeamState.GetActivePoint(ref defTeam);
                    incoming.Position = new FxVec2(Fx32.FromInt(defTeamIdx == 0 ? -5 : 5), Fx32.FromMilli(2600));
                    incoming.Velocity = FxVec2.Zero;
                    incoming.ActionState = FighterActionState.Airborne;
                    incoming.InvulnFrames = 30;
                    atkTeam.ComboHitCount = 0;
                    atkTeam.ComboTotalDamage = 0;
                }
                return;
            }

            // Apply Knockback / Launch / WallBounce / GroundBounce
            def.HitstunFrames = move.HitstunFrames;
            def.StateFrame = 0;
            def.VisualPose = SpritePoseKind.Hitstun;
            def.Velocity = new FxVec2(Fx32.FromInt(atkFacing) * move.Knockback.X, move.Knockback.Y);
            def.ActionState = (move.Launches || def.Position.Y > Fx32.Zero || move.Knockback.Y > Fx32.Zero)
                ? FighterActionState.Launched
                : FighterActionState.Hitstun;

            if (move.CausesGroundBounce && !def.HasUsedGroundBounce)
            {
                def.HasUsedGroundBounce = true;
                def.Velocity.Y = Fx32.FromMilli(340);
                Emit(SimEventKind.GroundBounce, defTeamIdx, impactPos, finalDmg);
            }
            else if (move.CausesWallBounce && !def.HasUsedWallBounce)
            {
                def.HasUsedWallBounce = true;
                Emit(SimEventKind.WallBounce, defTeamIdx, impactPos, finalDmg);
            }
            else if (move.Launches)
            {
                Emit(SimEventKind.Launcher, atkTeamIdx, impactPos, finalDmg);
            }
            else
            {
                Emit(move.Damage >= 70000 ? SimEventKind.HitHeavy : SimEventKind.HitLight, atkTeamIdx, impactPos, finalDmg);
            }
        }

        private void ApplyPhysics(ref FighterMemberState fighter, ref TeamState oppTeam, byte teamIdx)
        {
            fighter.Position.X += fighter.Velocity.X;

            if (fighter.Position.Y > Fx32.Zero || fighter.Velocity.Y.Raw != 0)
            {
                fighter.Velocity.Y += Gravity;
                fighter.Position.Y += fighter.Velocity.Y;

                if (fighter.Position.Y <= Fx32.Zero)
                {
                    fighter.Position.Y = Fx32.Zero;
                    fighter.Velocity = FxVec2.Zero;
                    if (fighter.ActionState == FighterActionState.Airborne)
                    {
                        fighter.ActionState = FighterActionState.Idle;
                        fighter.VisualPose = SpritePoseKind.Idle;
                    }
                }
            }
            else
            {
                // Ground friction
                fighter.Velocity.X = new Fx32((fighter.Velocity.X.Raw * 7) / 10);
            }

            // Wall bounce check on stage boundary
            if (fighter.ActionState == FighterActionState.Launched &&
                Fx32.Abs(fighter.Position.X) >= StageHalfWidth &&
                Fx32.Abs(fighter.Velocity.X) > Fx32.FromMilli(220))
            {
                fighter.Velocity.X = -new Fx32(fighter.Velocity.X.Raw / 2);
                fighter.Velocity.Y = Fx32.FromMilli(260);
            }

            fighter.Position.X = Fx32.Clamp(fighter.Position.X, -StageHalfWidth, StageHalfWidth);
        }

        private static FxRect ToWorldBox(FxVec2 pos, int facing, in FxRect local)
        {
            if (facing >= 0)
                return new FxRect(pos.X + local.MinX, pos.Y + local.MinY, pos.X + local.MaxX, pos.Y + local.MaxY);
            return new FxRect(pos.X - local.MaxX, pos.Y + local.MinY, pos.X - local.MinX, pos.Y + local.MaxY);
        }

        private static void ResolvePushboxesAndBounds(ref FighterMemberState p1, ref FighterMemberState p2)
        {
            // Evasive Roll passes cleanly through opponent pushbox (KOF / CVS2 roll-through!)
            bool rolling = p1.ActionState == FighterActionState.RollForward || p1.ActionState == FighterActionState.RollBack ||
                           p2.ActionState == FighterActionState.RollForward || p2.ActionState == FighterActionState.RollBack;
            if (!rolling)
            {
                Fx32 minDist = PushboxHalfWidth + PushboxHalfWidth;
                Fx32 dx = p2.Position.X - p1.Position.X;
                Fx32 absDx = Fx32.Abs(dx);

                if (absDx < minDist && Fx32.Abs(p1.Position.Y - p2.Position.Y) < Fx32.FromMilli(2100))
                {
                    Fx32 push = (minDist - absDx) / Fx32.FromInt(2);
                    if (dx.Raw >= 0)
                    {
                        p1.Position.X -= push;
                        p2.Position.X += push;
                    }
                    else
                    {
                        p1.Position.X += push;
                        p2.Position.X -= push;
                    }
                }
            }

            p1.Position.X = Fx32.Clamp(p1.Position.X, -StageHalfWidth, StageHalfWidth);
            p2.Position.X = Fx32.Clamp(p2.Position.X, -StageHalfWidth, StageHalfWidth);
        }

        private static void UpdateFacing(ref FighterMemberState p1, ref FighterMemberState p2)
        {
            if (p1.Position.Y == Fx32.Zero && (p1.ActionState == FighterActionState.Idle || p1.ActionState == FighterActionState.WalkForward || p1.ActionState == FighterActionState.WalkBack))
                p1.FacingSign = p2.Position.X >= p1.Position.X ? 1 : -1;

            if (p2.Position.Y == Fx32.Zero && (p2.ActionState == FighterActionState.Idle || p2.ActionState == FighterActionState.WalkForward || p2.ActionState == FighterActionState.WalkBack))
                p2.FacingSign = p1.Position.X >= p2.Position.X ? 1 : -1;
        }

        private void CheckMatchOutcome()
        {
            int a1 = State.Team1.AliveCount;
            int a2 = State.Team2.AliveCount;
            if (a1 == 0 && a2 == 0)
            {
                State.Outcome = MatchOutcome.Draw;
                Emit(SimEventKind.MatchEnd, 0, FxVec2.Zero, 0);
            }
            else if (a2 == 0)
            {
                State.Outcome = MatchOutcome.Team1Wins;
                TeamState.GetActivePoint(ref State.Team1).VisualPose = SpritePoseKind.Victory;
                Emit(SimEventKind.MatchEnd, 0, FxVec2.Zero, 1);
            }
            else if (a1 == 0)
            {
                State.Outcome = MatchOutcome.Team2Wins;
                TeamState.GetActivePoint(ref State.Team2).VisualPose = SpritePoseKind.Victory;
                Emit(SimEventKind.MatchEnd, 1, FxVec2.Zero, 2);
            }
        }

        private void ResolveTimeOver()
        {
            int hp1 = State.Team1.Slot0.CurrentHealth + State.Team1.Slot1.CurrentHealth + State.Team1.Slot2.CurrentHealth;
            int hp2 = State.Team2.Slot0.CurrentHealth + State.Team2.Slot1.CurrentHealth + State.Team2.Slot2.CurrentHealth;
            State.Outcome = hp1 > hp2 ? MatchOutcome.Team1Wins : (hp2 > hp1 ? MatchOutcome.Team2Wins : MatchOutcome.Draw);
            Emit(SimEventKind.MatchEnd, 0, FxVec2.Zero, (int)State.Outcome);
        }

        private void Emit(SimEventKind kind, byte teamIdx, FxVec2 pos, int value)
        {
            FrameEvents.Add(new SimEvent { Kind = kind, TeamIndex = teamIdx, WorldPos = pos, Value = value });
        }
    }
}
