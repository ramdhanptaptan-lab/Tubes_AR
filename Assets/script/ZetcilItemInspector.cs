using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Layar "inspect" bergaya Resident Evil:
// - Ketuk model 3D di atas kartu  -> layar inspect terbuka (model besar + keterangan di sebelahnya)
// - Di layar inspect: geser = putar, cubit / scroll = zoom, tombol Tutup memanggil Close()
// - Di mode AR: geser layar (di luar UI) memutar model yang terdaftar di arRotateTargets
// Model ditampilkan oleh kamera khusus (StageCamera) ke RenderTexture, jauh dari scene AR,
// sehingga tidak mengganggu Vuforia. Kompatibel dengan Input Manager (Old) dan Input System (New).
public class ZetcilItemInspector : MonoBehaviour
{
    [Header("Kamera AR")]
    [Tooltip("Kosongkan untuk memakai Camera.main (ARCamera bertag MainCamera).")]
    public Camera arCamera;

    [Header("UI Inspect")]
    public GameObject inspectPanel;
    public RawImage viewport;
    public TMP_Text titleText;
    public TMP_Text descriptionText;

    [Header("Panggung 3D (Stage)")]
    public Camera stageCamera;
    [Tooltip("Objek kosong yang diletakkan jauh dari scene AR, misal (0, -5000, 0).")]
    public Transform stageRoot;
    public int renderTextureSize = 1024;
    [Tooltip("Ukuran model di layar inspect. Model otomatis disesuaikan.")]
    public float fitSize = 1.2f;

    [Header("Kontrol di Layar Inspect")]
    public float rotateSpeed = 0.4f;
    public float minZoom = 0.6f;
    public float maxZoom = 3f;
    public float scrollStep = 0.1f;
    public float buttonZoomStep = 0.25f;
    public bool idleRotate = true;
    public float idleSpeed = 15f;

    [Header("Rotasi di Mode AR (opsional)")]
    public List<Transform> arRotateTargets = new List<Transform>();
    public float arRotateSpeed = 0.4f;

    [Header("Deteksi Ketukan")]
    public float tapMaxMove = 20f;
    public float tapMaxTime = 0.35f;

    private RenderTexture rt;
    private GameObject pivot;
    private bool inspecting;
    private float zoom = 1f;
    private float fitScale = 1f;
    private bool dragging;
    private float previousPinch = -1f;
    private Vector2 lastMousePos;

    // ketukan di mode AR
    private Vector2 downPos;
    private float downTime;
    private bool downOverUI;
    private bool dragMoved;
    private ZetcilInspectable candidate;

    void Start()
    {
        if (arCamera == null) arCamera = Camera.main;

        if (stageCamera != null)
        {
            rt = new RenderTexture(renderTextureSize, renderTextureSize, 24);
            stageCamera.targetTexture = rt;
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            stageCamera.fieldOfView = 30f;
            stageCamera.nearClipPlane = 0.1f;
            stageCamera.farClipPlane = 20f;
            AudioListener listener = stageCamera.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = false;
            stageCamera.enabled = false;
        }
        if (viewport != null) viewport.texture = rt;
        if (inspectPanel != null) inspectPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
    }

    void Update()
    {
        Vector2 pos, delta;
        bool down, held, up;
        bool hasPointer = ReadPointer(out pos, out delta, out down, out held, out up);

        if (inspecting) UpdateInspect(hasPointer, pos, delta, down, held, up);
        else if (hasPointer) UpdateAR(pos, delta, down, held, up);
    }

    // ============ MODE AR: ketuk objek untuk membuka inspect ============
    private void UpdateAR(Vector2 pos, Vector2 delta, bool down, bool held, bool up)
    {
        if (down)
        {
            downOverUI = IsOverUI();
            downPos = pos;
            downTime = Time.unscaledTime;
            dragMoved = false;
            candidate = downOverUI ? null : RaycastItem(pos);
        }

        float pinch;
        bool pinching = TryGetPinchDistance(out pinch);

        if (held && !downOverUI && !pinching)
        {
            if ((pos - downPos).magnitude > tapMaxMove) dragMoved = true;

            if (dragMoved)
            {
                foreach (Transform t in arRotateTargets)
                {
                    if (t != null) t.Rotate(Vector3.up, -delta.x * arRotateSpeed, Space.World);
                }
            }
        }

        if (up)
        {
            bool isTap = !dragMoved && (Time.unscaledTime - downTime) <= tapMaxTime;
            if (candidate != null && isTap) Open(candidate);
            candidate = null;
        }
    }

