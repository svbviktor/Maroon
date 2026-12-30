using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Maroon.ScoreView
{
    public class ExperimentScoreView : MonoBehaviour
    {
        [SerializeField] private ExperimentScore _experimentScore;

        [SerializeField] private TMP_Text experimenNameText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private GameObject[] stars = new GameObject[3];

        public ExperimentScore ExperimentScore
        {
            get => _experimentScore;
            set
            {
                _experimentScore = value;
                _experimentScore?.OnScoreChange.AddListener(UpdateScoreView);
                UpdateScoreView();
            }
        }

        public string TitleKey { get; set; }
        private GEAR.Localization.LanguageManager manager;

        private void UpdateTitle(SystemLanguage _ = SystemLanguage.English)
        {
            if (!experimenNameText || !ExperimentScore) return;
            var title = manager && !string.IsNullOrEmpty(TitleKey) ? manager.GetString(TitleKey) : null;
            experimenNameText.text = string.IsNullOrEmpty(title) || title == TitleKey ? ExperimentScore.ExperimentName : title;
        }

        private void OnDestroy()
        {
            if (manager) manager.OnLanguageChanged.RemoveListener(UpdateTitle);
        }

        private void Start()
        {
            manager = GEAR.Localization.LanguageManager.Instance;
            if (manager) manager.OnLanguageChanged.AddListener(UpdateTitle);
            ExperimentScore?.OnScoreChange.AddListener(UpdateScoreView);
            UpdateScoreView();
        }

        public void UpdateScoreView()
        {
            if(ExperimentScore == null) return;
            for (var starIndex = 0; starIndex < 3; starIndex++)
            {
                var starColor = ExperimentScore.Score >= (ExperimentScore.MaxScore / 3f) * (starIndex + 1)
                    ? Color.yellow
                    : Color.gray;

                var starImage = stars[starIndex].GetComponent<Image>();
                if (starImage) starImage.color = starColor;

                var starRenderer = stars[starIndex].GetComponent<Renderer>();
                if (starRenderer) starRenderer.material.SetColor("_Color", starColor);
            }

            UpdateTitle();
            if (scoreText) scoreText.text = $"{_experimentScore.Score}/{_experimentScore.MaxScore}";
        }
    }
}
