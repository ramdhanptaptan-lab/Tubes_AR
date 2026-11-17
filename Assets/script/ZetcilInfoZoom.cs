using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Zoom informasi (bubble) di atas kartu.
// - HP: cubit dua jari
// - Laptop: scroll mouse
// - Tombol UI: panggil ZoomIn() / ZoomOut() / ResetZoom() dari OnClick
// Kompatibel dengan Input Manager (Old) maupun Input System (New).
//
// REVISI: kalau target memiliki ZetcilBubbleBillboard (di dirinya atau di induknya),
// zoom dititipkan ke script itu sehingga tidak bentrok dengan efek "pop".
public class ZetcilInfoZoom : MonoBehaviour
{
    [Header("Objek yang di-zoom")]
    [Tooltip("Isi dengan objek Bubble atau Canvas bubble tiap kartu. Boleh juga objek 3D.")]
    public List<Transform> zoomTargets = new List<Transform>();

    [Header("Batas Zoom")]
    public float minZoom = 0.6f;
    public float maxZoom = 3f;

    [Header("Kontrol")]
    public float buttonStep = 0.25f;        // tiap klik tombol + / -
    public float scrollStep = 0.1f;         // tiap notch scroll mouse
    public float pinchSensitivity = 1f;     // >1 = lebih cepat
    public float smoothSpeed = 12f;         // kehalusan animasi zoom

    [Header("Tampilan (opsional)")]
    [Tooltip("Teks kecil penunjuk zoom, misal 'x1.5'.")]
    public TMP_Text zoomLabel;

    private class Entry
    {
        public Transform target;
        public ZetcilBubbleBillboard billboard;
        public Vector3 baseScale;
        public bool baseReady;
    }

    private List<Entry> entries = new List<Entry>();
    private float targetZoom = 1f;
    private float currentZoom = 1f;
    private float previousPinchDistance = -1f;

    void Start()
    {
        foreach (Transform t in zoomTargets)
        {
            if (t == null) continue;
            var e = new Entry();
            e.target = t;
            e.billboard = t.GetComponentInParent<ZetcilBubbleBillboard>(true);
            entries.Add(e);
        }
        UpdateLabel();
    }

    void Update()
    {
        // --- Cubit dua jari ---
        float distance;
        if (TryGetPinchDistance(out distance))
        {
            if (previousPinchDistance > 0f && distance > 0f)
            {
                float ratio = distance / previousPinchDistance;
                targetZoom *= Mathf.Pow(ratio, pinchSensitivity);
            }
            previousPinchDistance = distance;
        }
        else
        {
            previousPinchDistance = -1f;
        }

        // --- Scroll mouse ---
        float scroll = GetScroll();
        if (Mathf.Abs(scroll) > 0.01f)
            targetZoom += Mathf.Sign(scroll) * scrollStep;

        targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);

        // --- Terapkan dengan halus ---
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
        ApplyZoom();
        UpdateLabel();
    }

    // === Dipanggil dari OnClick tombol ===
    public void ZoomIn()    { targetZoom = Mathf.Clamp(targetZoom + buttonStep, minZoom, maxZoom); }
    public void ZoomOut()   { targetZoom = Mathf.Clamp(targetZoom - buttonStep, minZoom, maxZoom); }
    public void ResetZoom() { targetZoom = 1f; }

    private void ApplyZoom()
    {
        foreach (Entry e in entries)
        {
            if (e.target == null) continue;

            // Ada billboard: titipkan nilai zoom, billboard yang mengatur skala.
            if (e.billboard != null)
            {
                e.billboard.zoomMultiplier = currentZoom;
                continue;
            }

            // Tanpa billboard: baca ukuran dasar setelah skala tidak nol.
            if (!e.baseReady)
            {
                if (e.target.localScale.sqrMagnitude < 1e-8f) continue;
                e.baseScale = e.target.localScale;
                e.baseReady = true;
            }
            e.target.localScale = e.baseScale * currentZoom;
        }
    }

    private void UpdateLabel()
    {
        if (zoomLabel != null)
            zoomLabel.text = "x" + currentZoom.ToString("0.0");
    }

    private bool TryGetPinchDistance(out float distance)
    {
        distance = 0f;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount >= 2)
        {
            distance = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
            return true;
        }
#elif ENABLE_INPUT_SYSTEM
        var screen = Touchscreen.current;
        if (screen != null)
        {
            int count = 0;
            Vector2 a = Vector2.zero, b = Vector2.zero;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                if (count == 0) a = touch.position.ReadValue();
                else if (count == 1) b = touch.position.ReadValue();
                count++;
            }
            if (count >= 2)
            {
                distance = Vector2.Distance(a, b);
                return true;
            }
        }
#endif
        return false;
    }

    private float GetScroll()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mouseScrollDelta.y;
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
        return 0f;
#endif
    }
}