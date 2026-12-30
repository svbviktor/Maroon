using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Maroon.Experiments.AcousticResonance
{
    public sealed class AcousticDesktop : MonoBehaviour
    {
        public Camera view;
        public AcousticBench bench;
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        PointerEventData pointer;
        Transform hover;
        MaterialPropertyBlock glow;
        bool framed;

        void OnEnable()
        {
            glow = new MaterialPropertyBlock();
            // Only the acoustic bench owns this surface. Keep the shared room prefab intact.
            var top = transform.Find("Table/TableTop");
            if (!top) return;
            var material = Resources.Load<Material>("AcousticWorktop");
            var mesh = Resources.Load<Mesh>("AcousticWorktopMesh");
            if (!material || !mesh) return;
            top.GetComponent<MeshFilter>().sharedMesh = mesh;
            top.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        void Frame()
        {
            // Lens shift keeps the tube circular in cross-section even when the
            // instrument is framed off centre. All dimensions use one scale.
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            if (scale <= 0) return;
            bool detail = bench.panel.Enlarged;
            float size = bench.transform.lossyScale.x;
            float distance = Mathf.Max(view.nearClipPlane + size, size * (detail ? 2.9f : 3.8f));
            var rotation = bench.transform.rotation * Quaternion.Euler(detail ? 17 : 12, detail ? 38 : 23, 0);
            var focus = bench.transform.TransformPoint(detail ? new Vector3(-.06f,0,0) : new Vector3(-.10f,0,0));
            view.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
            float near = view.nearClipPlane;
            float pixel = near / distance * size * (detail ? 2.65f/1420 : 2.64f/952) / scale;
            float x = Screen.width * .5f - (detail ? 0 : 302) * scale;
            float y = Screen.height * .5f + (detail ? -36 : 206) * scale;
            view.projectionMatrix = Matrix4x4.Frustum(-x*pixel,(Screen.width-x)*pixel,
                -y*pixel,(Screen.height-y)*pixel,near,view.farClipPlane);
            framed = true;
        }

        // The stock Maroon scroll mask receives pointer hits even where its
        // content is empty. Exempt only the two masks, never their controls.
        static bool EmptyMask(Transform item)
        {
            if (item.name != "Viewport" || !item.parent || item.parent.name != "Scroll View") return false;
            var scroll = item.parent.GetComponent<ScrollRect>();
            if (!scroll || scroll.viewport != item) return false;
            var panel = item.parent.parent;
            if (panel && panel.name == "PanelScrollView") panel = panel.parent;
            return panel && panel.parent && panel.parent.name == "UI" &&
                (panel.name == "PanelLeft" || panel.name == "PanelRight");
        }

        public Transform Pick(Vector2 position)
        {
            if (!bench.panel.ObjectsEnabled || !view.pixelRect.Contains(position)) return null;
            var events = EventSystem.current;
            if (!events) return null;
            if (pointer == null) pointer = new PointerEventData(events);
            pointer.position = position;
            events.RaycastAll(pointer,hits);
            foreach (var hit in hits)
                if (hit.module is GraphicRaycaster && !EmptyMask(hit.gameObject.transform)) return null;
            if (!Physics.Raycast(view.ScreenPointToRay(position), out var target)) return null;
            if (target.transform.IsChildOf(bench.phone)) return bench.phone;
            if (!bench.Session.Recording && target.transform.IsChildOf(bench.cap)) return bench.cap;
            return null;
        }

        void Highlight(Transform part, bool on)
        {
            if (!part) return;
            foreach (var surface in part.GetComponentsInChildren<Renderer>())
            {
                if (!surface.sharedMaterial || !surface.sharedMaterial.HasProperty("_Color")) continue;
                if (!on) { surface.SetPropertyBlock(null); continue; }
                glow.SetColor("_Color",Color.Lerp(surface.sharedMaterial.color,AcousticPanel.Mint,.48f));
                surface.SetPropertyBlock(glow);
            }
        }

        public void Press(Vector2 position)
        {
            var part = Pick(position);
            if (part == bench.phone) bench.TogglePhone();
            else if (part == bench.cap) bench.ToggleCap();
        }

        void LateUpdate()
        {
            if (!view || !bench || !bench.panel.Surface) return;
            Frame();
            var part = Pick(Input.mousePosition);
            if (hover != part)
            {
                Highlight(hover,false);
                hover = part;
                Highlight(hover,true);
                bench.panel.Hover(hover);
            }
            if (Input.GetMouseButtonDown(0)) Press(Input.mousePosition);
        }

        void OnDisable()
        {
            Highlight(hover,false);
            hover = null;
            if (view && framed) view.ResetProjectionMatrix();
        }
    }
}
