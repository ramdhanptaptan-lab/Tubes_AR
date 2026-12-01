using TMPro;
using UnityEngine;

// Pasang ke ROOT model 3D kartu Trias (anak dari Image Target).
// - Model muncul seperti biasa saat kartu terdeteksi, beserta kartu info di sisi layar.
// - Ketuk model -> terpilih: geser = putar, cubit/scroll = zoom.
// - Ketuk bagian kosong (bukan tombol) atau ketuk model lagi -> selesai.
// - Saat kartu hilang, rotasi dan zoom dikembalikan seperti semula.
// Jangan pasang ZetcilInspectable di model yang sama (itu untuk kartu misi).
public class ZetcilManipulable : MonoBehaviour
{
    [Header("Informasi Item")]
    public string itemName = "Nama Item";
    [TextArea(4, 12)]
    public string description = "Keterangan item ditulis di sini.";

    [Header("Kartu Info di Sisi Layar (dibuat oleh menu Zetcil)")]
    public GameObject infoPanel;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text hintText;
    public string idleHint = "KETUK MODEL UNTUK MEMUTAR & ZOOM";
    public string selectedHint = "GESER: PUTAR  |  CUBIT / SCROLL: ZOOM  |  KETUK KOSONG: SELESAI";

    [Header("Kontrol")]
    public float rotateSpeed = 0.4f;
    public float minZoom = 0.5f;
    public float maxZoom = 3f;
    public float scrollStep = 0.1f;
    public float smoothSpeed = 12f;
    public bool resetWhenLost = true;

    [Header("Deteksi Ketukan")]
    public float tapMaxMove = 20f;
    public float tapMaxTime = 0.35f;

    // model yang sedang terpilih (hanya satu dalam satu waktu)
    public static ZetcilManipulable Selected;
    public static bool AnySelected { get { return Selected != null; } }

    private Renderer[] renderers;
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private float targetZoom = 1f;
    private float currentZoom = 1f;
    private float previousPinch = -1f;
    private bool wasVisible;

    private Vector2 downPos;
    private float downTime;
    private bool downOverUI;
    private bool dragMoved;
    private bool hitThis;

    void Awake()
    {
        EnsureCollider();
    }

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;

        if (titleText != null) titleText.text = itemName;
        if (descriptionText != null) descriptionText.text = description;
        if (hintText != null) hintText.text = idleHint;
        if (infoPanel != null) infoPanel.SetActive(false);
    }

    void OnDisable()
    {
        if (Selected == this) Selected = null;
    }

    void Update()
    {
        bool visible = IsVisible();
        if (visible != wasVisible)
        {
            wasVisible = visible;
            if (infoPanel != null) infoPanel.SetActive(visible);
            if (!visible && resetWhenLost) ResetState();
        }
        if (!visible) return;

        HandleInput();

        currentZoom = Mathf.Lerp(currentZoom, targetZoom, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
        transform.localScale = baseScale * currentZoom;
    }

    private void HandleInput()
    {
        Vector2 pos, delta;
        bool down, held, up;
        if (!ZetcilPointerInput.Read(out pos, out delta, out down, out held, out up)) return;

        float pinch;
        bool pinching = ZetcilPointerInput.TryGetPinch(out pinch);

        if (down)
        {
            downOverUI = ZetcilPointerInput.IsOverUI();
            downPos = pos;
            downTime = Time.unscaledTime;
            dragMoved = false;
            hitThis = !downOverUI && RaycastThis(pos);
        }

        if (Selected == this)
        {
            // zoom: cubit
            if (pinching)
            {
                if (previousPinch > 0f) targetZoom *= pinch / previousPinch;
                previousPinch = pinch;
            }
            else
            {
                previousPinch = -1f;
            }

            // zoom: scroll mouse
            float scroll = ZetcilPointerInput.GetScroll();
            if (Mathf.Abs(scroll) > 0.01f) targetZoom += Mathf.Sign(scroll) * scrollStep;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        if (held && !downOverUI && !pinching)
        {
            if ((pos - downPos).magnitude > tapMaxMove) dragMoved = true;

            if (dragMoved && Selected == this)
            {
                transform.Rotate(Vector3.up, -delta.x * rotateSpeed, Space.World);
                transform.Rotate(Vector3.right, delta.y * rotateSpeed, Space.World);
            }
        }

        if (up)
        {
            bool isTap = !dragMoved && (Time.unscaledTime - downTime) <= tapMaxTime;
            if (isTap && !downOverUI)
            {
                if (hitThis) { if (Selected == this) Deselect(); else Select(); }
                else if (Selected == this) Deselect();
            }
        }
    }

    public void Select()
    {
        if (Selected != null && Selected != this) Selected.Deselect();
        Selected = this;
        previousPinch = -1f;
        if (hintText != null) hintText.text = selectedHint;
    }

    public void Deselect()
    {
        if (Selected == this) Selected = null;
        if (hintText != null) hintText.text = idleHint;
    }

    // Opsional: tombol +/- bisa memanggil dua fungsi ini
    public void ZoomIn()  { if (Selected == this) targetZoom = Mathf.Clamp(targetZoom + 0.25f, minZoom, maxZoom); }
    public void ZoomOut() { if (Selected == this) targetZoom = Mathf.Clamp(targetZoom - 0.25f, minZoom, maxZoom); }

    private void ResetState()
    {
        Deselect();
        targetZoom = 1f;
        currentZoom = 1f;
        transform.localScale = baseScale;
        transform.localRotation = baseRotation;
    }

    private bool IsVisible()
    {
        if (renderers == null) return false;
        foreach (Renderer r in renderers)
        {
            if (r != null && r.enabled && r.gameObject.activeInHierarchy) return true;
        }
        return false;
    }

    private bool RaycastThis(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Ray ray = cam.ScreenPointToRay(screenPos);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 1000f))
            return hit.collider.GetComponentInParent<ZetcilManipulable>() == this;
        return false;
    }

    private void EnsureCollider()
    {
        if (GetComponentInChildren<Collider>(true) != null) return;

        Renderer[] rs = GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return;

        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        box.center = transform.InverseTransformPoint(b.center);

        Vector3 s = transform.lossyScale;
        box.size = new Vector3(
            b.size.x / Mathf.Max(0.0001f, Mathf.Abs(s.x)),
            b.size.y / Mathf.Max(0.0001f, Mathf.Abs(s.y)),
            b.size.z / Mathf.Max(0.0001f, Mathf.Abs(s.z)));
    }
}