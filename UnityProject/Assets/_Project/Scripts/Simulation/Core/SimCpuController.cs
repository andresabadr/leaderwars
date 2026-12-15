namespace Fighter.Simulation.Core
{
    /// <summary>
    /// Deterministic CPU AI controller for Arcade, Versus CPU, and Training Sparring modes.
    /// Uses pure integer LCG state (zero System.Random / UnityEngine.Random) to preserve determinism.
    /// </summary>
    public sealed class SimCpuController
    {
        private uint _seed;
        private int _comboStep;
        private int _cooldown;

        public SimCpuController(uint seed = 0x5F3759DFu) => _seed = seed;

        private uint NextRand()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return _seed >> 16;
        }

        public PlayerFrameInput ComputeInput(in MatchSnapshot snap, int cpuTeamIndex, int difficulty = 2)
        {
            var myTeam = cpuTeamIndex == 0 ? snap.Team1 : snap.Team2;
            var oppTeam = cpuTeamIndex == 0 ? snap.Team2 : snap.Team1;
            var me = myTeam.GetActivePointCopy();
            var opp = oppTeam.GetActivePointCopy();

            InputButtons btn = InputButtons.None;
            Fx32 dist = Fx32.Abs(opp.Position.X - me.Position.X);
            InputButtons forward = me.FacingSign > 0 ? InputButtons.Right : InputButtons.Left;
            InputButtons back = me.FacingSign > 0 ? InputButtons.Left : InputButtons.Right;

            if (_cooldown > 0) _cooldown--;

            // Defensive reaction when opponent is attacking up close
            if (opp.ActionState == FighterActionState.Attack && dist < Fx32.FromMilli(2600))
            {
                if ((NextRand() % 100) < (35 + difficulty * 18))
                    return new PlayerFrameInput { Frame = snap.Frame + 1, Buttons = back };
            }

            // Close range Magic Series offense
            if (dist < Fx32.FromMilli(2100))
            {
                if (_cooldown == 0)
                {
                    switch (_comboStep)
                    {
                        case 0: btn |= InputButtons.L; _comboStep = 1; _cooldown = 6; break;
                        case 1: btn |= InputButtons.M; _comboStep = 2; _cooldown = 9; break;
                        case 2: btn |= InputButtons.H; _comboStep = 3; _cooldown = 12; break;
                        case 3:
                            if (myTeam.SuperMeter >= 1000 && (NextRand() % 100) < 45)
                                btn |= InputButtons.M | InputButtons.H;
                            else
                                btn |= InputButtons.S;
                            _comboStep = 0;
                            _cooldown = 22;
                            break;
                    }
                }
            }
            else if (dist < Fx32.FromMilli(5500))
            {
                // Mid range: approach, fire projectile, or call assist
                uint roll = NextRand() % 100;
                if (_cooldown == 0 && roll < 8)
                {
                    btn |= forward | InputButtons.S; // Projectile special
                    _cooldown = 28;
                }
                else if (_cooldown == 0 && roll < 13 && myTeam.ActiveAssistIndex == -1)
                {
                    btn |= InputButtons.A1;
                    _cooldown = 20;
                }
                else
                {
                    btn |= forward;
                }
            }
            else
            {
                // Far range: walk or dash in
                btn |= forward;
                if (_cooldown == 0 && (NextRand() % 100) < 10)
                {
                    btn |= InputButtons.L | InputButtons.M;
                    _cooldown = 18;
                }
            }

            return new PlayerFrameInput { Frame = snap.Frame + 1, Buttons = btn };
        }
    }
}
