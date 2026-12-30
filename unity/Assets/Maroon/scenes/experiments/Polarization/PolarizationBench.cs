using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DAAD.Polarization
{
    // Axes repeat every 180 degrees. The reference is the signal AFTER parallel filters.
    [DefaultExecutionOrder(-500)]
    public sealed class PolarizationBench : MonoBehaviour
    {
        public Camera view;
        public Transform polarizer, analyzer;
        public Renderer[] transmittedLight;
        public PolarizationPanel panel;
        public bool InVR { get; set; }
        public event System.Action Restarted;
        public float PolarizerAngle { get; private set; }
        public float AnalyzerAngle { get; private set; }
        public bool Linked { get; private set; }
        public bool ShowCurve { get; private set; }
        public const int Limit = 20;
        readonly List<Vector2> readings = new List<Vector2>(Limit);
        public IReadOnlyList<Vector2> Readings => readings;
        public float Angle => Mathf.Abs(Mathf.DeltaAngle(2 * PolarizerAngle, 2 * AnalyzerAngle)) * .5f;
        public float Signal => Transmission(Angle);
        public bool CanRecord => readings.Count < Limit && (readings.Count > 0 || Angle == 0f);
        MaterialPropertyBlock paint;
        Transform dragging;
        float startY, startAngle;
        int width, height;

        public static float Transmission(float degrees)
        {
            if (degrees == 90f) return 0f;
            float projection = Mathf.Cos(degrees * Mathf.Deg2Rad);
            return projection * projection;
        }

        void Awake()
        {
            if (!view || gameObject.scene.name != "Polarization.pc") return;

            // The desktop lesson draws its own full-screen controls. Keep the
            // shared input module when switching from the room to the bench.
            var setting = view.transform.root;
            var ui = setting.Find("UserInterface");
            var events = ui.GetComponentInChildren<EventSystem>(true);
            events.transform.SetParent(view.transform.parent, false);
            ui.gameObject.SetActive(false);
            setting.Find("Environment").gameObject.SetActive(false);
            setting.Find("Experiment/SimulationController").gameObject.SetActive(false);
            view.orthographic = true;
            view.cullingMask = ~0;
        }

        void Start()
        {
            paint = new MaterialPropertyBlock();
            if (!InVR) Resize();
            panel.Setup(this);
            ResetBench();
        }

        void Resize()
        {
            width = Screen.width;
            height = Screen.height;
            if (width < 1 || height < 1) return;
            float units = 278f * Mathf.Min(width / 1600f, height / 900f);
            view.orthographicSize = height / (2f * units);
        }

        void Update()
        {
            if (InVR) return;
            if (width != Screen.width || height != Screen.height) Resize();
            if (Input.GetMouseButtonUp(0)) dragging = null;
            if (Input.GetMouseButtonDown(0) && panel.BenchVisible &&
                (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject()))
            {
                if (Physics.Raycast(view.ScreenPointToRay(Input.mousePosition), out var hit))
                {
                    if (hit.transform != polarizer && hit.transform != analyzer) return;
                    dragging = hit.transform;
                    startY = Input.mousePosition.y;
                    startAngle = dragging == polarizer ? PolarizerAngle : AnalyzerAngle;
                }
            }
            if (dragging && Input.GetMouseButton(0))
            {
                float dy = (Input.mousePosition.y - startY) / Mathf.Max(.1f, panel.Scale);
                SetAngle(dragging == polarizer, Mathf.Clamp(startAngle + dy * .6f, 0, 180));
            }
        }

        void OnApplicationFocus(bool focused) { if (!focused) dragging = null; }

        public void SetAngle(bool first, float degrees)
        {
            if (panel.Frozen) return;
            // One-degree steps keep the 10-degree series and the 45-degree task easy to dial in.
            float value = Mathf.Clamp(Mathf.Round(degrees), 0, 180);
            float delta = value - (first ? PolarizerAngle : AnalyzerAngle);
            if (delta == 0) return;
            if (first) PolarizerAngle = value;
            else AnalyzerAngle = value;
            if (Linked)
            {
                if (first) AnalyzerAngle = Mathf.Repeat(AnalyzerAngle + delta, 180);
                else PolarizerAngle = Mathf.Repeat(PolarizerAngle + delta, 180);
            }
            Refresh();
        }

        public void ToggleLink() { Linked = !Linked; Refresh(); }
        public void ToggleCurve() { ShowCurve = !ShowCurve; Refresh(); }

        public void SetPair(float first, float second, bool linked)
        {
            PolarizerAngle = first;
            AnalyzerAngle = second;
            Linked = linked;
            Refresh();
        }

        public void Record()
        {
            if (!CanRecord) return;
            readings.Add(new Vector2(Angle, Signal));
            Refresh();
        }

        public void ResetBench()
        {
            dragging = null;
            panel.ResetLesson();
            Linked = ShowCurve = false;
            PolarizerAngle = AnalyzerAngle = 0;
            readings.Clear();
            Refresh();
            Restarted?.Invoke();
        }

        void Refresh()
        {
            polarizer.localRotation = Quaternion.AngleAxis(PolarizerAngle, Vector3.right);
            analyzer.localRotation = Quaternion.AngleAxis(AnalyzerAngle, Vector3.right);
            float ratio = Signal;
            paint.SetColor("_Color", Color.Lerp(new Color(.07f,.12f,.15f), new Color(1f,.83f,.4f), ratio));
            foreach (var lightPart in transmittedLight)
            {
                lightPart.enabled = ratio > 0;
                lightPart.SetPropertyBlock(paint);
            }
            panel.Refresh();
        }
    }
}
