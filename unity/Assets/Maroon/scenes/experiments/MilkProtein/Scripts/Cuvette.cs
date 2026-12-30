// Cuvette — an interactable measurement vessel. Click/tap (OnMouseDown, works with mouse and
// VR laser pointer, same pattern as Maroon's OpenBurette) hands the click to the experiment flow.
//
// A cuvette carries its own chemistry: which standard it is (Blank / Standard / Sample),
// the known protein concentration and the absorbance the instrument will report.
// The colour of the biuret complex follows the concentration (pale -> violet).
using UnityEngine;

namespace DAAD.MilkProtein
{
    public enum CuvetteState { Empty, Protein, WithReagent, Incubating, Ready, Measured }

    [RequireComponent(typeof(Collider))]
    public class Cuvette : MonoBehaviour
    {
        [Header("Contents")]
        [Tooltip("Inner liquid mesh (a child cube) whose scale/visibility shows the fill level.")]
        [SerializeField] private Transform liquid;
        [SerializeField] private MeshRenderer liquidRenderer;
        [SerializeField] private Material milkMaterial;
        [SerializeField] private Material biuretMaterial; // violet base

        [Header("Identity")]
        [SerializeField] private CuvetteRole role = CuvetteRole.Standard;
        [SerializeField] private string displayLabel = "Cuvette";
        [Tooltip("Known protein concentration of this standard, g/100 ml.")]
        [SerializeField] private float concentration = 0f;
        [Tooltip("A540 this vessel gives in the instrument (simulated measurement).")]
        [SerializeField] private float absorbance = 0f;
        [Tooltip("Dilution factor applied to the concentration read from the curve.")]
        [SerializeField] private float dilutionFactor = 1f;
        [Tooltip("A540 of the undiluted milk (used when the student skips the dilution).")]
        [SerializeField] private float undilutedAbsorbance = 2.2f;
        [Tooltip("A540 of the 1:10 diluted milk (inside the calibrated range).")]
        [SerializeField] private float dilutedAbsorbance = 0.161f;

        [Header("Runtime")]
        [SerializeField] private CuvetteState state = CuvetteState.Empty;
        [Tooltip("State the vessel returns to on reset (the standards are already prepared).")]
        [SerializeField] private CuvetteState initialState = CuvetteState.Empty;
        public bool interactable = true;
        public MilkExperimentFlow flow;

        public CuvetteState State => state;
        public CuvetteRole Role => role;
        public string DisplayLabel => displayLabel;
        public float Concentration => concentration;
        public float Absorbance => absorbance;
        public float DilutionFactor => dilutionFactor;
        public bool IsSample => role == CuvetteRole.Sample;
        public bool IsReady => state == CuvetteState.Ready || state == CuvetteState.Measured;

        /// <summary>Absorbance of the darkest standard - sets the scale of the colour.</summary>
        private const float ColorReferenceAbsorbance = 0.311f;

        /// <summary>Where the vessel stands on the table (used to put it back after measuring).</summary>
        public Vector3 HomePosition { get; set; }

        private float _fullLocalY;
        private float _targetY;
        private Material _runtimeLiquid;

        private void Awake()
        {
            if (liquid != null) { _fullLocalY = liquid.localScale.y; _targetY = _fullLocalY; }
            if (biuretMaterial != null) _runtimeLiquid = new Material(biuretMaterial);
            ApplyVisual();
        }

        private void OnDestroy()
        {
            if (_runtimeLiquid != null) Destroy(_runtimeLiquid);
        }

        private void Update()
        {
            if (liquid == null || !Application.isPlaying) return;
            var s = liquid.localScale;
            s.y = Mathf.Lerp(s.y, _targetY, Time.deltaTime * 8f);
            if (Mathf.Abs(s.y - _targetY) < 0.0005f) s.y = _targetY;
            liquid.localScale = s;
        }

        private void OnMouseDown()
        {
            if (!interactable) return;
            if (flow == null) flow = FindObjectOfType<MilkExperimentFlow>();
            if (flow != null && !flow.TryPressCuvette(this, Input.mousePosition))
                flow.OnObjectClicked(this);
        }

