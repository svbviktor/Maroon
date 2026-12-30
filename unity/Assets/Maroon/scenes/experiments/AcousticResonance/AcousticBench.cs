using UnityEngine;

namespace Maroon.Experiments.AcousticResonance
{
    public sealed class AcousticBench : MonoBehaviour
    {
        public Transform tube, cap, phone, speaker, farSupport, lengthMarker;
        public AcousticPanel panel;
        public AcousticSession Session { get; } = new AcousticSession();

        void Start()
        {
            panel.Setup(this);
            Refresh();
        }

        public void Refresh()
        {
            var model = Session.Settings;
            float length = model.LengthCm * .04f;
            tube.localScale = new Vector3(length, 1, 1);
            tube.localPosition = Vector3.left * .43f;
            if (farSupport) farSupport.localPosition = new Vector3(length - .54f, -.16f, 0);
            if (lengthMarker) lengthMarker.localPosition = new Vector3(length - .43f, -.154f, -.211f);
            cap.localPosition = model.Capped
                ? new Vector3(length - .42f, 0, 0)
                : new Vector3(.833f, -.154f, -.02f);
            cap.localRotation = Quaternion.Euler(0, 0, model.Capped ? 0 : 90);
            phone.localPosition = Session.Docked
                ? new Vector3(-.625f, -.025f, 0)
                : new Vector3(-.938f, -.025f, 0);
            speaker.gameObject.SetActive(model.Speaker);
            panel.Refresh();
        }

        public void ToggleCap() => panel.Configure(0, 0, true, false);

        public void TogglePhone() => panel.MovePhone();
    }
}
