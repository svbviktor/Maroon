using GEAR.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Maroon.Menu
{
    // Cue ranges are frame numbers in maroon-main-menu-background.webm (30 fps).
    [RequireComponent(typeof(RawImage))]
    public sealed class LocalizedVideoHint : MonoBehaviour
    {
        [SerializeField] private VideoPlayer player;
        private TextMeshProUGUI caption;
        private GameObject strip;
        private string currentKey;
        private SystemLanguage currentLanguage;

        private void Start()
        {
            if (!player) return;
            strip = new GameObject("Localized video hint", typeof(RectTransform), typeof(Image));
            strip.layer = gameObject.layer;
            var bounds = (RectTransform)strip.transform;
            bounds.SetParent(transform, false);
            bounds.anchorMin = new Vector2(843f / 1280, 222f / 720);
            bounds.anchorMax = new Vector2(1157f / 1280, 283f / 720);
            bounds.offsetMin = bounds.offsetMax = Vector2.zero;
            var background = strip.GetComponent<Image>();
            background.color = new Color32(239, 239, 238, 255);
            background.raycastTarget = false;

            var label = new GameObject("Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.layer = gameObject.layer;
            caption = label.GetComponent<TextMeshProUGUI>();
            var rect = caption.rectTransform;
            rect.SetParent(bounds, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            caption.raycastTarget = false;
            caption.color = Color.black;
            caption.fontStyle = FontStyles.Bold;
            caption.alignment = TextAlignmentOptions.Center;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 1;
            caption.fontSizeMax = 160;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            strip.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!player || !strip) return;
            var frame = player.frame;
            var language = LanguageManager.Instance;
            string key = null;
            if (language && language.CurrentLanguage != SystemLanguage.English)
            {
                if ((frame >= 189 && frame <= 312) || (frame >= 1009 && frame <= 1132))
                    key = "Menu Reel Move";
                else if (frame >= 508 && frame <= 634)
                    key = "Menu Reel Interact";
            }
            if (key == null)
            {
                if (strip.activeSelf) strip.SetActive(false);
                return;
            }
            if (currentKey != key || currentLanguage != language.CurrentLanguage)
            {
                currentKey = key;
                currentLanguage = language.CurrentLanguage;
                caption.text = language.GetString(key);
            }
            if (!strip.activeSelf) strip.SetActive(true);
        }
    }
}
