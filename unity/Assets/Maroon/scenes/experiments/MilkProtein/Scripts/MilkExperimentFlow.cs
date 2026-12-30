// MilkExperimentFlow — OBJECT-DRIVEN flow of the "Protein in milk / ULAB 102 UV" experiment.
//
// The experiment advances ONLY by clicking 3D objects:
//   theory      : read the introduction, then start
//   calibration : seat a standard cuvette -> measure it in the instrument (6 times)
//   curve       : build the trend line (button on the chart panel)
//   sample      : dilute the milk -> add the biuret reagent -> incubate -> seat -> measure
// Hints go through the standard Maroon Helpi dialogue (Maroon.UI.DialogueManager) and are
// localized (EN / DE / UK) via MilkHints; the "why" explanation is available on demand and
// Helpi itself offers help when the student gets stuck.
// Implements IResetObject.
using Maroon.UI; // DialogueManager / Message / MessageIcon — standard Maroon hint dialogue (Helpi)
using System.Collections;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public enum MP_Phase { Theory, Calibration, Curve, Sample, Done }

    public partial class MilkExperimentFlow : MonoBehaviour, IResetObject
    {
        [Header("Logic")]
        public MilkProteinController controller;
        public Spectrophotometer spectro;
        public MilkHints hints;
        public CalibrationChart chart;
        public HintPanelView hintPanel;

        [Header("UX")]
        public TheoryWindow theoryWindow;
        public NextObjectHighlighter highlighter;
        public CalibrationEpisode episode;
                public PhaseVisibility phaseVisibility; // two bench phases: calibration / sample
public HoloReadout holo;
        public UiFeedback feedback;

        [Header("Calibration standards (in measuring order: blank first)")]
        public Cuvette[] calibrationCuvettes;

        [Header("Sample")]
        public Cuvette sampleTube;      // vessel where the milk is diluted 1:10
        public Cuvette sampleCuvette;   // measurement cuvette (2 ml + 8 ml reagent)
        public LabBottle milkBottle;
        public LabBottle reagentBottle;
        public LabBottle waterBottle;

        [Header("Timing")]
        [Tooltip("Real incubation time in the method, minutes (shown in the hint).")]
        public float incubationMinutes = 20f;
        [Tooltip("How long the incubation takes in the experiment, seconds.")]
        public float incubationSeconds = 6f;

        [Header("Maroon hint dialogue (Helpi)")]
        public DialogueManager dialogueManager;

        private MP_Phase _phase = MP_Phase.Theory;
        private int _step;
        private int _calIndex;
        private bool _busy;
        private bool _sampleDiluted;
        private bool _trendBuilt;
        private bool _theoryOpen;
        private int _assistStreak;

        public MP_Phase Phase { get { return _phase; } }
        public int Step { get { return _step; } }
        public bool Busy { get { return _busy; } }
        public bool TheoryOpen { get { return _theoryOpen; } }
        public bool TrendBuilt { get { return _trendBuilt; } }
        private StudioPresentation studio;
        public int StandardsRead => _calIndex;
        public float IncubationLeft { get; private set; } = -1;

        private void Awake() { studio = GetComponent<StudioPresentation>(); }

        private void Start()
        {
            if (dialogueManager == null) dialogueManager = FindObjectOfType<DialogueManager>();
            if (hints == null) hints = FindObjectOfType<MilkHints>();
            if (controller == null) controller = FindObjectOfType<MilkProteinController>();
            if (highlighter == null) highlighter = FindObjectOfType<NextObjectHighlighter>();
            if (episode == null) episode = FindObjectOfType<CalibrationEpisode>();
            if (holo == null) holo = FindObjectOfType<HoloReadout>();
                        if (phaseVisibility == null) phaseVisibility = FindObjectOfType<PhaseVisibility>();
if (feedback == null) feedback = FindObjectOfType<UiFeedback>();

            // the bottles must be clickable - find them by id or by name
            if (milkBottle == null) milkBottle = FindBottle("milk");
            if (reagentBottle == null) reagentBottle = FindBottle("reagent");
            if (waterBottle == null) waterBottle = FindBottle("water");

            if (theoryWindow != null) theoryWindow.OnStartExperiment += OnTheoryFinished;

            // every run starts from a clean state (the scene file may contain an old measurement)
            OnReset();
        }

        private void OnDestroy()
        {
            if (theoryWindow != null) theoryWindow.OnStartExperiment -= OnTheoryFinished;
        }

        /// <summary>Find a bottle by its id; add the missing LabBottle component if needed.</summary>
        static LabBottle FindBottle(string id)
        {
            foreach (var b in FindObjectsOfType<LabBottle>())
                if (b.bottleId == id) return b;

            string name = id == "milk" ? "MilkSample" : id == "reagent" ? "BiuretReagent" : "DistilledWater";
            var go = GameObject.Find(name);
            if (go == null) return null;

            var bottle = go.GetComponent<LabBottle>();
            if (bottle == null) bottle = go.AddComponent<LabBottle>();
            bottle.bottleId = id;
            return bottle;
        }

        // ---- object callbacks ---------------------------------------------------------

        /// <summary>A bottle was clicked (milk / reagent / water).</summary>
        public void OnBottleClicked(string bottleId)
        {
            if (_busy || _theoryOpen) return;

            if (_phase == MP_Phase.Sample)
            {
                if (_step == 0 && bottleId == "milk") { StartPour(PourMilk()); return; }
                if (_step == 1 && bottleId == "water") { StartPour(PourWater()); return; }
                if (_step == 2 && bottleId == "milk") { StartPour(PourUndilutedMilk()); return; }
                if (_step == 3 && bottleId == "reagent") { StartPour(PourReagent()); return; }
            }

            WarnWrongClick();
        }

        /// <summary>A vessel was clicked (standard cuvette, sample tube, sample cuvette).</summary>
        public void OnObjectClicked(Cuvette c)
        {
            if (_busy || _theoryOpen || c == null) return;

            if (_phase == MP_Phase.Calibration)
            {
                if (_step == 0)
                {
                    if (c == NextCalibrationCuvette()) StartPour(SeatCalibrationCuvette(c));
                    else WarnWrongClick();
                }
                else WarnWrongClick();
                return;
            }

            if (_phase == MP_Phase.Sample)
            {
                if (_step == 2 && c == sampleTube) { StartPour(TransferToCuvette()); return; }
                if (_step == 4 && c == sampleCuvette) { StartPour(Incubate()); return; }
                if (_step == 5 && c == sampleCuvette) { StartPour(SeatSampleCuvette()); return; }
            }

            WarnWrongClick();
        }

        private bool LoadingCell => (_phase == MP_Phase.Calibration && _step == 0)
            || (_phase == MP_Phase.Sample && _step == 5);
        private bool MeasuringCell => (_phase == MP_Phase.Calibration && _step == 1)
            || (_phase == MP_Phase.Sample && _step == 6);
        private bool BenchEnabled => !_busy && !_theoryOpen && !(theoryWindow && theoryWindow.IsOpen);
        public bool CanToggleLid => BenchEnabled && (LoadingCell || MeasuringCell)
            && spectro && spectro.LidPivot;
        public bool CanStartMeasurement => BenchEnabled && MeasuringCell
            && spectro && spectro.ReadyToMeasure;

        public void OnLidClicked()
        {
            if (CanToggleLid) StartPour(ToggleLid());
        }

        private IEnumerator ToggleLid()
        {
            if (feedback) feedback.PlayClick();
            yield return spectro.LidClosed ? OpenLid() : CloseLid();
            spectro.UpdateChamberDisplay();
            Refresh();
        }

        /// <summary>START does not move the lid or load the sample.</summary>
        public void OnSpectroClicked()
        {
            if (!BenchEnabled) return;
            if (!CanStartMeasurement)
            {
                if (feedback) feedback.PlayWarning();
                Refresh();
                return;
            }
            StartPour(_phase == MP_Phase.Calibration ? MeasureStandard() : MeasureSample());
        }

        // ---- the theory ----------------------------------------------------------------

        /// <summary>The student closed the theory card - the experiment starts.</summary>
        private void OnTheoryFinished()
        {
            BeginExperiment();
        }

        /// <summary>Leave the theory phase and start the calibration.</summary>
        public void BeginExperiment()
        {
            if (_phase != MP_Phase.Theory) return;
            _theoryOpen = false;
            _phase = MP_Phase.Calibration;
            _step = 0;
            if (phaseVisibility != null) phaseVisibility.SetPhase(false);
            Refresh();
        }

        // ---- the calibration curve -----------------------------------------------------

        /// <summary>Called by the "Build trend" button of the chart panel.</summary>
        public void BuildTrend()
        {
            if (studio && _trendBuilt) { ContinueToSample(); return; }
            if (_busy || _phase != MP_Phase.Curve) return;
            if (controller == null || !controller.calibrationReady) return;

            // the quality check: an unreliable calibration has to be repeated
            if (controller.rSquared < controller.minRSquared)
            {
                if (feedback != null) feedback.PlayWarning();
                if (hints != null) hints.Notify("mp_warn_low_r2", "R2 is too low - repeat the measurement");
                RepeatCalibration();
                return;
            }

            _trendBuilt = true;
            if (chart != null) chart.DrawTrend(controller.slope, controller.intercept);
            if (feedback != null) feedback.PlaySuccess();
            if (studio) return;
            ContinueToSample();
        }

        private void ContinueToSample()
        {
            if (_busy || !_trendBuilt || _phase != MP_Phase.Curve) return;

            _phase = MP_Phase.Sample;
            _step = 0;
            _sampleDiluted = false;
            if (phaseVisibility != null) phaseVisibility.SetPhase(true);
            Refresh();
        }

        /// <summary>Send the student back to the standards to measure them again.</summary>
        private void RepeatCalibration()
        {
            _phase = MP_Phase.Calibration;
            if (phaseVisibility != null) phaseVisibility.SetPhase(false);
            _step = 0;
            _calIndex = 0;
            if (calibrationCuvettes != null)
                foreach (var c in calibrationCuvettes)
                    if (c != null) c.ResetCuvette();
            if (controller != null) controller.ResetObject();
            if (chart != null) chart.ClearAll();
            Refresh();
        }

        /// <summary>Called by the "Read result" button of the chart panel.</summary>
        public void ReadResult()
        {
            if (_busy) return;
            if (controller == null || !controller.SampleMeasured) return;
            _phase = MP_Phase.Done;
            if (feedback != null) feedback.PlaySuccess();
            Refresh();
        }

        // ---- the automatic calibration --------------------------------------------------

        /// <summary>Measure all standards automatically (button in the hint panel).</summary>
        public void StartAutoCalibration()
        {
            if (_busy || _theoryOpen) return;
            if (_phase != MP_Phase.Calibration || _step != 0) return;
            if (episode == null) return;
            if (feedback != null) feedback.PlayClick();
            episode.StartEpisode(calibrationCuvettes);
        }

        /// <summary>Progress of the automatic run (called by the episode).</summary>
        public void NotifyCalibrationProgress(int done, int total)
        {
            if (hintPanel != null) hintPanel.SetProgress(done, total);
            if (hints != null && done > 0)
            {
                hints.Show("mp_hint_auto_calibration", "mp_why_measure_standards", MessageIcon.MI_Hint,
                    done + "/" + total);
            }
        }

        /// <summary>The automatic run is over (cancelled = the student interrupted it).</summary>
        public void OnAutoCalibrationFinished(bool cancelled)
        {
            if (hintPanel != null) hintPanel.SetProgress(0, 0);
            if (cancelled)
            {
                if (hints != null) hints.Notify("mp_assist_interrupted", "The automatic run was stopped - continue manually.");
            }
            Refresh();
        }

        // ---- the help of Helpi ----------------------------------------------------------

        /// <summary>Helpi was clicked: explain the current step, offer help if we are stuck.</summary>
        public void RequestAssistance()
        {
            if (_phase == MP_Phase.Theory)
            {
                if (theoryWindow != null) theoryWindow.Open();
                return;
            }

            _assistStreak++;

            if (_assistStreak == 1)
            {
                string what = hints != null ? hints.WhatText : "";
                string why = hints != null ? hints.WhyText : "";
                string target = CurrentTargetName();

                var sb = new System.Text.StringBuilder();
                sb.Append(what);
                if (!string.IsNullOrEmpty(why)) sb.Append("\n\n").Append(why);
                if (!string.IsNullOrEmpty(target))
                    sb.Append("\n\n").Append(MilkHints.T("mp_assist_target", "Click on: {0}").Replace("{0}", target));

                if (dialogueManager != null)
                    dialogueManager.ShowMessage(new Message(sb.ToString(), MessageIcon.MI_Hint));
                if (feedback != null) feedback.PlayClick();
                return;
            }

            // the student is stuck - Helpi offers to do the step
            if (hints != null) hints.Notify("mp_assist_offer", "I can do this step for you. Press the button in the panel.");
            if (hintPanel != null) hintPanel.ShowDoItButton(true);
            if (feedback != null) feedback.PlayClick();
        }

        /// <summary>The student accepted the help - the current step is performed.</summary>
        public void DoCurrentStepForStudent()
        {
            if (hintPanel != null) hintPanel.ShowDoItButton(false);
            _assistStreak = 0;
            if (feedback != null) feedback.PlayClick();
            DoNextStep();
        }

        /// <summary>Name of the object the student has to work with (for the help).</summary>
        private string CurrentTargetName()
        {
            if (MeasuringCell && spectro && !spectro.LidClosed)
                return MilkHints.T("mp_target_lid", "the lid");
            switch (_phase)
            {
                case MP_Phase.Calibration:
                    if (_step == 0)
                    {
                        var c = NextCalibrationCuvette();
                        return c != null ? c.DisplayLabel : "";
                    }
                    return MilkHints.T("mp_target_spectro", "the spectrophotometer");

                case MP_Phase.Sample:
                    switch (_step)
                    {
                        case 0: return MilkHints.T("mp_label_milk", "Milk");
                        case 1: return MilkHints.T("mp_label_water", "Distilled water");
                        case 2: return MilkHints.T("mp_label_sample_tube", "Sample tube");
                        case 3: return MilkHints.T("mp_label_reagent", "Biuret reagent");
                        case 4:
                        case 5: return MilkHints.T("mp_label_sample_cuvette", "Sample cuvette");
                        case 6: return MilkHints.T("mp_target_spectro", "the spectrophotometer");
                    }
                    break;
            }
            return "";
        }

        // ---- the standard step ----------------------------------------------------------

        /// <summary>Next logical action (the standard "Step forward" button of the Maroon UI).</summary>
        public void DoNextStep()
        {
            if (_busy) return;

            // The theory card is open at the very beginning: the "Step forward" button has to be
            // able to close it, otherwise the flow is stuck before the calibration can start.
            // The _theoryOpen guard only blocks the object clicks of the other phases.
            if (_phase == MP_Phase.Theory)
            {
                if (theoryWindow != null) theoryWindow.Close();
                BeginExperiment();
                return;
            }

            if (_theoryOpen) return;

            if (MeasuringCell && spectro && !spectro.LidClosed)
            {
                OnLidClicked();
                return;
            }

            switch (_phase)
            {
                case MP_Phase.Calibration:
                    if (_step == 0) OnObjectClicked(NextCalibrationCuvette());
                    else OnSpectroClicked();
                    break;
                case MP_Phase.Curve:
                    BuildTrend();
                    break;
                case MP_Phase.Sample:
                    if (_step < 4) StartPipetteStep(false);
                    else if (_step == 4) OnObjectClicked(sampleCuvette);
                    else if (_step == 5) OnObjectClicked(sampleCuvette);
                    else if (_step == 6) OnSpectroClicked();
                    else ReadResult();
                    break;
                default:
                    OnReset();
                    break;
            }
        }

        /// <summary>Run the whole experiment automatically (testing / "show me" helper).</summary>
        public void AutoPlayAll()
        {
            if (!Application.isPlaying) return;
            StartCoroutine(AutoRoutine());
        }

        private IEnumerator AutoRoutine()
        {
            int guard = 0;
            while (Phase != MP_Phase.Done && guard++ < 80)
            {
                yield return new WaitForSeconds(0.7f);
                if (Phase == MP_Phase.Theory && theoryWindow != null) theoryWindow.Close();
                else DoNextStep();
            }
        }

        // ---- calibration ---------------------------------------------------------------

        private Cuvette NextCalibrationCuvette()
        {
            if (calibrationCuvettes == null || _calIndex >= calibrationCuvettes.Length) return null;
            return calibrationCuvettes[_calIndex];
        }

        /// <summary>Seat and measure one standard (used by the manual and the automatic run).</summary>
        public IEnumerator RunCalibrationStep(Cuvette c)
        {
            if (!c || !spectro) yield break;
            yield return PlaceCuvette(c, c.transform.position, false, true);
            if (_step == 1) yield return MeasureStandard();
        }

        public IEnumerator SeatCalibrationCuvette(Cuvette c)
        {
            if (c == null || spectro == null) yield break;
            yield return PlaceCuvette(c, c.transform.position, false);
        }

        public IEnumerator MeasureStandard()
        {
            if (spectro == null) yield break;

            bool ok = spectro.Measure();

            if (!ok)
            {
                WarnWrongClick();
                yield break;
            }

            if (holo != null) holo.Show();
            if (feedback != null) feedback.PlayMeasure();
            yield return Tween.Wait(0.35f);

            // open the instrument again and take the measured cuvette out
            Cuvette c = spectro.SeatedCuvette;
            yield return OpenLid();
            if (c != null)
            {
                yield return Tween.MoveWorld(c.transform, c.transform.position + Vector3.up * 0.06f, 0.20f);
                yield return Tween.MoveWorld(c.transform, c.HomePosition, 0.35f);
            }
            spectro.Eject();
            yield return CloseLid();

            if (hintPanel != null) hintPanel.SetMeasureArmed(false);
            _calIndex++;
            if (_calIndex < (calibrationCuvettes != null ? calibrationCuvettes.Length : 0))
            {
                _step = 0;
            }
            else
            {
                _phase = MP_Phase.Curve;
                _step = 0;
            }
            Refresh();
        }

        // ---- sample --------------------------------------------------------------------

        internal Component PipetteSource => _step switch
        {
            0 => milkBottle,
            1 => waterBottle,
            2 => sampleTube,
            3 => reagentBottle,
            _ => null
        };

        internal Cuvette PipetteTarget => _step < 2 ? sampleTube : sampleCuvette;

        public bool CanTakePipette => studio && BenchEnabled && _phase == MP_Phase.Sample
            && PipetteTarget && PipetteSource && (PipetteSource is LabBottle bottle
                ? bottle.interactable : sampleTube.interactable);

        public bool CarryingPipette { get; private set; }

        internal bool BeginPipetteDrag()
        {
            if (!CanTakePipette) return false;
            CarryingPipette = _busy = true;
            return true;
        }

        internal void ReleasePipette(bool aligned)
        {
            if (!CarryingPipette) return;
            CarryingPipette = _busy = false;
            if (aligned && CanTakePipette) StartPipetteStep(true);
        }

        private void StartPipetteStep(bool atTarget)
        {
            switch (_step)
            {
                case 0: StartPour(PourMilk(atTarget)); break;
                case 1: StartPour(PourWater(atTarget)); break;
                case 2: StartPour(TransferToCuvette(atTarget)); break;
                case 3: StartPour(PourReagent(atTarget)); break;
            }
        }

        internal const float MilkVolumeMl = 2f;

        private IEnumerator PourMilk(bool atTarget = false)
        {
            yield return PourInto(milkBottle, sampleTube, MilkVolumeMl, atTarget);
            if (sampleTube != null) sampleTube.FillWith(0f, "Milk");
            if (feedback != null) feedback.PlayClick();
            _step = 1;
            Refresh();
        }

        private IEnumerator PourWater(bool atTarget = false)
        {
            yield return PourInto(waterBottle, sampleTube, 18f, atTarget);
            if (sampleTube != null) sampleTube.Dilute(10f);
            _sampleDiluted = true;
            if (feedback != null) feedback.PlayClick();
            _step = 2;
            Refresh();
        }

        private IEnumerator PourUndilutedMilk()
        {
            // wrong path: milk straight into the cuvette -> the value will be out of range
            yield return PourInto(milkBottle, sampleCuvette, 2f);
            if (sampleCuvette != null)
            {
                sampleCuvette.FillWith(0f, "Sample");
                sampleCuvette.SetUndiluted();      // A540 = 2.2, dilution factor 1
            }
            if (feedback != null) feedback.PlayClick();
            _step = 3;
            Refresh();
        }

        private IEnumerator TransferToCuvette(bool atTarget = false)
        {
            yield return PourInto(sampleTube, sampleCuvette, 2f, atTarget);
            if (sampleCuvette != null)
            {
                sampleCuvette.FillWith(0f, "Sample");
                sampleCuvette.SetDiluted(10f);       // A540 = 0.161, x10
            }
            if (feedback != null) feedback.PlayClick();
            _step = 3;
            Refresh();
        }

        private IEnumerator PourReagent(bool atTarget = false)
        {
            yield return PourInto(reagentBottle, sampleCuvette, 8f, atTarget);
            if (sampleCuvette != null) sampleCuvette.AddReagent();
            if (feedback != null) feedback.PlayClick();
            _step = 4;
            Refresh();
        }

        private IEnumerator Incubate()
        {
            if (sampleTube != null && sampleCuvette != null)
            {
                Transform ct = sampleCuvette.transform;
                Quaternion home = ct.localRotation;
                sampleCuvette.BeginIncubation();
                yield return Tween.RotateLocal(ct, Quaternion.Euler(0f, 0f, 8f), 0.15f);
                yield return Tween.RotateLocal(ct, Quaternion.Euler(0f, 0f, -8f), 0.25f);
                yield return Tween.RotateLocal(ct, home, 0.15f);

                // the 20 minutes of the method are shown as a countdown
                float left = incubationSeconds;
                while (left > 0f)
                {
                    left -= Time.deltaTime;
                    IncubationLeft = Mathf.Clamp01(left / incubationSeconds);
                    if (hintPanel != null)
                    {
                        int minutes = Mathf.CeilToInt(left / incubationSeconds * incubationMinutes);
                        hintPanel.SetStatus(MilkHints.T("mp_incubation_status", "Incubation: {0} min left").Replace("{0}", minutes.ToString()));
                    }
                    yield return null;
                }

                sampleCuvette.FinishIncubation();
                if (studio) { studio.Bell(); yield return new WaitForSeconds(.8f); }
                IncubationLeft = -1;
            }
            if (hintPanel != null) hintPanel.SetStatus("");
            if (feedback != null) feedback.PlayClick();
            _step = 5;
            Refresh();
        }

        private IEnumerator SeatSampleCuvette()
        {
            if (spectro == null || sampleCuvette == null) yield break;
            yield return PlaceCuvette(sampleCuvette, sampleCuvette.transform.position, false);
        }

        private IEnumerator PlaceCuvette(Cuvette cell, Vector3 home, bool lifted, bool automatic = false)
        {
            var ct = cell.transform;
            var socket = spectro.SocketPosition;
            // Dragging or explicitly opening the lid leaves the final closure to the learner.
            bool closeAfter = automatic || !studio || (!lifted && spectro.LidClosed);
            if (!lifted)
            {
                if (spectro.LidClosed) yield return OpenLid();
                yield return Tween.MoveWorld(ct, home + Vector3.up * 0.06f, 0.20f);
            }
            yield return Tween.MoveWorld(ct, socket + Vector3.up * 0.06f, lifted ? 0.12f : 0.40f);
            yield return Tween.MoveWorld(ct, socket, 0.20f);
            cell.HomePosition = home;
            spectro.Seat(cell);
            if (closeAfter) yield return CloseLid();
            spectro.UpdateChamberDisplay();

            bool sample = cell == sampleCuvette;
            _step = sample ? 6 : 1;
            if (feedback != null) feedback.PlayClick();
            Refresh();
        }

        private IEnumerator MeasureSample()
        {
            if (spectro == null || !spectro.ReadyToMeasure) yield break;

            bool ok = spectro.Measure();
            yield return Tween.Wait(0.35f);

            if (!ok)
            {
                // OUT OF RANGE: the sample was not diluted -> send the student back to the dilution
                yield return OpenLid();
                if (spectro.SeatedCuvette != null)
                {
                    yield return Tween.MoveWorld(spectro.SeatedCuvette.transform, spectro.SeatedCuvette.HomePosition, 0.35f);
                }
                spectro.Eject();
                yield return CloseLid();
                _sampleDiluted = false;
                _phase = MP_Phase.Sample;
                _step = 1;
                if (studio)
                {
                    // Retry the dilution with fresh milk and a clean cuvette.
                    sampleTube.FillWith(0f, "Milk");
                    sampleTube.SetUndiluted();
                    sampleCuvette.ResetCuvette();
                    studio.RestoreMilkForRetry();
                }
                if (feedback != null) feedback.PlayWarning();
                Refresh();
                yield break;
            }

            if (holo != null) holo.Show();
            if (feedback != null) feedback.PlayMeasure();

            // the reading step: project the unknown onto the X axis
            if (chart != null && controller != null && controller.calibrationReady)
                chart.ShowProjection(controller.dilutedConcentration, controller.sampleAbsorbance);

            // open the instrument and take the sample cuvette out
            yield return OpenLid();
            if (spectro.SeatedCuvette != null)
                yield return Tween.MoveWorld(spectro.SeatedCuvette.transform, spectro.SeatedCuvette.HomePosition, 0.35f);
            spectro.Eject();
            yield return CloseLid();

            if (hintPanel != null) hintPanel.SetMeasureArmed(false);
            _step = 7;
            Refresh();
        }

        // ---- lid -----------------------------------------------------------------------

        /// <summary>Open the instrument lid and wait for the animation.</summary>
        private IEnumerator OpenLid()
        {
            if (spectro == null) yield break;
            if (spectro.HasLidAnimation)
            {
                spectro.OpenLid();
                yield return Tween.Wait(0.8f);
            }
            else
            {
                // the lid is rotated by the experiment: the model's animator snaps it shut again
                yield return Tween.RotateLocal(spectro.LidPivot, spectro.LidOpenRotation, 0.45f);
            }
        }

        /// <summary>Close the instrument lid again.</summary>
        private IEnumerator CloseLid()
        {
            if (spectro == null) yield break;
            if (spectro.HasLidAnimation)
            {
                spectro.CloseLid();
                yield return Tween.Wait(0.5f);
            }
            else
            {
                yield return Tween.RotateLocal(spectro.LidPivot, spectro.LidClosedRotation, 0.35f);
            }
        }

        // ---- pouring animation ---------------------------------------------------------

        private IEnumerator PourInto(LabBottle bottle, Cuvette target, float amountMl, bool atTarget = false)
        {
            Transform bt = bottle != null ? bottle.transform : null;
            if (bt == null || target == null) yield break;
            if (studio && Application.isPlaying) { yield return studio.Transfer(bt, target, amountMl, atTarget); yield break; }

            Vector3 home = bt.position;
            Quaternion homeRot = bt.localRotation;
            Vector3 dst = target.transform.position;
            Vector3 over = new Vector3(dst.x - 0.04f, home.y + 0.10f, dst.z);

            yield return Tween.MoveWorld(bt, over, 0.30f);
            yield return Tween.RotateLocal(bt, Quaternion.Euler(0f, 0f, -70f), 0.25f);

            GameObject stream = MakeStream(bt.position);
            yield return Tween.Wait(0.5f);
            if (stream != null)
            {
                if (Application.isPlaying) Destroy(stream);
                else DestroyImmediate(stream);
            }

            yield return Tween.RotateLocal(bt, homeRot, 0.25f);
            yield return Tween.MoveWorld(bt, home, 0.30f);
        }

        /// <summary>Pour from one vessel into another (tube -> cuvette).</summary>
        private IEnumerator PourInto(Cuvette from, Cuvette target, float amountMl, bool atTarget)
        {
            if (from == null || target == null) yield break;

            Transform ft = from.transform;
            if (studio && Application.isPlaying) { yield return studio.Transfer(ft, target, amountMl, atTarget); yield break; }
            Vector3 home = ft.position;
            Quaternion homeRot = ft.localRotation;
            Vector3 dst = target.transform.position;
            Vector3 over = new Vector3(dst.x - 0.03f, home.y + 0.08f, dst.z);

            yield return Tween.MoveWorld(ft, over, 0.30f);
            yield return Tween.RotateLocal(ft, Quaternion.Euler(0f, 0f, -60f), 0.25f);

            GameObject stream = MakeStream(ft.position);
            yield return Tween.Wait(0.4f);
            if (stream != null)
            {
                if (Application.isPlaying) Destroy(stream);
                else DestroyImmediate(stream);
            }

            yield return Tween.RotateLocal(ft, homeRot, 0.25f);
            yield return Tween.MoveWorld(ft, home, 0.30f);
        }

        private GameObject MakeStream(Vector3 mouth)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = "PourStream";
            g.transform.position = new Vector3(mouth.x + 0.015f, mouth.y - 0.05f, mouth.z);
            g.transform.localScale = new Vector3(0.005f, 0.035f, 0.005f);
            var col = g.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            }
            var r = g.GetComponent<MeshRenderer>();
            if (r != null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var m = new Material(sh);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.85f, 0.9f, 1f));
                if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.85f, 0.9f, 1f));
                r.sharedMaterial = m;
            }
            return g;
        }

        // ---- state ---------------------------------------------------------------------

        /// <summary>Set the busy flag (used by the automatic calibration run).</summary>
        public void SetBusy(bool busy)
        {
            _busy = busy;
        }

        public void OnReset()
        {
            ReleasePipette(false);
            CancelCuvetteDrag();
            if (studio && Application.isPlaying)
            {
                StopAllCoroutines();
                if (episode) episode.ResetEpisode();
                studio.ClearEffects();
            }
            IncubationLeft = -1;
            _step = 0;
            _calIndex = 0;
            _busy = false;
            _sampleDiluted = false;
            _trendBuilt = false;
            _assistStreak = 0;

            if (calibrationCuvettes != null)
                foreach (var c in calibrationCuvettes)
                    if (c != null) c.ResetCuvette();

            if (sampleTube != null) sampleTube.ResetCuvette();
            if (sampleCuvette != null) sampleCuvette.ResetCuvette();
            if (spectro != null) spectro.ResetSpectro();
            if (controller != null) controller.ResetObject();
            if (chart != null) chart.ClearAll();
            if (holo != null) holo.Hide();
            if (highlighter != null) highlighter.Clear();
            if (hintPanel != null)
            {
                hintPanel.SetProgress(0, 0);
                hintPanel.SetStatus("");
                hintPanel.ShowDoItButton(false);
            }

            if (phaseVisibility != null) phaseVisibility.SetPhase(false);

            if (theoryWindow != null)
            {
                _phase = MP_Phase.Theory;
                _theoryOpen = true;
                theoryWindow.Open();
            }
            else
            {
                _phase = MP_Phase.Calibration;
                _theoryOpen = false;
            }

            Refresh();
        }

        public void ResetObject() { OnReset(); }

        private void StartPour(IEnumerator routine)
        {
            _busy = true;
            if (Application.isPlaying) StartCoroutine(RunBusy(routine));
            else { Drain(routine); _busy = false; }
        }

        private IEnumerator RunBusy(IEnumerator routine)
        {
            yield return routine;
            _busy = false;
        }

        private static void Drain(IEnumerator en)
        {
            while (en.MoveNext())
            {
                var nested = en.Current as IEnumerator;
                if (nested != null) Drain(nested);
            }
        }

        // ---- hints ---------------------------------------------------------------------

        private void WarnWrongClick()
        {
            if (feedback != null) feedback.PlayWarning();
            if (hints != null) hints.Notify("mp_wrong_object", "This is not needed now - follow the hint.", MessageIcon.MI_Warning);
            else if (dialogueManager != null)
                dialogueManager.ShowMessage(new Message(MilkHints.T("mp_wrong_object", "This is not needed now - follow the hint."), MessageIcon.MI_Warning));
        }

        private void Refresh()
        {
            string whatKey = null, whyKey = null, arg = null;

            if (hintPanel != null)
            {
                switch (_phase)
                {
                    case MP_Phase.Theory: hintPanel.SetPhase("mp_phase_theory"); break;
                    case MP_Phase.Calibration: hintPanel.SetPhase("mp_phase_calibration"); break;
                    case MP_Phase.Curve: hintPanel.SetPhase("mp_phase_curve"); break;
                    case MP_Phase.Sample: hintPanel.SetPhase("mp_phase_sample"); break;
                    case MP_Phase.Done: hintPanel.SetPhase("mp_phase_result"); break;
                }
                hintPanel.ShowAutoCalibrationButton(_phase == MP_Phase.Calibration && controller != null && !controller.CalibrationComplete);
            }

            switch (_phase)
            {
                case MP_Phase.Theory:
                    whatKey = "mp_hint_read_theory";
                    whyKey = "mp_why_theory";
                    break;

                case MP_Phase.Calibration:
                    {
                        var next = NextCalibrationCuvette();
                        arg = next != null ? next.DisplayLabel : "";
                        if (_step == 0)
                        {
                            whatKey = "mp_hint_seat_standard";
                            whyKey = "mp_why_measure_standards";
                        }
                        else
                        {
                            whatKey = "mp_hint_measure_standard";
                            whyKey = "mp_why_measure_standards";
                        }
                    }
                    break;

                case MP_Phase.Curve:
                    whatKey = "mp_hint_build_trend";
                    whyKey = "mp_why_trend";
                    break;

                case MP_Phase.Sample:
                    switch (_step)
                    {
                        case 0: whatKey = "mp_hint_pour_milk"; whyKey = "mp_why_dilute_milk"; break;
                        case 1: whatKey = "mp_hint_pour_water"; whyKey = "mp_why_dilute_milk"; break;
                        case 2: whatKey = "mp_hint_transfer_sample"; whyKey = "mp_why_dilute_milk"; break;
                        case 3: whatKey = "mp_hint_add_reagent"; whyKey = "mp_why_reagent"; break;
                        case 4: whatKey = "mp_hint_incubate"; whyKey = "mp_why_incubation"; break;
                        case 5: whatKey = "mp_hint_seat_sample"; whyKey = "mp_why_wavelength"; break;
                        case 6: whatKey = "mp_hint_measure_sample"; whyKey = "mp_why_wavelength"; break;
                        case 7: whatKey = "mp_hint_read_result"; whyKey = "mp_why_projection"; break;
                    }
                    break;

                case MP_Phase.Done:
                    whatKey = "mp_hint_done";
                    whyKey = "mp_why_error";
                    break;
            }

            UpdateHighlight();

            if (hintPanel) hintPanel.SetMeasureArmed(MeasuringCell && spectro && spectro.ReadyToMeasure);
            if (MeasuringCell && spectro && !spectro.LidClosed)
            {
                whatKey = "mp_hint_close_lid";
                whyKey = "mp_why_close_lid";
                arg = null;
            }

            if (whatKey == null) return;

            if (hints != null)
            {
                hints.Show(whatKey, whyKey, _phase == MP_Phase.Done ? MessageIcon.MI_Ok : MessageIcon.MI_Hint, arg);
            }
            else if (dialogueManager != null)
            {
                dialogueManager.ShowMessage(new Message(MilkHints.T(whatKey, whatKey), MessageIcon.MI_Hint));
            }
        }

        /// <summary>Mark the object the student has to work with next.</summary>
        private void UpdateHighlight()
        {
            if (highlighter == null) return;

            Renderer r = null;
            switch (_phase)
            {
                case MP_Phase.Calibration:
                    if (_step == 0)
                    {
                        var c = NextCalibrationCuvette();
                        if (c != null) r = c.GetComponent<Renderer>();
                    }
                    else if (spectro != null) r = spectro.GetComponent<Renderer>();
                    break;

                case MP_Phase.Sample:
                    switch (_step)
                    {
                        case 0: if (milkBottle != null) r = milkBottle.GetComponent<Renderer>(); break;
                        case 1: if (waterBottle != null) r = waterBottle.GetComponent<Renderer>(); break;
                        case 2: if (sampleTube != null) r = sampleTube.GetComponent<Renderer>(); break;
                        case 3: if (reagentBottle != null) r = reagentBottle.GetComponent<Renderer>(); break;
                        case 4:
                        case 5: if (sampleCuvette != null) r = sampleCuvette.GetComponent<Renderer>(); break;
                        case 6: if (spectro != null) r = spectro.GetComponent<Renderer>(); break;
                    }
                    break;
            }

            if (studio && r && !r.enabled)
            {
                var vessel = r.transform.Find("Vessel");
                if (vessel) r = vessel.GetComponentInChildren<Renderer>(true);
            }
            highlighter.SetTarget(r);

            // the buttons that have to be pressed are marked on the panel
            if (hintPanel != null)
            {
                if (_phase == MP_Phase.Curve) hintPanel.PulseButton("buildTrend");
                else if (_phase == MP_Phase.Sample && _step == 7) hintPanel.PulseButton("readResult");
            }
        }
    }
}
