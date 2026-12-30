using UnityEngine;
using UnityEngine.UI;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace DAAD.Polarization
{
    [DefaultExecutionOrder(-500)]
    public sealed class PolarizationVR : MonoBehaviour
    {
        public PolarizationBench bench;
        public Player player;
        public Camera headset, preview;
        public Material laser;
        readonly Collider[] rings = new Collider[2];
        readonly Cursor[] hands = { new Cursor(), new Cursor() };
        RectTransform board;
        Selectable[] controls;
        bool live;

        sealed class Cursor
        {
            public bool down, near;
            public int ring = -1;
            public float angle, depth;
            public Vector3 start;
            public Selectable control;
            public LineRenderer line;
        }

        void Awake()
        {
            bench.InVR = true;
            live = UnityEngine.XR.XRSettings.isDeviceActive || SteamVR.active;
            preview.gameObject.SetActive(!live);
            if (!live)
            {
                player.gameObject.SetActive(false);
                player.transform.parent.Find("Teleporting").gameObject.SetActive(false);
                player.transform.parent.Find("Environment/TeleportPoints").gameObject.SetActive(false);
                // Hand customization invokes Player.instance during Start, before any input.
                var drawer = player.transform.parent.Find(
                    "UserInterface/ShelveWithDrawer/MoveableShelve/HeightController/CustomizationDrawer/Controls");
                if (drawer)
                {
                    drawer.Find("HandSlider")?.gameObject.SetActive(false);
                    drawer.Find("Buttons_Hands")?.gameObject.SetActive(false);
                }
            }
            rings[0] = bench.polarizer.GetComponent<Collider>();
            rings[1] = bench.analyzer.GetComponent<Collider>();
            foreach (var h in hands)
            {
                h.line = new GameObject("Pointer").AddComponent<LineRenderer>();
                h.line.transform.SetParent(transform,false);
                h.line.sharedMaterial = laser;
                h.line.startWidth = .002f;
                h.line.endWidth = .004f;
                h.line.positionCount = 2;
                h.line.enabled = false;
            }
        }

        void Configure()
        {
            var canvas = bench.panel.Surface;
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = live ? headset : preview;
            board = (RectTransform)canvas.transform;
            board.sizeDelta = new Vector2(1600,900);
            board.SetPositionAndRotation(new Vector3(0,1.71f,1.78f),Quaternion.identity);
            board.localScale = Vector3.one * .0009f;
            var bg = new GameObject("Backing",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            bg.rectTransform.SetParent(board,false);
            bg.rectTransform.SetAsFirstSibling();
            bg.rectTransform.sizeDelta = board.sizeDelta + Vector2.one * 16;
            bg.color = new Color32(11,26,38,255);
            bg.raycastTarget = false;
            controls = board.GetComponentsInChildren<Selectable>(true);
            Canvas.ForceUpdateCanvases();
        }

        void LateUpdate()
        {
            if (!board && bench.panel.Surface) Configure();
            if (!board) return;
            if (live)
            {
                Read(0,player.leftHand);
                Read(1,player.rightHand);
            }
            else if (Application.isFocused)
                Sample(0,preview.ScreenPointToRay(Input.mousePosition),Input.GetMouseButton(0),false);
        }

        void Read(int id, Hand hand)
        {
            if (!hand || !hand.trackedObject || !hand.isActive || !hand.isPoseValid)
            {
                Cancel(hands[id]);
                return;
            }
            var side = hand.handType;
            bool trigger = hand.uiInteractAction.GetState(side) || hand.grabPinchAction.GetState(side);
            Sample(id,new Ray(hand.transform.position,hand.transform.forward),trigger,hand.grabGripAction.GetState(side));
        }

        // Testable boundary between SteamVR tracking and the two independent pointers.
        internal void Sample(int id, Ray ray, bool trigger, bool grip)
        {
            var h = hands[id];
            var other = hands[1-id];
            bool held = trigger || grip;
            Vector3 palm = ray.GetPoint(.055f);
            float distance = 4;
            int candidate = -1;
            float best = .045f;
            for (int i=0;i<2;i++)
            {
                float gap = Vector3.Distance(rings[i].ClosestPoint(palm),palm);
                if (gap < best) { best=gap; candidate=i; }
            }
            bool near = candidate>=0;
            if (!near && Physics.Raycast(ray,out var hit,distance))
            {
                distance = hit.distance;
                for (int i=0;i<2;i++) if (hit.collider==rings[i]) candidate=i;
            }

            Selectable target = null;
            var plane = new Plane(board.forward,board.position);
            if (!near && plane.Raycast(ray,out float d) && d<distance)
            {
                Vector3 point = ray.GetPoint(d);
                if (board.rect.Contains(board.InverseTransformPoint(point)))
                {
                    distance=d;
                    foreach (var c in controls)
                    {
                        if (!c || !c.isActiveAndEnabled || !c.IsInteractable()) continue;
                        var r=(RectTransform)c.transform;
                        if (r.rect.Contains(r.InverseTransformPoint(point))) { target=c; break; }
                    }
                }
            }

            h.line.enabled = !near && !(h.down && h.near);
            h.line.SetPosition(0,ray.origin);
            h.line.SetPosition(1,ray.GetPoint(distance));
            if (!held)
            {
                var click = h.control as Button;
                h.control=null;
                h.down=false;
                h.ring=-1;
                if (click && click==target) click.onClick.Invoke();
                return;
            }
            if (!h.down)
            {
                h.down=true;
                h.near=near;
                if (candidate>=0 && !bench.panel.Frozen && other.ring!=candidate &&
                    (!bench.Linked || other.ring<0))
                {
                    h.ring=candidate;
                    h.depth=distance;
                    h.start=near ? palm : ray.GetPoint(distance);
                    h.angle=candidate==0 ? bench.PolarizerAngle : bench.AnalyzerAngle;
                }
                else if (trigger && target && target!=other.control) h.control=target;
            }
            if (h.ring>=0)
            {
                if (bench.panel.Frozen) { h.ring=-1; return; }
                var ring=rings[h.ring].transform;
                float delta;
                if (h.near)
                {
                    var a=Vector3.ProjectOnPlane(h.start-ring.position,ring.right);
                    var b=Vector3.ProjectOnPlane(palm-ring.position,ring.right);
                    if (a.magnitude<.025f || b.magnitude<.025f)
                        delta=(palm.y-h.start.y)*360;
                    else delta=Vector3.SignedAngle(a,b,ring.right);
                }
                else
                {
                    // Same upward drag as on PC, at the original hit depth.
                    delta=(ray.GetPoint(h.depth).y-h.start.y)*360;
                }
                bench.SetAngle(h.ring==0,h.angle+delta);
            }
            else if (h.control is Slider slider && slider.isActiveAndEnabled && slider.IsInteractable()
                     && plane.Raycast(ray,out float along))
            {
                var rect=(RectTransform)slider.transform;
                slider.normalizedValue=Mathf.InverseLerp(rect.rect.xMin,rect.rect.xMax,
                    rect.InverseTransformPoint(ray.GetPoint(along)).x);
            }
        }

        void Cancel(Cursor h)
        {
            h.ring=-1;
            h.control=null;
            h.down=false;
            if (h.line) h.line.enabled=false;
        }
        void Clear() { foreach(var h in hands) Cancel(h); }
        void BeforeTeleport(TeleportMarkerBase marker) => Clear();
        void OnApplicationFocus(bool focused) { if (!focused) Clear(); }
        void OnEnable()
        {
            bench.Restarted+=Clear;
            Teleport.PlayerPre.AddListener(BeforeTeleport);
        }
        void OnDisable()
        {
            bench.Restarted-=Clear;
            Teleport.PlayerPre.RemoveListener(BeforeTeleport);
            Clear();
        }
    }
}
