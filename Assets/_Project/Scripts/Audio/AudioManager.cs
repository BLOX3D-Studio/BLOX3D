using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string MusicVolumeKey = "BLOX3D_MusicVolume";
    private const string SfxVolumeKey = "BLOX3D_SfxVolume";
    private const string MusicMutedKey = "BLOX3D_MusicMuted";
    private const string SfxMutedKey = "BLOX3D_SfxMuted";

    [Header("Optional Clips")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip moveClip;
    [SerializeField] private AudioClip fallClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip pauseClip;
    [SerializeField] private AudioClip buttonActivateClip;
    [SerializeField] private AudioClip bridgeOpenClip;
    [SerializeField] private AudioClip teleportClip;
    [SerializeField] private AudioClip fragileClip;
    [SerializeField] private AudioClip levelUnlockClip;
    [SerializeField] private AudioClip hintClip;

    [Header("Volumes")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.55f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
    [SerializeField] private bool musicMuted;
    [SerializeField] private bool sfxMuted;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private readonly Dictionary<string, AudioClip> generatedClips = new Dictionary<string, AudioClip>();

    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;
    public bool IsMusicMuted => musicMuted;
    public bool IsSfxMuted => sfxMuted;
    public bool IsMuted => musicMuted && sfxMuted;

    public static AudioManager EnsureExists()
    {
        if (Instance != null)
        {
            return Instance;
        }

        AudioManager existing = FindObjectOfType<AudioManager>();
        if (existing != null)
        {
            return existing;
        }

        GameObject audioObject = new GameObject("AudioManager");
        return audioObject.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureAudioListener();
        CreateAudioSources();
        LoadSettings();
        ApplyVolumes();
    }

    private void Start()
    {
        PlayMusic();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        SaveSettings();
        ApplyVolumes();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        SaveSettings();
        ApplyVolumes();
    }

    public void SetMusicMuted(bool value)
    {
        musicMuted = value;
        SaveSettings();
        ApplyVolumes();
    }

    public void SetSfxMuted(bool value)
    {
        sfxMuted = value;
        SaveSettings();
        ApplyVolumes();
    }

    public void SetMuted(bool value)
    {
        SetMusicMuted(value);
        SetSfxMuted(value);
    }

    public void PlayMusic()
    {
        if (musicSource == null)
        {
            CreateAudioSources();
        }

        AudioClip clip = backgroundMusic != null ? backgroundMusic : GetGeneratedClip("music");
        if (clip == null)
        {
            return;
        }

        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            return;
        }

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlayMoveSound()
    {
        PlaySfx(moveClip, "move", 0.78f);
    }

    public void PlayFallSound()
    {
        PlaySfx(fallClip, "fall", 0.85f);
    }

    public void PlayWinSound()
    {
        PlaySfx(winClip, "win", 0.95f);
    }

    public void PlayButtonClick()
    {
        PlaySfx(buttonClickClip, "button", 0.55f);
    }

    public void PlayPauseSound()
    {
        PlaySfx(pauseClip, "pause", 0.65f);
    }

    public void PlayButtonActivateSound()
    {
        PlaySfx(buttonActivateClip, "mechanicButton", 0.8f);
    }

    public void PlayBridgeOpenSound()
    {
        PlaySfx(bridgeOpenClip, "bridge", 0.82f);
    }

    public void PlayTeleportSound()
    {
        PlaySfx(teleportClip, "teleport", 0.86f);
    }

    public void PlayFragileSound()
    {
        PlaySfx(fragileClip, "fragile", 0.86f);
    }

    public void PlayLevelUnlockSound()
    {
        PlaySfx(levelUnlockClip, "unlock", 0.78f);
    }

    public void PlayHintSound()
    {
        PlaySfx(hintClip, "hint", 0.55f);
    }

    private void CreateAudioSources()
    {
        musicSource = GetOrCreateSource("Music Source");
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        sfxSource = GetOrCreateSource("SFX Source");
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
    }

    private AudioSource GetOrCreateSource(string childName)
    {
        Transform existing = transform.Find(childName);
        if (existing != null && existing.TryGetComponent(out AudioSource existingSource))
        {
            return existingSource;
        }

        GameObject sourceObject = new GameObject(childName);
        sourceObject.transform.SetParent(transform);
        sourceObject.transform.localPosition = Vector3.zero;
        return sourceObject.AddComponent<AudioSource>();
    }

    private void PlaySfx(AudioClip clip, string fallbackName, float volumeScale)
    {
        if (sfxMuted || sfxSource == null)
        {
            return;
        }

        AudioClip playableClip = clip != null ? clip : GetGeneratedClip(fallbackName);
        if (playableClip != null)
        {
            sfxSource.PlayOneShot(playableClip, sfxVolume * volumeScale);
        }
    }

    private void LoadSettings()
    {
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);
        musicMuted = PlayerPrefs.GetInt(MusicMutedKey, musicMuted ? 1 : 0) == 1;
        sfxMuted = PlayerPrefs.GetInt(SfxMutedKey, sfxMuted ? 1 : 0) == 1;
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        PlayerPrefs.SetInt(MusicMutedKey, musicMuted ? 1 : 0);
        PlayerPrefs.SetInt(SfxMutedKey, sfxMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicMuted ? 0f : musicVolume;
        }

        if (sfxSource != null)
        {
            sfxSource.volume = sfxMuted ? 0f : sfxVolume;
        }
    }

    private AudioClip GetGeneratedClip(string clipName)
    {
        if (generatedClips.TryGetValue(clipName, out AudioClip clip))
        {
            return clip;
        }

        AudioClip generated = CreateGeneratedClip(clipName);
        generatedClips[clipName] = generated;
        return generated;
    }

    private AudioClip CreateGeneratedClip(string clipName)
    {
        // Placeholder clips keep the project testable even before real sound files are imported.
        switch (clipName)
        {
            case "music":
                return CreateMusicLoopClip();
            case "move":
                return CreateToneClip("BLOX3D Move", 0.11f, 320f, 560f, 0.42f);
            case "fall":
                return CreateToneClip("BLOX3D Fall", 0.28f, 180f, 64f, 0.36f);
            case "win":
                return CreateToneClip("BLOX3D Win", 0.42f, 480f, 920f, 0.36f);
            case "pause":
                return CreateToneClip("BLOX3D Pause", 0.11f, 280f, 360f, 0.24f);
            case "mechanicButton":
                return CreateToneClip("BLOX3D Button Activate", 0.16f, 260f, 620f, 0.32f);
            case "bridge":
                return CreateToneClip("BLOX3D Bridge Open", 0.28f, 180f, 540f, 0.32f);
            case "teleport":
                return CreateToneClip("BLOX3D Teleport", 0.24f, 880f, 320f, 0.3f);
            case "fragile":
                return CreateToneClip("BLOX3D Fragile", 0.2f, 220f, 80f, 0.36f);
            case "unlock":
                return CreateToneClip("BLOX3D Unlock", 0.3f, 480f, 980f, 0.3f);
            case "hint":
                return CreateToneClip("BLOX3D Hint", 0.08f, 700f, 840f, 0.22f);
            default:
                return CreateToneClip("BLOX3D Button", 0.07f, 650f, 720f, 0.24f);
        }
    }

    private AudioClip CreateToneClip(string name, float lengthSeconds, float startFrequency, float endFrequency, float amplitude)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * lengthSeconds));
        float[] data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleCount;
            float frequency = Mathf.Lerp(startFrequency, endFrequency, t);
            float fade = Mathf.Sin(t * Mathf.PI);
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * amplitude * fade;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void EnsureAudioListener()
    {
        if (FindObjectOfType<AudioListener>() != null)
        {
            return;
        }

        gameObject.AddComponent<AudioListener>();
    }

    private AudioClip CreateMusicLoopClip()
    {
        int sampleRate = 44100;
        float lengthSeconds = 18f;
        int sampleCount = Mathf.RoundToInt(sampleRate * lengthSeconds);
        float[] data = new float[sampleCount];

        float[] rootNotes = { 110f, 146.83f, 164.81f, 130.81f };
        float beatLength = 0.5f;

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            int chordIndex = Mathf.FloorToInt(time / 4.5f) % rootNotes.Length;
            float root = rootNotes[chordIndex];
            float beatPulse = Mathf.Pow(Mathf.Sin((time % beatLength) / beatLength * Mathf.PI), 2f);

            float bass = Mathf.Sin(2f * Mathf.PI * root * time) * 0.052f;
            float fifth = Mathf.Sin(2f * Mathf.PI * root * 1.5f * time) * 0.03f;
            float octave = Mathf.Sin(2f * Mathf.PI * root * 2f * time) * 0.023f;
            float shimmer = Mathf.Sin(2f * Mathf.PI * root * 4f * time + Mathf.Sin(time * 0.8f)) * 0.013f;
            float pulse = beatPulse * Mathf.Sin(2f * Mathf.PI * root * 3f * time) * 0.016f;

            float fadeIn = Mathf.Clamp01(time / 1.4f);
            float fadeOut = Mathf.Clamp01((lengthSeconds - time) / 1.4f);
            float loopFade = Mathf.Min(fadeIn, fadeOut);

            data[i] = (bass + fifth + octave + shimmer + pulse) * loopFade * 1.75f;
        }

        AudioClip clip = AudioClip.Create("BLOX3D Ambient Puzzle Loop", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
