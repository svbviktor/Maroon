using UnityEngine;

namespace DAAD.MilkProtein
{
    // The existing dispensing animation owns this same model after a successful drop.
    public sealed class StudioMilkPipette : MonoBehaviour
    {
        private MilkExperimentFlow flow;
        private Transform barrel;
        private BoxCollider handle;
        private Camera view;
        private Vector2 pressPoint;
        private bool aligned;
        public const float Radius = .04f;
        public Vector3 Rim => StudioPresentation.Inlet(flow.PipetteTarget.transform);
        private Vector3 Tip => Rim + Vector3.up * StudioPresentation.PourHeight;
        private float FrameRadius => Mathf.Max(22f, view.pixelHeight * .05f);

        internal void Setup(MilkExperimentFlow owner, Transform body)
        {
            flow = owner;
            barrel = body;
            handle = gameObject.AddComponent<BoxCollider>();
            handle.center = Vector3.up * .075f;
            handle.size = new Vector3(.038f, .11f, .038f);
        }

        internal void ShowAtSource(bool visible)
        {
            if (visible && !gameObject.activeSelf)
            {
                transform.position = StudioPresentation.Inlet(flow.PipetteSource.transform) - Vector3.up * .012f;
                StudioPresentation.Tint(barrel, new Color(.46f, .78f, .86f));
                handle.enabled = true;
            }
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        internal void EndInput()
        {
            view = null;
            handle.enabled = false;
        }

        public bool Take()
        {
            if (!isActiveAndEnabled || !handle.enabled || !flow.BeginPipetteDrag()) return false;
            handle.enabled = false;
            StudioPresentation.Tint(barrel, StudioPresentation.LiquidColor(flow.PipetteSource));
            return true;
        }

        public void Release(bool overTarget)
        {
            view = null;
            if (!flow.CarryingPipette) return;
            flow.ReleasePipette(overTarget);
            if (!flow.Busy) ShowAtSource(false);
        }

        public bool MoveHand(Vector3 palm)
        {
            // Hold the vertical pipette by its grip. Snap the tip, not the controller.
            Vector3 tip = palm - Vector3.up * .099f;
            var delta = tip - Rim;
            bool near = delta.x * delta.x + delta.z * delta.z <= Radius * Radius
                && delta.y >= -.035f && delta.y <= .115f;
            tip.y = Mathf.Max(tip.y, Rim.y + .012f);
            transform.position = near ? Tip : tip;
            return near;
        }

        private void OnMouseDown()
        {
            if (!flow.CanTakePipette || UnityEngine.XR.XRSettings.isDeviceActive) return;
            view = Camera.main;
            pressPoint = Input.mousePosition;
        }

        private void Update()
        {
            if (!view) return;
            if (flow.theoryWindow.IsOpen || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                Release(false);
                return;
            }
            MovePointer(Input.mousePosition, !Input.GetMouseButton(0));
        }

        private void MovePointer(Vector2 point, bool released)
        {
            if (!flow.CarryingPipette)
            {
                if (Vector2.Distance(pressPoint, point) < Mathf.Max(6f, view.pixelHeight * .008f))
                {
                    if (released)
                    {
                        view = null;
                        if (flow.CanTakePipette) flow.DoNextStep();
                    }
                    return;
                }
                if (!Take()) { view = null; return; }
            }

            var offset = point - (Vector2)view.WorldToScreenPoint(Rim);
            aligned = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) <= FrameRadius;
            var ray = view.ScreenPointToRay(point);
            var plane = new Plane(Vector3.up, Rim);
            if (plane.Raycast(ray, out float distance))
            {
                var travel = Vector3.ClampMagnitude(ray.GetPoint(distance) - Rim, .55f);
                transform.position = aligned ? Tip : Rim + travel + Vector3.up * .085f;
            }
            if (released) Release(aligned);
        }

        private void OnGUI()
        {
            if (view && flow.CarryingPipette && Event.current.type == EventType.Repaint)
                MilkExperimentFlow.DrawDropFrame(view.WorldToScreenPoint(Rim), FrameRadius, aligned);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Release(false);
        }

        private void OnDisable()
        {
            view = null;
            if (flow) flow.ReleasePipette(false);
        }
    }
}
