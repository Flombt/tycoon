using NUnit.Framework;

namespace Snowlift
{
    public sealed class MobilePresentationTests
    {
        [TestCase(30, 30)]
        [TestCase(60, 60)]
        [TestCase(0, 60)]
        [TestCase(-100, 60)]
        [TestCase(144, 60)]
        public void FrameRateIsBounded(int requested, int expected)
        {
            var value = new MobileDisplayOptions(requested, 2, false, false);
            Assert.AreEqual(expected, value.EffectiveFrameRate);
        }

        [TestCase(0, MobileQuality.Economy, 0, 60)]
        [TestCase(1, MobileQuality.Balanced, 2, 115)]
        [TestCase(2, MobileQuality.High, 4, 175)]
        [TestCase(-1, MobileQuality.High, 4, 175)]
        [TestCase(999, MobileQuality.High, 4, 175)]
        public void QualityDoesNotAlterGameplay(int saved, MobileQuality quality, int aa, int distance)
        {
            var value = new MobileDisplayOptions(60, saved, false, false);
            Assert.AreEqual(quality, value.EffectiveQuality);
            Assert.AreEqual(aa, value.AntiAliasing);
            Assert.AreEqual(distance, value.ShadowDistance);
        }

        [Test]
        public void BatteryOverridesButPreservesChosenSettings()
        {
            var value = new MobileDisplayOptions(60, 2, true, true);
            Assert.AreEqual(60, value.FrameRate);
            Assert.AreEqual(MobileQuality.High, value.Quality);
            Assert.AreEqual(30, value.EffectiveFrameRate);
            Assert.AreEqual(MobileQuality.Economy, value.EffectiveQuality);
            Assert.IsTrue(value.Haptics);
            var restored = new MobileDisplayOptions(value.FrameRate, (int)value.Quality, false, value.Haptics);
            Assert.AreEqual(60, restored.EffectiveFrameRate);
            Assert.AreEqual(MobileQuality.High, restored.EffectiveQuality);
        }

        [Test]
        public void BatteryAllowsSystemScreenTimeoutWithoutLosingPreference()
        {
            var normal = new MobileDisplayOptions(60, 2, false, false, true);
            var battery = new MobileDisplayOptions(60, 2, true, false, true);
            Assert.IsTrue(normal.EffectiveKeepScreenAwake);
            Assert.IsTrue(battery.KeepScreenAwake);
            Assert.IsFalse(battery.EffectiveKeepScreenAwake);
            Assert.IsFalse(MobileDisplayOptions.Defaults.EffectiveKeepScreenAwake);
        }

        [Test]
        public void DisplayDefaultsArePredictable()
        {
            var value = MobileDisplayOptions.Defaults;
            Assert.AreEqual(60, value.FrameRate);
            Assert.AreEqual(MobileQuality.High, value.Quality);
            Assert.IsFalse(value.Battery);
            Assert.IsFalse(value.Haptics);
            Assert.IsFalse(value.KeepScreenAwake);
        }

        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("http://example.test/privacy", false)]
        [TestCase("https://example.test/privacy", true)]
        [TestCase("https://localhost/privacy", false)]
        [TestCase("https://name:secret@example.test/privacy", false)]
        [TestCase("file:///local/privacy", false)]
        [TestCase("javascript:alert('x')", false)]
        public void ExternalLinksRequirePublicHttps(string value, bool expected) =>
            Assert.AreEqual(expected, SnowliftPublicLinks.ValidUrl(value));
    }
}
