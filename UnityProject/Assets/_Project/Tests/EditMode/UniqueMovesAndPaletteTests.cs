using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Fighter.Core;
using Fighter.Characters;
using Fighter.UI;
using Fighter.Combat;
using Fighter.Presentation;
using Fighter.Simulation.Core;

namespace Fighter.Tests.EditMode
{
    public class UniqueMovesAndPaletteTests
    {
        [Test]
        public void All13Fighters_HaveUniqueSignatureMoves_SecondaryHypers_AndCustomCombos()
        {
            Assert.AreEqual(13, FighterRosterCatalog.Count);

            var sigNames = new HashSet<string>();
            var hyper1BNames = new HashSet<string>();
            var comboNames = new HashSet<string>();

            for (int id = 0; id < FighterRosterCatalog.Count; id++)
            {
                ref readonly var spec = ref FighterRosterCatalog.Get(id);
                Assert.IsFalse(string.IsNullOrEmpty(spec.SignatureMoveName), $"Fighter {id} missing SignatureMoveName");
                Assert.IsFalse(string.IsNullOrEmpty(spec.SecondaryHyperName), $"Fighter {id} missing SecondaryHyperName");
                Assert.IsFalse(string.IsNullOrEmpty(spec.CustomComboName), $"Fighter {id} missing CustomComboName");
                Assert.IsFalse(string.IsNullOrEmpty(spec.CustomComboRoute), $"Fighter {id} missing CustomComboRoute");
                Assert.AreNotEqual(FighterComboTrait.None, spec.ComboTraits, $"Fighter {id} must have a custom ComboTrait");

                Assert.IsTrue(sigNames.Add(spec.SignatureMoveName), $"Duplicate SignatureMoveName on {spec.DisplayName}");
                Assert.IsTrue(hyper1BNames.Add(spec.SecondaryHyperName), $"Duplicate SecondaryHyperName on {spec.DisplayName}");
                Assert.IsTrue(comboNames.Add(spec.CustomComboName), $"Duplicate CustomComboName on {spec.DisplayName}");

                Assert.IsTrue(spec.TryGetMove(MoveKind.SpecialCommand, out SimMoveSpec cmdMove), $"Fighter {id} missing SpecialCommand");
                Assert.AreEqual(spec.SignatureMoveName, cmdMove.Name);

                Assert.IsTrue(spec.TryGetMove(MoveKind.HyperLv1B, out SimMoveSpec hyper1B), $"Fighter {id} missing HyperLv1B");
                Assert.AreEqual(spec.SecondaryHyperName, hyper1B.Name);
                Assert.AreEqual(1000, hyper1B.MeterCost);
            }
        }

        [Test]
        public void UniqueMovesAndCustomCombos_ExecuteDeterministicallyInSimulation()
        {
            // 1. Test ReverseBeat (H -> M) + Crossup Teleport SpecialCommand (Down+S) on The Chainsaw (5)!
            var sim = new SimulationRunner();
            sim.InitializeMatch(SimulationRunner.CreateDefault3v3Match(
                new[] { FighterRosterCatalog.IdTheChainsaw, FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdLaDoctora },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 },
                new[] { FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdKingCharles, FighterRosterCatalog.IdJadeDragon },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 }));

