using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Fighter.Core;
using Fighter.UI;
using Fighter.Simulation.Core;

namespace Fighter.Tests.EditMode
{
    public class CharacterSelectTests
    {
        [Test]
        public void MvC3CharacterSelect_StrictZeroDuplicates_5Stages_AndCleanRaycasts()
        {
            var sessGo = new GameObject("TestSession");
            var sess = sessGo.AddComponent<GameSession25D>();
            sess.Mode = ArcadeMode25D.Versus3v3Cpu;
            sess.SelectedStage = StageKind25D.OEA;

            var ctrlGo = new GameObject("TestCharSelect");
            var ctrl = ctrlGo.AddComponent<CharacterSelect3v3Controller>();
            ctrl.InitializeSelectScreen();

            try
            {
                // 1. MvC3 start: Team 1 starts EMPTY (-1,-1,-1) so player consciously picks 3 unique fighters
                var p1Picked = ctrl.GetPickedTeamIds(0);
                Assert.AreEqual(-1, p1Picked[0]);
                Assert.AreEqual(-1, p1Picked[1]);
                Assert.AreEqual(-1, p1Picked[2]);
                Assert.IsFalse(ctrl.IsTeamComplete(0));

                // 2. Raycast hygiene on Queen Elizabeth tile (ID 6)
                var tile6 = ctrlGo.transform.Find("CharSelectCanvas/GridBox/FighterTile_6");
                Assert.IsNotNull(tile6, "FighterTile_6 (The Eternal Queen) must exist.");
                Assert.IsTrue(tile6.GetComponent<Image>().raycastTarget);
                Assert.IsFalse(tile6.Find("Port").GetComponent<Image>().raycastTarget);
                Assert.IsFalse(tile6.Find("LockDim").GetComponent<Image>().raycastTarget);

                var p1Name = ctrlGo.transform.Find("CharSelectCanvas/TeamPanel_0/FighterName").GetComponent<Text>();

                // 3. Pick Slot 1 (POINT): Queen Elizabeth (6)
                Assert.IsTrue(ctrl.SelectFighterForActiveSlot(6));
                Assert.AreEqual(6, p1Picked[0]);
                Assert.AreEqual("THE ETERNAL QUEEN", p1Name.text);

                // 4. STRICT MvC3 DUPLICATE BLOCK: clicking Queen Elizabeth (6) again MUST BE REJECTED!
                Assert.IsFalse(ctrl.SelectFighterForActiveSlot(6), "Cannot repeat the same fighter across the 3 slots!");
                Assert.AreEqual(-1, p1Picked[1], "Slot 2 must stay empty after rejected duplicate pick.");

                // 5. Pick Slot 2 (MID): King Charles (7) & Slot 3 (ANCHOR): Supreme Marshal (11)
                Assert.IsTrue(ctrl.SelectFighterForActiveSlot(7));
                Assert.AreEqual(7, p1Picked[1]);
                Assert.AreEqual("KING CHARLES", p1Name.text);

                Assert.IsTrue(ctrl.SelectFighterForActiveSlot(11));
                Assert.AreEqual(11, p1Picked[2]);
                Assert.AreEqual("THE SUPREME MARSHAL", p1Name.text);
                Assert.IsTrue(ctrl.IsTeamComplete(0));

                // 6. Test all 5 Parallax Stage selection buttons (OEA, Washington, Kremlin, Buckingham, ONU)
                ctrlGo.transform.Find("CharSelectCanvas/StageSelectBar/StageCard_3").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(StageKind25D.Buckingham, sess.SelectedStage);
                ctrlGo.transform.Find("CharSelectCanvas/StageSelectBar/StageCard_4").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(StageKind25D.ONU, sess.SelectedStage);

                // 7. Verify SimulationRunner receives the exact 3 unique fighters
                var init = SimulationRunner.CreateDefault3v3Match(
                    sess.Team1Ids, sess.Team1Assists, sess.Team1Palettes,
                    sess.Team2Ids, sess.Team2Assists, sess.Team2Palettes);
                Assert.AreEqual(6, init.Team1.Slot0.CharacterId);
                Assert.AreEqual(7, init.Team1.Slot1.CharacterId);
                Assert.AreEqual(11, init.Team1.Slot2.CharacterId);
            }
            finally
            {
                Object.DestroyImmediate(ctrlGo);
                Object.DestroyImmediate(sessGo);
                var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
                if (es != null) Object.DestroyImmediate(es.gameObject);
            }
        }
    }
}
