using Maroon.GlobalEntities;
using Maroon.GlobalEntities.SettingsManager;
using UnityEngine;
using UnityEngine.UI;


public class scrMenuColumnAudio : MonoBehaviour
{
    // #################################################################################################################
    // Members

    // +++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
    // Buttons/Sliders

    [SerializeField] private GameObject _musicSlider;

    [SerializeField] private GameObject _soundEffectSlider;

    // #################################################################################################################
    // Methods

    void Start()
    {
        // Apply initial slider value from Music AudioSource and listen to music slider
        if (_musicSlider)
        {
            var musicSliderComponent = _musicSlider.GetComponent<Slider>();
            musicSliderComponent.SetValueWithoutNotify(SoundManager.Instance.MusicVolume);
            musicSliderComponent.onValueChanged.AddListener(this.OnChangeMusicSlider);
        }
        
        // Apply initial slider value from Sound Effect AudioSource and listen to sound effect slider
        if (_soundEffectSlider)
        {
            var soundEffectSliderComponent = _soundEffectSlider.GetComponent<Slider>();
            soundEffectSliderComponent.SetValueWithoutNotify(SoundManager.Instance.SoundEffectVolume);
            soundEffectSliderComponent.onValueChanged.AddListener(this.OnChangeSoundEffectSlider);
        }
    }

    public void OnChangeMusicSlider(float value)
    {
        // The VR drawer can fire serialized callbacks before settings load on frame two.
        var settings = SettingsManager.Instance?.Settings;
        if (settings != null) settings.MusicVolume = value;
    }

    public void OnChangeSoundEffectSlider(float value)
    {
        var settings = SettingsManager.Instance?.Settings;
        if (settings != null) settings.SoundEffectVolume = value;
    }
}
