#if UNITY_EDITOR
using NUnit.Framework;
using Tycoon.Commerce;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Snowlift.Tests
{
    // Tests the real imported fuselage and Draw(), independently of the player's saved career.
    public sealed class FlightDeckPlay
    {
        const float Step = .05f;

        // Blender heliport.py declares +Y aft; export (x,z,y) makes the actual nose -Z in Unity.
        static void CheckHeading(Transform body, Vector3 movement, string stage)
        {
            Vector3 travel = Vector3.ProjectOnPlane(movement, Vector3.up);
            Vector3 nose = Vector3.ProjectOnPlane(-body.forward, Vector3.up);
            Assert.Greater(Vector3.Dot(nose.normalized, travel.normalized), .94f,
                stage + ": le nez doit suivre le mouvement");
        }

        [TestCase("claim")]
        [TestCase("dismiss")]
        [TestCase("expire")]
        public void HelicopterLeavesNoseFirstAfterEveryOfferEnding(string ending)
        {
            var w = new GuestWallet();
            for (int i = 0; i < GuestWallet.FirstFlight; ++i) w.MapSecond(100, true, true);
            Assert.AreEqual(VisitOffer.Flight, w.offer);
            var parent = new GameObject("Test helicopter");
            try
            {
                using var deck = new FlightDeck(parent.transform, Vector3.zero);
                // The imported parts are the landing pad followed by the fuselage.
                var body = parent.transform.GetChild(0).GetChild(1);
                int approachFrames = 0;
                for (int i = 0; i < 200 && !deck.Landed; ++i)
                {
                    bool wasActive = body.gameObject.activeSelf;
                    Vector3 old = body.position;
                    deck.Draw(Step, w.offer == VisitOffer.Flight && !w.quiet, false);
                    Vector3 movement = body.position - old;
                    if (wasActive && Vector3.ProjectOnPlane(movement, Vector3.up).magnitude > .01f)
                    {
                        CheckHeading(body, movement, "Arrivee");
                        ++approachFrames;
                    }
                }
                Assert.IsTrue(deck.Landed);
                Assert.IsTrue(body.gameObject.activeSelf);
                Assert.Greater(approachFrames, 10, "L'approche comporte bien un trajet visible");
                float ground = body.position.y;
                float highest = ground;

                long cash = 10000, quote = w.offerCash;
                long stamp = w.shownAt;
                if (ending == "claim") Assert.IsTrue(w.Redeem(VisitOffer.Flight, stamp, ref cash));
                else if (ending == "dismiss") Assert.IsTrue(w.Dismiss(VisitOffer.Flight, stamp));
                else for (int i = 0; i < GuestWallet.Stay; ++i) w.MapSecond(100, true, true);
                Assert.AreEqual(VisitOffer.None, w.offer);
                Assert.AreEqual(10000L + (ending == "claim" ? quote : 0L), cash);
                Assert.AreEqual(GuestWallet.Interval, w.CooldownSecondsRemaining);

                int departureFrames = 0;
                for (int i = 0; i < 200 && body.gameObject.activeSelf; ++i)
                {
                    Vector3 old = body.position;
                    deck.Draw(Step, w.offer == VisitOffer.Flight && !w.quiet, false);
                    Vector3 movement = body.position - old;
                    highest = Mathf.Max(highest, body.position.y);
                    if (body.gameObject.activeSelf && Vector3.ProjectOnPlane(movement, Vector3.up).magnitude > .01f)
                    {
                        Assert.Greater(body.position.y - ground, 4f, "Montee avant le deplacement");
                        CheckHeading(body, movement, "Depart apres " + ending);
                        ++departureFrames;
                    }
                }
                Assert.Greater(departureFrames, 10, "Le depart comporte bien un trajet visible");
                Assert.Greater(highest - ground, 10f);
                Assert.IsFalse(deck.Landed);
                Assert.IsFalse(body.gameObject.activeSelf);
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void MidairReversalTurnsBeforeResumingHorizontalTravel()
        {
            var parent = new GameObject("Test helicopter demi-tour");
            try
            {
                using var deck = new FlightDeck(parent.transform, Vector3.zero);
                var body = parent.transform.GetChild(0).GetChild(1);
                // Interrupt the inbound flight at altitude, then reverse again.
                for (int i = 0; i < 50; ++i) deck.Draw(Step, true, false);
                Assert.IsTrue(body.gameObject.activeSelf);
                Assert.IsFalse(deck.Landed);
                foreach (bool incoming in new[] { false, true })
                {
                    int movingFrames = 0, turningFrames = 0;
                    for (int i = 0; i < 30; ++i)
                    {
                        Vector3 old = body.position;
                        deck.Draw(Step, incoming, false);
                        Assert.IsTrue(body.gameObject.activeSelf);
                        Vector3 movement = body.position - old;
                        if (Vector3.ProjectOnPlane(movement, Vector3.up).magnitude > .01f)
                        {
                            CheckHeading(body, movement, "Demi-tour");
                            ++movingFrames;
                        }
                        else ++turningFrames;
                    }
                    Assert.Greater(turningFrames, 3, "Le demi-tour ne doit pas translater en arriere");
                    Assert.Greater(movingFrames, 3, "Le trajet doit reprendre une fois le cap atteint");
                }
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void ReducedMotionLandsAndRemovesHelicopterWithoutWaiting()
        {
            var parent = new GameObject("Test helicopter sans animation");
            try
            {
                using var deck = new FlightDeck(parent.transform, Vector3.zero);
                var body = parent.transform.GetChild(0).GetChild(1);
                deck.Draw(Step, true, true);
                Assert.IsTrue(deck.Landed);
                Assert.IsTrue(body.gameObject.activeSelf);
                deck.Draw(Step, false, true);
                Assert.IsFalse(deck.Landed);
                Assert.IsFalse(body.gameObject.activeSelf);
            }
            finally { Object.Destroy(parent); }
        }
    }
}
#endif
