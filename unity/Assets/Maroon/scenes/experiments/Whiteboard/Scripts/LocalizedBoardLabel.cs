using GEAR.Localization.Text;
using UnityEngine;

namespace Maroon.Experiments.Whiteboard
{
    [RequireComponent(typeof(TextMesh))]
    public sealed class LocalizedBoardLabel : LocalizedTextBase
    {
        public override void UpdateLocalizedText()
        {
            if (this) GetComponent<TextMesh>().text = GetText();
        }
    }
}
