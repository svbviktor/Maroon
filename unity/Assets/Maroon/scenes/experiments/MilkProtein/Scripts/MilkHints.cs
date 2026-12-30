// MilkHints — localized hint layer of the milk protein experiment.
//
// Every hint exists in three languages (EN / DE / UK) in
// Assets/Resources/MLG/milkprotein.xml and is addressed by a readable key.
// Each step has TWO texts:
//   mp_hint_<step> — what to do right now (shown in the Helpi dialogue)
//   mp_why_<step>  — why it is done this way (shown on demand, button "Why?")
//
// The layer listens to LanguageManager.OnLanguageChanged, so switching the language
// re-renders the current hint, the chart axes and the readouts immediately.
using System;
using GEAR.Localization;
using Maroon.UI;
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class MilkHints : MonoBehaviour
    {
        public static MilkHints Instance { get; private set; }

        [Header("Wiring")]
        [Tooltip("Standard Maroon DialogueManager (Helpi). Auto-found if empty.")]
        [SerializeField] private DialogueManager dialogueManager;

        private string _whatKey;
        private string _whyKey;
        private string _arg;
        private string _lastSignature = "";
        private string _whatText = "";
        private string _whyText = "";
        private LanguageManager languageSource;

        /// <summary>Raised whenever the visible hint texts change (also on language switch).</summary>
        public event Action OnHintsChanged;

        public string WhatText { get { return _whatText; } }
        public string WhyText { get { return _whyText; } }
        public bool HasWhy { get { return !string.IsNullOrEmpty(_whyText); } }

        private void Awake()
        {
            Instance = this;
            if (dialogueManager == null) dialogueManager = FindObjectOfType<DialogueManager>();
        }

        // The scene's language manager may run Awake after this component.
        private void Start() => BindLanguage();

        private void BindLanguage()
        {
            var manager = LanguageManager.Instance;
            if (!manager || languageSource == manager) return;
            if (languageSource) languageSource.OnLanguageChanged.RemoveListener(OnLanguageChanged);
            languageSource = manager;
            languageSource.OnLanguageChanged.AddListener(OnLanguageChanged);
        }

        private void OnDestroy()
        {
            if (languageSource) languageSource.OnLanguageChanged.RemoveListener(OnLanguageChanged);
            if (Instance == this) Instance = null;
        }

        /// <summary>Set the Helpi dialogue used to show the hints (called by the editor builder).</summary>
        public void SetDialogueManager(DialogueManager manager)
        {
            dialogueManager = manager;
        }

        /// <summary>Localized text with a fallback when the key is missing in the language file.</summary>
        public static string T(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? "";
            var lm = LanguageManager.Instance;
            if (lm == null) return fallback ?? key;
            string s = lm.GetString(key);
            if (string.IsNullOrEmpty(s) || s == key) return fallback ?? key;
            return s;
        }

        /// <summary>Show the current step hint (and remember its explanation).</summary>
        /// <param name="arg">Optional value for the {0} placeholder in the text (e.g. a cuvette label).</param>
        public void Show(string whatKey, string whyKey = null, MessageIcon icon = MessageIcon.MI_Hint, string arg = null)
        {
            // do not queue the same hint twice - the Helpi dialogue types letter by letter
            string signature = whatKey + "|" + whyKey + "|" + (arg ?? "");
            if (signature == _lastSignature) return;
            _lastSignature = signature;

            _whatKey = whatKey;
            _whyKey = whyKey;
            _arg = arg;
            Reload();
            if (dialogueManager != null)
                dialogueManager.ShowMessage(new Message(_whatText, icon));
            if (OnHintsChanged != null) OnHintsChanged();
        }

        /// <summary>Show only a message (errors, results) without changing the current step.</summary>
        public void Notify(string key, string fallback = null, MessageIcon icon = MessageIcon.MI_Warning)
        {
            string text = T(key, fallback ?? key);
            if (dialogueManager != null)
                dialogueManager.ShowMessage(new Message(text, icon));
        }

        /// <summary>Show the "why" explanation of the current step.</summary>
        public void ShowWhy()
        {
            if (string.IsNullOrEmpty(_whyText)) return;
            if (dialogueManager != null)
                dialogueManager.ShowMessage(new Message(_whyText, MessageIcon.MI_Hint));
        }

        /// <summary>Switch the language of the whole experiment (EN / DE / UK).</summary>
        public void SetLanguage(SystemLanguage language)
        {
            BindLanguage();
            if (languageSource) languageSource.SetLanguage(language.ToString());
        }

        private void OnLanguageChanged(SystemLanguage language)
        {
            _lastSignature = "";   // show the hint again in the new language
            Reload();
            if (!string.IsNullOrEmpty(_whatText) && dialogueManager != null)
                dialogueManager.ShowMessage(new Message(_whatText, MessageIcon.MI_Hint));
            if (OnHintsChanged != null) OnHintsChanged();
        }

        private void Reload()
        {
            _whatText = string.IsNullOrEmpty(_whatKey) ? "" : T(_whatKey, _whatKey);
            if (dialogueManager && dialogueManager.FollowCurrentStep)
                _whatText = StudioPresentation.Instruction(_whatKey, _whatText);
            _whyText = string.IsNullOrEmpty(_whyKey) ? "" : T(_whyKey, "");
            if (!string.IsNullOrEmpty(_arg) && _whatText.Contains("{0}"))
                _whatText = _whatText.Replace("{0}", _arg);
        }
    }
}
