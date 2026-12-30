using System;
using GEAR.Localization;
using GameLabGraz.VRInteraction;
using UnityEngine;
using UnityEngine.Events;

public class LanguageChangeHelper : MonoBehaviour
{
    [SerializeField] private UnityEvent onSwitchToGerman;
    [SerializeField] private UnityEvent onSwitchToEnglish;
    [SerializeField] private UnityEvent onSwitchToUkrainian;

    [SerializeField] private GameObject germanButton;
    [SerializeField] private GameObject englishButton;
    [SerializeField] private GameObject ukrainianButton;
    
    private bool _ignoreEvents = false;

    protected void Start()
    {
        var germanBtn = germanButton.GetComponent<VRHoverButton>();
        var englishBtn = englishButton.GetComponent<VRHoverButton>();
        var ukrainianBtn = ukrainianButton ? ukrainianButton.GetComponent<VRHoverButton>() : null;
        if (germanBtn && englishBtn)
        {
            if (LanguageManager.Instance.CurrentLanguage == SystemLanguage.German)
            {
                germanBtn.ForceButtonState(true);
            }
            else if (LanguageManager.Instance.CurrentLanguage == SystemLanguage.Ukrainian && ukrainianBtn)
            {
                ukrainianBtn.ForceButtonState(true);
            }
            else
            {
                englishBtn.ForceButtonState(true);
            }
            
            if (ukrainianBtn)
            {
                ukrainianBtn.OnButtonOn.AddListener(() =>
                {
                    if (_ignoreEvents) return;
                    _ignoreEvents = true;
                    OnSwitchToUkrainian();
                    germanBtn.ForceButtonState(false);
                    englishBtn.ForceButtonState(false);
                    _ignoreEvents = false;
                });
            }
            
            germanBtn.OnButtonOn.AddListener(() =>
            {
                if (_ignoreEvents) return;
                _ignoreEvents = true;
                OnSwitchToGerman();
                englishBtn.ForceButtonState(false);
                if (ukrainianBtn) ukrainianBtn.ForceButtonState(false);
                _ignoreEvents = false;
            });
            germanBtn.OnButtonOff.AddListener(() =>
            {
                if (_ignoreEvents) return;
                _ignoreEvents = true;
                OnSwitchToEnglish();
                englishBtn.ForceButtonState(true);
                if (ukrainianBtn) ukrainianBtn.ForceButtonState(false);
                _ignoreEvents = false;
            });
            
            englishBtn.OnButtonOn.AddListener(() =>
            {
                if (_ignoreEvents) return;
                _ignoreEvents = true;
                OnSwitchToEnglish();
                germanBtn.ForceButtonState(false);
                if (ukrainianBtn) ukrainianBtn.ForceButtonState(false);
                _ignoreEvents = false;
            });
            englishBtn.OnButtonOff.AddListener(() =>
            {
                if (_ignoreEvents) return;
                _ignoreEvents = true;
                OnSwitchToGerman();
                germanBtn.ForceButtonState(true);
                if (ukrainianBtn) ukrainianBtn.ForceButtonState(false);
                _ignoreEvents = false;
            });
        }
    }

    public void OnSwitchToGerman()
    {
        LanguageManager.Instance.CurrentLanguage = SystemLanguage.German;
        onSwitchToGerman.Invoke();
    }

    public void OnSwitchToEnglish()
    {
        LanguageManager.Instance.CurrentLanguage = SystemLanguage.English;
        onSwitchToEnglish.Invoke();
    }

    public void OnSwitchToUkrainian()
    {
        LanguageManager.Instance.CurrentLanguage = SystemLanguage.Ukrainian;
        if (onSwitchToUkrainian != null)
            onSwitchToUkrainian.Invoke();
    }
}
