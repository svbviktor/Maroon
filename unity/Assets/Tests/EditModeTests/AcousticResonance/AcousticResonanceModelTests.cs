using System;
using NUnit.Framework;

namespace Maroon.Experiments.AcousticResonance.Tests
{
    public class AcousticResonanceModelTests
    {
        AcousticSession session;

        [SetUp]
        public void Setup() => session = new AcousticSession();

        [Test]
        public void M1_DefaultsForecastAndInvalidSettings()
        {
            var original = session.Settings;
            Assert.AreEqual(343, original.Speed);
            Assert.AreEqual(20, original.LengthCm);
            Assert.False(original.Capped || original.Speaker || session.NoiseOn || session.Docked);
            Assert.IsEmpty(session.Journal);
            Assert.False(session.Start());
            Assert.False(session.Forecast(1, double.NaN));
            Assert.False(session.Forecast(1, double.PositiveInfinity));
            Assert.True(session.Forecast(1, 150));
            Assert.False(session.Start());
            Assert.True(session.Forecast(2, 300));
            foreach (string value in new[] { null, "", "NaN", "∞", "14", "26", "15.5" })
                Assert.False(session.Configure(value, "20", true, true));
            foreach (string value in new[] { "-1", "31", "1.5", "Infinity" })
                Assert.False(session.Configure("20", value, true, true));
            Assert.AreSame(original, session.Settings);
            Assert.True(session.Start());
            session.Restart(true);
            Assert.True(session.Start());
        }

        [TestCase(false, 0.248, 691.53, 1383.06, 2074.60, 2766.13, 3457.66)]
        [TestCase(true, 0.224, 382.81, 1148.44, 1914.06, 2679.69, 3445.31)]
        public void M2_Resonances(bool capped, double length, params double[] frequencies)
        {
            var model = new AcousticModel(capped: capped);
            Assert.AreEqual(length, model.EffectiveLengthM, 1e-10);
            Assert.AreEqual(2511.15, model.CutoffHz, .01);
            Assert.AreEqual(capped ? 3 : 2, model.Harmonic(2));
            for (int i = 0; i < frequencies.Length; i++)
                Assert.AreEqual(frequencies[i], model.Predict(i + 1), .01);
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Predict(0));
        }

        [Test]
        public void M2_Bounds()
        {
            Assert.AreEqual(866.16, new AcousticModel(15).Predict(1), .01);
            Assert.AreEqual(575.50, new AcousticModel(25).Predict(1), .01);
            Assert.AreEqual(492.82, new AcousticModel(15, 20, true).Predict(1), .01);
            Assert.AreEqual(312.96, new AcousticModel(25, 20, true).Predict(1), .01);
            Assert.AreEqual(667.34, new AcousticModel(20, 0).Predict(1), .01);
            Assert.AreEqual(703.63, new AcousticModel(20, 30).Predict(1), .01);
        }

        [Test]
        public void M3_Spectrum()
        {
            var open = new AcousticModel(speaker: true);
            var closed = new AcousticModel(capped: true, speaker: true);
            var phone = new AcousticModel(capped: true);
            Assert.AreEqual(1, open.Response(691.53226), .001);
            Assert.AreEqual(1, closed.Response(382.8125), .001);
            Assert.AreEqual(1.0 / 9, open.Response(345.766), .001);
            Assert.AreEqual(1.0 / 9, closed.Response(765.625), .001);
            Assert.AreSame(open.Spectrum, open.Spectrum);
            Assert.AreEqual(4001, open.Spectrum.Count);
            Assert.AreEqual(0, open.Spectrum[0]);
            CollectionAssert.AreEqual(new[] {692,1383,2075,2766,3458}, open.Peaks);
            CollectionAssert.AreEqual(new[] {383,1148,1914,2680,3445}, closed.Peaks);
            Assert.AreEqual(385, phone.Peaks[0]);
            Assert.AreEqual(.768, phone.Spectrum[385], .001);
            Assert.AreEqual(1, closed.Spectrum[383], .001);
            Assert.AreEqual(382.8125, phone.Predict(1), .01);
            var limit = new AcousticModel(15, 11, true);
            Assert.AreEqual(485.057, limit.Predict(1), .01);
            Assert.AreEqual(488, limit.Peaks[0]);
        }

