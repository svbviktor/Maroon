// MilkProteinController — data + math of the "Protein in milk / ULAB 102 UV" experiment.
//
// The calibration curve is NOT hardcoded any more: every standard is measured by the
// instrument (Spectrophotometer -> Cuvette.Absorbance) and the trend line is fitted from
// those measurements (least squares + R²). The unknown sample is read back FROM that curve,
// so the student really performs the calibration.
//
// Method source: manlab_methodics/chemistry/milk_protein_concentration.md
//   standards 1:10 .. 5:10 -> 0.11 .. 0.55 g/100 ml, blank = 0,
//   milk diluted 1:10, label 2.9 g/100 g.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DAAD.MilkProtein
{
    /// <summary>Role of a vessel in the biuret determination.</summary>
    public enum CuvetteRole { Blank, Standard, Sample }

    [Serializable]
    public class CalibrationPoint
    {
        public string label;         // "Blank", "S1".."S5", "Sample"
        public float concentration;  // known concentration, g/100 ml (0 = blank)
        public float absorbance;     // A540 reported by the instrument
        public bool measured;
        public bool isSample;
    }

    public class MilkProteinController : MonoBehaviour, IResetObject
    {
        [Header("Method constants")]
        [Tooltip("Protein in the egg-white stock, g/100 ml.")]
        public float eggWhiteConcentration = 11f;
        [Tooltip("Stock after 1:10 dilution, g/100 ml.")]
        public float stockConcentration = 1.1f;
        [Tooltip("Value printed on the milk label, g/100 g.")]
        public float milkLabelValue = 2.9f;
        [Tooltip("Dilution of the milk sample before measuring.")]
        public float sampleDilutionFactor = 10f;
        [Tooltip("Measurement wavelength, nm.")]
        public float wavelength = 540f;
        [Tooltip("Below this R² the calibration is considered unreliable.")]
        public float minRSquared = 0.8f;

        [Header("Calibration standards (concentrations known in advance)")]
        public List<CalibrationPoint> points = new List<CalibrationPoint>();

        [Header("Calibration result (computed at runtime)")]
        public float slope;
        public float intercept;
        public float rSquared;
        public bool calibrationReady;

        [Header("Sample result (computed at runtime)")]
        public float sampleAbsorbance;
        public float dilutedConcentration;   // read from the curve, g/100 ml
        public float measuredConcentration;   // x dilution factor, g/100 g
        public float relativeError;

        /// <summary>Raised when a standard or the sample has been measured.</summary>
        public event Action<CalibrationPoint> OnPointMeasured;
        /// <summary>Raised when the trend line has been (re)computed.</summary>
        public event Action OnCalibrationUpdated;

        public int StandardCount
        {
            get { int c = 0; foreach (var p in points) if (!p.isSample) c++; return c; }
        }

        public int MeasuredCount
        {
            get { int c = 0; foreach (var p in points) if (p.measured && !p.isSample) c++; return c; }
        }

        public bool CalibrationComplete
        {
            get { return StandardCount > 0 && MeasuredCount >= StandardCount; }
        }

        public bool SampleMeasured { get { return sampleAbsorbance > 0f; } }

        /// <summary>Highest absorbance of the calibration range (for the OUT OF RANGE check).</summary>
        public float MaxStandardAbsorbance
        {
            get
            {
                float m = 0f;
                foreach (var p in points)
                    if (!p.isSample && p.measured && p.absorbance > m) m = p.absorbance;
                return m;
            }
        }

        /// <summary>True when the value lies outside the calibrated range (extrapolation).</summary>
        public bool IsOutOfRange(float a540)
        {
            if (!calibrationReady) return false;
            float max = MaxStandardAbsorbance;
            return max > 0f && a540 > max + 0.0005f;
        }

        /// <summary>Trend line equation, e.g. "A540 = 0.678x - 0.048".</summary>
        public string TrendEquation
        {
            get { return string.Format("A540 = {0:0.000}x {1} {2:0.000}", slope, intercept >= 0f ? "+" : "-", Mathf.Abs(intercept)); }
        }

        /// <summary>Concentration (g/100 ml) for an absorbance, read from the calibration curve.</summary>
        public float ConcentrationFromAbsorbance(float a540)
        {
            if (!calibrationReady || Mathf.Abs(slope) < 1e-6f) return 0f;
            return (a540 - intercept) / slope;
        }

        /// <summary>Register a standard (known concentration, not measured yet).</summary>
        public CalibrationPoint RegisterStandard(string label, float concentration)
        {
            foreach (var p in points)
                if (!p.isSample && p.label == label) return p;

            var point = new CalibrationPoint { label = label, concentration = concentration, measured = false };
            points.Add(point);
            return point;
        }

        /// <summary>Register a measurement of a vessel and update the calibration / result.</summary>
        public void RegisterMeasurement(Cuvette cuvette)
        {
            if (cuvette == null) return;

            CalibrationPoint point = null;
            if (cuvette.Role == CuvetteRole.Sample)
            {
                point = new CalibrationPoint
                {
                    label = string.IsNullOrEmpty(cuvette.DisplayLabel) ? "Sample" : cuvette.DisplayLabel,
                    concentration = 0f,
                    isSample = true
                };
                points.Add(point);
            }
            else
            {
                point = RegisterStandard(cuvette.DisplayLabel, cuvette.Concentration);
            }

            point.absorbance = cuvette.Absorbance;
            point.measured = true;

            if (point.isSample)
            {
                sampleAbsorbance = point.absorbance;
                if (calibrationReady) ComputeSampleResult();
            }
            else
            {
                FitCalibrationFromStandards();
            }

            if (OnPointMeasured != null) OnPointMeasured(point);
            if (OnCalibrationUpdated != null) OnCalibrationUpdated();
        }

        /// <summary>Least-squares fit of the measured standards (x = concentration, y = A540).</summary>
        /// <remarks>The blank (water + reagent) is the zero of the instrument, not a calibration
        /// point, so it is measured and shown but not used in the regression.</remarks>
        public void FitCalibrationFromStandards()
        {
            var measured = new List<CalibrationPoint>();
            foreach (var p in points)
                if (p.measured && !p.isSample && p.concentration > 0f) measured.Add(p);

            calibrationReady = TryFitStandardLine(measured, out float m, out float b, out float r2);
            if (!calibrationReady) return;
            slope = m;
            intercept = b;
            rSquared = r2;
        }

        private static bool TryFitStandardLine(List<CalibrationPoint> measured,
            out float slope, out float intercept, out float rSquared)
        {
            slope = intercept = rSquared = 0f;
            int n = measured.Count;
            if (n < 2) return false;

            float sx = 0f, sy = 0f, sxy = 0f, sxx = 0f, syy = 0f;
            foreach (var p in measured)
            {
                sx += p.concentration;
                sy += p.absorbance;
                sxy += p.concentration * p.absorbance;
                sxx += p.concentration * p.concentration;
                syy += p.absorbance * p.absorbance;
            }

            float denom = n * sxx - sx * sx;
            if (Mathf.Abs(denom) < 1e-9f) return false;

            slope = (n * sxy - sx * sy) / denom;
            intercept = (sy - slope * sx) / n;

            float sxyc = sxy - sx * sy / n;
            float sxxc = sxx - sx * sx / n;
            float syyc = syy - sy * sy / n;
            rSquared = (sxxc * syyc) < 1e-12f ? 0f : (sxyc * sxyc) / (sxxc * syyc);

            return true;
        }

        /// <summary>Read the unknown from the curve, apply the dilution and the label error.</summary>
        public void ComputeSampleResult()
        {
            if (!calibrationReady) return;
            dilutedConcentration = ConcentrationFromAbsorbance(sampleAbsorbance);
            measuredConcentration = dilutedConcentration * sampleDilutionFactor;
            if (!Mathf.Approximately(milkLabelValue, 0f))
                relativeError = (measuredConcentration - milkLabelValue) / milkLabelValue;
        }

        public void ResetObject()
        {
            foreach (var p in points)
            {
                p.measured = false;
                p.absorbance = 0f;
            }
            points.RemoveAll(p => p.isSample);

            slope = 0f;
            intercept = 0f;
            rSquared = 0f;
            calibrationReady = false;
            sampleAbsorbance = 0f;
            dilutedConcentration = 0f;
            measuredConcentration = 0f;
            relativeError = 0f;

            if (OnCalibrationUpdated != null) OnCalibrationUpdated();
        }
    }
}