        // ---- chemistry ----------------------------------------------------------------

        /// <summary>Fill the vessel with a protein solution of a known concentration.</summary>
        public void FillWith(float proteinConcentration, string label = null)
        {
            concentration = proteinConcentration;
            if (!string.IsNullOrEmpty(label)) displayLabel = label;
            state = CuvetteState.Protein;
            ApplyVisual();
        }

        /// <summary>Dilute the content of the vessel by the given factor (e.g. 10 for 1:10).</summary>
        public void Dilute(float factor)
        {
            if (factor <= 0f) return;
            dilutionFactor = factor;
            concentration = concentration / factor;
            state = CuvetteState.Protein;
            ApplyVisual();
        }

        /// <summary>The vessel holds undiluted milk: the value will be outside the calibrated range.</summary>
        public void SetUndiluted()
        {
            absorbance = undilutedAbsorbance;
            dilutionFactor = 1f;
            state = CuvetteState.Protein;
            ApplyVisual();
        }

        /// <summary>The vessel holds the 1:10 diluted milk: the value is inside the calibrated range.</summary>
        public void SetDiluted(float factor)
        {
            absorbance = dilutedAbsorbance;
            dilutionFactor = factor;
            state = CuvetteState.Protein;
            ApplyVisual();
        }

        /// <summary>Add the biuret reagent: the solution turns violet.</summary>
        public void AddReagent()
        {
            if (state == CuvetteState.Empty) state = CuvetteState.Protein;
            state = CuvetteState.WithReagent;
            ApplyVisual();
        }

        /// <summary>Start the 20 minute incubation (shortened in the experiment).</summary>
        public void BeginIncubation()
        {
            state = CuvetteState.Incubating;
            ApplyVisual();
        }

        /// <summary>Mark the vessel as incubated and ready for the measurement.</summary>
        public void FinishIncubation()
        {
            state = CuvetteState.Ready;
            ApplyVisual();
        }

        public void MarkMeasured()
        {
            state = CuvetteState.Measured;
            ApplyVisual();
        }

        public void ResetCuvette()
        {
            state = initialState;
            ApplyVisual();
        }

        // ---- visuals ------------------------------------------------------------------

        private void ApplyVisual()
        {
            if (liquid == null) return;

            switch (state)
            {
                case CuvetteState.Empty:
                    liquid.gameObject.SetActive(false);
                    break;

                case CuvetteState.Protein:
                    liquid.gameObject.SetActive(true);
                    if (liquidRenderer != null && milkMaterial != null) liquidRenderer.sharedMaterial = milkMaterial;
                    SetFill(0.7f);
                    break;

                case CuvetteState.WithReagent:
                case CuvetteState.Incubating:
                    liquid.gameObject.SetActive(true);
                    ApplyBiuretColor();
                    SetFill(0.9f);
                    break;

                case CuvetteState.Ready:
                case CuvetteState.Measured:
                    liquid.gameObject.SetActive(true);
                    ApplyBiuretColor();
                    SetFill(0.95f);
                    break;
            }
        }

        /// <summary>Violet intensity grows with the measured absorbance (Beer-Lambert).</summary>
        private void ApplyBiuretColor()
        {
            if (liquidRenderer == null) return;
            if (_runtimeLiquid == null)
            {
                if (biuretMaterial == null) return;
                _runtimeLiquid = new Material(biuretMaterial);
            }

            float t = Mathf.Clamp01(absorbance / ColorReferenceAbsorbance);
            Color pale = new Color(0.74f, 0.80f, 0.88f);
            Color violet = new Color(0.42f, 0.22f, 0.72f);
            SetMaterialColor(_runtimeLiquid, Color.Lerp(pale, violet, t));
            liquidRenderer.sharedMaterial = _runtimeLiquid;
        }

        private static void SetMaterialColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        private void SetFill(float fraction)
        {
            if (liquid == null) return;
            _targetY = Mathf.Max(0.001f, _fullLocalY * fraction);
            if (!Application.isPlaying)
            {
                var s = liquid.localScale;
                s.y = _targetY;
                liquid.localScale = s;
            }
        }
    }
}
