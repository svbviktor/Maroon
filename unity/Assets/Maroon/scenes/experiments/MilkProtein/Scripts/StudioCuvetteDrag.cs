using UnityEngine;

namespace DAAD.MilkProtein
{
    // Both input paths use the same rack position, lid and measurement sequence.
    public partial class MilkExperimentFlow
    {
        private Cuvette pressedCell;
        private Camera dragView;
        private Vector2 pressPoint;
        private Vector3 rackPosition;
        private bool carrying;
        private bool openedForDrag;
        private bool overSocket;

        private bool CanPlace(Cuvette cell)
        {
            if (!cell || !cell.interactable || !spectro || spectro.SeatedCuvette || _theoryOpen)
                return false;
            return (_phase == MP_Phase.Calibration && _step == 0 && cell == NextCalibrationCuvette())
                || (_phase == MP_Phase.Sample && _step == 5 && cell == sampleCuvette);
        }

        public bool CanPickUpCuvette(Cuvette cell)
        {
            return studio && !_busy && !carrying && CanPlace(cell);
        }

        public bool IsCarrying(Cuvette cell) => carrying && pressedCell == cell;

        public bool BeginCuvetteDrag(Cuvette cell)
        {
            if (!CanPickUpCuvette(cell) || (pressedCell && pressedCell != cell)) return false;
            pressedCell = cell;
            rackPosition = cell.transform.position;
            carrying = true;
            _busy = true;
            openedForDrag = spectro.LidClosed;
            if (openedForDrag) spectro.OpenLid();
            return true;
        }

        public void ReleaseCuvette(Cuvette cell, bool inSocket)
        {
            if (!IsCarrying(cell)) return;
            if (!inSocket || !CanPlace(cell))
            {
                CancelCuvetteDrag();
                return;
            }
            dragView = null;
            pressedCell = null;
            carrying = overSocket = false;
            StartPour(PlaceCuvette(cell, rackPosition, true));
        }

        internal bool TryPressCuvette(Cuvette cell, Vector2 point)
        {
            if (gameObject.scene.name.EndsWith(".vr") || pressedCell || !CanPickUpCuvette(cell))
                return false;
            dragView = Camera.main;
            if (!dragView) return false;
            pressedCell = cell;
            pressPoint = point;
            return true;
        }

        private void Update()
        {
            if (!pressedCell || !dragView) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                CancelCuvetteDrag();
                return;
            }
            MoveCuvettePointer(Input.mousePosition, !Input.GetMouseButton(0));
        }

        private float SocketRadius => Mathf.Max(22f, dragView.pixelHeight * 0.055f);

        private void MoveCuvettePointer(Vector2 point, bool released)
        {
            if (!pressedCell || !dragView || !CanPlace(pressedCell) || (!carrying && _busy))
            {
                CancelCuvetteDrag();
                return;
            }

            var cell = pressedCell;
            if (!carrying)
            {
                if (Vector2.Distance(point, pressPoint) < Mathf.Max(6f, dragView.pixelHeight * 0.008f))
                {
                    if (released)
                    {
                        pressedCell = null;
                        dragView = null;
                        OnObjectClicked(cell);
                    }
                    return;
                }
                if (!BeginCuvetteDrag(cell))
                {
                    CancelCuvetteDrag();
                    return;
                }
            }

            // Follow the pointer on the horizontal plane of the socket. Keep the
            // glass above the instrument until the user lets go over the opening.
            var socket = spectro.SocketPosition;
            var ray = dragView.ScreenPointToRay(point);
            var plane = new Plane(Vector3.up, socket);
            Vector2 offset = point - (Vector2)dragView.WorldToScreenPoint(socket);
            overSocket = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) <= SocketRadius;
            if (plane.Raycast(ray, out float distance))
            {
                var target = ray.GetPoint(distance);
                target.x = Mathf.Clamp(target.x, socket.x - .34f, socket.x + .32f);
                target.z = Mathf.Clamp(target.z, socket.z - .48f, socket.z + .75f);
                cell.transform.position = (overSocket ? socket : target) + Vector3.up * .09f;
            }

            if (released) ReleaseCuvette(cell, overSocket);
        }

        private void CancelCuvetteDrag()
        {
            dragView = null;
            if (carrying)
            {
                if (pressedCell) pressedCell.transform.position = rackPosition;
                if (spectro && openedForDrag) spectro.CloseLid();
                _busy = false;
            }
            pressedCell = null;
            carrying = overSocket = false;
        }

        private void OnDisable() => CancelCuvetteDrag();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelCuvetteDrag();
        }

        private void OnGUI()
        {
            if (!carrying || !dragView || !spectro || Event.current.type != EventType.Repaint) return;
            DrawDropFrame(dragView.WorldToScreenPoint(spectro.SocketPosition), SocketRadius, overSocket);
        }

        internal static void DrawDropFrame(Vector2 p, float r, bool aligned)
        {
            var old = GUI.color;
            GUI.color = aligned ? new Color(.2f, 1f, .55f) : new Color(1f, .78f, .2f);
            var fill = Texture2D.whiteTexture;
            float left = p.x - r, top = Screen.height - p.y - r;
            GUI.DrawTexture(new Rect(left, top, 2*r, 3), fill);
            GUI.DrawTexture(new Rect(left, top + 2*r - 3, 2*r, 3), fill);
            GUI.DrawTexture(new Rect(left, top, 3, 2*r), fill);
            GUI.DrawTexture(new Rect(left + 2*r - 3, top, 3, 2*r), fill);
            GUI.color = old;
        }
    }
}
