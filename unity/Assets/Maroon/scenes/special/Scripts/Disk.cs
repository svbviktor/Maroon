using GEAR.Localization.Text;
using TMPro;
using UnityEngine;

public class Disk : MonoBehaviour
{
    [Header("Design Settings")]
    [SerializeField] protected GameObject innerModel;
    [SerializeField] protected TextMeshPro nameField;
    [SerializeField] protected LocalizedTMP descriptionField;

    [SerializeField] protected GameObject activateSnapObject = null;
    
    private string titleKey;
    private GEAR.Localization.LanguageManager manager;

    private void RefreshTitle(SystemLanguage language)
    {
        if (!nameField || string.IsNullOrEmpty(titleKey)) return;
        var title = manager ? manager.GetString(titleKey, language) : null;
        nameField.text = string.IsNullOrEmpty(title) ? titleKey : title;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnLanguageChanged.RemoveListener(RefreshTitle);
    }

    public void Setup(Material outsideMaterial, Material highlightImageMaterial, string displayName = "", string descriptionKey = "")
    {
        if (!innerModel)
            return;

        var rend = innerModel.GetComponent<Renderer>();
        if(!rend)
            return;
        
        Debug.Assert(rend.materials.Length == 2);
        var materials = rend.materials;
        materials[0] = outsideMaterial;
        materials[1] = highlightImageMaterial;
        rend.materials = materials;

        if(displayName != "")
        {
            titleKey = displayName;
            if (manager) manager.OnLanguageChanged.RemoveListener(RefreshTitle);
            manager = GEAR.Localization.LanguageManager.Instance;
            if (manager) manager.OnLanguageChanged.AddListener(RefreshTitle);
            RefreshTitle(manager ? manager.CurrentLanguage : SystemLanguage.English);
        }

        if (descriptionKey != "")
        {
            descriptionField.Key = descriptionKey;
            descriptionField.UpdateLocalizedText();
        }
    }

    public GameObject GetActivateSnapObject()
    {
        return activateSnapObject;
    }
}
