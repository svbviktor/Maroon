using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    // One target per moving part. The same colliders serve the mouse and the VR pointer.
    public sealed class StudioInstrumentControl : MonoBehaviour
    {
        private MilkExperimentFlow flow;
        private bool lid;

        internal static void Bind(Renderer part, MilkExperimentFlow owner, bool isLid)
        {
            var control = part.gameObject.AddComponent<StudioInstrumentControl>();
            control.flow = owner;
            control.lid = isLid;

            var box = part.gameObject.AddComponent<BoxCollider>();
            var scale = part.transform.lossyScale;
            float minimum = isLid ? .014f : .033f;
            box.center = part.localBounds.center;
            box.size = Vector3.Max(part.localBounds.size, new Vector3(
                minimum / Mathf.Abs(scale.x), minimum / Mathf.Abs(scale.y), minimum / Mathf.Abs(scale.z)));
        }

        public void Press()
        {
            if (lid) flow.OnLidClicked();
            else flow.OnSpectroClicked();
        }

        private void OnMouseDown()
        {
            // A UI action over the instrument must only fire once, on button release.
            var system = EventSystem.current;
            if (system)
            {
                var hits = new List<RaycastResult>();
                system.RaycastAll(new PointerEventData(system) { position = Input.mousePosition }, hits);
                foreach (var hit in hits)
                    if (hit.gameObject.GetComponentInParent<Selectable>()) return;
            }
            Press();
        }
    }
}
