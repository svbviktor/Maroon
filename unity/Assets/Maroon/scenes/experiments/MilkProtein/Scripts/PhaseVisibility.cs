// PhaseVisibility — groups the bench objects into the two experiment phases.
//
// Phase 1 (calibration): only the spectrophotometer and the ready-made
//   standard cuvettes are on the bench.
// Phase 2 (sample): the standards disappear and the sample objects
//   (milk / water / biuret bottles, sample tube, sample cuvette and their
//   paper cards) appear.
//
// The groups are plain GameObjects built by BuildCalibrationStage
// (Group_Calibration / Group_Sample under TableSetup). This component only
// toggles them; MilkExperimentFlow calls SetPhase from its phase transitions.
using System.Collections.Generic;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class PhaseVisibility : MonoBehaviour
    {
        [Header("Phase groups")]
        [SerializeField] private GameObject calibrationGroup;
        [SerializeField] private GameObject sampleGroup;

        private bool _sampleVisible;

        /// <summary>Show the calibration group (phase 1) or the sample group (phase 2).</summary>
        public void SetPhase(bool samplePhase)
        {
            _sampleVisible = samplePhase;
            if (calibrationGroup != null) calibrationGroup.SetActive(!samplePhase);
            if (sampleGroup != null) sampleGroup.SetActive(samplePhase);
        }

        public bool SampleVisible { get { return _sampleVisible; } }

        /// <summary>Wire the groups (called by the editor builder).</summary>
        public void Setup(GameObject calibration, GameObject sample)
        {
            calibrationGroup = calibration;
            sampleGroup = sample;
            SetPhase(false);
        }
    }
}
