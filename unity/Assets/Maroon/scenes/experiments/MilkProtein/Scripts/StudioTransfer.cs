using System.Collections;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public sealed partial class StudioPresentation
    {
        private Transform pipette, jet, barrel, tubeFill, cellFill;
        private StudioMilkPipette milkTool;
        private float tubeLevel, cellLevel;
        private AudioSource sound;
        public AudioClip waterSound, bellSound;
        public void Bell() { if (sound && bellSound) sound.PlayOneShot(bellSound, .65f); }

        public void ClearEffects()
        {
            foreach(var item in homes) item.Key.SetPositionAndRotation(item.Value.position,item.Value.rotation);
            wasTiming = confirmed = wasArmed = false;
            if (pipette) pipette.gameObject.SetActive(false);
            if (jet) jet.gameObject.SetActive(false);
            if (tubeFill) tubeFill.gameObject.SetActive(false);
            if (cellFill) cellFill.gameObject.SetActive(false);
            tubeLevel = cellLevel = 0;
            journalOpen = enlarged = false;
            if (sound) sound.Stop();
        }

        static Transform Part(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name;
            g.GetComponent<Collider>().enabled = false;
            g.transform.SetParent(parent, true);
            g.transform.position = pos;
            g.transform.localScale = scale;
            Tint(g.transform,color);
            return g.transform;
        }

        internal static void Tint(Transform part, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color",color);
            part.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        private void SetupTransfer()
        {
            sound = flow.transform.Find("UiAudio").GetComponent<AudioSource>();
            pipette = new GameObject("Pipette tip").transform;
            pipette.SetParent(transform,true);
            Part("Tip",pipette,Vector3.up*.015f,new Vector3(.003f,.015f,.003f),Color.white);
            barrel = Part("Barrel",pipette,Vector3.up*.056f,new Vector3(.009f,.026f,.009f),Color.white);
            Part("Grip",pipette,Vector3.up*.099f,new Vector3(.014f,.017f,.014f),new Color(.06f,.32f,.42f));
            Part("Plunger",pipette,Vector3.up*.12f,new Vector3(.01f,.005f,.01f),Color.white);
            milkTool = pipette.gameObject.AddComponent<StudioMilkPipette>();
            milkTool.Setup(flow, barrel);
            jet = Part("Stream",transform,Vector3.zero,Vector3.one,Color.white);
            ClearEffects();
        }

        static void Level(Transform fill, Transform vessel,float amount,Color color)
        {
            var b = vessel.GetComponent<Renderer>().bounds;
            float height = b.size.y * amount;
            fill.position = b.center + Vector3.up*(height*.5f-b.extents.y+.002f);
            var s=fill.localScale;
            s.y=height*.5f / vessel.lossyScale.y;
            fill.localScale=s;
            fill.gameObject.SetActive(true);
            Tint(fill,color);
        }

        internal static Vector3 Inlet(Transform source)
        {
            var mouth = source.Find("Mouth");
            if (mouth) return mouth.position;
            var bounds = source.GetComponent<Renderer>().bounds;
            return bounds.center + Vector3.up * bounds.extents.y;
        }

        internal const float PourHeight = .037f;

        // The 20 mL dilution occupies 78% of the tube, leaving space above the liquid.
        private const float TubeHeightPerMl = .78f / 20f;

        private const float CellHeightPerMl = .78f / 10f;

        internal void RestoreMilkForRetry()
        {
            tubeLevel = MilkExperimentFlow.MilkVolumeMl * TubeHeightPerMl;
            cellLevel = 0f;
            if (tubeFill) Level(tubeFill, flow.sampleTube.transform, tubeLevel, Color.white);
            if (cellFill) cellFill.gameObject.SetActive(false);
        }

        internal static Color LiquidColor(Component source)
        {
            if (source is LabBottle bottle)
            {
                if (bottle.bottleId == "reagent") return new Color(.13f, .37f, .92f);
                if (bottle.bottleId == "water") return new Color(.53f, .85f, .96f);
            }
            return Color.white;
        }

        public IEnumerator Transfer(Transform source, Cuvette target, float amountMl, bool atTarget)
        {
            var to = target.transform;
            bool tube = target == flow.sampleTube;
            var color = LiquidColor(source.GetComponent<LabBottle>());
            Vector3 inlet = Inlet(source);
            var b = to.GetComponent<Renderer>().bounds;
            Vector3 rim = Inlet(to);
            Vector3 tip = rim + Vector3.up * PourHeight;
            milkTool.EndInput();
            if (!atTarget && (!pipette.gameObject.activeSelf || source != flow.PipetteSource.transform))
                pipette.position = inlet + Vector3.up * .05f;
            pipette.gameObject.SetActive(true);
            if (!atTarget)
            {
                Tint(barrel,Color.white);
                yield return Tween.MoveWorld(pipette,inlet-Vector3.up*.012f,.28f);
                Tint(barrel,color);
                yield return Tween.MoveWorld(pipette,inlet+Vector3.up*.045f,.32f);
                yield return Tween.MoveWorld(pipette,tip,.53f);
            }
            pipette.position = tip;
            Tint(barrel,color);
            var fill = tube ? tubeFill : cellFill;
            if (!fill)
            {
                fill=Part("Visible liquid",null,b.center,new Vector3(b.size.x*.78f,.001f,b.size.z*.78f),color);
                fill.SetParent(to,true);
                if(tube) tubeFill=fill; else cellFill=fill;
            }
            if (waterSound) sound.PlayOneShot(waterSound,.72f);
            Tint(jet,color);
            jet.gameObject.SetActive(true);
            float before = tube ? tubeLevel : cellLevel;
            float after = before + amountMl * (tube ? TubeHeightPerMl : CellHeightPerMl);
            bool fromTube = source == flow.sampleTube.transform && tubeFill;
            float remaining = Mathf.Max(0, tubeLevel - amountMl * TubeHeightPerMl);
            for(float elapsed=0;elapsed<.82f;elapsed+=Time.deltaTime)
            {
                float t=Mathf.Clamp01(elapsed/.77f);
                var axis = pipette.position-rim;
                jet.position = rim + axis*.5f;
                jet.up=axis.normalized;
                jet.localScale=new Vector3(.0025f,axis.magnitude*.5f,.0025f);
                Level(fill,to,Mathf.Lerp(before,after,t),Color.Lerp(before>0?Color.white:color,color,t));
                if(fromTube) Level(tubeFill,source,Mathf.Lerp(tubeLevel,remaining,t),Color.white);
                yield return null;
            }
            Level(fill,to,after,color);
            if (fromTube)
            {
                tubeLevel = remaining;
                Level(tubeFill,source,tubeLevel,Color.white);
            }
            if(tube) tubeLevel=after; else cellLevel=after;
            jet.gameObject.SetActive(false);
            Tint(barrel,Color.white);
            yield return Tween.MoveWorld(pipette,tip+Vector3.up*.07f,.25f);
            pipette.gameObject.SetActive(false);
        }
    }
}
