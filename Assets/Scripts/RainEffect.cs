using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek animasi hujan 2D atmosferik untuk latar belakang / gedung noir.
/// Memiliki preset instan (Gerimis, Sedang, Lebat, Badai) dan slider kustomisasi
/// untuk mengatur jumlah/kerapatan, kecepatan, dan transparansi rintik hujan.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RawImage))]
public class RainEffect : MonoBehaviour
{
    public enum RainPreset
    {
        Custom,
        GerimisTipis,    // Sedikit rintik halus & lambat
        HujanSedang,     // Hujan standar atmosferik noir (Default)
        HujanLebat,      // Rintik banyak dan deras
        BadaiNoir        // Hujan sangat lebat dengan angin kencang
    }

    [Header("Preset Instan (Pilih Suasana)")]
    [Tooltip("Pilih tingkat curah hujan secara instan atau pilih Custom")]
    [SerializeField] private RainPreset preset = RainPreset.HujanSedang;

    [Header("Kustomisasi Jumlah & Tampilan Hujan")]
    [Tooltip("Mengatur seberapa BANYAK / PADAT rintik hujan di layar")]
    [Range(0.3f, 3.5f)]
    [SerializeField] private float rainDensity = 1.2f;

    [Tooltip("Tingkat ketebalan / transparansi rintik hujan (0 = transparan, 1 = sangat tegas)")]
    [Range(0.1f, 1.0f)]
    [SerializeField] private float rainOpacity = 0.75f;

    [Tooltip("Warna dasar rintik hujan")]
    [SerializeField] private Color rainColor = new Color(0.85f, 0.92f, 1.0f, 1f);

    [Header("Kecepatan & Arah Jatuh")]
    [Tooltip("Pengali kecepatan jatuh hujan")]
    [Range(0.2f, 4.0f)]
    [SerializeField] private float speedMultiplier = 1.0f;

    [Tooltip("Arah vektor jatuh: X condong ke kiri, Y jatuh ke bawah")]
    [SerializeField] private Vector2 fallDirection = new Vector2(0.6f, 2.8f);

    [Header("Dinamika Angin (Wind Gust)")]
    [Tooltip("Membuat hujan bergoyang lembut tertiup angin malam")]
    [SerializeField] private bool enableWindGust = true;
    [SerializeField] private float windFrequency = 0.8f;
    [Range(0f, 1f)]
    [SerializeField] private float windStrength = 0.3f;

    [Header("Variasi Intensitas Hujan (Pulse)")]
    [Tooltip("Opasitas rintik bernapas halus meniru perubahan curah hujan alami")]
    [SerializeField] private bool enableIntensityPulse = true;
    [SerializeField] private float pulseSpeed = 1.5f;
    [Range(0f, 0.3f)]
    [SerializeField] private float pulseAmount = 0.12f;

    [Header("Aset Tekstur Hujan")]
    [SerializeField] private Texture rainTexture;

    [Header("Audio Suasana Hujan (Opsional)")]
    [Tooltip("Slot untuk memasukkan audio hujan (misal: sfx_rain). Jika diisi, audio hujan akan otomatis diputar.")]
    [SerializeField] private AudioClip rainAudioClip;
    [Range(0f, 1f)]
    [SerializeField] private float rainAudioVolume = 0.6f;
    [SerializeField] private bool autoPlayRainAudio = true;
    [SerializeField] private AudioSource localAudioSource;

    [Header("Mode Animasi Komik Noir")]
    [Tooltip("Jika dicentang, hujan bergerak patah-patah (15 FPS) ala kartun/komik")]
    [SerializeField] private bool useComicStopMotion = false;
    [SerializeField] private float stopMotionFPS = 15f;

    private RawImage _rawImage;
    private Vector2 _currentUVOffset;
    private float _frameTimer;

    private void Awake()
    {
        InitComponents();
    }

    private void OnEnable()
    {
        InitComponents();
    }

