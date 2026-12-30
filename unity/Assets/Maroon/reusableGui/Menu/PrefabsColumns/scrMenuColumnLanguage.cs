using GEAR.Localization;
using Maroon.GlobalEntities.SettingsManager;
using UnityEngine;
using UnityEngine.UI;

public class scrMenuColumnLanguage : MonoBehaviour
{
    [SerializeField] private GameObject ButtonEnglish;

    [SerializeField] private GameObject ButtonGerman;

    [SerializeField] private GameObject ButtonUkrainian;

    [SerializeField] private Texture TextureIconBase;

    [SerializeField] private Texture TextureIconSelected;


    private LanguageManager manager;

    private void OnLanguageChanged(SystemLanguage _) => UpdateActiveButton();

    private void OnDestroy()
    {
        if (manager) manager.OnLanguageChanged.RemoveListener(OnLanguageChanged);
    }

    private void Start()
    {
        manager = LanguageManager.Instance;
        if (manager) manager.OnLanguageChanged.AddListener(OnLanguageChanged);
        if (this.ButtonGerman)
            this.ButtonGerman.GetComponent<Button>()?.onClick.AddListener(() => this.OnClickGerman());
        if (this.ButtonEnglish)
            this.ButtonEnglish.GetComponent<Button>()?.onClick.AddListener(() => this.OnClickEnglish());
        if (this.ButtonUkrainian)
            this.ButtonUkrainian.GetComponent<Button>()?.onClick.AddListener(() => this.OnClickUkrainian());
        this.UpdateActiveButton();
    }

    private void OnClickGerman()
    {
        if (SettingsManager.Instance?.Settings != null)
            SettingsManager.Instance.Settings.Language = SystemLanguage.German;
        else if (LanguageManager.Instance)
            LanguageManager.Instance.CurrentLanguage = SystemLanguage.German;
        this.UpdateActiveButton();
    }

    private void OnClickEnglish()
    {
        if (SettingsManager.Instance?.Settings != null)
            SettingsManager.Instance.Settings.Language = SystemLanguage.English;
        else if (LanguageManager.Instance)
            LanguageManager.Instance.CurrentLanguage = SystemLanguage.English;
        this.UpdateActiveButton();
    }

    private void OnClickUkrainian()
    {
        if (SettingsManager.Instance?.Settings != null)
            SettingsManager.Instance.Settings.Language = SystemLanguage.Ukrainian;
        else if (LanguageManager.Instance)
            LanguageManager.Instance.CurrentLanguage = SystemLanguage.Ukrainian;
        this.UpdateActiveButton();
    }

    private void UpdateActiveButton()
    {
        RawImage icon_english = this.ButtonEnglish ? this.ButtonEnglish.transform.Find("IconContainer")?.Find("Icon")?.GetComponent<RawImage>() : null;
        RawImage icon_german = this.ButtonGerman ? this.ButtonGerman.transform.Find("IconContainer")?.Find("Icon")?.GetComponent<RawImage>() : null;
        RawImage icon_ukrainian = this.ButtonUkrainian ? this.ButtonUkrainian.transform.Find("IconContainer")?.Find("Icon")?.GetComponent<RawImage>() : null;

        if (icon_english) icon_english.texture = this.TextureIconBase;
        if (icon_german) icon_german.texture = this.TextureIconBase;
        if (icon_ukrainian) icon_ukrainian.texture = this.TextureIconBase;

        if (!LanguageManager.Instance) return;

        if (LanguageManager.Instance.CurrentLanguage == SystemLanguage.English && icon_english)
        {
            icon_english.texture = this.TextureIconSelected;
        }
        else if (LanguageManager.Instance.CurrentLanguage == SystemLanguage.German && icon_german)
        {
            icon_german.texture = this.TextureIconSelected;
        }
        else if (LanguageManager.Instance.CurrentLanguage == SystemLanguage.Ukrainian && icon_ukrainian)
        {
            icon_ukrainian.texture = this.TextureIconSelected;
        }
    }
}
