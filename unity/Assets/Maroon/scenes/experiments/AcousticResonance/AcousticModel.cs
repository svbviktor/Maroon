using System;
using System.Collections.Generic;

namespace Maroon.Experiments.AcousticResonance
{
    // One immutable instrument configuration. The microphone samples a relative
    // radiated response, not the pressure at the ideal open-end node.
    public sealed class AcousticModel
    {
        public const int MaxHz = 4000;
        public const double DiameterM = 0.080;
        const double ReturnAmplitude = 0.8;
        public int LengthCm { get; }
        public int TemperatureC { get; }
        public bool Capped { get; }
        public bool Speaker { get; }
        public double Speed => 331 + 0.6 * TemperatureC;
        public double EffectiveLengthM => LengthCm / 100.0 + (Capped ? 0.3 : 0.6) * DiameterM;
        public double CutoffHz => 1.84 * Speed / (Math.PI * DiameterM);
        public int ToleranceHz => Speaker ? 1 : 3;

        public AcousticModel(int lengthCm = 20, int temperatureC = 20, bool capped = false, bool speaker = false)
        {
            if (lengthCm < 15 || lengthCm > 25) throw new ArgumentOutOfRangeException(nameof(lengthCm));
            if (temperatureC < 0 || temperatureC > 30) throw new ArgumentOutOfRangeException(nameof(temperatureC));
            LengthCm = lengthCm;
            TemperatureC = temperatureC;
            Capped = capped;
            Speaker = speaker;
        }

        // Mode is one-based. A capped tube admits only odd harmonics.
        public int Harmonic(int mode)
        {
            if (mode < 1) throw new ArgumentOutOfRangeException(nameof(mode));
            return Capped ? checked(2 * mode - 1) : mode;
        }

        public double Predict(int mode) =>
            Speed * Harmonic(mode) / ((Capped ? 4 : 2) * EffectiveLengthM);

        public double Response(double hz)
        {
            if (!(hz > 0 && hz <= MaxHz)) throw new ArgumentOutOfRangeException(nameof(hz));
            double phase = 4 * Math.PI * hz * EffectiveLengthM / Speed;
            double r = ReturnAmplitude;
            double source = Speaker ? 1 : Math.Min(1, hz / 500);
            return source * (1 - r) / Math.Sqrt(1 + r * r - (Capped ? -2 : 2) * r * Math.Cos(phase));
        }

        IReadOnlyList<double> spectrum;
        IReadOnlyList<int> peaks;

        // Index is Hz. Index zero is a sentinel, never a sample for plotting.
        public IReadOnlyList<double> Spectrum
        {
            get
            {
                if (spectrum == null)
                {
                    var values = new double[MaxHz + 1];
                    for (int hz = 1; hz <= MaxHz; hz++) values[hz] = Response(hz);
                    spectrum = Array.AsReadOnly(values);
                }
                return spectrum;
            }
        }

        public IReadOnlyList<int> Peaks => peaks ?? (peaks = FindPeaks(Spectrum, 1));

        public static IReadOnlyList<int> FindPeaks(IReadOnlyList<double> values, int first = 0)
        {
            var result = new List<int>();
            for (int i = first + 1; i < values.Count - 1; i++)
            {
                if (values[i] <= values[i - 1]) continue;
                int right = values[i] == values[i + 1] ? i + 2 : i + 1;
                if (right < values.Count && values[i] > values[right]) result.Add(i);
            }
            return result.AsReadOnly();
        }

        public bool SameTube(AcousticModel other) =>
            other != null && LengthCm == other.LengthCm && TemperatureC == other.TemperatureC;

        public bool CanCompareCap(AcousticModel other) =>
            SameTube(other) && Speaker == other.Speaker && Capped != other.Capped;

        public bool CanCompareSource(AcousticModel other) =>
            SameTube(other) && Speaker != other.Speaker && Capped == other.Capped;
    }
}