    private void InitComponents()
    {
        _rawImage = GetComponent<RawImage>();
        if (_rawImage != null)
        {
            _rawImage.raycastTarget = false;

            if (rainTexture != null && _rawImage.texture != rainTexture)
            {
                _rawImage.texture = rainTexture;
            }
            else if (_rawImage.texture != null && rainTexture == null)
            {
                rainTexture = _rawImage.texture;
            }

            ApplyVisuals();
            _currentUVOffset = _rawImage.uvRect.position;
        }

        // Putar audio hujan jika dalam mode Play
        if (Application.isPlaying && autoPlayRainAudio && rainAudioClip != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayRain(rainAudioClip);
            }
            else
            {
                if (localAudioSource == null)
                {
                    localAudioSource = gameObject.AddComponent<AudioSource>();
                }
                localAudioSource.clip = rainAudioClip;
                localAudioSource.loop = true;
                localAudioSource.volume = rainAudioVolume;
                if (!localAudioSource.isPlaying)
                {
                    localAudioSource.Play();
                }
            }
        }
    }

    private void Update()
    {
        if (_rawImage == null) return;

        if (_rawImage.texture == null && rainTexture != null)
        {
            _rawImage.texture = rainTexture;
        }

        float dt = Application.isPlaying ? Time.deltaTime : 0.016f;
        float currentTime = Application.isPlaying ? Time.time : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds);

        // 1. Hitung Kecepatan Jatuh + Angin
        float currentSpeedX = fallDirection.x;
        if (enableWindGust)
        {
            currentSpeedX += Mathf.Sin(currentTime * windFrequency) * windStrength;
        }
        Vector2 velocity = new Vector2(currentSpeedX, fallDirection.y) * speedMultiplier;

        // 2. Aliran UV Hujan
        if (useComicStopMotion)
        {
            _frameTimer += dt;
            float frameInterval = 1f / Mathf.Max(1f, stopMotionFPS);
            if (_frameTimer >= frameInterval)
            {
                _currentUVOffset += velocity * _frameTimer;
                _frameTimer = 0f;
                ApplyUVRect();
            }
        }
        else
        {
            _currentUVOffset += velocity * dt;
            ApplyUVRect();
        }

        // 3. Efek Fluktuasi Opasitas
        if (enableIntensityPulse)
        {
            float pulse = Mathf.Sin(currentTime * pulseSpeed) * pulseAmount;
            Color c = rainColor;
            c.a = Mathf.Clamp01(rainOpacity + pulse);
            _rawImage.color = c;
        }
        else
        {
            Color c = rainColor;
            c.a = rainOpacity;
            _rawImage.color = c;
        }
    }

    private void ApplyUVRect()
    {
        _currentUVOffset.x = Mathf.Repeat(_currentUVOffset.x, 1f);
        _currentUVOffset.y = Mathf.Repeat(_currentUVOffset.y, 1f);

        _rawImage.uvRect = new Rect(_currentUVOffset.x, _currentUVOffset.y, rainDensity, rainDensity);
    }

    private void ApplyVisuals()
    {
        if (_rawImage != null)
        {
            Color c = rainColor;
            c.a = rainOpacity;
            _rawImage.color = c;
            ApplyUVRect();
        }
    }

    private void OnValidate()
    {
        // Terapkan preset otomatis jika bukan Custom
        switch (preset)
        {
            case RainPreset.GerimisTipis:
                rainDensity = 0.7f;
                rainOpacity = 0.45f;
                speedMultiplier = 0.75f;
                windStrength = 0.15f;
                break;
            case RainPreset.HujanSedang:
                rainDensity = 1.3f;
                rainOpacity = 0.7f;
                speedMultiplier = 1.0f;
                windStrength = 0.3f;
                break;
            case RainPreset.HujanLebat:
                rainDensity = 2.2f;
                rainOpacity = 0.85f;
                speedMultiplier = 1.4f;
                windStrength = 0.5f;
                break;
            case RainPreset.BadaiNoir:
                rainDensity = 3.0f;
                rainOpacity = 0.95f;
                speedMultiplier = 1.8f;
                windStrength = 0.75f;
                break;
            case RainPreset.Custom:
                // Biarkan nilai yang diatur manual oleh user
                break;
        }

        if (_rawImage != null)
        {
            if (rainTexture != null) _rawImage.texture = rainTexture;
            ApplyVisuals();
        }
    }
}
