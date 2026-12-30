using UnityEngine;
using UnityEngine.UI;

public class ScreenController : MonoBehaviour
{
    [SerializeField]
    private string valueDisplayText;

    [SerializeField]
    private Text valueDisplay;

    [SerializeField]
    private GameObject valueGetterObject;

    [SerializeField]
    private string valueGetterMethodByReference;

    private string DisplayLabel()
    {
        var lm = GEAR.Localization.LanguageManager.Instance;
        return lm && valueDisplayText == "Capacitance: " ? lm.GetString("CapacitanceLabel") + ": " : valueDisplayText;
    }

    private void Start()
    {
        if (valueDisplay == null)
            GameObject.Find("ValueDisplay").GetComponent<Text>();

        valueDisplay.text = DisplayLabel();
    }

    private void FixedUpdate()
    {
        var messageArgs = new MessageArgs();
        valueGetterObject.SendMessage(valueGetterMethodByReference, messageArgs);
        valueDisplay.text = DisplayLabel() + messageArgs.value.ToString();
    }
}
