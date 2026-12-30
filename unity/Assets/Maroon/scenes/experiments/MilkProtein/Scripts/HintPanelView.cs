// HintPanelView — the on-screen hint panel of the experiment.
//
// Shows at the same time:
//   * WHAT to do now (short instruction, from MilkHints)
//   * WHY it is done this way (explanation, toggled by the "Why?" button)
//   * the live calibration table: measured standards, trend equation, R², sample result
//   * the progress of the phase and the buttons of the current step
// All texts are localized (EN / DE / UK).
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    public class HintPanelView : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private MilkHints hints;
        [SerializeField] private MilkProteinController controller;

        [Header("Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text whatText;
        [SerializeField] private TMP_Text whyText;
        [SerializeField] private TMP_Text tableText;
        [SerializeField] private TMP_Text resultText;

        [Header("Buttons")]
        [SerializeField] private Button whyButton;
        [SerializeField] private Button buildTrendButton;
        [SerializeField] private Button readResultButton;
        [SerializeField] private Button theoryButton;
        [SerializeField] private Button autoCalibrationButton;
        [SerializeField] private Button hologramButton;
                [SerializeField] private Button measureButton;
[SerializeField] private Button doItButton;

        [Header("Progress")]
        [SerializeField] private Image progressFill;

        private bool _whyVisible;
        private Coroutine _pulse;
        private readonly System.Collections.Generic.List<Button> extraButtons = new System.Collections.Generic.List<Button>();
        private readonly System.Collections.Generic.List<string> extraKeys = new System.Collections.Generic.List<string>();

        private void Start()
        {
            if (hints == null) hints = FindObjectOfType<MilkHints>();
            if (controller == null) controller = FindObjectOfType<MilkProteinController>();
            var flow = FindObjectOfType<MilkExperimentFlow>();
            var holo = FindObjectOfType<HoloReadout>();

            if (whyButton != null) whyButton.onClick.AddListener(ToggleWhy);
            if (buildTrendButton != null && flow != null) buildTrendButton.onClick.AddListener(flow.BuildTrend);
            if (readResultButton != null && flow != null) readResultButton.onClick.AddListener(flow.ReadResult);
            if (theoryButton != null && flow != null) theoryButton.onClick.AddListener(flow.DoNextStep);
            if (autoCalibrationButton != null && flow != null) autoCalibrationButton.onClick.AddListener(flow.StartAutoCalibration);
                        if (measureButton != null && flow != null) measureButton.onClick.AddListener(flow.OnSpectroClicked);
if (hologramButton != null && holo != null) hologramButton.onClick.AddListener(holo.Toggle);
            if (doItButton != null && flow != null) doItButton.onClick.AddListener(flow.DoCurrentStepForStudent);

            SetLabel(whyButton, "mp_button_why");
            SetLabel(buildTrendButton, "mp_button_build_trend");
            SetLabel(readResultButton, "mp_button_read_result");
            SetLabel(theoryButton, "mp_button_theory");
            SetLabel(autoCalibrationButton, "mp_button_measure_all");
                        SetLabel(measureButton, "mp_button_measure");
SetLabel(hologramButton, "mp_button_hologram");
            SetLabel(doItButton, "mp_button_do_it");

            if (doItButton != null) doItButton.gameObject.SetActive(false);

            if (hints != null) hints.OnHintsChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (hints != null) hints.OnHintsChanged -= Refresh;
        }

        private static void SetLabel(Button button, string key)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = MilkHints.T(key, key);
        }

        /// <summary>Register a button of another panel (e.g. the chart panel) for localization.</summary>
        public void RegisterButton(Button button, string key)
        {
            if (button == null) return;
            SetLabel(button, key);
            extraButtons.Add(button);
            extraKeys.Add(key);
        }

        private void ToggleWhy()
        {
            _whyVisible = !_whyVisible;
            if (hints != null && _whyVisible) hints.ShowWhy();
            Refresh();
        }

        public void Refresh()
        {
            if (hints != null)
            {
                if (titleText != null) titleText.text = MilkHints.T("mp_panel_title", "Protein concentration in milk");
                if (whatText != null) whatText.text = hints.WhatText;
                if (whyText != null)
                {
                    whyText.text = _whyVisible ? hints.WhyText : "";
                    whyText.gameObject.SetActive(_whyVisible);
                }
            }

            for (int i = 0; i < extraButtons.Count && i < extraKeys.Count; i++)
                SetLabel(extraButtons[i], extraKeys[i]);

            if (tableText != null) tableText.text = BuildTable();
            if (resultText != null) resultText.text = BuildResult();
        }

        /// <summary>Show the current phase in the header (localized key).</summary>
        public void SetPhase(string key)
        {
            if (phaseText == null) return;
            phaseText.text = MilkHints.T(key, key);
        }

        /// <summary>Progress of the current phase (done / total).</summary>
        public void SetProgress(int done, int total)
        {
            if (progressText != null)
            {
                progressText.text = total > 0
                    ? MilkHints.T("mp_progress", "{0} / {1}").Replace("{0}", done.ToString()).Replace("{1}", total.ToString())
                    : "";
                progressText.gameObject.SetActive(total > 0);
            }
            if (progressFill != null)
            {
                progressFill.gameObject.SetActive(total > 0);
                progressFill.fillAmount = total > 0 ? Mathf.Clamp01((float)done / total) : 0f;
            }
        }

        /// <summary>A short status line (e.g. the incubation countdown).</summary>
        public void SetStatus(string text)
        {
            if (statusText == null) return;
            statusText.text = text ?? "";
            statusText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>Show the button "Do it for me" (Helpi offered help).</summary>
        public void ShowDoItButton(bool show)
        {
            if (doItButton != null) doItButton.gameObject.SetActive(show);
        }

        /// <summary>Show the button that starts the automatic calibration.</summary>
        public void ShowAutoCalibrationButton(bool show)
        {
            if (autoCalibrationButton != null) autoCalibrationButton.gameObject.SetActive(show);
        }

        /// <summary>Briefly enlarge a button to show that it has to be pressed.</summary>
        public void PulseButton(string name)
        {
            Button b = null;
            switch (name)
            {
                case "buildTrend": b = buildTrendButton; break;
                case "readResult": b = readResultButton; break;
                case "doIt": b = doItButton; break;
                case "autoCalibration": b = autoCalibrationButton; break;
                case "measure": b = measureButton; break;
            }
            if (b == null) return;
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = StartCoroutine(Pulse(b));
        }

        /// <summary>Continuously highlight the measure action while a cuvette is seated
        /// and the instrument is waiting for the measurement click.</summary>
        private Coroutine _measurePulse;

        /// <summary>Continuously highlight the Measure button while a cuvette is seated
        /// and the instrument is waiting for the measurement click.</summary>
        public void SetMeasureArmed(bool armed)
        {
            if (armed)
            {
                if (_measurePulse == null && measureButton != null)
                    _measurePulse = StartCoroutine(MeasurePulseLoop());
            }
            else
            {
                if (_measurePulse != null) { StopCoroutine(_measurePulse); _measurePulse = null; }
                if (measureButton != null)
                {
                    var rt = measureButton.GetComponent<RectTransform>();
                    if (rt != null) rt.localScale = Vector3.one;
                }
            }
        }

        private IEnumerator MeasurePulseLoop()
        {
            var rt = measureButton != null ? measureButton.GetComponent<RectTransform>() : null;
            while (rt != null)
            {
                float k = 1f + 0.10f * Mathf.Sin(Time.time * 6f);
                rt.localScale = Vector3.one * k;
                yield return null;
            }
            _measurePulse = null;
        }


        private IEnumerator Pulse(Button b)
        {
            var rt = b.GetComponent<RectTransform>();
            Vector3 baseScale = rt.localScale;
            for (int i = 0; i < 6; i++)
            {
                float k = 1f + 0.12f * Mathf.Sin(i / 5f * Mathf.PI);
                rt.localScale = baseScale * k;
                yield return new WaitForSeconds(0.09f);
            }
            rt.localScale = baseScale;
            _pulse = null;
        }

        /// <summary>Live table of the measured standards.</summary>
        private string BuildTable()
        {
            if (controller == null) return "";

            var sb = new System.Text.StringBuilder();
            sb.Append(MilkHints.T("mp_table_header", "Measurement table")).Append('\n');

            foreach (var p in controller.points)
            {
                if (p.isSample) continue;
                // "✓" (U+2713) is not part of the LiberationSans SDF font and would be
                // replaced by a "missing glyph" box, so a bullet from the same font is used.
                string mark = p.measured ? "•" : "…";
                sb.AppendFormat("{0} {1,-6} {2,6:0.00} {3,7:0.000}\n",
                    mark, p.label == "Blank" ? MilkHints.T("mp_table_blank", "Blank") : p.label, p.concentration, p.absorbance);
            }
            sb.Append(MilkHints.T("mp_unit_conc", "g/100 ml"));
            return sb.ToString();
        }

        /// <summary>Trend line, quality of the calibration and the result of the determination.</summary>
        private string BuildResult()
        {
            if (controller == null) return "";

            var sb = new System.Text.StringBuilder();
            if (controller.calibrationReady)
            {
                sb.Append(MilkHints.T("mp_table_trend", "Trend")).Append(":\n").Append(controller.TrendEquation).Append('\n');
                sb.Append("R² = ").Append(controller.rSquared.ToString("0.000")).Append('\n');
                if (controller.rSquared < controller.minRSquared)
                    sb.Append(MilkHints.T("mp_warn_low_r2", "R² is too low - repeat the measurement")).Append('\n');
            }

            if (controller.SampleMeasured)
            {
                sb.Append('\n');
                sb.Append(MilkHints.T("mp_result_reading", "Reading from the curve")).Append(": ")
                  .Append(controller.dilutedConcentration.ToString("0.000")).Append(' ')
                  .Append(MilkHints.T("mp_unit_conc", "g/100 ml"))
                  .Append("  ×").Append(controller.sampleDilutionFactor.ToString("0")).Append('\n');
                sb.Append(MilkHints.T("mp_result_concentration", "Concentration")).Append(": ")
                  .Append(controller.measuredConcentration.ToString("0.00")).Append(' ')
                  .Append(MilkHints.T("mp_unit_milk", "g/100 g")).Append('\n');
                sb.Append(MilkHints.T("mp_result_label", "Label")).Append(": ")
                  .Append(controller.milkLabelValue.ToString("0.00")).Append(' ')
                  .Append(MilkHints.T("mp_unit_milk", "g/100 g")).Append('\n');
                sb.Append(MilkHints.T("mp_result_error", "Error")).Append(": ")
                  .Append((controller.relativeError * 100f).ToString("0.0")).Append(" %");
            }
            return sb.ToString();
        }
    }
}