    private ZetcilInspectable RaycastItem(Vector2 screenPos)
    {
        if (arCamera == null) return null;
        Ray ray = arCamera.ScreenPointToRay(screenPos);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 1000f))
            return hit.collider.GetComponentInParent<ZetcilInspectable>();
        return null;
    }

    // ============ MODE INSPECT ============
    private void UpdateInspect(bool hasPointer, Vector2 pos, Vector2 delta, bool down, bool held, bool up)
    {
        float pinch;
        bool pinching = TryGetPinchDistance(out pinch);

        // cubit untuk zoom
        if (pinching)
        {
            if (previousPinch > 0f) zoom *= pinch / previousPinch;
            previousPinch = pinch;
            dragging = false;
        }
        else
        {
            previousPinch = -1f;
        }

        // scroll untuk zoom
        float scroll = GetScroll();
        if (Mathf.Abs(scroll) > 0.01f) zoom += Mathf.Sign(scroll) * scrollStep;

        // geser untuk memutar (hanya jika dimulai di area viewport)
        if (hasPointer && !pinching)
        {
            if (down && viewport != null &&
                RectTransformUtility.RectangleContainsScreenPoint(viewport.rectTransform, pos, null))
                dragging = true;

            if (up || !held) dragging = false;

            if (dragging && pivot != null)
            {
                pivot.transform.Rotate(Vector3.up, -delta.x * rotateSpeed, Space.World);
                pivot.transform.Rotate(Vector3.right, delta.y * rotateSpeed, Space.World);
            }
        }

        if (!dragging && idleRotate && pivot != null)
            pivot.transform.Rotate(Vector3.up, idleSpeed * Time.unscaledDeltaTime, Space.World);

        zoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        if (pivot != null) pivot.transform.localScale = Vector3.one * fitScale * zoom;
    }

    // === Buka layar inspect untuk item tertentu ===
    public void Open(ZetcilInspectable item)
    {
        if (inspecting || item == null || stageRoot == null) return;

        ClearStage();

        pivot = new GameObject("InspectPivot");
        pivot.transform.SetParent(stageRoot, false);

        GameObject clone = Instantiate(item.gameObject, pivot.transform);
        clone.SetActive(true);

        ZetcilInspectable ins = clone.GetComponent<ZetcilInspectable>();
        if (ins != null) Destroy(ins);
        foreach (Collider c in clone.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Renderer r in clone.GetComponentsInChildren<Renderer>(true)) r.enabled = true;

        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;

        // sesuaikan ukuran dan pusatkan model
        Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            fitScale = maxDim > 0.0001f ? fitSize / maxDim : 1f;
            clone.transform.position -= (b.center - pivot.transform.position);
        }
        else
        {
            fitScale = 1f;
        }

        zoom = 1f;
        pivot.transform.localScale = Vector3.one * fitScale;

        if (titleText != null) titleText.text = item.itemName;
        if (descriptionText != null) descriptionText.text = item.description;

        if (stageCamera != null) stageCamera.enabled = true;
        if (inspectPanel != null) inspectPanel.SetActive(true);

        inspecting = true;
        dragging = false;
        previousPinch = -1f;
    }

    // === Dipanggil dari tombol TUTUP ===
    public void Close()
    {
        inspecting = false;
        dragging = false;
        ClearStage();
        if (stageCamera != null) stageCamera.enabled = false;
        if (inspectPanel != null) inspectPanel.SetActive(false);
    }

    // === Opsional: tombol + / - di layar inspect ===
    public void InspectZoomIn()  { zoom = Mathf.Clamp(zoom + buttonZoomStep, minZoom, maxZoom); }
    public void InspectZoomOut() { zoom = Mathf.Clamp(zoom - buttonZoomStep, minZoom, maxZoom); }

    private void ClearStage()
    {
        if (pivot != null) Destroy(pivot);
        pivot = null;
    }

    // ============ INPUT (mendukung Old dan New) ============
    private bool IsOverUI()
    {
        if (EventSystem.current == null) return false;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
            return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
#endif
        return EventSystem.current.IsPointerOverGameObject();
    }

    private bool ReadPointer(out Vector2 pos, out Vector2 delta, out bool down, out bool held, out bool up)
    {
        pos = Vector2.zero; delta = Vector2.zero; down = false; held = false; up = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            pos = t.position;
            delta = t.deltaPosition;
            down = t.phase == TouchPhase.Began;
            up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            held = !up;
            return true;
        }
        pos = Input.mousePosition;
        delta = pos - lastMousePos;
        lastMousePos = pos;
        down = Input.GetMouseButtonDown(0);
        up = Input.GetMouseButtonUp(0);
        held = Input.GetMouseButton(0);
        return true;
#elif ENABLE_INPUT_SYSTEM
        Pointer p = Pointer.current;
        if (p == null) return false;
        pos = p.position.ReadValue();
        delta = p.delta.ReadValue();
        down = p.press.wasPressedThisFrame;
        up = p.press.wasReleasedThisFrame;
        held = p.press.isPressed;
        return true;
#else
        return false;
#endif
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
        Touchscreen screen = Touchscreen.current;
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