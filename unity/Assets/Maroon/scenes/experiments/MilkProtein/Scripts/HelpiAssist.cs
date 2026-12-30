// HelpiAssist — the Helpi help character becomes an on-demand assistant.
//
// Clicking Helpi shows a detailed help for the CURRENT step (what to do, why, which object to
// click). If the student clicks again without making progress, Helpi offers to do the step
// for them - the panel then shows the button "Do it for me" (the student stays in control).
//
// The Helpi object is a UI element, so it needs a Button (UI does not receive OnMouseDown).
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    public class HelpiAssist : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private Button button;
        [SerializeField] private MilkExperimentFlow flow;

        private void Start()
        {
            if (button == null) button = GetComponent<Button>();
            if (flow == null) flow = FindObjectOfType<MilkExperimentFlow>();
            if (button != null) button.onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            if (flow == null) return;
            flow.RequestAssistance();
        }
    }
}
