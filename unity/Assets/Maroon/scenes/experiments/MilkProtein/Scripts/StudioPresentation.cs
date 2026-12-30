using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    // Scene-specific presentation. Measurement state belongs to MilkExperimentFlow.
    [DefaultExecutionOrder(500)]
    public sealed partial class StudioPresentation : MonoBehaviour
    {
        [SerializeField] private MilkExperimentFlow flow;
        [SerializeField] private Button theory, trend, read, auto, start;
        [SerializeField] private RectTransform card, canvas, results;
        [SerializeField] private TMP_Text table, result, dialogueText;
        [SerializeField] private CanvasGroup dialogue, hud, graph, frame;
        private bool expanded;
        private readonly System.Collections.Generic.Dictionary<Transform, Pose> homes = new System.Collections.Generic.Dictionary<Transform, Pose>();
        private void Awake()
        {
            flow.dialogueManager.FollowCurrentStep = true;
            flow.spectro.HoldReading = true;
            void Save(Transform t) => homes[t] = new Pose(t.position,t.rotation);
            foreach(var standard in flow.calibrationCuvettes) Save(standard.transform);
            Save(flow.sampleCuvette.transform);
        }
        private TMP_Text startLabel;

        private void Start()
        {
            theory.onClick.RemoveListener(flow.DoNextStep);
            theory.onClick.AddListener(flow.theoryWindow.Open);
            startLabel = start.GetComponentInChildren<TMP_Text>(true);
            SetupDesk();
            SetupLesson();
            SetupNavigation();
        }

        private TMP_Text backLabel, resetLabel;
        private bool? navigationShowsTheory;

        private void SetupNavigation()
        {
            var manager = Maroon.GlobalEntities.SceneManager.Instance;
            if (!manager) return;
            var current = manager.GetSceneAssetBySceneName(gameObject.scene.name);
            if (current == null) return;
            // Direct editor entry has no history. Normal menu entry is already on the stack.
            manager.AddToSceneHistory(current);
            // The generic simulation bar starts and resets the experiment on Play.
            // This lesson already owns its playback and reset state.
            canvas.Find("PanelExit").gameObject.SetActive(false);
            canvas.Find("PanelControls").gameObject.SetActive(false);
            backLabel = LessonButton(canvas, "Leave lesson", 0, 0, 210, manager.LoadPreviousScene);
            // A standalone experiment build has no menu to return to.
            if (UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings == 1)
                backLabel.transform.parent.gameObject.SetActive(false);
            resetLabel = LessonButton(canvas, "Restart lesson", 0, 0, 255, flow.OnReset);
            var reset = (RectTransform)resetLabel.transform.parent;
            reset.anchorMin = reset.anchorMax = Vector2.zero;
            reset.anchoredPosition = new Vector2(400, 60);
            reset.sizeDelta = new Vector2(255, 74);
            Tint(resetLabel, navy, Color.white);
            Tint(backLabel, navy, Color.white);
        }

        private static void Visible(CanvasGroup group, bool visible)
        {
            float opacity = visible ? 1f : 0f;
            if (group.alpha != opacity) group.alpha = opacity;
            if (group.blocksRaycasts != visible) group.blocksRaycasts = visible;
        }

        private void LateUpdate()
        {
            bool open = flow.theoryWindow.IsOpen;
            if (!flow.Busy) milkTool.ShowAtSource(flow.CanTakePipette);
            if (backLabel && navigationShowsTheory != open)
            {
                navigationShowsTheory = open;
                var back = (RectTransform)backLabel.transform.parent;
                back.anchorMin = back.anchorMax = open ? Vector2.up : Vector2.zero;
                back.anchoredPosition = open ? new Vector2(188, -38) : new Vector2(148, 60);
                back.sizeDelta = new Vector2(210, open ? 58 : 74);
                resetLabel.transform.parent.gameObject.SetActive(!open);
            }
            if (backLabel)
            {
                backLabel.text = L("Back", "Zurück", "Назад");
                resetLabel.text = L("Restart", "Neustart", "Спочатку");
            }
            UpdateDesk(open);
            Visible(hud, !open && (journalOpen || flow.Phase == MP_Phase.Done));
            Visible(graph, !open);
            Visible(frame, !open);
            Visible(dialogue, !open && flow.Phase != MP_Phase.Done);
            if (open)
            {
                card.localScale = Vector3.one * Mathf.Min(1f, (canvas.rect.height - 136f) / card.rect.height,
                    (canvas.rect.width - 64f) / card.rect.width);
                if (lessonLanguage != CurrentLessonLanguage)
                    RefreshLesson();
                if (flow.Phase != MP_Phase.Theory)
                    startLabel.text = MilkHints.T("mp_theory_close", "Close");
            }
            bool curve = flow.Phase == MP_Phase.Curve;
            bool measured = flow.Phase == MP_Phase.Sample && flow.Step == 7 && flow.controller.SampleMeasured;
            if (trend.gameObject.activeSelf != curve) trend.gameObject.SetActive(curve);
            if (read.gameObject.activeSelf != measured) read.gameObject.SetActive(measured);
            trend.interactable = read.interactable = theory.interactable = !flow.Busy;
            auto.interactable = !flow.Busy && flow.Step == 0;
            bool done = flow.Phase == MP_Phase.Done;
            if (expanded == done) return;
            expanded = done;
            table.gameObject.SetActive(!done);
            results.anchoredPosition = new Vector2(16, done ? -230 : -256);
            results.sizeDelta = new Vector2(720, done ? 190 : 164);
            result.rectTransform.anchoredPosition = new Vector2(done ? 30 : 380, done ? -232 : -258);
            result.rectTransform.sizeDelta = new Vector2(done ? 692 : 350, done ? 186 : 160);
            result.fontSizeMax = done ? 23 : 20;
            result.fontStyle = done ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
