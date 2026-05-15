using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string localizationKey;

    private Text text;

    private void Awake()
    {
        text = GetComponent<Text>();
        Refresh();
    }

    private void OnEnable()
    {
        LocalizationManager.LanguageChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationManager.LanguageChanged -= Refresh;
    }

    public void Configure(string key)
    {
        localizationKey = key;
        if (text == null)
        {
            text = GetComponent<Text>();
        }

        Refresh();
    }

    private void Refresh()
    {
        if (text != null && !string.IsNullOrEmpty(localizationKey))
        {
            text.text = LocalizationManager.Get(localizationKey);
        }
    }
}
