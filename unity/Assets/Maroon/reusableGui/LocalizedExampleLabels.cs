using System.Collections;
using GEAR.Localization;
using GEAR.Localization.DropDown;
using GEAR.Localization.Text;
using TMPro;
using UnityEngine;

namespace Maroon.UI
{
    // The sample scenes instantiate UI controls from package prefabs.
    public sealed class LocalizedExampleLabels : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return null;
            var lm = LanguageManager.Instance;
            if (!lm) yield break;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var field in root.GetComponentsInChildren<TMP_Dropdown>(true))
                {
                    if (!field.GetComponent<LocalizedDropDownTMP>() && field.options.Count > 0 &&
                        field.options.TrueForAll(option => lm.Translations.ContainsKey(option.text)))
                        field.gameObject.AddComponent<LocalizedDropDownTMP>();
                }
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.name == "Marker_Text")
                    {
                        text.fontSizeMax = text.fontSize;
                        text.fontSizeMin = text.fontSize * .3f;
                        text.enableAutoSizing = true;
                        continue;
                    }
                    if (text.GetComponent<LocalizedTextBase>() || text.GetComponentInParent<TMP_Dropdown>(true))
                        continue;
                    var input = text.GetComponentInParent<TMP_InputField>(true);
                    if (input && input.placeholder != text) continue;
                    var key = string.Join(" ", text.text.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries));
                    if (!lm.Translations.ContainsKey(key)) continue;
                    text.gameObject.AddComponent<LocalizedTMP>().Key = key;
                }
            }
        }
    }
}
