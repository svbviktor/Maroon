// CalibrationEpisode — the automatic calibration run.
//
// Measuring six standards one by one is the most repetitive part of the experiment, so the
// student can let the instrument do it: the episode seats every standard, measures it and
// puts it back, while the points appear on the calibration curve one by one.
//
// The student stays in control: any mouse click interrupts the run and the manual mode
// continues from the standard that is next.
using System.Collections;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class CalibrationEpisode : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private MilkExperimentFlow flow;

        /// <summary>True while the automatic run is going on.</summary>
        public bool Running { get; private set; }
        /// <summary>Number of standards that are already measured.</summary>
        public int Done { get; private set; }
        /// <summary>Total number of standards.</summary>
        public int Total { get; private set; }

        private bool _cancelled;

        private void Awake()
        {
            if (flow == null) flow = FindObjectOfType<MilkExperimentFlow>();
        }

        private void Update()
        {
            if (!Running) return;
            // any click of the student stops the automatic run
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) Cancel();
        }

        /// <summary>Start the automatic measurement of all standards that are not measured yet.</summary>
        public void StartEpisode(Cuvette[] standards)
        {
            if (Running || standards == null) return;
            StartCoroutine(Run(standards));
        }

        /// <summary>Stop the automatic run (the student continues manually).</summary>
        public void ResetEpisode()
        {
            StopAllCoroutines();
            Running = false;
            Done = 0;
        }

        public void Cancel()
        {
            if (!Running) return;
            _cancelled = true;
        }

        private IEnumerator Run(Cuvette[] standards)
        {
            Running = true;
            _cancelled = false;
            Total = standards.Length;
            Done = 0;

            if (flow != null) flow.SetBusy(true);

            for (int i = 0; i < standards.Length; i++)
            {
                if (_cancelled) break;

                Cuvette c = standards[i];
                if (c == null) continue;
                if (c.State == CuvetteState.Measured) { Done++; continue; }

                if (flow != null) yield return flow.RunCalibrationStep(c);
                Done++;
                if (flow != null) flow.NotifyCalibrationProgress(Done, Total);
            }

            Running = false;
            if (flow != null)
            {
                flow.SetBusy(false);
                flow.OnAutoCalibrationFinished(_cancelled);
            }
        }
    }
}
