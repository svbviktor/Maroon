using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XRSettings = UnityEngine.XR.XRSettings;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace DAAD.MilkProtein
{
    // Only the .vr scene owns a rig. Keep the desktop view for editor runs without a headset.
    [DefaultExecutionOrder(-10000)]
    public sealed partial class StudioVR : MonoBehaviour
    {
        public Player player;
        public Camera desktop;
        public Camera headset;
        public Canvas panel;
        public MilkExperimentFlow flow;
        public Material laserMaterial;
        public GameLabGraz.QuestManager.QuestManager quests;
        private MP_Phase previousPhase;

        private RectTransform surface;
        private GraphicRaycaster graphics;
        private PointerEventData pointer;
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private readonly RaycastHit[] objects = new RaycastHit[32];
        private LineRenderer beam;
        private Hand current;
        private Selectable hover;
        private Selectable pressed;

        private void Awake()
        {
            if (!XRSettings.isDeviceActive && !SteamVR.active)
            {
                // In the editor the desktop camera and desktop EventSystem own input.
                var room = player.transform.parent;
                player.gameObject.SetActive(false);
                room.Find("Teleporting").gameObject.SetActive(false);
                room.Find("Environment/TeleportPoints").gameObject.SetActive(false);
                room.Find("UserInterface").gameObject.SetActive(false);
                return;
            }

            desktop.gameObject.SetActive(false);
            panel.worldCamera.enabled = false;
            panel.GetComponentInChildren<EventSystem>().gameObject.SetActive(false);
            ConfigurePanel(headset);
            beam = gameObject.AddComponent<LineRenderer>();
            beam.sharedMaterial = laserMaterial;
            beam.startWidth = .002f;
            beam.endWidth = .004f;
            beam.positionCount = 2;
            beam.enabled = false;
            CreateSocketMarker();
        }

        private void ConfigurePanel(Camera eye)
        {
            panel.GetComponent<CanvasScaler>().enabled = false;
            panel.renderMode = RenderMode.WorldSpace;
            panel.worldCamera = eye;
            surface = (RectTransform)panel.transform;
            surface.sizeDelta = new Vector2(2560, 1440);
            surface.pivot = Vector2.one * .5f;
            surface.SetPositionAndRotation(new Vector3(1.55f, 1.76f, .05f), Quaternion.Euler(0, 90, 0));
            surface.localScale = Vector3.one * .00072f;
            graphics = panel.GetComponent<GraphicRaycaster>();
            var board = new GameObject("Panel backing", typeof(RectTransform), typeof(Image));
            board.layer = panel.gameObject.layer;
            var rect = (RectTransform)board.transform;
            rect.SetParent(surface, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(24, 24);
            var image = board.GetComponent<Image>();
            image.color = new Color32(19, 49, 67, 235);
            image.raycastTarget = false;
        }

        private static bool Trigger(Hand hand)
        {
            return hand.uiInteractAction.GetState(hand.handType) || hand.grabPinchAction.GetState(hand.handType);
        }

        private System.Collections.IEnumerator Start()
        {
            // QuestManager and its view both initialize in Start. If the view subscribed
            // after the initial read, give it the already loaded data once.
            yield return null;
            if (quests.MainQuests.Count > 0 && !quests.MainQuests[0].QuestBody)
                GameLabGraz.QuestManager.QuestManager.OnQuestsRead.Invoke();
        }

        private void LateUpdate()
        {
            if (flow.Phase == MP_Phase.Theory && previousPhase != MP_Phase.Theory)
            {
                // The package clears MainQuests but appends to SubQuests on reload.
                quests.SubQuests.Clear();
                quests.ResetQuests();
            }
            previousPhase = flow.Phase;
            if (!beam) return;
            if (!EventSystem.current || !SteamVR.active)
            {
                CancelGrab();
                beam.enabled = false;
                return;
            }
            if (pressed && !Tracked(current))
            {
                pressed.OnPointerUp(pointer);
                pressed = null;
            }
            // Keep the ray on the hand that started a drag until that trigger is released.
            if (!pressed && !picked && !pickedTool)
            {
                current = player.rightHand;
                var left = player.leftHand;
                if (Tracked(left) && (!Tracked(current) || Trigger(left) || Grip(left))) current = left;
            }
            if (!Tracked(current))
            {
                CancelGrab();
                beam.enabled = false;
                return;
            }

            var ray = new Ray(current.transform.position, current.transform.forward);
            if (picked || pickedTool)
            {
                if (current.currentAttachedObject || flow.theoryWindow.IsOpen)
                    CancelGrab();
                else
                    AdvanceGrab(ray, gripGrab ? Grip(current) : Trigger(current), Time.unscaledTime);
                beam.enabled = false;
                return;
            }
            bool down = current.uiInteractAction.GetStateDown(current.handType) ||
                        current.grabPinchAction.GetStateDown(current.handType);
            if (!pressed && !flow.Busy && !flow.theoryWindow.IsOpen)
            {
                if (current.currentAttachedObject || current.hoveringInteractable)
                {
                    beam.enabled = false;
                    return;
                }
                bool gripDown = current.grabGripAction.GetStateDown(current.handType);
                if ((gripDown || down) && PickNearby(ray, gripDown))
                {
                    beam.enabled = false;
                    return;
                }
            }
            float distance = Point(ray, down, Trigger(current));
            beam.enabled = true;
            beam.SetPosition(0, ray.origin);
            beam.SetPosition(1, ray.GetPoint(distance));
        }

        // Project the controller ray onto the panel, not the headset's gaze ray.
        private float Point(Ray ray, bool down, bool held)
        {
            if (pointer == null) pointer = new PointerEventData(EventSystem.current);
            Selectable target = null;
            var plane = new Plane(surface.forward, surface.position);
            bool onPlane = plane.Raycast(ray, out float distance);
            if (onPlane)
            {
                var point = ray.GetPoint(distance);
                pointer.position = panel.worldCamera.WorldToScreenPoint(point);
                hits.Clear();
                graphics.Raycast(pointer, hits);
                foreach (var hit in hits)
                {
                    target = hit.gameObject.GetComponentInParent<Selectable>();
                    if (target) break;
                }
            }

            if (hover != target)
            {
                if (hover) hover.OnPointerExit(pointer);
                hover = target;
                if (hover) hover.OnPointerEnter(pointer);
            }
            if (down && target && target.IsInteractable())
            {
                pressed = target;
                pressed.OnPointerDown(pointer);
            }
            if (held && pressed is Slider slider && onPlane)
            {
                var track = (RectTransform)slider.handleRect.parent;
                var local = track.InverseTransformPoint(ray.GetPoint(distance));
                slider.normalizedValue = Mathf.InverseLerp(track.rect.xMin, track.rect.xMax, local.x);
            }
            if (!held && pressed)
            {
                pressed.OnPointerUp(pointer);
                if (pressed == target && pressed is Button button) button.OnPointerClick(pointer);
                pressed = null;
            }
            if (target || pressed || flow.theoryWindow.IsOpen) return onPlane ? distance : 2f;
            return PointAtBench(ray, down);
        }

        private float PointAtBench(Ray ray, bool select)
        {
            int count = Physics.RaycastNonAlloc(ray, objects, 3f);
            float nearest = 3f;
            Component selected = null;
            for (int i = 0; i < count; i++)
            {
                var hit = objects[i];
                if (hit.distance >= nearest) continue;
                Component item = hit.collider.GetComponentInParent<Cuvette>();
                if (!item) item = hit.collider.GetComponentInParent<LabBottle>();
                if (!item) item = hit.collider.GetComponent<StudioInstrumentControl>();
                if (!item) item = hit.collider.GetComponent<StudioMilkPipette>();
                if (!item) continue;
                selected = item;
                nearest = hit.distance;
            }
            if (select && !flow.Busy)
            {
                if (selected is Cuvette cell && cell.interactable)
                {
                    if (!PrepareGrab(cell, false, Time.unscaledTime)) flow.OnObjectClicked(cell);
                }
                else if (selected is LabBottle bottle && bottle.interactable) flow.OnBottleClicked(bottle.bottleId);
                else if (selected is StudioInstrumentControl control) control.Press();
                else if (selected is StudioMilkPipette tool) PrepareTool(tool, false);
            }
            return nearest;
        }
    }
}
