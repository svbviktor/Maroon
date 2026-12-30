using System.Collections.Generic;
using System.Globalization;

namespace Maroon.Experiments.AcousticResonance
{
    public sealed class AcousticReading
    {
        public int Series { get; }
        public AcousticModel Settings { get; }
        public int Mode { get; }
        public int Harmonic => Settings.Harmonic(Mode);
        public double? ForecastHz { get; }
        public int Hz { get; }
        public double Amplitude { get; }
        public double TheoryHz => Settings.Predict(Mode);
        public double ErrorHz => Hz - TheoryHz;
        public double ErrorPercent => 100 * System.Math.Abs(ErrorHz) / TheoryHz;

        internal AcousticReading(int series, AcousticModel settings, int mode, double? forecast, int hz)
        {
            Series = series;
            Settings = settings;
            Mode = mode;
            ForecastHz = forecast;
            Hz = hz;
            Amplitude = settings.Spectrum[hz];
        }
    }

    public sealed class AcousticSession
    {
        readonly List<AcousticReading> journal = new List<AcousticReading>();
        readonly double?[] forecasts = new double?[2];
        readonly int?[] marks = new int?[2];
        int series;
        bool captured;

        public AcousticModel Settings { get; private set; }
        public IReadOnlyList<AcousticReading> Journal { get; }
        public bool FreeMode { get; private set; }
        public bool Docked { get; private set; }
        public bool Recording { get; private set; }
        public bool NoiseOn { get; private set; }
        public bool Frozen { get; private set; }
        public bool Saved { get; private set; }
        public bool Live => Recording && Docked && NoiseOn;
        public bool ShowTheory => marks[0].HasValue && marks[1].HasValue;
        public IReadOnlyList<double> Display => Live || Frozen ? Settings.Spectrum : null;

        public AcousticSession()
        {
            Journal = journal.AsReadOnly();
            Restart();
        }

        public void Restart(bool freeMode = false)
        {
            FreeMode = freeMode;
            Settings = new AcousticModel();
            Docked = Recording = NoiseOn = false;
            series = 0;
            journal.Clear();
            ClearFrame();
            forecasts[0] = forecasts[1] = null;
        }

        void ClearFrame()
        {
            Frozen = Saved = captured = false;
            marks[0] = marks[1] = null;
        }

        static bool Integer(string text, out int value) =>
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

        public bool Configure(string lengthCm, string temperatureC, bool capped, bool speaker)
        {
            if (Recording || !Integer(lengthCm, out int length) || length < 15 || length > 25 ||
                !Integer(temperatureC, out int temp) || temp < 0 || temp > 30) return false;

            var next = new AcousticModel(length, temp, capped, speaker);
            if (Settings.SameTube(next) && Settings.Capped == capped && Settings.Speaker == speaker)
                return true;
            if (!Settings.SameTube(next) || Settings.Capped != capped)
                forecasts[0] = forecasts[1] = null;
            Settings = next;
            ClearFrame();
            return true;
        }

        public bool Forecast(int mode, double hz)
        {
            if (Recording || Frozen || mode < 1 || mode > 2 || !(hz > 0 && hz <= AcousticModel.MaxHz))
                return false;
            forecasts[mode - 1] = hz;
            return true;
        }

        public bool Start()
        {
            if (Recording || (!FreeMode && (!forecasts[0].HasValue || !forecasts[1].HasValue)))
                return false;
            ClearFrame();
            Recording = true;
            captured = Live;
            return true;
        }

        public void SetNoise(bool on)
        {
            NoiseOn = on;
            if (Live) captured = true;
        }

        public void SetDocked(bool docked)
        {
            Docked = docked;
            if (Live) captured = true;
            if (!docked && Recording && captured)
            {
                Recording = NoiseOn = false;
                ClearFrame();
            }
        }

        // Settings cannot change during capture, so the immutable cached
        // spectrum is also the final frame, even after switching noise off.
        public bool Stop()
        {
            if (!Recording) return false;
            Recording = NoiseOn = false;
            Frozen = captured;
            return Frozen;
        }

        public int? MarkedHz(int mode) => mode == 1 || mode == 2 ? marks[mode - 1] : null;

        public bool Mark(int mode, int hz)
        {
            if (!Frozen || Saved || mode < 1 || mode > 2 || hz < 1 || hz > AcousticModel.MaxHz ||
                marks[2 - mode] == hz) return false;
            marks[mode - 1] = hz;
            return true;
        }

        public bool Correct(int mode)
        {
            int? hz = MarkedHz(mode);
            if (!hz.HasValue || mode > Settings.Peaks.Count) return false;
            return hz.Value == Settings.Peaks[mode - 1] &&
                   System.Math.Abs(hz.Value - Settings.Predict(mode)) <= Settings.ToleranceHz;
        }

        public bool Save()
        {
            if (Saved || !Correct(1) || !Correct(2)) return false;
            series++;
            for (int i = 0; i < 2; i++)
                journal.Add(new AcousticReading(series, Settings, i + 1, forecasts[i], marks[i].Value));
            Saved = true;
            return true;
        }

        public bool HasCapPair
        {
            get
            {
                for (int i = 0; i < journal.Count; i += 2)
                    for (int j = 0; j < i; j += 2)
                        if (journal[i].Settings.CanCompareCap(journal[j].Settings)) return true;
                return false;
            }
        }
    }
}
