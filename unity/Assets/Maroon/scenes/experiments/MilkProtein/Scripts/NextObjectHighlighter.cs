// NextObjectHighlighter — marks the object the student has to work with next.
//
// The hint text names the object ("click the cuvette S3"), but on a bench with 15 objects
// that is not enough - the target has to be visible. The highlighter pulses the material of
// the target (a runtime copy, the shared assets are never touched) and restores the original
// material when the target changes.
//
// Pattern follows the project (SortingAlgorithms/SortingColumn.Highlight, ArrayPlace.HighlightForSeconds).
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class NextObjectHighlighter : MonoBehaviour
    {
        [Header("Look")]
        [Tooltip("Colour the target is pulsed towards.")]
        [SerializeField] private Color highlightColor = new Color(0.20f, 0.85f, 1f);
        [Tooltip("Pulses per second.")]
        [SerializeField] private float pulseSpeed = 2.2f;
        [Tooltip("0 = no pulse, 1 = full highlight colour.")]
        [Range(0f, 1f)]
        [SerializeField] private float pulseAmount = 0.75f;

        private Renderer _target;
        private Material _runtimeMaterial;
        private Material _originalMaterial;
        private Color _originalColor;

        /// <summary>The object that is currently marked.</summary>
        public Renderer Target { get { return _target; } }

        /// <summary>Mark an object (null clears the mark).</summary>
        public void SetTarget(Renderer target)
        {
            Clear();
            if (target == null) return;

            _target = target;
            _originalMaterial = target.sharedMaterial;
            if (_originalMaterial == null) return;

            _runtimeMaterial = new Material(_originalMaterial);
            _originalColor = GetColor(_originalMaterial);
            target.sharedMaterial = _runtimeMaterial;
        }

        /// <summary>Remove the mark and restore the original material.</summary>
        public void Clear()
        {
            if (_target != null && _runtimeMaterial != null)
            {
                _target.sharedMaterial = _originalMaterial;
                if (Application.isPlaying) Destroy(_runtimeMaterial);
                else DestroyImmediate(_runtimeMaterial);
            }
            _target = null;
            _runtimeMaterial = null;
            _originalMaterial = null;
        }

        private void Update()
        {
            if (_runtimeMaterial == null) return;

            float t = (Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
            float k = pulseAmount * (0.35f + 0.65f * t);
            SetColor(_runtimeMaterial, Color.Lerp(_originalColor, highlightColor, k));
        }

        private void OnDestroy()
        {
            Clear();
        }

        private static Color GetColor(Material m)
        {
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.GetColor("_Color");
            return Color.white;
        }

        private static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
    }
}
