// UiFeedback — short sounds for the actions of the experiment.
//
// The project has no default UI sounds yet (the SoundManager's _ui* slots are empty), so the
// experiment carries its own little player with the clips that are already in the project.
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class UiFeedback : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private AudioSource source;

        [Header("Clips")]
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip warningClip;
        [SerializeField] private AudioClip measureClip;

        public void PlayClick() { Play(clickClip, 0.9f); }
        public void PlaySuccess() { Play(successClip, 1f); }
        public void PlayWarning() { Play(warningClip, 1f); }
        public void PlayMeasure() { Play(measureClip, 0.8f); }

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (source == null)
            {
                source = GetComponent<AudioSource>();
                if (source == null) source = gameObject.AddComponent<AudioSource>();
            }
            source.PlayOneShot(clip, volume);
        }
    }
}
