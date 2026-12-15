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

    [Header("Default BGM & Master Volume")]
    [SerializeField] private AudioClip defaultBgmClip;
    [Range(0f, 1f)]
    [SerializeField] private float defaultBgmVolume = 0.7f;
    [Range(0f, 1f)]
    [SerializeField] private float defaultSfxVolume = 0.8f;
    [Tooltip("Aktifkan agar perubahan volume di Inspector langsung dipakai saat Start (mengabaikan PlayerPrefs lama).")]
    [SerializeField] private bool useInspectorDefaultsOnStart = false;

    [Header("Audio Suasana Cuaca / Hujan")]
    [Tooltip("Slot untuk memasukkan file audio hujan (misal: sfx_rain)")]
    [SerializeField] private AudioClip rainAudioClip;
    [Range(0f, 1f)]
    [SerializeField] private float rainVolume = 0.6f;
    [SerializeField] private bool playRainOnAwake = true;

    [Header("Koleksi SFX & Volume Masing-Masing")]
    [SerializeField] private AudioClip clickSFX;
    [Range(0f, 1f)] [SerializeField] private float clickVolume = 1f;
    [SerializeField] private AudioClip hoverSFX;
    [Range(0f, 1f)] [SerializeField] private float hoverVolume = 1f;
    [SerializeField] private AudioClip modalOpenSFX;
    [Range(0f, 1f)] [SerializeField] private float modalOpenVolume = 1f;
    [SerializeField] private AudioClip modalCloseSFX;
    [Range(0f, 1f)] [SerializeField] private float modalCloseVolume = 1f;
    [SerializeField] private AudioClip tabSwitchSFX;
    [Range(0f, 1f)] [SerializeField] private float tabSwitchVolume = 1f;
    [SerializeField] private AudioClip cameraShutterSFX;
    [Range(0f, 1f)] [SerializeField] private float cameraShutterVolume = 1f;
    [SerializeField] private AudioClip scanSuccessSFX;
    [Range(0f, 1f)] [SerializeField] private float scanSuccessVolume = 1f;
    [SerializeField] private AudioClip thunderSFX;
    [Range(0f, 1f)] [SerializeField] private float thunderVolume = 1f;
    [SerializeField] private AudioClip attackSFX;
    [Range(0f, 1f)] [SerializeField] private float attackVolume = 1f;
    [SerializeField] private AudioClip policeTapeSFX;
    [Range(0f, 1f)] [SerializeField] private float policeTapeVolume = 1f;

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
            // Salin klip & pengaturan volume terbaru dari _AudioManager scene ini ke instance yang bertahan
            SyncFromSceneManager(_instance, this);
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

        // Muat pengaturan volume terakhir dari PlayerPrefs (atau pakai default Inspector)
        if (useInspectorDefaultsOnStart)
        {
            _bgmVolume = defaultBgmVolume;
            _sfxVolume = defaultSfxVolume;
            _rainVolume = rainVolume;
            _isMuted = false;
        }
        else
        {
            _bgmVolume = PlayerPrefs.GetFloat(PREF_BGM_VOL, defaultBgmVolume);
            _sfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, defaultSfxVolume);
            _rainVolume = PlayerPrefs.GetFloat(PREF_RAIN_VOL, rainVolume);
            _isMuted = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;
        }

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

        if (sceneName.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase) ||
            sceneName.Equals("MainMenu_Trial", System.StringComparison.OrdinalIgnoreCase))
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

    public void PlaySFX(AudioClip clip) => PlaySFX(clip, 1f);

    public void PlaySFX(AudioClip clip, float volumeScale)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, _sfxVolume * Mathf.Clamp01(volumeScale));
    }

    public void PlayClickSFX() => PlaySFX(clickSFX, clickVolume);
    public void PlayHoverSFX() => PlaySFX(hoverSFX, hoverVolume);
    public void PlayModalOpenSFX() => PlaySFX(modalOpenSFX, modalOpenVolume);
    public void PlayModalCloseSFX() => PlaySFX(modalCloseSFX, modalCloseVolume);
    public void PlayTabSwitchSFX() => PlaySFX(tabSwitchSFX, tabSwitchVolume);
    public void PlayShutterSFX() => PlaySFX(cameraShutterSFX, cameraShutterVolume);
    public void PlayScanSuccessSFX() => PlaySFX(scanSuccessSFX, scanSuccessVolume);
    public void PlayThunderSFX(AudioClip fallbackClip = null) => PlaySFX(thunderSFX != null ? thunderSFX : fallbackClip, thunderVolume);
    public void PlayAttackSFX() => PlaySFX(attackSFX != null ? attackSFX : cameraShutterSFX, attackVolume);
    public void PlayPoliceTapeSFX() => PlaySFX(policeTapeSFX, policeTapeVolume);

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

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            _bgmVolume = defaultBgmVolume;
            _sfxVolume = defaultSfxVolume;
            _rainVolume = rainVolume;
            ApplyVolumes();
        }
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

    private static void SyncFromSceneManager(AudioManager target, AudioManager source)
    {
        if (target == null || source == null) return;

        if (source.defaultBgmClip != null) target.defaultBgmClip = source.defaultBgmClip;
        if (source.rainAudioClip != null) target.rainAudioClip = source.rainAudioClip;
        if (source.clickSFX != null) target.clickSFX = source.clickSFX;
        if (source.hoverSFX != null) target.hoverSFX = source.hoverSFX;
        if (source.modalOpenSFX != null) target.modalOpenSFX = source.modalOpenSFX;
        if (source.modalCloseSFX != null) target.modalCloseSFX = source.modalCloseSFX;
        if (source.tabSwitchSFX != null) target.tabSwitchSFX = source.tabSwitchSFX;
        if (source.cameraShutterSFX != null) target.cameraShutterSFX = source.cameraShutterSFX;
        if (source.scanSuccessSFX != null) target.scanSuccessSFX = source.scanSuccessSFX;
        if (source.thunderSFX != null) target.thunderSFX = source.thunderSFX;
        if (source.attackSFX != null) target.attackSFX = source.attackSFX;
        if (source.policeTapeSFX != null) target.policeTapeSFX = source.policeTapeSFX;

        target.clickVolume = source.clickVolume;
        target.hoverVolume = source.hoverVolume;
        target.modalOpenVolume = source.modalOpenVolume;
        target.modalCloseVolume = source.modalCloseVolume;
        target.tabSwitchVolume = source.tabSwitchVolume;
        target.cameraShutterVolume = source.cameraShutterVolume;
        target.scanSuccessVolume = source.scanSuccessVolume;
        target.thunderVolume = source.thunderVolume;
        target.attackVolume = source.attackVolume;
        target.policeTapeVolume = source.policeTapeVolume;
        target.rainVolume = source.rainVolume;

        if (source.useInspectorDefaultsOnStart)
        {
            target.defaultBgmVolume = source.defaultBgmVolume;
            target.defaultSfxVolume = source.defaultSfxVolume;
            target._bgmVolume = source.defaultBgmVolume;
            target._sfxVolume = source.defaultSfxVolume;
            target._rainVolume = source.rainVolume;
            target.ApplyVolumes();
        }

        // Terapkan aturan audio sesuai scene aktif
        string activeScene = SceneManager.GetActiveScene().name;
        target.HandleSceneAudio(activeScene);
    }
}
