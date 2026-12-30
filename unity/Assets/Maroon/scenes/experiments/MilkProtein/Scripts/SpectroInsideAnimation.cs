// SpectroInsideAnimation — infinite UI animation of what happens INSIDE the
// spectrophotometer, shown in the theory window ("Let's think" column).
//
// A beam of photons travels left to right through four blocks:
//   light source -> monochromator (rainbow fan, single green beam out)
//   -> cuvette (part of the photons is absorbed) -> detector (signal A540).
//
// Everything is plain Unity UI Images created by the editor builder
// (BuildCalibrationStage.BuildSpectroAnimation). This component only animates
// their transforms/colours from Time.time, so it is cheap and needs no
// AnimationClips or textures. Motion stops while the theory window is hidden
// (the GameObjects are deactivated by TheoryWindow anyway).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    public class SpectroInsideAnimation : MonoBehaviour
    {
        [Header("Photon streams (moving dots)")]
        [SerializeField] private List<Image> sourcePhotons = new List<Image>();
        [SerializeField] private List<Image> monoPhotons = new List<Image>();
        [SerializeField] private List<Image> samplePhotons = new List<Image>();

        [Header("Static parts")]
        [SerializeField] private Image sourceLamp;
        [SerializeField] private Image cuvetteLiquid;
        [SerializeField] private Image detectorPlate;
        [SerializeField] private Image beamSourceToMono;
        [SerializeField] private List<Image> rainbowFan = new List<Image>();
        [SerializeField] private Image beamMonoToCuvette;
        [SerializeField] private Image beamCuvetteToDetector;

        [Header("Motion")]
        [Tooltip("Seconds a photon needs to travel one segment.")]
        [SerializeField] private float travelSeconds = 0.9f;
        [Tooltip("Pause between photon waves (seconds).")]
        [SerializeField] private float wavePause = 0.25f;

        static readonly Color[] spectrum =
        {
            new Color(0.95f, 0.30f, 0.30f), new Color(0.98f, 0.65f, 0.20f),
            new Color(0.98f, 0.90f, 0.25f), new Color(0.35f, 0.90f, 0.35f),
            new Color(0.20f, 0.60f, 0.98f), new Color(0.55f, 0.35f, 0.95f)
        };

        static readonly Color beamColor = new Color(0.30f, 0.95f, 0.45f, 1f);
        static readonly Color liquidColor = new Color(0.62f, 0.30f, 0.85f, 0.85f);
        private float transmission = 0.67f;
        private Color sampleColor = liquidColor;

        public void SetSample(float relativeTransmission, float colorStrength)
        {
            transmission = Mathf.Clamp01(relativeTransmission);
            sampleColor = Color.Lerp(new Color(0.49f, 0.82f, 1f, 0.85f), liquidColor, colorStrength);
        }

        float SegmentLength(Image beam)
        {
            if (beam == null) return 0f;
            var rt = beam.rectTransform;
            return Mathf.Abs(rt.rect.width);
        }

        float TravelT(float offset, float t)
        {
            float period = travelSeconds + wavePause;
            float local = Mathf.Repeat(t + offset, period);
            if (local > travelSeconds) return -1f; // pause gap between waves
            return local / travelSeconds;
        }

        void MoveAlong(Image img, Image beam, float t01)
        {
            if (img == null || beam == null) return;
            var brt = beam.rectTransform;
            var irt = img.rectTransform;
            float len = Mathf.Abs(brt.rect.width);
            float x = (t01 - 0.5f) * len;
            irt.anchoredPosition = new Vector2(x, 0f);
            irt.localScale = Vector3.one;
            img.enabled = t01 >= 0f && t01 <= 1f;
        }

        void Update()
        {
            float t = Time.time;

            // stable beam glow (no cumulative fading)
            Pulse(beamSourceToMono, t, 0f);
            Pulse(beamMonoToCuvette, t, 0.3f);
            Pulse(beamCuvetteToDetector, t, 0.6f);

            // rainbow fan inside the monochromator: colour breathing only,
            // the blades stay put so the spectrum reads as a fan.
            for (int i = 0; i < rainbowFan.Count; i++)
            {
                var f = rainbowFan[i];
                if (f == null) continue;
                f.color = spectrum[i % spectrum.Length] * (0.88f + 0.12f * Mathf.Sin(t * 2.2f + i));
            }

            // photons: continuous flow (no pause gaps, no disappearing waves)
            for (int i = 0; i < sourcePhotons.Count; i++)
            {
                var p = sourcePhotons[i];
                if (p == null) continue;
                float ph = FlowT(i * 0.14f, t);
                MoveAlong(p, beamSourceToMono, ph);
                if (p.enabled) p.color = Color.white;
            }
            for (int i = 0; i < monoPhotons.Count; i++)
            {
                var p = monoPhotons[i];
                if (p == null) continue;
                float ph = FlowT(i * 0.14f + 0.07f, t);
                MoveAlong(p, beamMonoToCuvette, ph);
                if (p.enabled) p.color = beamColor;
            }
            for (int i = 0; i < samplePhotons.Count; i++)
            {
                var p = samplePhotons[i];
                if (p == null) continue;
                float ph = FlowT(i * 0.14f + 0.12f, t);
                MoveAlong(p, beamCuvetteToDetector, ph);
                if (p.enabled)
                {
                    // The loss occurs inside the cuvette. The outgoing beam is uniform.
                    var c = beamColor;
                    c.a = transmission;
                    p.color = c;
                }
            }

            // gentle breathing of lamp / liquid / detector around fixed colours
            if (sourceLamp != null)
                sourceLamp.color = new Color(1f, 0.95f, 0.75f) * (0.94f + 0.06f * Mathf.Sin(t * 3f));
            if (cuvetteLiquid != null)
                cuvetteLiquid.color = sampleColor;
            if (detectorPlate != null)
                detectorPlate.color = Color.Lerp(new Color(0.1f, 0.22f, 0.35f), new Color(0.25f, 0.85f, 1f), transmission);
        }

        float FlowT(float offset, float t)
        {
            // continuous left-to-right flow; each photon wraps seamlessly
            return Mathf.Repeat(t / Mathf.Max(0.05f, travelSeconds) + offset, 1f);
        }

        void Pulse(Image beam, float t, float phase)
        {
            if (beam == null) return;
            // Gentle brightness breathing around the authored beam colour.
            // The old version multiplied the *current* colour every frame, so
            // the beam faded to almost invisible and never recovered.
            float k = 0.92f + 0.08f * Mathf.Sin(t * 3.2f + phase);
            if (beam == beamSourceToMono) beam.color = new Color(1f, 0.99f, 0.94f, 0.62f) * k;
            else
            {
                var color = beamColor;
                color.a = 0.92f * (beam == beamCuvetteToDetector ? transmission : 1f);
                beam.color = color;
            }
        }

        /// <summary>Called by the builder to assign the photon Images.</summary>
        public void SetPhotons(List<Image> source, List<Image> mono, List<Image> sample)
        {
            sourcePhotons = source ?? new List<Image>();
            monoPhotons = mono ?? new List<Image>();
            samplePhotons = sample ?? new List<Image>();
        }

        /// <summary>Called by the builder to assign the rainbow fan blades.</summary>
        public void SetRainbow(List<Image> fan)
        {
            rainbowFan = fan ?? new List<Image>();
        }
    }
}