        [Test]
        public void M4_LostPositionAndOff()
        {
            session.Restart(true);
            Assert.True(session.Start());
            session.SetNoise(true);
            Assert.IsNull(session.Display);
            Assert.False(session.Stop());
            Assert.False(session.Mark(1, 692));
            Assert.True(session.Start());
            session.SetNoise(true);
            session.SetDocked(true);
            Assert.True(session.Live);
            Assert.False(session.Configure("21", "20", true, true));
            session.SetDocked(false);
            Assert.False(session.Recording || session.Frozen || session.NoiseOn);
            Assert.IsEmpty(session.Journal);
            session.SetDocked(true);
            session.Start();
            session.SetNoise(true);
            var frame = session.Display;
            Assert.NotNull(frame);
            session.SetNoise(false);
            Assert.IsNull(session.Display);
            Assert.True(session.Stop());
            Assert.AreSame(frame, session.Display);
            session.Start();
            Assert.False(session.Stop());
            Assert.IsNull(session.Display);
        }

        void Capture()
        {
            Assert.True(session.Start());
            session.SetDocked(true);
            session.SetNoise(true);
            Assert.True(session.Stop());
            Assert.False(session.ShowTheory);
        }

        [Test]
        public void M4_CursorJournalAndPairs()
        {
            CollectionAssert.AreEqual(new[] {1}, AcousticModel.FindPeaks(new double[] {1,3,3,1}));
            Assert.True(session.Configure("20", "20", true, false));
            session.Forecast(1, 400);
            session.Forecast(2, 1200);
            Capture();
            Assert.True(session.Mark(1, 4000));
            Assert.False(session.Correct(1));
            Assert.True(session.Mark(1, 384));
            Assert.False(session.Mark(2, 384));
            Assert.False(session.ShowTheory);
            Assert.True(session.Mark(2, 1148));
            Assert.True(session.ShowTheory);
            Assert.False(session.Save());
            Assert.True(session.Mark(1, 385));
            Assert.True(session.Save());
            Assert.False(session.Save());
            var first = session.Journal[0];
            Assert.AreEqual(400, first.ForecastHz);
            Assert.AreEqual(385, first.Hz);
            Assert.AreEqual(2.19, first.ErrorHz, .005);
            Assert.AreEqual(.57, first.ErrorPercent, .005);
            Assert.AreEqual(3, session.Journal[1].Harmonic);
            Capture();
            session.Mark(1, 385);
            session.Mark(2, 1148);
            Assert.True(session.Save());
            Assert.AreEqual(first.Amplitude, session.Journal[2].Amplitude);
            Assert.AreNotEqual(first.Series, session.Journal[2].Series);
            session.Configure("20", "20", true, true);
            Assert.True(first.Settings.CanCompareSource(session.Settings));
            Assert.False(session.HasCapPair);
            Assert.False(first.Settings.CanCompareCap(new AcousticModel(21)));
            session.Configure("20", "20", false, false);
            Assert.False(session.Start());
            session.Forecast(1, 700);
            session.Forecast(2, 1400);
            Capture();
            session.Mark(1, 692);
            session.Mark(2, 1383);
            Assert.True(session.Save());
            Assert.True(session.HasCapPair);
            Assert.AreSame(first, session.Journal[0]);
            session.Restart();
            Assert.IsEmpty(session.Journal);
            Assert.False(session.HasCapPair || session.ShowTheory || session.Frozen || session.Docked);
            Assert.False(session.Start());
        }
    }
}
