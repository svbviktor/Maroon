// Spectrophotometer — the ULAB 102 UV interaction. A cuvette placed in the chamber is measured
// on click. The instrument reads the absorbance of THAT cuvette (Cuvette.Absorbance) — different
// standards give different values — and the result is shown on the 128x64 LCD (TMP text).
// Values outside the calibrated range are reported as OUT OF RANGE (extrapolation is refused).
// Uses OnMouseDown (mouse + VR laser pointer), same interaction pattern as Maroon's OpenBurette.
using System;
using TMPro;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class Spectrophotometer : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private MilkProteinController controller;
        [SerializeField] private TMP_Text lcdText;            // 128x64 style readout
        [SerializeField] private Transform chamberSocket;      // where a cuvette is seated
        [SerializeField] private Transform lidPivot;            // lid hinge pivot (open animation)
        [SerializeField] private Animator lidAnimator;         // "LidPivot" controller: OpenLid / CloseLid triggers
        [Tooltip("Use the shipped animator for the lid. Off by default: the controller's 'StayOpen' state " +
                 "has no motion and snaps the lid shut again, so the rotation is animated by the experiment instead.")]
        [SerializeField] private bool useAnimatorForLid = false;
        [SerializeField] private Light measureFlash;           // optional beam flash on measure
        [SerializeField] private AudioSource measureBeep;      // optional feedback sound

        /// <summary>Rotation of the closed lid used when the model has no animation (degrees around X).</summary>
        [SerializeField] private float lidOpenAngle = -97.6f;

        [Header("Runtime")]
        [SerializeField] private bool interactable = true;
        [SerializeField] private Cuvette seatedCuvette;

        /// <summary>Raised after a successful measurement (cuvette may be null).</summary>
        public event Action<Cuvette> OnMeasured;
        /// <summary>Raised when the value was outside the calibrated range.</summary>
        public event Action<Cuvette> OnOutOfRange;

        /// <summary>Last measured absorbance (A540).</summary>
        public float LastValue { get; private set; }
        /// <summary>Label of the last measured vessel (e.g. "S3").</summary>
        public string LastLabel { get; private set; }
        /// <summary>True when the last reading was outside the calibrated range.</summary>
        public bool LastOutOfRange { get; private set; }
        /// <summary>Time of the last reading (Time.time).</summary>
        public float LastMeasurementTime { get; private set; }

        public Cuvette SeatedCuvette => seatedCuvette;
        public bool HasSample => seatedCuvette != null;
        public bool LidClosed => !lidPivot || Quaternion.Angle(lidPivot.localRotation, LidClosedRotation) < 0.1f;
        public bool ReadyToMeasure => LidClosed && seatedCuvette && seatedCuvette.IsReady;

        /// <summary>The LCD readout text of the instrument (null if the model has none).</summary>
        public TMP_Text LcdText { get { return lcdText; } }

        /// <summary>Where a cuvette sits inside the chamber (null if the model has no socket).</summary>
        public Transform ChamberSocket { get { return chamberSocket; } }

        private void Awake()
        {
            if (controller == null) controller = FindObjectOfType<MilkProteinController>();
            ShowIdle();
        }

        private void OnMouseDown()
        {
            SelectInstrument(FindObjectOfType<MilkExperimentFlow>());
        }

        public void SelectInstrument(MilkExperimentFlow flow)
        {
            if (!interactable) return;
            if (flow != null) flow.OnSpectroClicked();
            else Measure();
        }

        /// <summary>World position where a cuvette is seated.</summary>
        public Vector3 SocketPosition
        {
            get { return chamberSocket != null ? chamberSocket.position : transform.position + new Vector3(-0.13f, 0.20f, 0.06f); }
        }

        /// <summary>Lid hinge pivot (null if the model has no lid).</summary>
        public Transform LidPivot { get { return lidPivot; } }

        /// <summary>True when the lid is animated by the model's Animator (see useAnimatorForLid).</summary>
        public bool HasLidAnimation { get { return useAnimatorForLid && lidAnimator != null; } }

        /// <summary>Rotation of the opened lid (the model animation uses -97.6 degrees around X).</summary>
        public Quaternion LidOpenRotation { get { return Quaternion.Euler(lidOpenAngle, 0f, 0f); } }

        /// <summary>Rotation of the closed lid.</summary>
        public Quaternion LidClosedRotation { get { return Quaternion.identity; } }

        /// <summary>Open the lid so the cuvette can be placed into the chamber.</summary>
        public void OpenLid()
        {
            if (HasLidAnimation)
            {
                lidAnimator.SetTrigger("OpenLid");
                return;
            }
            if (lidPivot != null) lidPivot.localRotation = LidOpenRotation;
        }

        /// <summary>Close the lid again after the measurement.</summary>
        public void CloseLid()
        {
            if (HasLidAnimation)
            {
                lidAnimator.SetTrigger("CloseLid");
                return;
            }
            if (lidPivot != null) lidPivot.localRotation = LidClosedRotation;
        }

        /// <summary>Seat a cuvette into the chamber.</summary>
        public void Seat(Cuvette cuvette)
        {
            if (cuvette == null) return;
            seatedCuvette = cuvette;
            if (chamberSocket != null)
                cuvette.transform.SetPositionAndRotation(chamberSocket.position, chamberSocket.rotation);
            cuvette.interactable = false;
            UpdateChamberDisplay();
        }

        public void UpdateChamberDisplay()
        {
            if (!LidClosed) ShowLcd(LcdHeader() + "\nLID OPEN");
            else if (ReadyToMeasure) ShowLcd(LcdHeader() + "\nREADY");
            else ShowIdle();
        }

        /// <summary>Take the measurement of the seated cuvette. Returns true when a value was read.</summary>
        public bool Measure()
        {
            if (controller == null) { ShowLcd("ERR"); return false; }
            if (!LidClosed)
            {
                UpdateChamberDisplay();
                return false;
            }

            if (seatedCuvette == null)
            {
                ShowLcd("NO SAMPLE");
                return false;
            }

            if (!seatedCuvette.IsReady)
            {
                ShowLcd("NO SAMPLE");
                return false;
            }

            float a540 = seatedCuvette.Absorbance;

            // only the unknown sample can be out of range - the standards define the range
            if (seatedCuvette.Role == CuvetteRole.Sample && controller.IsOutOfRange(a540))
            {
                LastValue = a540;
                LastLabel = seatedCuvette.DisplayLabel;
                LastOutOfRange = true;
                LastMeasurementTime = Time.time;
                ShowLcd(string.Format("{0}\nA {1:0.000}\nOUT OF RANGE", LcdHeader(), a540));
                if (OnOutOfRange != null) OnOutOfRange(seatedCuvette);
                return false;
            }

            controller.RegisterMeasurement(seatedCuvette);
            seatedCuvette.MarkMeasured();

            LastValue = a540;
            LastLabel = seatedCuvette.DisplayLabel;
            LastOutOfRange = false;
            LastMeasurementTime = Time.time;

            ShowLcd(string.Format("{0}\nA {1:0.000}", LcdHeader(), a540));

            if (measureFlash != null) StartCoroutine(Flash());
            if (measureBeep != null) measureBeep.Play();
            if (OnMeasured != null) OnMeasured(seatedCuvette);
            return true;
        }

        public bool HoldReading { get; set; }
        public void Eject()
        {
            if (seatedCuvette != null) seatedCuvette.interactable = true;
            seatedCuvette = null;
            if (!HoldReading) ShowIdle();
        }

        private System.Collections.IEnumerator Flash()
        {
            measureFlash.enabled = true;
            yield return new WaitForSeconds(0.25f);
            measureFlash.enabled = false;
        }

        private string LcdHeader()
        {
            float wl = controller != null ? controller.wavelength : 540f;
            return string.Format(HoldReading ? "{0:0} nm" : "L{0:0}nm", wl);
        }

        private void ShowIdle()
        {
            ShowLcd(string.Format("{0}\nA 0.000", LcdHeader()));
        }

        private void ShowLcd(string msg)
        {
            if (lcdText != null) lcdText.text = msg;
        }

        public void ResetSpectro()
        {
            if (seatedCuvette != null) seatedCuvette.interactable = true;
            seatedCuvette = null;
            if (lidPivot != null) lidPivot.localRotation = Quaternion.identity;
            LastValue = 0f;
            LastLabel = "";
            LastOutOfRange = false;
            ShowIdle();
        }
    }
}
