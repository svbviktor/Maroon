// TableLabel — a small world-space label that stands next to an object on the lab bench.
// (reconnect the MCP plugin)
// The text is localized (EN / DE / UK) and the label always faces the camera.
using TMPro;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class TableLabel : MonoBehaviour
    {
        [Header("Content")]
        [Tooltip("Localization key of the label text (see Assets/Resources/MLG/milkprotein.xml).")]
        [SerializeField] private string textKey = "";
        [Tooltip("Fallback text when the key is not translated.")]
        [SerializeField] private string fallback = "";

        [Header("Look")]
        [SerializeField] private TMP_Text text;
        [SerializeField] private Color color = new Color(0.12f, 0.12f, 0.14f, 1f);
        [SerializeField] private bool faceCamera = true;

        private void Awake()
        {
            if (text == null) text = GetComponentInChildren<TMP_Text>(true);
            Apply();
        }

        private void Start()
        {
            if (MilkHints.Instance != null) MilkHints.Instance.OnHintsChanged += Apply;
            Apply();
        }

        private void OnDestroy()
        {
            if (MilkHints.Instance != null) MilkHints.Instance.OnHintsChanged -= Apply;
        }

        private void LateUpdate()
        {
            if (!faceCamera) return;
            var cam = Camera.main;
            if (cam == null) return;
            transform.rotation = cam.transform.rotation;
        }

        /// <summary>Set the label text from a localization key.</summary>
        public void SetKey(string key, string fallbackText = null)
        {
            textKey = key;
            fallback = fallbackText ?? fallback;
            Apply();
        }

        private void Apply()
        {
            if (text == null) return;
            text.text = string.IsNullOrEmpty(textKey) ? fallback : MilkHints.T(textKey, fallback);
            text.color = color;
        }
    }
}
