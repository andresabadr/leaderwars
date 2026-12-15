using NUnit.Framework;
using Fighter.Simulation.Core;
using Fighter.Netcode;

namespace Fighter.Tests.EditMode
{
    public class SimulationDeterminismTests
    {
        private static MatchSnapshot CreateStandardMatch() =>
            SimulationRunner.CreateDefault3v3Match(
                new[] { FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdTheDon },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma },
                new byte[] { 0, 1, 2 },
                new[] { FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdTheTsar },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma },
                new byte[] { 3, 4, 5 });

        [Test]
        public void DeterministicReplay_ProducesBitExactChecksum()
        {
            var simA = new SimulationRunner();
            var simB = new SimulationRunner();
            var initial = CreateStandardMatch();
            simA.InitializeMatch(initial);
            simB.InitializeMatch(initial);

            var cpu1A = new SimCpuController(101u);
            var cpu2A = new SimCpuController(202u);
            var cpu1B = new SimCpuController(101u);
            var cpu2B = new SimCpuController(202u);

            for (int f = 0; f < 600; f++)
            {
                simA.StepFrame(cpu1A.ComputeInput(simA.State, 0), cpu2A.ComputeInput(simA.State, 1));
                simB.StepFrame(cpu1B.ComputeInput(simB.State, 0), cpu2B.ComputeInput(simB.State, 1));
                Assert.AreEqual(simA.State.ComputeChecksum(), simB.State.ComputeChecksum(), $"Desync at frame {f + 1}");
            }
        }

        [Test]
        public void RollbackUnderLatency_MatchesZeroLatencySimulation()
        {
            var initial = CreateStandardMatch();

            // Reference zero-latency run
            var refSim = new SimulationRunner();
            refSim.InitializeMatch(initial);

            // Two rollback peers with 3 frames (~100ms RTT) latency
            var simP1 = new SimulationRunner();
            var simP2 = new SimulationRunner();
            simP1.InitializeMatch(initial);
            simP2.InitializeMatch(initial);

            var (t1, t2) = SimulatedLatencyTransport.CreatePair(oneWayDelayTicks: 3);
            var rb1 = new RollbackManager(simP1, t1, localPlayerIndex: 0, inputDelayFrames: 0);
            var rb2 = new RollbackManager(simP2, t2, localPlayerIndex: 1, inputDelayFrames: 0);

            var p1Script = new InputButtons[] { InputButtons.Right, InputButtons.Right | InputButtons.L, InputButtons.Right | InputButtons.M, InputButtons.S };
            var p2Script = new InputButtons[] { InputButtons.Left, InputButtons.Left | InputButtons.L, InputButtons.Down | InputButtons.M, InputButtons.A1 };

            const int totalFrames = 180;
            for (int f = 1; f <= totalFrames; f++)
            {
                InputButtons b1 = p1Script[(f / 15) % p1Script.Length];
                InputButtons b2 = p2Script[(f / 13) % p2Script.Length];

                refSim.StepFrame(new PlayerFrameInput { Frame = f, Buttons = b1 }, new PlayerFrameInput { Frame = f, Buttons = b2 });
                rb1.AdvanceFrame(b1);
                rb2.AdvanceFrame(b2);
            }

            // Drain final 6 idle frames so delayed packets arrive and rollback settles
            for (int f = totalFrames + 1; f <= totalFrames + 8; f++)
            {
                refSim.StepFrame(new PlayerFrameInput { Frame = f, Buttons = InputButtons.None }, new PlayerFrameInput { Frame = f, Buttons = InputButtons.None });
                rb1.AdvanceFrame(InputButtons.None);
                rb2.AdvanceFrame(InputButtons.None);
            }

            Assert.Greater(rb1.RollbackCount, 0, "Expected rollback events under latency.");
            Assert.AreEqual(refSim.State.ComputeChecksum(), simP1.State.ComputeChecksum(), "P1 rollback diverged from reference!");
            Assert.AreEqual(refSim.State.ComputeChecksum(), simP2.State.ComputeChecksum(), "P2 rollback diverged from reference!");
        }

        [Test]
        public void TagTeam_AssistAndHardTag_FunctionDeterministically()
        {
            var sim = new SimulationRunner();
            sim.InitializeMatch(CreateStandardMatch());

            // Quick tap A1 -> Assist call
            sim.StepFrame(new PlayerFrameInput { Frame = 1, Buttons = InputButtons.A1 }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = 2, Buttons = InputButtons.None }, default);
            Assert.AreEqual(1, sim.State.Team1.ActiveAssistIndex, "Assist 1 should be summoned.");

            // Hold A2 for TagHoldThresholdFrames -> Hard Tag to Slot 2
            for (int i = 0; i < SimulationRunner.TagHoldThresholdFrames + 1; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = 3 + i, Buttons = InputButtons.A2 }, default);

            Assert.AreEqual(2, sim.State.Team1.ActivePointIndex, "Hard Tag should switch point fighter to Slot 2.");
        }

        [Test]
        public void MagicSeries_InputBufferDuringHitstop_ChainsIntoLauncher()
        {
            var sim = new SimulationRunner();
            sim.InitializeMatch(CreateStandardMatch());
            int f = 0;

            // Walk into close range
            for (int i = 0; i < 50; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.Right }, default);

            // Press L, wait for connect, press M during hitstop, wait, press S Launcher
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.L }, default);
            for (int i = 0; i < 6; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.M }, default);
            for (int i = 0; i < 14; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.S }, default);
            bool launched = false;
            for (int i = 0; i < 30; i++)
            {
                sim.StepFrame(new PlayerFrameInput { Frame = ++f }, default);
                if (sim.State.Team2.GetActivePointCopy().Position.Y > Fx32.FromMilli(250))
                    launched = true;
            }

            Assert.GreaterOrEqual(sim.State.Team1.MaxComboAchieved, 3, "Magic Series L -> M -> S should combo cleanly.");
            Assert.IsTrue(launched, "Launcher S should launch opponent airborne.");
        }

        [Test]
        public void WalkForwardThenQcf236_FiresProjectileInsteadOfDP()
        {
            var sim = new SimulationRunner();
            sim.InitializeMatch(CreateStandardMatch());
            int f = 0;

            // Walk forward 20 frames (previously caused DP 623 to steal QCF 236)
            for (int i = 0; i < 20; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.Right }, default);

            // Clean neutral pause 2 frames then 2 -> 3 -> 6 + L
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.None }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.None }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.Down }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.Down | InputButtons.Right }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.Right | InputButtons.L }, default);

            bool projSpawned = false;
            for (int i = 0; i < 16; i++)
            {
                sim.StepFrame(new PlayerFrameInput { Frame = ++f }, default);
                if (sim.State.Proj0.Active || sim.State.Proj1.Active)
                    projSpawned = true;
            }

            Assert.IsTrue(projSpawned, "Walking forward then inputting QCF (236+L) must fire projectile, not DP.");
        }

        [Test]
        public void EvasiveRollAndDirectionalJump_And13UniqueWorldLeaders_FunctionDeterministically()
        {
            Assert.AreEqual(13, FighterRosterCatalog.Count, "Expected 13 100%-unique World Leaders (including Queen Elizabeth & King Charles, zero clones).");

            var sim = new SimulationRunner();
            sim.InitializeMatch(SimulationRunner.CreateDefault3v3Match(
                new[] { FighterRosterCatalog.IdQueenElizabeth, FighterRosterCatalog.IdKingCharles, FighterRosterCatalog.IdSupremeMarshal },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 },
                new[] { FighterRosterCatalog.IdJadeDragon, FighterRosterCatalog.IdLaDoctora, FighterRosterCatalog.IdTheChainsaw },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 }));

            // 1. Trigger Forward Evasive Roll
            sim.StepFrame(new PlayerFrameInput { Frame = 1, Buttons = InputButtons.Right | InputButtons.Roll }, default);
            Assert.AreEqual(FighterActionState.RollForward, TeamState.GetActivePoint(ref sim.State.Team1).ActionState);
            Assert.Greater(TeamState.GetActivePoint(ref sim.State.Team1).InvulnFrames, 0);

            for (int f = 2; f <= 20; f++)
                sim.StepFrame(new PlayerFrameInput { Frame = f }, default);
            Assert.AreEqual(FighterActionState.Idle, TeamState.GetActivePoint(ref sim.State.Team1).ActionState);

            // 2. Trigger Forward Diagonal Jump (JumpDir == +1) & P2 Backflip (JumpDir == -1)
            sim.StepFrame(
                new PlayerFrameInput { Frame = 21, Buttons = InputButtons.Up | InputButtons.Right },
                new PlayerFrameInput { Frame = 21, Buttons = InputButtons.Up | InputButtons.Right });
            Assert.AreEqual(FighterActionState.Airborne, TeamState.GetActivePoint(ref sim.State.Team1).ActionState);
            Assert.AreEqual(1, TeamState.GetActivePoint(ref sim.State.Team1).JumpDir, "P1 jumping right while facing right should be forward somersault (+1).");
            Assert.AreEqual(-1, TeamState.GetActivePoint(ref sim.State.Team2).JumpDir, "P2 jumping right while facing left should be backflip (-1).");
        }
    }
}
