using UnityEngine;
using UnityEngine.UI;

namespace DAAD.Polarization
{
    // One canvas mesh, including the grid, curve, recorded observations and live cursor.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PolarizationPlot : MaskableGraphic
    {
        public PolarizationBench bench;

        void Line(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color tint)
        {
            Vector2 n = Vector2.Perpendicular(b - a).normalized * thickness * .5f;
            int k = vh.currentVertCount;
            vh.AddVert(a + n, tint, Vector2.zero);
            vh.AddVert(b + n, tint, Vector2.zero);
            vh.AddVert(b - n, tint, Vector2.zero);
            vh.AddVert(a - n, tint, Vector2.zero);
            vh.AddTriangle(k, k+1, k+2);
            vh.AddTriangle(k, k+2, k+3);
        }

        void Dot(VertexHelper vh, Vector2 point, float radius, Color tint)
        {
            int k = vh.currentVertCount;
            vh.AddVert(point, tint, Vector2.zero);
            for (int i = 0; i <= 20; ++i)
            {
                float t = i * Mathf.PI / 10;
                vh.AddVert(point + new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * radius, tint, Vector2.zero);
                if (i > 0) vh.AddTriangle(k, k+i, k+i+1);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!bench) return;
            Rect r = rectTransform.rect;
            Vector2 At(float degrees, float signal) => new Vector2(r.xMin + r.width * degrees / 90, r.yMin + signal * r.height);
            Color grid = new Color(.26f,.36f,.42f);
            Color gold = new Color(1f,.79f,.35f);
            for (int x = 0; x <= 90; x += 15) Line(vh, At(x,0), At(x,1), 1.3f, grid);
            for (int y = 0; y <= 4; ++y) Line(vh, At(0,y/4f), At(90,y/4f), 1.3f, grid);
            if (bench.ShowCurve)
                for (int x = 1; x <= 90; ++x)
                    Line(vh, At(x-1, PolarizationBench.Transmission(x-1)), At(x, PolarizationBench.Transmission(x)), 3, PolarizationPanel.Mint);
            foreach (var p in bench.Readings) Dot(vh, At(p.x,p.y), 5, gold);
            var cursor = At(bench.Angle,bench.Signal);
            Line(vh, At(bench.Angle,0), cursor, 2, new Color(1,1,1,.6f));
            Dot(vh, cursor, 9, Color.white);
            Dot(vh, cursor, 6, bench.Readings.Count == 0 ? grid : gold);
        }
    }
}
