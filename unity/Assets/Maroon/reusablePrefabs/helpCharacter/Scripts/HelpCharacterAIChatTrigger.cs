using UnityEngine;

namespace HelpCharacter
{
    public class HelpCharacterAIChatTrigger : MonoBehaviour
    {
        [Tooltip("Direct reference to OpenRouterChatMultilang, or left empty to find automatically")]
        [SerializeField] private OpenRouterChatMultilang _aiChat;

        private void Start()
        {
            if (_aiChat == null)
                _aiChat = FindObjectOfType<OpenRouterChatMultilang>(true);
        }

        private void OnMouseDown()
        {
            if (_aiChat == null)
                _aiChat = FindObjectOfType<OpenRouterChatMultilang>(true);

            if (_aiChat != null)
            {
                _aiChat.ToggleChat();
            }
        }
    }
}