            int f = 0;
            // Walk close to opponent
            for (int i = 0; i < 36; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.Right }, default);

            // Reverse Beat: H -> M!
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.H }, default);
            for (int i = 0; i < 15; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f }, default);
            sim.StepFrame(new PlayerFrameInput { Frame = ++f, Buttons = InputButtons.M }, default);
            for (int i = 0; i < 12; i++)
                sim.StepFrame(new PlayerFrameInput { Frame = ++f }, default);
            Assert.GreaterOrEqual(sim.State.Team1.MaxComboAchieved, 2, "The Chainsaw ReverseBeat (H -> M) must combo!");

            // Reset cleanly and verify Crossup Teleport SpecialCommand (Down+S) blinks behind opponent!
            var simTp = new SimulationRunner();
            simTp.InitializeMatch(SimulationRunner.CreateDefault3v3Match(
                new[] { FighterRosterCatalog.IdLeStratege, FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdTheChainsaw },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 },
                new[] { FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdKingCharles, FighterRosterCatalog.IdJadeDragon },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 }));

            Fx32 p2StartX = simTp.State.Team2.GetActivePointCopy().Position.X;
            Assert.Less(simTp.State.Team1.GetActivePointCopy().Position.X.Raw, p2StartX.Raw);

            simTp.StepFrame(new PlayerFrameInput { Frame = 1, Buttons = InputButtons.Down | InputButtons.S }, default);
            Assert.AreEqual(MoveKind.SpecialCommand, simTp.State.Team1.GetActivePointCopy().ActiveMoveKind);
            for (int i = 2; i <= 10; i++)
                simTp.StepFrame(new PlayerFrameInput { Frame = i }, default);

            Assert.Greater(simTp.State.Team1.GetActivePointCopy().Position.X.Raw, p2StartX.Raw,
                "Le Stratege's Elysee Phantom Step (Down+S) must teleport cleanly behind the opponent!");

            // 2. Verify Secondary Hyper (Back + M + H -> HyperLv1B) on The Mogul!
            var simH = new SimulationRunner();
            simH.InitializeMatch(SimulationRunner.CreateDefault3v3Match(
                new[] { FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdIronHawk },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 0, 0, 0 },
                new[] { FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdLaDoctora, FighterRosterCatalog.IdJadeDragon },
                new[] { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma }, new byte[] { 1, 0, 0 }));

            simH.StepFrame(new PlayerFrameInput { Frame = 1, Buttons = InputButtons.Left | InputButtons.M | InputButtons.H }, default);
            Assert.AreEqual(MoveKind.HyperLv1B, simH.State.Team1.GetActivePointCopy().ActiveMoveKind,
                "Back + M + H with 1 bar must trigger character's unique HyperLv1B (Twin Tariff Cannon)!");
        }

        [Test]
        public void MirrorMatchPaletteAntiClash_AndColorCycling_GuaranteesDistinctColors()
        {
            // Direct unit test: Full 3v3 Mirror Match with identical starting palettes {0, 2, 3}
            int[] t1Ids = { 0, 6, 7 };
            byte[] t1Pals = { 0, 2, 3 };
            int[] t2Ids = { 0, 6, 7 };
            byte[] t2Pals = { 0, 2, 3 };

            bool changed = FighterPaletteCatalog.ResolveMirrorPalettes(t1Ids, t1Pals, t2Ids, t2Pals);
            Assert.IsTrue(changed, "Mirror match with matching palettes must auto-resolve.");
            for (int i = 0; i < 3; i++)
                Assert.AreNotEqual(t1Pals[i], t2Pals[i], $"Mirror fighter slot {i} MUST have distinct palettes!");

            // UI integration test: CharacterSelect3v3Controller color cycle + automatic mirror resolution
            var sessGo = new GameObject("TestPalSession");
            var sess = sessGo.AddComponent<GameSession25D>();
            sess.Mode = ArcadeMode25D.Versus3v3Cpu;
            sess.Team1Palettes = new byte[] { 0, 0, 0 };
            sess.Team2Ids = new[] { 0, 3, 5 }; // Team 2 starts with The Mogul (0) on Classic (0)
            sess.Team2Palettes = new byte[] { 0, 0, 0 };

            var ctrlGo = new GameObject("TestPalCharSelect");
            var ctrl = ctrlGo.AddComponent<CharacterSelect3v3Controller>();
            ctrl.InitializeSelectScreen();

            try
            {
                // P1 cycles slot 0 color from 0 (CLASSIC) -> 1 (RIVAL EX) -> 0
                ctrl.CycleColorForActiveSlot();
                Assert.AreEqual(1, sess.Team1Palettes[0]);
                // Cycle back to 0, then pick The Mogul (0) — mirrors Team 2's The Mogul (0)!
                sess.Team1Palettes[0] = 0;
                Assert.IsTrue(ctrl.SelectFighterForActiveSlot(0));
                Assert.AreNotEqual(sess.Team1Palettes[0], sess.Team2Palettes[0],
                    "Picking the same character as Team 2 must automatically give Team 2 a distinct non-clashing color!");
            }
            finally
            {
                Object.DestroyImmediate(ctrlGo);
                Object.DestroyImmediate(sessGo);
                var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
                if (es != null) Object.DestroyImmediate(es.gameObject);
            }
        }

        [Test]
        public void FlowMusicRouting_MapsAll5StagesToDedicatedTracks()
        {
            var tracks = new HashSet<MusicTrackKind>
            {
                FighterAudioManager.StageToMusicTrack((int)StageKind25D.OEA),
                FighterAudioManager.StageToMusicTrack((int)StageKind25D.Washington),
                FighterAudioManager.StageToMusicTrack((int)StageKind25D.Kremlin),
                FighterAudioManager.StageToMusicTrack((int)StageKind25D.Buckingham),
                FighterAudioManager.StageToMusicTrack((int)StageKind25D.ONU)
            };
            Assert.AreEqual(5, tracks.Count, "All 5 parallax stages must route to 5 distinct Flow Music BGM tracks.");
        }

        [Test]
        public void FlowMusicAssets_All10BgmAnd12Sfx_ImportedAsValidStereoClips()
        {
            string[] bgms =
            {
                "BGM_Intro", "BGM_Title", "BGM_MainMenu", "BGM_CharSelect",
                "BGM_Stage_OEA", "BGM_Stage_Washington", "BGM_Stage_Kremlin",
                "BGM_Stage_Buckingham", "BGM_Stage_ONU", "BGM_Victory"
            };
            foreach (string name in bgms)
            {
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/FlowMusic/Music/{name}.wav");
                Assert.IsNotNull(clip, $"Missing Flow Music BGM clip: {name}.wav");
                Assert.Greater(clip.length, 15f, $"Flow Music BGM {name} should be a full track (>15s)");
                Assert.AreEqual(2, clip.channels, $"Flow Music BGM {name} must be stereo");
            }

            string[] sfxs =
            {
                "SFX_HitLight", "SFX_HitHeavy", "SFX_Block", "SFX_GuardCrush",
                "SFX_Launcher", "SFX_SuperFlash", "SFX_Tag", "SFX_Roll",
                "SFX_Projectile", "SFX_KO", "SFX_UIMove", "SFX_UIConfirm"
            };
            foreach (string name in sfxs)
            {
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/FlowMusic/SFX/{name}.wav");
                Assert.IsNotNull(clip, $"Missing Flow Music SFX clip: {name}.wav");
                Assert.Greater(clip.length, 0.08f, $"Flow Music SFX {name} must have valid audio length");
            }
        }

        [Test]
        public void PauseOptionsSpecialsAndCombosTab_DisplaysUniqueMovesAndKeyBindingsForAll13Fighters()
        {
            for (int id = 0; id < FighterRosterCatalog.Count; id++)
            {
                ref readonly var spec = ref FighterRosterCatalog.Get(id);
                string specials = BattleArena25DController.FormatCharacterSpecialsSheet(id);
                string combo = BattleArena25DController.FormatCharacterCustomComboCard(id);

                StringAssert.Contains(spec.SignatureMoveName, specials);
                StringAssert.Contains(spec.SecondaryHyperName, specials);
                StringAssert.Contains("U/I/O", specials, "Keyboard special inputs must be shown.");
                StringAssert.Contains("Mando:", specials, "Gamepad button inputs must be shown.");

                StringAssert.Contains(spec.CustomComboName, combo);
                StringAssert.Contains("TECLADO 1P:", combo);
                StringAssert.Contains("MANDO PAD:", combo);
            }
        }

        [Test]
        public void All13PlayableFighters_HaveUniqueBespokeIdleSprites_AndMatchingCatalogBindings()
        {
            var cat = UnityEditor.AssetDatabase.LoadAssetAtPath<HD2DAssetCatalogSO>("Assets/_Project/ScriptableObjects/Fighters/HD2DAssetCatalog.asset");
            Assert.IsNotNull(cat, "HD2DAssetCatalog.asset must exist.");

            var idlePaths = new HashSet<string>();
            var portPaths = new HashSet<string>();
            for (int id = 0; id < 13; id++)
            {
                var bank = cat.GetBankForFighter(id);
                Assert.IsNotNull(bank, $"SpriteBank missing for id={id}");
                Assert.IsNotNull(bank.Idle, $"Idle sprite missing for id={id}");
                Assert.IsNotNull(bank.Special, $"Special sprite missing for id={id}");
                string idlePath = UnityEditor.AssetDatabase.GetAssetPath(bank.Idle);
                Assert.IsTrue(idlePaths.Add(idlePath), $"Duplicate Idle sprite asset path detected for fighter {id}: {idlePath}");

                var port = cat.GetPortrait(id);
                Assert.IsNotNull(port, $"Portrait missing for id={id}");
                string portPath = UnityEditor.AssetDatabase.GetAssetPath(port);
                Assert.IsTrue(portPaths.Add(portPath), $"Duplicate Portrait asset path detected for fighter {id}: {portPath}");
            }
            Assert.AreEqual(13, idlePaths.Count);
            Assert.AreEqual(13, portPaths.Count);
        }
    }
}
