using GEAR.Localization;
using TMPro;
using UnityEngine;

// Translate only known display tokens. The control keeps the original value.
[RequireComponent(typeof(TMP_Text))]
public sealed class LocalizedDisplayToken : MonoBehaviour, ITextPreprocessor
{
    [SerializeField] private string sourceTokens;
    private string[] tokens;
    private LanguageManager language;
    private TMP_Text label;
    private ITextPreprocessor previous;

    private void Start()
    {
        label = GetComponent<TMP_Text>();
        language = LanguageManager.Instance;
        if (!language || string.IsNullOrEmpty(sourceTokens)) return;
        tokens = sourceTokens.Split('|');
        // TMP clones the template for each row. Keep its option values intact.
        var dropdown = label.GetComponentInParent<TMP_Dropdown>(true);
        if (dropdown && dropdown.captionText == label && dropdown.itemText &&
            !dropdown.itemText.GetComponent<LocalizedDisplayToken>())
            dropdown.itemText.gameObject.AddComponent<LocalizedDisplayToken>().sourceTokens = sourceTokens;

        previous = label.textPreprocessor;
        label.textPreprocessor = this;
        language.OnLanguageChanged.AddListener(Refresh);
        Refresh(language.CurrentLanguage);
    }

    public string PreprocessText(string text)
    {
        if (language && System.Array.IndexOf(tokens, text) >= 0)
            text = language.GetString(text);
        return previous == null ? text : previous.PreprocessText(text);
    }

    private void Refresh(SystemLanguage current)
    {
        if (!label) return;
        label.havePropertiesChanged = true;
        label.SetVerticesDirty();
    }

    private void OnDestroy()
    {
        if (language) language.OnLanguageChanged.RemoveListener(Refresh);
        if (label && label.textPreprocessor == this) label.textPreprocessor = previous;
    }
}
