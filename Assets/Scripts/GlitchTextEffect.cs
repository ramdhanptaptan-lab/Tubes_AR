using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Memberikan efek glitch gerakan (jitter / displacement) dan visual 
/// pada teks digital judul (seperti '00:00') secara periodik lalu kembali normal.
/// </summary>
public class GlitchTextEffect : MonoBehaviour
{
    [Header("Interval Glitch")]
    [Tooltip("Waktu minimal jeda antar glitch (detik)")]
    [SerializeField] private float minInterval = 2.5f;

    [Tooltip("Waktu maksimal jeda antar glitch (detik)")]
    [SerializeField] private float maxInterval = 5.0f;

    [Tooltip("Durasi satu burst glitch (detik)")]
    [SerializeField] private float glitchDuration = 0.2f;

    [Header("Intensitas Gerakan (Motion Glitch)")]
    [Tooltip("Seberapa jauh teks bergeser horizontal saat glitch (pixel)")]
    [SerializeField] private float glitchDisplacementX = 12f;

    [Tooltip("Seberapa jauh teks bergeser vertikal saat glitch (pixel)")]
    [SerializeField] private float glitchDisplacementY = 4f;

    [Tooltip("Rotasi mikro saat glitch (derajat)")]
    [SerializeField] private float maxRotationOffset = 2f;

    [Tooltip("Distorsi skala mikro saat glitch")]
    [SerializeField] private bool enableScaleJitter = true;

    [Header("Efek Angka Malfungsi (Digit Glitch)")]
    [Tooltip("Apakah teks angka sempat teracak/berubah saat glitch")]
    [SerializeField] private bool enableTextGlitch = true;

    [SerializeField] private string originalText = "00:00";

    [SerializeField] private string[] glitchVariations = new string[] 
    { 
        "08:00", 
        "00:80", 
        "88:00", 
        "00:08", 
        "--:--", 
        "0?:00",
        "00:00" 
    };

    [Header("Efek Flash Warna")]
    [Tooltip("Apakah warna teks berkedip terang sesaat saat glitch")]
    [SerializeField] private bool enableColorFlash = true;

    [SerializeField] private Color glitchColor = new Color(1f, 0.4f, 0.4f, 1f); // Merah terang / neon

    private RectTransform _rectTransform;
    private TextMeshProUGUI _tmpText;
    
    private Vector3 _originalLocalPos;
    private Quaternion _originalRotation;
    private Vector3 _originalLocalScale;
    private Color _originalColor;
    private Coroutine _glitchCoroutine;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _tmpText = GetComponent<TextMeshProUGUI>();

        if (_rectTransform != null)
        {
            _originalLocalPos = _rectTransform.localPosition;
            _originalRotation = _rectTransform.localRotation;
            _originalLocalScale = _rectTransform.localScale;
        }

        if (_tmpText != null)
        {
            if (string.IsNullOrEmpty(originalText)) originalText = _tmpText.text;
            _originalColor = _tmpText.color;
        }
    }

    private void OnEnable()
    {
        // Tangkap kembali posisi awal jika sempat bergeser saat nonaktif
        if (_rectTransform != null)
        {
            _originalLocalPos = _rectTransform.localPosition;
            _originalRotation = _rectTransform.localRotation;
            _originalLocalScale = _rectTransform.localScale;
        }

        _glitchCoroutine = StartCoroutine(GlitchLoop());
    }

    private void OnDisable()
    {
        if (_glitchCoroutine != null)
        {
            StopCoroutine(_glitchCoroutine);
            _glitchCoroutine = null;
        }
        ResetToOriginal();
    }

    private IEnumerator GlitchLoop()
    {
        while (true)
        {
            // Tunggu interval acak dalam kondisi normal
            float waitTime = Random.Range(minInterval, maxInterval);
            yield return new WaitForSeconds(waitTime);

            // Eksekusi Glitch Burst
            yield return StartCoroutine(DoGlitchBurst());

            // 30% peluang double-glitch (kedutan kembar cepat)
            if (Random.value < 0.3f)
            {
                yield return new WaitForSeconds(0.08f);
                yield return StartCoroutine(DoGlitchBurst());
            }

            // Pastikan selalu kembali normal
            ResetToOriginal();
        }
    }

    private IEnumerator DoGlitchBurst()
    {
        float elapsed = 0f;

        while (elapsed < glitchDuration)
        {
            // 1. Gerakan jitter / loncatan koordinat acak
            if (_rectTransform != null)
            {
                float offsetX = Random.Range(-glitchDisplacementX, glitchDisplacementX);
                float offsetY = Random.Range(-glitchDisplacementY, glitchDisplacementY);
                _rectTransform.localPosition = _originalLocalPos + new Vector3(offsetX, offsetY, 0f);

                float rotZ = Random.Range(-maxRotationOffset, maxRotationOffset);
                _rectTransform.localRotation = _originalRotation * Quaternion.Euler(0f, 0f, rotZ);

                if (enableScaleJitter)
                {
                    float scaleX = _originalLocalScale.x * Random.Range(0.93f, 1.07f);
                    float scaleY = _originalLocalScale.y * Random.Range(0.95f, 1.05f);
                    _rectTransform.localScale = new Vector3(scaleX, scaleY, _originalLocalScale.z);
                }
            }

            // 2. Ganti angka acak sesaat (malfungsi angka)
            if (enableTextGlitch && _tmpText != null && glitchVariations != null && glitchVariations.Length > 0)
            {
                _tmpText.text = glitchVariations[Random.Range(0, glitchVariations.Length)];
            }

            // 3. Kedipan warna merah terang
            if (enableColorFlash && _tmpText != null)
            {
                _tmpText.color = (Random.value > 0.4f) ? glitchColor : _originalColor;
            }

            // Frame glitch sangat singkat (25 - 45 milidetik)
            float stepDuration = Random.Range(0.025f, 0.045f);
            elapsed += stepDuration;
            yield return new WaitForSeconds(stepDuration);
        }

        ResetToOriginal();
    }

    private void ResetToOriginal()
    {
        if (_rectTransform != null)
        {
            _rectTransform.localPosition = _originalLocalPos;
            _rectTransform.localRotation = _originalRotation;
            _rectTransform.localScale = _originalLocalScale;
        }

        if (_tmpText != null)
        {
            _tmpText.text = originalText;
            _tmpText.color = _originalColor;
        }
    }
}
