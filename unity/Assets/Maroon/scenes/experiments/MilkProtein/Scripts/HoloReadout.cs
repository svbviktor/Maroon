// HoloReadout — the holographic magnified readout of the instrument display.
//
// The ULAB 102 UV is a closed box, so the student can not look inside while the lid is shut.
// This component shows what happens inside the instrument as a hologram floating above it:
// a second camera sits inside the chamber and looks at the cuvette, its image is rendered
// into a RenderTexture and shown on an unlit cyan quad, with a crisp text caption below.
//
// The camera is inside the closed instrument, so the outer shell is back-face culled and the
// cuvette (glass + violet liquid) stays visible even with the lid closed.
using TMPro;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class HoloReadout : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private Spectrophotometer spectro;
        [SerializeField] private Camera holoCamera;
        [SerializeField] private Renderer panelRenderer;
        [SerializeField] private TMP_Text captionText;

        [Header("Look")]
        [SerializeField] private Color tint = new Color(0.65f, 1f, 1f, 0.92f);
        [SerializeField] private float flickerSpeed = 2.4f;
        [SerializeField] private float flickerAmount = 0.10f;
        [Tooltip("The hologram hides after this many seconds without a measurement.")]
        [SerializeField] private float idleHideSeconds = 6f;
        [Tooltip("Mirror the rendered image. Off: the camera looks at the cuvette from the front, " +
                 "so the interior view must not be mirrored.")]
        [SerializeField] private bool mirrorTexture = false;

        [Header("Interior view (what the hologram shows)")]
        [Tooltip("Camera offset from the cuvette seat in the instrument's local space. " +
                 "The camera sits inside the closed instrument and looks at the cuvette.")]
        [SerializeField] private Vector3 interiorOffset = new Vector3(0f, 0.02f, -0.085f);
        [Tooltip("Field of view of the interior camera.")]
        [SerializeField] private float interiorFov = 30f;
        [Tooltip("Near clip of the interior camera.")]
        [SerializeField] private float interiorNearClip = 0.004f;

        private RenderTexture _rt;
        private Material _material;
        private float _lastShowTime;

        public bool Visible { get; private set; }

        private void Awake()
        {
            if (spectro == null) spectro = FindObjectOfType<Spectrophotometer>();
            if (holoCamera == null) holoCamera = FindHoloCamera();

            if (holoCamera != null)
            {
                _rt = new RenderTexture(512, 256, 16) { name = "HoloReadoutRT" }; // 2:1 like the instrument LCD
                _rt.antiAliasing = 2;
                holoCamera.targetTexture = _rt;
                // The readout camera only ever renders into the RenderTexture above.
                // It must never draw to the screen, even if it is switched on by mistake.
                holoCamera.depth = -10f;
                holoCamera.clearFlags = CameraClearFlags.SolidColor;
                holoCamera.backgroundColor = new Color(0.02f, 0.03f, 0.05f, 1f);
                holoCamera.enabled = false;
            }

            DisableStrayHoloCameras();
            AlignCameraToScreen();

            if (panelRenderer != null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Unlit/Texture");
                if (sh != null)
                {
                    _material = new Material(sh);
                    if (_material.HasProperty("_MainTex") && _rt != null) _material.SetTexture("_MainTex", _rt);
                    if (_material.HasProperty("_BaseMap") && _rt != null) _material.SetTexture("_BaseMap", _rt);
                    if (mirrorTexture)
                    {
                        if (_material.HasProperty("_MainTex")) _material.SetTextureScale("_MainTex", new Vector2(-1f, 1f));
                        if (_material.HasProperty("_BaseMap")) _material.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
                    }
                    if (_material.HasProperty("_Color")) _material.SetColor("_Color", tint);
                    if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", tint);
                    panelRenderer.sharedMaterial = _material;
                }
            }

            Hide();
        }

        /// <summary>Find the camera that renders the inside of the instrument.</summary>
        private static Camera FindHoloCamera()
        {
            foreach (var cam in FindObjectsOfType<Camera>(true))
                if (cam != null && cam.gameObject.name == "HoloCamera") return cam;
            return null;
        }

        /// <summary>
        /// Put the camera inside the instrument and aim it at the cuvette. The camera is
        /// placed relative to the instrument (not to absolute scene coordinates), so the
        /// hologram keeps showing the chamber even when the scene holds old coordinates.
        /// </summary>
        private void AlignCameraToScreen()
        {
            if (holoCamera == null || spectro == null) return;

            // the cuvette that is being measured; fall back to the empty chamber socket
            Transform seat = spectro.SeatedCuvette != null
                ? spectro.SeatedCuvette.transform
                : spectro.ChamberSocket;
            if (seat == null) return;

            Vector3 camPos = seat.position + spectro.transform.TransformDirection(interiorOffset);
            holoCamera.transform.position = camPos;
            holoCamera.transform.rotation =
                Quaternion.LookRotation((seat.position - camPos).normalized, spectro.transform.up);
            holoCamera.fieldOfView = interiorFov;
            holoCamera.nearClipPlane = interiorNearClip;
        }

        /// <summary>
        /// A "HoloCamera" without a RenderTexture clears the whole screen with a solid black
        /// colour at depth 0 - the same depth as the main camera - so the view goes dark.
        /// This happens with a leftover camera from an older build, therefore such a camera
        /// is always switched off.
        /// </summary>
        private static void DisableStrayHoloCameras()
        {
            foreach (var cam in FindObjectsOfType<Camera>(true))
            {
                if (cam == null || cam.gameObject.name != "HoloCamera") continue;
                if (cam.targetTexture != null) continue;   // the real readout camera
                cam.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_rt != null) { if (Application.isPlaying) Destroy(_rt); else DestroyImmediate(_rt); }
        }

        private void Update()
        {
            if (Visible && spectro != null && spectro.LastMeasurementTime > _lastShowTime + idleHideSeconds)
                Hide();

            if (_material != null)
            {
                float f = 1f - flickerAmount * (Mathf.Sin(Time.time * flickerSpeed * Mathf.PI * 2f) * 0.5f + 0.5f);
                Color c = tint;
                c.a *= f;
                if (_material.HasProperty("_Color")) _material.SetColor("_Color", c);
                if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", c);
            }
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || panelRenderer == null) return;

            panelRenderer.transform.rotation = cam.transform.rotation;

            // the caption always hangs below the hologram (also when it is not its child)
            if (captionText != null && !captionText.transform.IsChildOf(panelRenderer.transform))
            {
                captionText.transform.position = panelRenderer.transform.position + panelRenderer.transform.up * -0.13f;
                captionText.transform.rotation = cam.transform.rotation;
            }
        }

        /// <summary>Show the hologram (called after every measurement).</summary>
        public void Show()
        {
            Visible = true;
            _lastShowTime = Time.time;
            if (holoCamera != null)
            {
                AlignCameraToScreen();
                holoCamera.enabled = true;
            }
            SetActive(true);
            UpdateCaption();
        }

        /// <summary>Hide the hologram.</summary>
        public void Hide()
        {
            Visible = false;
            if (holoCamera != null) holoCamera.enabled = false;
            SetActive(false);
        }

        /// <summary>Toggle the hologram (button in the hint panel).</summary>
        public void Toggle()
        {
            if (Visible) Hide(); else Show();
        }

        private void SetActive(bool active)
        {
            if (panelRenderer != null) panelRenderer.gameObject.SetActive(active);
            if (captionText != null) captionText.gameObject.SetActive(active);
        }

                private TMP_Text _panelNumberText;

        private void EnsurePanelNumberText()
        {
            if (_panelNumberText != null || panelRenderer == null) return;
            var existing = panelRenderer.transform.Find("HoloNumber");
            if (existing != null) { _panelNumberText = existing.GetComponent<TMP_Text>(); return; }
            var go = new GameObject("HoloNumber", typeof(TextMeshPro));
            go.transform.SetParent(panelRenderer.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            go.transform.localScale = new Vector3(0.22f, 0.11f, 0.11f);
            _panelNumberText = go.GetComponent<TextMeshPro>();
            _panelNumberText.alignment = TextAlignmentOptions.Center;
            _panelNumberText.fontSize = 15f;
            _panelNumberText.color = new Color(0.65f, 1f, 1f, 1f);
            _panelNumberText.raycastTarget = false;
            _panelNumberText.text = "";
            if (TMP_Settings.defaultFontAsset != null) _panelNumberText.font = TMP_Settings.defaultFontAsset;
        }

        private void UpdateCaption()
        {
            if (spectro == null) return;
            EnsurePanelNumberText();

            if (spectro.LastOutOfRange)
            {
                if (captionText != null) captionText.text = "A540  " + spectro.LastValue.ToString("0.000") + "  OUT OF RANGE";
                if (_panelNumberText != null) _panelNumberText.text = "A " + spectro.LastValue.ToString("0.000") + "\nOUT OF RANGE";
                return;
            }

            string label = spectro.LastLabel;
            if (captionText != null) captionText.text = string.Format("A540 = {0:0.000}{1}", spectro.LastValue,
                    string.IsNullOrEmpty(label) ? "" : "   " + label);
            if (_panelNumberText != null) _panelNumberText.text = "A " + spectro.LastValue.ToString("0.000") + (string.IsNullOrEmpty(label) ? "" : "\n" + label);
        }
    }
}
