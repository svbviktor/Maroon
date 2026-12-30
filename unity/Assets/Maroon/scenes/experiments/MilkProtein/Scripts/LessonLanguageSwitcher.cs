// Keep the lesson controls in sync with the global language selection.
using System.Collections.Generic;
using GEAR.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    public class LessonLanguageSwitcher : MonoBehaviour
    {
        [System.Serializable]
        public class LanguageButton
        {
            public SystemLanguage language;
            public Button button;
            public Image background;
        }

        [SerializeField] private List<LanguageButton> buttons = new List<LanguageButton>();

        static readonly Color ActiveColor = new Color(0.10f, 0.52f, 0.46f, 1f);
        static readonly Color InactiveColor = new Color(0.24f, 0.31f, 0.42f, 1f);

        private SystemLanguage _current;
        private bool _hasCurrent;

        /// <summary>Wire the three buttons (called by the editor builder).</summary>
        /// <summary>Assign the three buttons (called by the editor builder).
        /// Runtime listeners are (re)bound in Awake, because listeners added in
        /// edit mode do not survive the domain reload on entering Play.</summary>
        public void Setup(List<LanguageButton> wired)
        {
            buttons = wired ?? new List<LanguageButton>();
            BindButtons();
            RefreshHighlight();
        }

        private void BindButtons()
        {
            foreach (var entry in buttons)
            {
                if (entry == null || entry.button == null) continue;
                var lang = entry.language;
                entry.button.onClick.RemoveAllListeners();
                entry.button.onClick.AddListener(() => SetLanguage(lang));
            }
        }

        public void SetLanguage(SystemLanguage language)
        {
            EnsureLanguageManager();
            var hints = MilkHints.Instance;
            if (hints != null)
            {
                hints.SetLanguage(language);
            }
            else if (LanguageManager.Instance != null)
            {
                LanguageManager.Instance.SetLanguage(language.ToString());
            }
            // Debug switcher must repaint the theory card immediately, even if
            // its language subscription was not set up in this Play session.
            var theory = Object.FindObjectOfType<TheoryWindow>(true);
            if (theory != null) theory.Refresh();
            RefreshHighlight();
        }

        private void EnsureLanguageManager()
        {
            if (LanguageManager.Instance != null) return;
            var managers = Object.FindObjectsOfType<LanguageManager>(true);
            if (managers == null || managers.Length == 0) return;
            // The GEAR manager is [ExecuteAlways] and only becomes the singleton
            // from Awake(). In some Play sessions that Awake does not run before
            // the switcher is used, leaving Instance null: GetString then returns
            // fallbacks and the card looks empty. Wake the first manager up.
            var awake = managers[0].GetType().GetMethod("Awake",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (awake != null) awake.Invoke(managers[0], null);
        }

        private void OnEnable()
        {
            EnsureLanguageManager();
            if (LanguageManager.Instance != null)
                LanguageManager.Instance.OnLanguageChanged.AddListener(OnLanguageChanged);
            RefreshHighlight();
        }

        private void OnDisable()
        {
            if (LanguageManager.Instance != null)
                LanguageManager.Instance.OnLanguageChanged.RemoveListener(OnLanguageChanged);
        }

        private void OnLanguageChanged(SystemLanguage language)
        {
            _current = language;
            _hasCurrent = true;
            RefreshHighlight();
        }

        private void RefreshHighlight()
        {
            var lm = LanguageManager.Instance;
            SystemLanguage current;
            bool ok = false;
            if (lm != null)
            {
                // CurrentLanguage is a SystemLanguage on the GEAR manager.
                try { current = lm.CurrentLanguage; ok = true; }
                catch { current = SystemLanguage.English; }
            }
            else if (_hasCurrent)
            {
                current = _current; ok = true;
            }
            else
            {
                current = SystemLanguage.English; ok = false;
            }

            foreach (var entry in buttons)
            {
                if (entry == null) continue;
                bool active = ok && entry.language == current;
                if (entry.background != null)
                    entry.background.color = active ? ActiveColor : InactiveColor;
                if (entry.button != null)
                    entry.button.interactable = true; // debug switcher: never disable buttons
            }
        }


        private void Awake()
        {
            BindButtons();
        }
    }
}
