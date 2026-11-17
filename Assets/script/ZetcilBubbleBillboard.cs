using UnityEngine;

// Pasang ke objek Canvas (World Space) bubble yang menjadi child Image Target.
// Fungsi: bubble selalu menghadap kamera, melayang naik-turun pelan,
// "pop" (membesar halus) saat pertama aktif, dan mendukung zoom dari ZetcilInfoZoom.
public class ZetcilBubbleBillboard : MonoBehaviour
{
    [Header("Billboard")]
    public bool faceCamera = true;

    [Header("Floating")]
    public float floatAmplitude = 0.01f;  // tinggi gerak naik-turun
    public float floatSpeed = 2f;

    [Header("Pop Animation")]
    public float popDuration = 0.25f;

    [Header("Zoom (diatur otomatis oleh ZetcilInfoZoom)")]
    public float zoomMultiplier = 1f;

    private Vector3 startLocalPos;
    private Vector3 targetScale;
    private float popTimer;

    void Awake()
    {
        startLocalPos = transform.localPosition;
        targetScale = transform.localScale;
    }

    void OnEnable()
    {
        popTimer = 0f;
        transform.localScale = Vector3.zero;
    }

    void LateUpdate()
    {
        // pop in
        if (popTimer < popDuration) popTimer += Time.deltaTime;
        float t = popDuration > 0f ? Mathf.Clamp01(popTimer / popDuration) : 1f;
        float ease = 1f - Mathf.Pow(1f - t, 3f);

        // skala akhir = ukuran asli x efek pop x zoom
        transform.localScale = targetScale * ease * zoomMultiplier;

        // melayang
        float offset = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        transform.localPosition = startLocalPos + new Vector3(0, offset, 0);

        // menghadap kamera
        if (faceCamera && Camera.main != null)
        {
            Transform cam = Camera.main.transform;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position, cam.up);
        }
    }
}