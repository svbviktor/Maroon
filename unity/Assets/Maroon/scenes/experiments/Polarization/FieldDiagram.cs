using UnityEngine;
using UnityEngine.UI;

namespace DAAD.Polarization
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FieldDiagram : MaskableGraphic
    {
        public PolarizationBench bench;
        public bool hideProjection;

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float w, Color tint)
        {
            Vector2 n=Vector2.Perpendicular((b-a).normalized)*(.5f*w);
            int k=vh.currentVertCount;
            vh.AddVert(a+n,tint,Vector2.zero);
            vh.AddVert(b+n,tint,Vector2.zero);
            vh.AddVert(b-n,tint,Vector2.zero);
            vh.AddVert(a-n,tint,Vector2.zero);
            vh.AddTriangle(k,k+1,k+2);
            vh.AddTriangle(k,k+2,k+3);
        }

        static Vector2 Axis(float angle)
        {
            float t=angle*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(t),Mathf.Cos(t));
        }

        static void Arrow(VertexHelper vh, Vector2 origin, Vector2 v, Color c)
        {
            if (v.sqrMagnitude<1) return;
            Vector2 end=origin+v;
            Vector2 tip=v.normalized*Mathf.Min(v.magnitude*.3f,14);
            Line(vh,origin,end,6,c);
            for (int i=-1;i<=1;i+=2)
                Line(vh,end,end-tip+Vector2.Perpendicular(tip)*.55f*i,5,c);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!bench) return;
            var center=rectTransform.rect.center;
            Color grid=new Color(.32f,.48f,.58f);
            Color gold=new Color(1,.79f,.35f);
            for(int i=0;i<360;i+=4)
                Line(vh,center+Axis(i)*139,center+Axis(i+4)*139,2,grid);
            var field=Axis(bench.PolarizerAngle)*124;
            var axis=Axis(bench.AnalyzerAngle);
            // Signed projection preserves the vector direction even beyond 90°.
            var projection=Vector2.Dot(field,axis)*axis;
            Line(vh,center-axis*143,center+axis*143,3,gold*.85f);
            Arrow(vh,center,field,PolarizationPanel.Mint);
            if(hideProjection) return;
            for(int i=0;i<15;i+=2)
                Line(vh,center+Vector2.Lerp(field,projection,i/15f),center+Vector2.Lerp(field,projection,(i+1)/15f),2,Color.white);
            Arrow(vh,center,projection,gold);
        }
    }
}
