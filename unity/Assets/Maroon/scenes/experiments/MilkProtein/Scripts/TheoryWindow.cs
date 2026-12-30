// TheoryWindow — the theoretical introduction shown before the experiment starts.
//
// A modal card over the laboratory with the goal of the experiment, what the student will
// learn, a short description of the procedure and the list of equipment. The 3D objects are
// visible behind it, but clicks on them are ignored while the window is open.
//
// All texts are localized (EN / DE / UK) and read from Assets/Resources/MLG/milkprotein.xml.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    public class TheoryWindow : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text goalHeader;
        [SerializeField] private TMP_Text goalText;
        [SerializeField] private TMP_Text learnHeader;
        [SerializeField] private TMP_Text learnText;
        [SerializeField] private TMP_Text stepsHeader;
        [SerializeField] private TMP_Text stepsText;
        [SerializeField] private TMP_Text equipmentHeader;
        [SerializeField] private TMP_Text equipmentText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject dimmer;

        [Header("Think column (right)")]
        [SerializeField] private TMP_Text thinkHeader;
        [SerializeField] private TMP_Text thinkText;
        [SerializeField] private TMP_Text animSourceLabel;
        [SerializeField] private TMP_Text animMonoLabel;
        [SerializeField] private TMP_Text animSampleLabel;
        [SerializeField] private TMP_Text animDetectorLabel;
                [SerializeField] private TMP_Text animCaptionMeaning;
[SerializeField] private TMP_Text animCaption;
        [SerializeField] private SpectroInsideAnimation spectroAnimation;
        /// <summary>Raised when the student starts the experiment.</summary>
        public event System.Action OnStartExperiment;
        /// <summary>Raised whenever the window is opened or closed.</summary>
        public event System.Action<bool> OnVisibilityChanged;


        private bool _subscribedMilkHints;
        private bool _subscribedLanguage;
public bool IsOpen { get; private set; }

        private void Start()
        {
            if (startButton != null) startButton.onClick.AddListener(Close);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            Subscribe();
            Refresh();
        }

        private void OnEnable()
        {
            Subscribe();
            if (IsOpen) Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!_subscribedMilkHints && MilkHints.Instance != null)
            {
                MilkHints.Instance.OnHintsChanged += Refresh;
                _subscribedMilkHints = true;
            }
            var lm = GEAR.Localization.LanguageManager.Instance;
            if (!_subscribedLanguage && lm != null)
            {
                lm.OnLanguageChanged.AddListener(OnLanguageChanged);
                _subscribedLanguage = true;
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedMilkHints && MilkHints.Instance != null)
                MilkHints.Instance.OnHintsChanged -= Refresh;
            _subscribedMilkHints = false;
            var lm = GEAR.Localization.LanguageManager.Instance;
            if (_subscribedLanguage && lm != null)
                lm.OnLanguageChanged.RemoveListener(OnLanguageChanged);
            _subscribedLanguage = false;
        }

        private void OnLanguageChanged(SystemLanguage language)
        {
            Refresh();
        }


        /// <summary>Show the theory card (the experiment is paused until it is closed).</summary>
        public void Open()
        {
            // children may have been inactive in edit mode, so Start() might not have run yet
            Subscribe();
            IsOpen = true;
            gameObject.SetActive(true);
            SetChildrenActive(true);
            Refresh();
            if (OnVisibilityChanged != null) OnVisibilityChanged(true);
        }

        /// <summary>Close the card and start the experiment.</summary>
        public void Close()
        {
            bool wasOpen = IsOpen;
            IsOpen = false;
            SetChildrenActive(false);
            if (OnVisibilityChanged != null) OnVisibilityChanged(false);
            if (wasOpen && OnStartExperiment != null) OnStartExperiment();
        }

        /// <summary>Hide the dimmer and the card (they are the children of the window).</summary>
        private void SetChildrenActive(bool active)
        {
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(active);
        }

        /// <summary>Fill the texts with the localized content.</summary>
        public void Refresh()
        {
            EnsureLanguageManager();
            if (titleText != null) titleText.text = MilkHints.T("mp_theory_title", "Protein concentration in milk");
            if (goalHeader != null) goalHeader.text = MilkHints.T("mp_theory_goal_header", "Goal of the experiment");
            if (goalText != null) goalText.text = MilkHints.T("mp_theory_goal", "Determine the protein concentration of milk.");
            if (learnHeader != null) learnHeader.text = MilkHints.T("mp_theory_learn_header", "What you will learn");
            if (learnText != null) learnText.text = MilkHints.T("mp_theory_learn", "What you will learn");
            if (stepsHeader != null) stepsHeader.text = MilkHints.T("mp_theory_steps_header", "Procedure");
            if (stepsText != null) stepsText.text = MilkHints.T("mp_theory_steps", "Procedure");
            if (equipmentHeader != null) equipmentHeader.text = MilkHints.T("mp_theory_equipment_header", "Equipment");
            if (equipmentText != null) equipmentText.text = MilkHints.T("mp_theory_equipment", "Equipment");
            if (thinkHeader != null) thinkHeader.text = MilkHints.T("mp_theory_think_header", "Let's think");
            if (thinkText != null) thinkText.text = MilkHints.T("mp_theory_think", "Let's think");
            if (animSourceLabel != null) animSourceLabel.text = MilkHints.T("mp_anim_source", "Light source");
            if (animMonoLabel != null) animMonoLabel.text = MilkHints.T("mp_anim_mono", "Monochromator");
            if (animSampleLabel != null) animSampleLabel.text = MilkHints.T("mp_anim_sample", "Sample in cuvette");
            if (animDetectorLabel != null) animDetectorLabel.text = MilkHints.T("mp_anim_detector", "Detector");
                        if (animCaptionMeaning != null) animCaptionMeaning.text = MilkHints.T("mp_anim_caption_meaning", "A540 = absorbance at 540 nm");
if (animCaption != null) animCaption.text = MilkHints.T("mp_anim_caption", "A540");

            var start = startButton != null ? startButton.GetComponentInChildren<TMP_Text>(true) : null;
            if (start != null) start.text = MilkHints.T("mp_theory_start", "Start the experiment");
            var close = closeButton != null ? closeButton.GetComponentInChildren<TMP_Text>(true) : null;
            if (close != null) close.text = MilkHints.T("mp_theory_close", "Close");
        }

        private void EnsureLanguageManager()
        {
            if (GEAR.Localization.LanguageManager.Instance != null) return;
            var managers = Object.FindObjectsOfType<GEAR.Localization.LanguageManager>(true);
            if (managers == null || managers.Length == 0) return;
            var awake = managers[0].GetType().GetMethod("Awake",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (awake != null) awake.Invoke(managers[0], null);
        }


        private void Awake()
        {
            Subscribe();
        }
}
}
