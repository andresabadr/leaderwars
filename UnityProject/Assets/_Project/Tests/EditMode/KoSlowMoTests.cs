using NUnit.Framework;
using Fighter.Animation;

namespace Fighter.Tests.EditMode
{
    public class KoSlowMoTests
    {
        [Test]
        public void KoSlowMoFinale_ProgressesThroughFreeze_SlowMoArc_GroundBounce_AndLandsFlatOnBack()
        {
            var ko = new KoSlowMoFinale();
            ko.Begin(losingTeamIdx: 1, startX: 2.0f, startY: 0.4f, loserFacingSign: -1, knockDirX: 1f);

            bool sawFreeze = false;
            bool sawAscent = false;
            bool sawDescent = false;
            bool sawBounce = false;
            bool sawFlatOnBack = false;
            float maxHeight = 0f;
            int groundHits = 0;
            bool completed = false;

            // Step at 60fps real-time (~4 seconds max budget)
            const float dt = 1f / 60f;
            for (int step = 0; step < 300 && !completed; step++)
            {
                completed = ko.Step(dt);
                if (ko.PosY > maxHeight) maxHeight = ko.PosY;
                if (ko.JustHitGroundThisStep) groundHits++;

                if (ko.Phase == KoFallPhase.ImpactFreeze) sawFreeze = true;
                else if (ko.Phase == KoFallPhase.SlowMoAscent) sawAscent = true;
                else if (ko.Phase == KoFallPhase.SlowMoDescent) sawDescent = true;
                else if (ko.Phase == KoFallPhase.GroundBounce) sawBounce = true;
                else if (ko.Phase == KoFallPhase.FlatOnBack) sawFlatOnBack = true;
            }

            Assert.IsTrue(sawFreeze, "Must start with dramatic K.O. impact freeze frames.");
            Assert.IsTrue(sawAscent, "Defeated fighter must launch upward in slow motion.");
            Assert.IsTrue(sawDescent, "Defeated fighter must arc downward onto their back in slow motion.");
            Assert.IsTrue(sawBounce, "Defeated fighter must bounce once when hitting the stage floor.");
            Assert.IsTrue(sawFlatOnBack, "Defeated fighter must rest flat on their back (KD_Ground) before Victory Screen.");
            Assert.AreEqual(2, groundHits, "Expected 1st impact bounce + 2nd final flat touchdown.");
            Assert.Greater(maxHeight, 1.4f, "Slow-motion launch arc should rise visibly before falling.");
            Assert.AreEqual(0f, ko.PosY, 0.001f, "Defeated fighter must end solidly on floor Y=0.");
            Assert.IsTrue(completed, "Slow-motion finale must finish cleanly and hand off to Victory Screen.");
        }
    }
}
