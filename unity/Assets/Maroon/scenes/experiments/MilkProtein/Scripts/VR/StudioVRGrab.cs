using UnityEngine;
using Valve.VR.InteractionSystem;

namespace DAAD.MilkProtein
{
    public sealed partial class StudioVR
    {
        private const float HoldTime = .22f;
        private const float PickupRadius = .065f;
        private const float SocketRadius = .055f;
        private readonly Collider[] nearby = new Collider[32];
        private Cuvette picked;
        private StudioMilkPipette pickedTool;
        private bool gripGrab, lifted;
        private float pressTime;
        private LineRenderer socketMarker;
        private Material markerMaterial;

        private void OnDestroy()
        {
            if (markerMaterial) Destroy(markerMaterial);
        }

        private static bool Tracked(Hand hand) =>
            hand && hand.trackedObject && hand.isActive && hand.isPoseValid;

        private static bool Grip(Hand hand) => hand.grabGripAction.GetState(hand.handType);

        private void OnEnable() => Teleport.PlayerPre.AddListener(BeforeTeleport);

        private void OnDisable()
        {
            Teleport.PlayerPre.RemoveListener(BeforeTeleport);
            CancelGrab();
        }

        private void BeforeTeleport(TeleportMarkerBase marker) => CancelGrab();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelGrab();
        }

        // Do not attach a SteamVR Throwable: the experiment owns the cuvette's pose.
        private bool PickNearby(Ray ray, bool grip)
        {
            Vector3 palm = ray.GetPoint(.055f);
            int count = Physics.OverlapSphereNonAlloc(palm, PickupRadius, nearby);
            float best = float.PositiveInfinity;
            Cuvette nearest = null;
            StudioInstrumentControl control = null;
            for (int i = 0; i < count; i++)
            {
                if (nearby[i].TryGetComponent<StudioMilkPipette>(out var tool) && PrepareTool(tool, grip))
                    return true;
                if (!grip && nearby[i].TryGetComponent<StudioInstrumentControl>(out var part)
                    && (nearby[i].ClosestPoint(palm) - palm).sqrMagnitude <= .025f * .025f)
                    control = part;
                var cell = nearby[i].GetComponentInParent<Cuvette>();
                if (!cell || !cell.interactable) continue;
                float distance = (cell.transform.position - palm).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = cell;
            }
            if (nearest && PrepareGrab(nearest, grip, Time.unscaledTime)) return true;
            if (!control) return false;
            control.Press();
            return true;
        }

        private bool PrepareTool(StudioMilkPipette tool, bool grip)
        {
            if (picked || pickedTool || !flow.CanTakePipette) return false;
            pickedTool = tool;
            pressTime = Time.unscaledTime;
            gripGrab = grip;
            return true;
        }

        private bool PrepareGrab(Cuvette cell, bool grip, float now)
        {
            if (picked || pickedTool || !flow.CanPickUpCuvette(cell)) return false;
            picked = cell;
            pressTime = now;
            gripGrab = grip;
            return true;
        }

        private void AdvanceGrab(Ray ray, bool held, float now)
        {
            if (pickedTool)
            {
                AdvanceTool(ray, held, now);
                return;
            }
            if (!lifted)
            {
                if (!flow.CanPickUpCuvette(picked))
                {
                    CancelGrab();
                    return;
                }
                if (!gripGrab && now - pressTime < HoldTime)
                {
                    if (held) return;
                    var tapped = picked;
                    CancelGrab();
                    flow.OnObjectClicked(tapped);
                    return;
                }
                if (!flow.BeginCuvetteDrag(picked))
                {
                    CancelGrab();
                    return;
                }
                lifted = true;
            }

            // Reset or loss of focus can end the drag between controller frames.
            if (!flow.IsCarrying(picked))
            {
                CancelGrab();
                return;
            }

            Vector3 socket = flow.spectro.SocketPosition;
            Vector3 palm = ray.GetPoint(.055f);
            Vector3 delta = palm - socket;
            bool aligned = delta.x * delta.x + delta.z * delta.z <= SocketRadius * SocketRadius
                && delta.y >= -.025f && delta.y <= .14f;

            // Keep the glass upright and clear of the bench and instrument housing.
            bool aboveInstrument = Mathf.Abs(delta.x) < .16f && Mathf.Abs(delta.z + .09f) < .25f;
            palm.y = Mathf.Max(palm.y, socket.y + (aboveInstrument ? .085f : -.055f));
            picked.transform.position = aligned ? socket + Vector3.up * .085f : palm;
            ShowSocket(socket, aligned);

            if (held) return;
            flow.ReleaseCuvette(picked, aligned);
            ClearGrab();
        }

        private void AdvanceTool(Ray ray, bool held, float now)
        {
            if (!lifted)
            {
                if (!flow.CanTakePipette) { ClearGrab(); return; }
                if (!gripGrab && now - pressTime < HoldTime)
                {
                    if (held) return;
                    ClearGrab();
                    flow.DoNextStep();
                    return;
                }
                if (!pickedTool.Take()) { ClearGrab(); return; }
                lifted = true;
            }
            if (!flow.CarryingPipette) { ClearGrab(); return; }
            bool aligned = pickedTool.MoveHand(ray.GetPoint(.055f));
            ShowSocket(pickedTool.Rim, aligned, StudioMilkPipette.Radius, .008f);
            if (held) return;
            pickedTool.Release(aligned);
            ClearGrab();
        }

        private void CancelGrab()
        {
            if (pickedTool && lifted) pickedTool.Release(false);
            else if (flow && lifted) flow.ReleaseCuvette(picked, false);
            ClearGrab();
        }

        private void ClearGrab()
        {
            picked = null;
            pickedTool = null;
            lifted = gripGrab = false;
            if (socketMarker) socketMarker.enabled = false;
        }

        private void CreateSocketMarker()
        {
            var marker = new GameObject("Cuvette socket guide");
            marker.transform.SetParent(transform, false);
            socketMarker = marker.AddComponent<LineRenderer>();
            markerMaterial = new Material(laserMaterial) { color = Color.white };
            socketMarker.sharedMaterial = markerMaterial;
            socketMarker.useWorldSpace = false;
            socketMarker.loop = true;
            socketMarker.positionCount = 32;
            for (int i = 0; i < socketMarker.positionCount; i++)
            {
                float angle = 2 * Mathf.PI * i / socketMarker.positionCount;
                socketMarker.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * SocketRadius);
            }
            socketMarker.enabled = false;
        }

        private void ShowSocket(Vector3 socket, bool aligned, float radius = SocketRadius, float height = .06f)
        {
            if (!socketMarker) return;
            socketMarker.transform.position = socket + Vector3.up * height;
            socketMarker.transform.localScale = Vector3.one * (radius / SocketRadius);
            socketMarker.startWidth = socketMarker.endWidth = aligned ? .007f : .003f;
            socketMarker.startColor = socketMarker.endColor = aligned ? Color.green : Color.yellow;
            socketMarker.enabled = true;
        }
    }
}
