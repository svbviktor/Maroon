using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using Maroon.GlobalEntities;

namespace Maroon.UI
{
    public enum MessageIcon
    {
        MI_None,
        MI_Ok,
        MI_Warning,
        MI_Error,
        MI_Hint
    }
    
    public class Message
    {
        public MessageIcon Icon { get; set; }
        public string Text { get; set; }
        public string TranslationKey { get; set; }
        public Color Color { get; set; }

        public Message(string text, MessageIcon icon = MessageIcon.MI_None) : this(text, Color.black, icon) { }

        public Message(string text, Color color, MessageIcon icon = MessageIcon.MI_None )
        {
            Text = text;
            Color = color;
            Icon = icon;
        }
    }

    public class DialogueManager : MonoBehaviour
    {
        [SerializeField]
        private DialogueView dialogView;
        [SerializeField] [Range(0.001f, 0.05f)]
        private float letterPause = 0.01f;
        [SerializeField]
        private AudioClip typeSound;

        [Range(2f, 10f)] [SerializeField] private float minMessageTime = 2f;

        private IEnumerator _coroutine;        private readonly Queue<Message> _messages = new Queue<Message>();

        public bool TypeMessageRunning { get; private set; }
        public bool FollowCurrentStep { get; set; }

        private GEAR.Localization.LanguageManager language;
        private Message displayed;
        private int visibleLetters;

        public void ShowLocalizedMessage(string key)
        {
            ShowMessage(new Message(language ? language.GetString(key) : key) { TranslationKey = key });
        }

        private void RefreshMessage(SystemLanguage current)
        {
            if (displayed == null || string.IsNullOrEmpty(displayed.TranslationKey) || !dialogView || !dialogView.IsActive) return;
            var previousLength = displayed.Text.Length;
            displayed.Text = language.GetString(displayed.TranslationKey, current);
            visibleLetters = previousLength == 0 ? displayed.Text.Length :
                Mathf.RoundToInt((float)visibleLetters / previousLength * displayed.Text.Length);
            dialogView.ShowMessage(displayed.Text.Substring(0, visibleLetters));
        }

        private void OnDestroy()
        {
            if (language) language.OnLanguageChanged.RemoveListener(RefreshMessage);
        }

        private void Awake()
        {
            if (!dialogView)
            {
                Debug.LogError("DialogueManager::Awake: There is no dialogue view.");
                return;
            }
            language = GEAR.Localization.LanguageManager.Instance;
            if (language) language.OnLanguageChanged.AddListener(RefreshMessage);
            dialogView.SetActive(false);
        }

        private void Update()
        {
            if (!dialogView)
                return;

            if (!FollowCurrentStep && dialogView.IsActive && Input.GetMouseButtonDown(0))
            {
                StopCoroutine(_coroutine);
                dialogView.SetActive(false);
                TypeMessageRunning = false;
            }

            if (_messages.Count > 0 && !TypeMessageRunning)
            {
                _coroutine = TypeMessage(_messages.Dequeue());
                StartCoroutine(_coroutine);
            }
        }

        public void ShowMessage(string message)
        {
            ShowMessage(new Message(message));
        }

        public void ShowMessage(Message message)
        {
            if (FollowCurrentStep)
            {
                _messages.Clear();
                if (_coroutine != null) StopCoroutine(_coroutine);
                TypeMessageRunning = false;
            }
            _messages.Enqueue(message);
        }

        //Function to display text letter-by-letter
        private IEnumerator TypeMessage(Message message)
        {
            TypeMessageRunning = true;

            dialogView.SetActive(true);
            if (!FollowCurrentStep) SoundManager.Instance.PlaySoundEffect(typeSound);

            displayed = message;
            if (language && !string.IsNullOrEmpty(message.TranslationKey)) message.Text = language.GetString(message.TranslationKey);
            visibleLetters = 0;
            dialogView.ClearMessage();
            dialogView.SetTextColor(message.Color);
            dialogView.SetIcon(message.Icon);

            while (visibleLetters < message.Text.Length)
            {
                if (!dialogView.IsActive)
                {
                    TypeMessageRunning = false;
                    yield break;
                }

                dialogView.ShowMessage(message.Text.Substring(0, ++visibleLetters));

                yield return new WaitForSeconds(letterPause);
            }

            if (FollowCurrentStep) { TypeMessageRunning = false; yield break; }
            yield return new WaitForSeconds(Mathf.Max(minMessageTime, letterPause * 5f * message.Text.Length));
            dialogView.SetActive(false);
            TypeMessageRunning = false;
        }
    }
}
