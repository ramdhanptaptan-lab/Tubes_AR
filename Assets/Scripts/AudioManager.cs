using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton Audio Manager untuk mengatur BGM, SFX, dan penyimpanan volume (PlayerPrefs).
/// Mengatur pemutaran audio otomatis per scene:
/// - Splash: Hening (tidak ada suara)
/// - MainMenu: Memutar BGM Noir Ambience & Efek Hujan
/// - GameBoardAR: Hening saat scan AR (SFX tombol tetap aktif)
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<AudioManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("_AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                }
            }
            return _instance;
        }
    }

    [Header("Audio Sources (Otomatis dibuat jika kosong)")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource ambientSource;

    [Header("Default BGM")]
    [SerializeField] private AudioClip defaultBgmClip;

    [Header("Audio Suasana Cuaca / Hujan")]
    [Tooltip("Slot untuk memasukkan file audio hujan (misal: sfx_rain)")]
    [SerializeField] private AudioClip rainAudioClip;
    [Range(0f, 1f)]
    [SerializeField] private float rainVolume = 0.6f;
    [SerializeField] private bool playRainOnAwake = true;

    [Header("Koleksi SFX")]
    [SerializeField] private AudioClip clickSFX;
    [SerializeField] private AudioClip hoverSFX;
    [SerializeField] private AudioClip modalOpenSFX;
    [SerializeField] private AudioClip modalCloseSFX;
    [SerializeField] private AudioClip tabSwitchSFX;
    [SerializeField] private AudioClip cameraShutterSFX;
    [SerializeField] private AudioClip scanSuccessSFX;

    private const string PREF_BGM_VOL = "BGM_VOLUME";
    private const string PREF_SFX_VOL = "SFX_VOLUME";
    private const string PREF_RAIN_VOL = "RAIN_VOLUME";
    private const string PREF_MUTE = "MUTE_STATE";

    private float _bgmVolume = 0.7f;
    private float _sfxVolume = 0.8f;
    private float _rainVolume = 0.6f;
    private bool _isMuted = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            // Jika instance yang sudah ada belum memiliki klip, salin dari instance ini
            CopyMissingClips(_instance, this);
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // Siapkan AudioSource secara otomatis jika belum di-assign
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
        }
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f; // Pastikan 2D murni agar selalu terdengar

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        if (ambientSource == null)
        {
            ambientSource = gameObject.AddComponent<AudioSource>();
        }
        ambientSource.loop = true;
        ambientSource.playOnAwake = false;
        ambientSource.spatialBlend = 0f;

        // Muat pengaturan volume terakhir dari PlayerPrefs
        _bgmVolume = PlayerPrefs.GetFloat(PREF_BGM_VOL, 0.7f);
        _sfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.8f);
        _rainVolume = PlayerPrefs.GetFloat(PREF_RAIN_VOL, rainVolume);
        _isMuted = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;

        ApplyVolumes();

        string currentScene = SceneManager.GetActiveScene().name;
        HandleSceneAudio(currentScene);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HandleSceneAudio(scene.name);
    }

    /// <summary>
    /// Mengatur pemutaran audio sesuai scene:
    /// - Splash: Hening (Stop BGM & Hujan)
    /// - MainMenu: Putar BGM Noir & Hujan
    /// - GameBoardAR: Hening saat scan AR (Stop BGM & Hujan, SFX tombol tetap aktif)
    /// </summary>
    public void HandleSceneAudio(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (sceneName.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase))
        {
            // Di Main Menu: Putar musik BGM Noir & Suasana Hujan
            if (defaultBgmClip != null && bgmSource != null && !bgmSource.isPlaying)
            {
                PlayBGM(defaultBgmClip);
            }
            if (rainAudioClip != null && playRainOnAwake && ambientSource != null && !ambientSource.isPlaying)
            {
                PlayRain(rainAudioClip);
            }
        }
        else if (sceneName.Equals("Splash", System.StringComparison.OrdinalIgnoreCase) ||
                 sceneName.Contains("AR") || sceneName.Contains("GameBoard"))
        {
            // Di Splash dan saat Scan AR: Hening (matikan BGM dan Hujan)
            StopBGM();
            StopRain();
        }
    }

    // === BGM CONTROLS ===

    public void PlayBGM(AudioClip clip = null)
    {
        AudioClip target = clip != null ? clip : defaultBgmClip;
        if (target == null) return;

        if (bgmSource.clip == target && bgmSource.isPlaying) return;

        bgmSource.clip = target;
        bgmSource.volume = _bgmVolume;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    // === AMBIENT / RAIN CONTROLS ===

    public void PlayRain(AudioClip clip = null)
    {
        AudioClip target = clip != null ? clip : rainAudioClip;
        if (target == null) return;

        if (ambientSource == null)
        {
            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.loop = true;
        }

        if (ambientSource.clip == target && ambientSource.isPlaying) return;

        ambientSource.clip = target;
        ambientSource.volume = _rainVolume * _bgmVolume;
        ambientSource.Play();
    }

    public void StopRain()
    {
        if (ambientSource != null) ambientSource.Stop();
    }

    public void SetRainVolume(float volume)
    {
        _rainVolume = Mathf.Clamp01(volume);
        if (ambientSource != null) ambientSource.volume = _rainVolume * _bgmVolume;
        PlayerPrefs.SetFloat(PREF_RAIN_VOL, _rainVolume);
    }

    public float GetRainVolume() => _rainVolume;

    // === SFX CONTROLS ===

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, _sfxVolume);
    }

    public void PlayClickSFX() => PlaySFX(clickSFX);
    public void PlayHoverSFX() => PlaySFX(hoverSFX);
    public void PlayModalOpenSFX() => PlaySFX(modalOpenSFX);
    public void PlayModalCloseSFX() => PlaySFX(modalCloseSFX);
    public void PlayTabSwitchSFX() => PlaySFX(tabSwitchSFX);
    public void PlayShutterSFX() => PlaySFX(cameraShutterSFX);
    public void PlayScanSuccessSFX() => PlaySFX(scanSuccessSFX);

    // === SETTINGS & PLAYERPREFS ===

    public void SetBGMVolume(float volume)
    {
        _bgmVolume = Mathf.Clamp01(volume);
        if (bgmSource != null) bgmSource.volume = _bgmVolume;
        if (ambientSource != null) ambientSource.volume = _rainVolume * _bgmVolume;
        PlayerPrefs.SetFloat(PREF_BGM_VOL, _bgmVolume);
    }

    public void SetSFXVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        if (sfxSource != null) sfxSource.volume = _sfxVolume;
        PlayerPrefs.SetFloat(PREF_SFX_VOL, _sfxVolume);
    }

    public void SetMute(bool isMuted)
    {
        _isMuted = isMuted;
        AudioListener.pause = _isMuted;
        PlayerPrefs.SetInt(PREF_MUTE, _isMuted ? 1 : 0);
    }

    private void ApplyVolumes()
    {
        if (bgmSource != null) bgmSource.volume = _bgmVolume;
        if (sfxSource != null) sfxSource.volume = _sfxVolume;
        if (ambientSource != null) ambientSource.volume = _rainVolume * _bgmVolume;
        AudioListener.pause = _isMuted;
    }

    public float GetBGMVolume() => _bgmVolume;
    public float GetSFXVolume() => _sfxVolume;
    public bool IsMuted() => _isMuted;

    private static void CopyMissingClips(AudioManager target, AudioManager source)
    {
        if (target == null || source == null) return;
        if (target.defaultBgmClip == null) target.defaultBgmClip = source.defaultBgmClip;
        if (target.rainAudioClip == null) target.rainAudioClip = source.rainAudioClip;
        if (target.clickSFX == null) target.clickSFX = source.clickSFX;
        if (target.hoverSFX == null) target.hoverSFX = source.hoverSFX;
        if (target.modalOpenSFX == null) target.modalOpenSFX = source.modalOpenSFX;
        if (target.modalCloseSFX == null) target.modalCloseSFX = source.modalCloseSFX;
        if (target.tabSwitchSFX == null) target.tabSwitchSFX = source.tabSwitchSFX;
        if (target.cameraShutterSFX == null) target.cameraShutterSFX = source.cameraShutterSFX;
        if (target.scanSuccessSFX == null) target.scanSuccessSFX = source.scanSuccessSFX;

        // Terapkan aturan audio sesuai scene aktif
        string activeScene = SceneManager.GetActiveScene().name;
        target.HandleSceneAudio(activeScene);
    }
}
