using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using GEAR.Localization;

namespace HelpCharacter
{
    /// <summary>
    /// AI Chat client for Maroon (Helpi AI Assistant) connected via OpenRouter proxy.
    /// Supports automatic experiment context detection and multilingual responses (en, uk, de).
    /// </summary>
    public class OpenRouterChatMultilang : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject chatPanel;
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private TMP_Text outputText;
        [SerializeField] private TMP_Text sendButtonLabel;
        [SerializeField] private TMP_Text placeholderLabel;
        [SerializeField] private TMP_Text experimentTitleLabel;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Button closeButton;

        [Header("Server Configuration")]
        [SerializeField] private string proxyUrl = "";
        [SerializeField] private string model = "nvidia/nemotron-3-ultra-550b-a55b:free";

        private string _currentLang = "en";
        private bool _isSending = false;

        private void Awake()
        {
            if (string.IsNullOrWhiteSpace(proxyUrl))
                proxyUrl = Environment.GetEnvironmentVariable("MAROON_CHAT_PROXY_URL");
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseChat);

            if (inputField != null)
                inputField.onSubmit.AddListener(OnInputSubmit);
        }

        private void Start()
        {
            if (LanguageManager.Instance != null)
            {
                LanguageManager.Instance.OnLanguageChanged.AddListener(OnLanguageChanged);
                UpdateCurrentLanguage(LanguageManager.Instance.CurrentLanguage);
            }
            else
            {
                UpdateCurrentLanguage(Application.systemLanguage);
            }

            ApplyLocalization();
            UpdateExperimentTitle();
        }

        private void OnDestroy()
        {
            if (LanguageManager.Instance != null)
                LanguageManager.Instance.OnLanguageChanged.RemoveListener(OnLanguageChanged);
        }

        public void ToggleChat()
        {
            if (chatPanel != null)
                SetChatActive(!chatPanel.activeSelf);
            else
                SetChatActive(!gameObject.activeSelf);
        }

        public void OpenChat()
        {
            SetChatActive(true);
        }

        public void CloseChat()
        {
            SetChatActive(false);
        }

        private void SetChatActive(bool active)
        {
            if (chatPanel != null)
                chatPanel.SetActive(active);
            else
                gameObject.SetActive(active);

            if (active)
            {
                UpdateExperimentTitle();
                ApplyLocalization();
                if (inputField != null)
                {
                    inputField.ActivateInputField();
                    inputField.Select();
                }
            }
        }

        private void OnLanguageChanged(SystemLanguage lang)
        {
            UpdateCurrentLanguage(lang);
            ApplyLocalization();
        }

        private void UpdateCurrentLanguage(SystemLanguage lang)
        {
            switch (lang)
            {
                case SystemLanguage.Ukrainian:
                    _currentLang = "uk";
                    break;
                case SystemLanguage.German:
                    _currentLang = "de";
                    break;
                default:
                    _currentLang = "en";
                    break;
            }
        }

        private void UpdateExperimentTitle()
        {
            if (experimentTitleLabel != null)
            {
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                string displayName = ExperimentPromptsConfig.GetExperimentDisplayName(sceneName);

                string prefix = _currentLang switch
                {
                    "uk" => "Хелпі — Помічник: ",
                    "de" => "Helpi — Assistent: ",
                    _ => "Helpi — Assistant: "
                };
                experimentTitleLabel.text = prefix + displayName;
            }
        }

        private void ApplyLocalization()
        {
            if (sendButtonLabel != null)
            {
                sendButtonLabel.text = _currentLang switch
                {
                    "uk" => "Надіслати",
                    "de" => "Senden",
                    _ => "Send"
                };
            }

            if (placeholderLabel != null)
            {
                placeholderLabel.text = _currentLang switch
                {
                    "uk" => "Запитайте щось про дослід...",
                    "de" => "Frage zum Experiment stellen...",
                    _ => "Ask about this experiment..."
                };
            }

            UpdateExperimentTitle();
        }

        private void OnInputSubmit(string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && !_isSending)
                OnSendButtonClicked();
        }

        public void OnSendButtonClicked()
        {
            if (_isSending || inputField == null || string.IsNullOrWhiteSpace(inputField.text))
                return;

            if (!Uri.TryCreate(proxyUrl, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps)
            {
                if (outputText != null)
                    outputText.text = _currentLang switch
                    {
                        "uk" => "Чат не налаштовано.",
                        "de" => "Der Chat ist nicht eingerichtet.",
                        _ => "Chat is not configured."
                    };
                return;
            }

            string userMessage = inputField.text.Trim();
            inputField.text = string.Empty;
            StartCoroutine(SendRequest(userMessage));
        }

        private IEnumerator SendRequest(string userPrompt)
        {
            _isSending = true;

            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string systemPrompt = ExperimentPromptsConfig.GetSystemPrompt(sceneName, _currentLang);

            string escapedSystem = EscapeJson(systemPrompt);
            string escapedUser = EscapeJson(userPrompt);

            string jsonBody = "{"
                + "\"model\":\"" + model + "\","
                + "\"lang\":\"" + _currentLang + "\","
                + "\"forceLanguage\":true,"
                + "\"messages\":["
                + "{\"role\":\"system\",\"content\":\"" + escapedSystem + "\"},"
                + "{\"role\":\"user\",\"content\":\"" + escapedUser + "\"}"
                + "]}";

            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

            UnityWebRequest request = new UnityWebRequest(proxyUrl, "POST")
            {
                uploadHandler = new UploadHandlerRaw(bodyRaw),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Content-Type", "application/json; charset=utf-8");

            if (outputText != null)
            {
                outputText.text = _currentLang switch
                {
                    "uk" => "<i>Хелпі думає...</i>",
                    "de" => "<i>Helpi denkt nach...</i>",
                    _ => "<i>Helpi is thinking...</i>"
                };
            }

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = request.downloadHandler.text;
                    OpenRouterResponse response = JsonUtility.FromJson<OpenRouterResponse>(json);
                    if (response?.choices != null && response.choices.Length > 0 && response.choices[0].message != null)
                    {
                        if (outputText != null)
                            outputText.text = response.choices[0].message.content;
                    }
                    else
                    {
                        if (outputText != null)
                        {
                            outputText.text = _currentLang switch
                            {
                                "uk" => "Не вдалося отримати відповідь від сервера.",
                                "de" => "Keine Antwort vom Server erhalten.",
                                _ => "Empty response received from the server."
                            };
                        }
                    }
                }
                catch (Exception e)
                {
                    if (outputText != null)
                        outputText.text = (LanguageManager.Instance ? LanguageManager.Instance.GetString("ChatParseError") : "Parse error") + ": " + e.Message;
                }
            }
            else
            {
                if (outputText != null)
                {
                    string errPrefix = _currentLang switch
                    {
                        "uk" => "Помилка зв'язку: ",
                        "de" => "Netzwerkfehler: ",
                        _ => "Network error: "
                    };
                    outputText.text = errPrefix + request.error;
                }
            }

            // Auto scroll down if scrollRect is attached
            if (scrollRect != null)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0f;
            }

            _isSending = false;
        }

        private string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }
    }

    [Serializable] public class OpenRouterMessage { public string role; public string content; }
    [Serializable] public class OpenRouterChoice { public OpenRouterMessage message; }
    [Serializable] public class OpenRouterResponse { public OpenRouterChoice[] choices; }
}
