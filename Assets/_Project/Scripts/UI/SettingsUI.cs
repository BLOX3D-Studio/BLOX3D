using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle musicMuteToggle;
    [SerializeField] private Toggle sfxMuteToggle;
    [SerializeField] private Text musicValueText;
    [SerializeField] private Text sfxValueText;
    [SerializeField] private Button englishButton;
    [SerializeField] private Button turkishButton;

    private bool refreshing;

    private void Awake()
    {
        AddListeners();
    }

    private void OnEnable()
    {
        RefreshFromAudioManager();
    }

    public void Configure(Slider newMusicSlider, Slider newSfxSlider, Toggle newMuteToggle, Text newMusicValueText, Text newSfxValueText)
    {
        Configure(newMusicSlider, newSfxSlider, newMuteToggle, newMuteToggle, newMusicValueText, newSfxValueText);
    }

    public void Configure(Slider newMusicSlider, Slider newSfxSlider, Toggle newMusicMuteToggle, Toggle newSfxMuteToggle, Text newMusicValueText, Text newSfxValueText)
    {
        musicSlider = newMusicSlider;
        sfxSlider = newSfxSlider;
        musicMuteToggle = newMusicMuteToggle;
        sfxMuteToggle = newSfxMuteToggle;
        musicValueText = newMusicValueText;
        sfxValueText = newSfxValueText;
    }

    public void ConfigureFull(Slider newMusicSlider, Slider newSfxSlider, Toggle newMusicMuteToggle, Toggle newSfxMuteToggle, Text newMusicValueText, Text newSfxValueText, Button newEnglishButton, Button newTurkishButton)
    {
        Configure(newMusicSlider, newSfxSlider, newMusicMuteToggle, newSfxMuteToggle, newMusicValueText, newSfxValueText);
        englishButton = newEnglishButton;
        turkishButton = newTurkishButton;
        AddLanguageListeners();
    }

    public void SetMusicVolume(float value)
    {
        if (refreshing)
        {
            return;
        }

        AudioManager.EnsureExists().SetMusicVolume(value);
        UpdateLabels();
    }

    public void SetSfxVolume(float value)
    {
        if (refreshing)
        {
            return;
        }

        AudioManager.EnsureExists().SetSfxVolume(value);
        UpdateLabels();
    }

    public void SetMusicMuted(bool value)
    {
        if (refreshing)
        {
            return;
        }

        AudioManager.EnsureExists().SetMusicMuted(value);
        UpdateLabels();
    }

    public void SetSfxMuted(bool value)
    {
        if (refreshing)
        {
            return;
        }

        AudioManager.EnsureExists().SetSfxMuted(value);
        UpdateLabels();
    }

    public void SetMuted(bool value)
    {
        SetMusicMuted(value);
        SetSfxMuted(value);
    }

    private void AddListeners()
    {
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        }

        if (musicMuteToggle != null)
        {
            musicMuteToggle.onValueChanged.AddListener(SetMusicMuted);
        }

        if (sfxMuteToggle != null && sfxMuteToggle != musicMuteToggle)
        {
            sfxMuteToggle.onValueChanged.AddListener(SetSfxMuted);
        }

        AddLanguageListeners();
    }

    private void AddLanguageListeners()
    {
        if (englishButton != null)
        {
            englishButton.onClick.RemoveAllListeners();
            englishButton.onClick.AddListener(() => SetLanguage(BLOX3DLanguage.English));
        }

        if (turkishButton != null)
        {
            turkishButton.onClick.RemoveAllListeners();
            turkishButton.onClick.AddListener(() => SetLanguage(BLOX3DLanguage.Turkish));
        }
    }

    private void SetLanguage(BLOX3DLanguage language)
    {
        AudioManager.EnsureExists().PlayButtonClick();
        LocalizationManager.SetLanguage(language);
    }

    private void RefreshFromAudioManager()
    {
        AudioManager audioManager = AudioManager.EnsureExists();
        refreshing = true;

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(audioManager.MusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(audioManager.SfxVolume);
        }

        if (musicMuteToggle != null)
        {
            musicMuteToggle.SetIsOnWithoutNotify(audioManager.IsMusicMuted);
        }

        if (sfxMuteToggle != null)
        {
            sfxMuteToggle.SetIsOnWithoutNotify(audioManager.IsSfxMuted);
        }

        refreshing = false;
        UpdateLabels();
    }

    private void UpdateLabels()
    {
        if (musicValueText != null && musicSlider != null)
        {
            musicValueText.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        }

        if (sfxValueText != null && sfxSlider != null)
        {
            sfxValueText.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
        }
    }
}
