// LabBottle — a clickable reagent bottle (milk, biuret reagent, distilled water, egg white).
// Clicks are delegated to the MilkExperimentFlow so the experiment advances
// by interacting with 3D objects, not by flipping UI slides.
// Uses OnMouseDown (mouse + VR laser pointer), same as Maroon's OpenBurette.
using UnityEngine;

namespace DAAD.MilkProtein
{
    public class LabBottle : MonoBehaviour
    {
        [Tooltip("Bottle id: 'milk', 'reagent', 'water' or 'eggwhite'.")]
        public string bottleId = "milk";

        [Tooltip("Volume of the bottle in ml (shown in the hint).")]
        public float volumeMl = 100f;

        public MilkExperimentFlow flow;
        public bool interactable = true;

        private void OnMouseDown()
        {
            if (!interactable) return;
            if (flow == null) flow = FindObjectOfType<MilkExperimentFlow>();
            if (flow != null) flow.OnBottleClicked(bottleId);
        }
    }
}
