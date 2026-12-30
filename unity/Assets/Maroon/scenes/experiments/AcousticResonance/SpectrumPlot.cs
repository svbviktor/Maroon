using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Maroon.Experiments.AcousticResonance
{
    public sealed class SpectrumPlot : MaskableGraphic, IPointerDownHandler, IDragHandler
    {
        public AcousticPanel panel;
        public int Cursor { get; private set; } = 500;
        public int Left { get; private set; }
        public int Width { get; private set; } = 4000;
        public int Mode { get; private set; }
        public void Range(bool zoom)
        {
            Width = zoom ? 200 : 4000;
            Left = Mathf.Clamp(Cursor - Width / 2, 0, 4000 - Width);
            SetVerticesDirty();
        }

        public void Select(int hz)
        {
            Cursor = Mathf.Clamp(hz, 1, 4000);
            if (Cursor < Left || Cursor > Left + Width) Range(true);
            SetVerticesDirty();
        }

        public void Show(int mode)
        {
            Mode = mode;
            SetVerticesDirty();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (Mode != 0 || !panel.Session.Frozen) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position,
                    e.pressEventCamera, out var point)) return;
            var r = rectTransform.rect;
            int hz = Left + Mathf.RoundToInt(Mathf.Clamp01((point.x - r.xMin) / r.width) * Width);
            float pixels = Mathf.Max(1f, r.width * canvas.scaleFactor);
            int radius = Mathf.Max(1, Mathf.RoundToInt(Width * Mathf.Min(.03f, 16f / pixels)));
            Select(SnapToPeak(hz, Left, Width, radius, panel.Session.Settings.Peaks));
            panel.Refresh();
        }
        public void OnDrag(PointerEventData e) => OnPointerDown(e);

        // Only pointer input snaps. Keep fine steps and restored marks exact.
        static int SnapToPeak(int hz, int left, int width, int radius,
            System.Collections.Generic.IReadOnlyList<int> peaks)
        {
            int nearest = hz;
            int bestDistance = radius + 1;
            for (int i = 0; i < peaks.Count; i++)
            {
                int peak = peaks[i];
                if (peak < left || peak > left + width) continue;
                int distance = System.Math.Abs(peak - hz);
                if (distance >= bestDistance) continue;
                nearest = peak;
                bestDistance = distance;
            }
            return nearest;
        }

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, Color c, float width = 2)
        {
            Vector2 d = b - a;
            Vector2 n = new Vector2(-d.y, d.x).normalized * (.5f * width);
            int i = vh.currentVertCount;
            vh.AddVert(a - n, c, Vector2.zero);
            vh.AddVert(a + n, c, Vector2.zero);
            vh.AddVert(b + n, c, Vector2.zero);
            vh.AddVert(b - n, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        static float LogY(double amplitude, float height) =>
            height * Mathf.Clamp01(1 + .25f * Mathf.Log10(Mathf.Max(.0001f, (float)amplitude)));

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!panel) return;
            var session = panel.Session;
            var model = session.Settings;
            Rect r = rectTransform.rect;
            var grid = new Color(.22f,.33f,.40f);
            var gold = AcousticPanel.Gold;
            var mint = AcousticPanel.Mint;
            for (int i = 0; i <= 4; i++)
            {
                float y = r.yMin + r.height * i / 4;
                float x = r.xMin + r.width * i / 4;
                Line(vh, new Vector2(r.xMin,y), new Vector2(r.xMax,y), grid, 1);
                Line(vh, new Vector2(x,r.yMin), new Vector2(x,r.yMax), grid, 1);
            }
            if (Mode != 0)
            {
                float phase = Mathf.PI * model.Harmonic(Mode) * (model.Capped ? .5f : 1);
                for (int wave = 0; wave < 2; wave++)
                {
                    Vector2 prev = default;
                    for (int i = 0; i <= 300; i++)
                    {
                        float f = i / 300f;
                        float z = wave == 0 ? Mathf.Sin(f * phase) : Mathf.Cos(f * phase);
                        var point = new Vector2(r.xMin + r.width * f, r.center.y + z * r.height * .44f);
                        if (i > 0) Line(vh, prev, point, wave == 0 ? mint : gold, 3);
                        prev = point;
                    }
                }
                float edge = r.width * .024f / (float)model.EffectiveLengthM;
                for (int y = 0; y < r.height; y += 10)
                    foreach (float x in new[] {r.xMin + edge, r.xMax - (model.Capped ? 0 : edge)})
                        Line(vh, new Vector2(x,r.yMin+y), new Vector2(x,r.yMin+y+5), Color.white);
                return;
            }

            float limit = Mathf.Clamp01(((float)model.CutoffHz - Left) / Width);
            if (limit < 1)
                Line(vh, new Vector2(r.xMin+r.width*limit,r.center.y), new Vector2(r.xMax,r.center.y),
                    new Color(1,.65f,.2f,.13f), r.height);
            var data = session.Display;
            if (data == null) return;
            int columns = Mathf.Clamp(Mathf.RoundToInt(r.width * canvas.scaleFactor), 1, Mathf.Min(Width, 2000));
            Vector2 previous = default;
            for (int i = 0; i < columns; i++)
            {
                int start = Mathf.Max(1,Left + (i*Width + columns-1)/columns);
                int end = Left + ((i+1)*Width + columns-1)/columns - 1;
                if (i == columns - 1) end = Left + Width;
                if (end < start) continue;
                float x = r.xMin + r.width * (start - Left) / Width;
                float low = r.height, high = 0;
                for (int j = start; j <= end; j++)
                {
                    float y = LogY(data[j], r.height);
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
                var point = new Vector2(x, r.yMin + high);
                if (previous != default) Line(vh, previous, point, mint, 2.5f);
                if (high > low) Line(vh, point, new Vector2(x, r.yMin + low), mint);
                previous = point;
            }
            for (int mode = 0; mode <= 2; mode++)
            {
                int? hz = mode == 0 ? Cursor : session.MarkedHz(mode);
                if (!hz.HasValue || hz < Left || hz > Left + Width) continue;
                float x = r.xMin + r.width * (hz.Value - Left) / Width;
                Line(vh, new Vector2(x,r.yMin), new Vector2(x,r.yMax), mode == 0 ? gold : Color.white);
            }
        }
    }
}
