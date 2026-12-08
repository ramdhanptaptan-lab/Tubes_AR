using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pasang ke "InspectSceneManager" di scene InspectItem (dibuat otomatis oleh menu Zetcil).
// Menampilkan salinan model yang diketuk, bisa diputar dan di-zoom, dengan keterangan di sebelahnya.
public class ZetcilInspectScene : MonoBehaviour
{
    [Header("Panggung 3D")]
    public Transform stageRoot;
    public Camera inspectCamera;
    [Tooltip("Ukuran model di layar. Model otomatis disesuaikan.")]
    public float fitSize = 1.2f;
    [Tooltip("Geser model ke kiri (negatif) agar ada ruang untuk kartu keterangan di kanan.")]
    public float modelOffsetX = -0.55f;

    [Header("UI")]
    public TMP_Text titleText;
    public TMP_Text descriptionText;

    [Header("Isi Kartu Terstruktur (opsional)")]
    [Tooltip("Objek kotak hitam; disembunyikan kalau item tidak punya Key Value.")]
    public GameObject keyBox;
    public TMP_Text keyLabelText;
    public TMP_Text keyValueText;
    public TMP_Text keyNoteText;
    [Tooltip("Satu TMP per bagian. Heading ke-1 dipasangkan dengan Body ke-1, dst. Bagian yang tidak terpakai disembunyikan.")]
    public TMP_Text[] sectionHeadingTexts;
    public TMP_Text[] sectionBodyTexts;
    [Tooltip("Warna judul bagian bila semua bagian digabung ke satu teks (Description Text).")]
    public string headingColorHex = "#9C2B1E";
    public Button closeButton;
    public Button zoomInButton;
    public Button zoomOutButton;
    [Tooltip("EventSystem milik scene ini. Dihapus otomatis kalau scene AR sudah punya EventSystem.")]
    public GameObject localEventSystem;

    [Header("Kontrol")]
    public float rotateSpeed = 0.4f;
    public float minZoom = 0.6f;
    public float maxZoom = 3f;
    public float scrollStep = 0.1f;
    public float buttonZoomStep = 0.25f;
    public bool idleRotate = true;
    public float idleSpeed = 15f;

    private GameObject pivot;
    private float zoom = 1f;
    private float fitScale = 1f;
    private bool dragging;
    private float previousPinch = -1f;

    void Awake()
    {
        if (localEventSystem != null && EventSystem.current != null &&
            EventSystem.current.gameObject != localEventSystem)
        {
            Destroy(localEventSystem);
        }
    }

    void Start()
    {
        if (inspectCamera != null)
        {
            inspectCamera.depth = 100f; // tampil di atas kamera AR
            AudioListener listener = inspectCamera.GetComponent<AudioListener>();
            if (listener != null &&
                FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length > 1)
                listener.enabled = false;
        }

        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (zoomInButton != null) zoomInButton.onClick.AddListener(ZoomIn);
        if (zoomOutButton != null) zoomOutButton.onClick.AddListener(ZoomOut);

        ZetcilInspectable item = ZetcilInspectData.Current;
        if (item != null) BuildModel(item);
    }

    private void BuildModel(ZetcilInspectable item)
    {
        FillContent(item);
        if (stageRoot == null) return;

        pivot = new GameObject("InspectPivot");
        pivot.transform.SetParent(stageRoot, false);

        GameObject clone = Instantiate(item.gameObject, pivot.transform);
        clone.SetActive(true);

        ZetcilInspectable ins = clone.GetComponent<ZetcilInspectable>();
        if (ins != null) Destroy(ins);
        foreach (Collider c in clone.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Renderer r in clone.GetComponentsInChildren<Renderer>(true)) r.enabled = true;

        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = item.transform.localRotation;

        // ukur lalu pusatkan model (pivot masih di titik nol, tanpa rotasi dan skala)
        Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            fitScale = maxDim > 0.0001f ? fitSize / maxDim : 1f;
            clone.transform.position -= (b.center - pivot.transform.position);
        }

        pivot.transform.localPosition = new Vector3(modelOffsetX, 0f, 0f);
        pivot.transform.localRotation = Quaternion.Euler(item.inspectStartRotation);
        pivot.transform.localScale = Vector3.one * fitScale;
    }

    // Mengisi semua teks kartu dari data item.
    private void FillContent(ZetcilInspectable item)
    {
        string title = string.IsNullOrEmpty(item.caseTitle) ? item.itemName : item.caseTitle;
        if (titleText != null) titleText.text = title;

        // kotak kunci
        bool hasKey = !string.IsNullOrEmpty(item.keyValue) || !string.IsNullOrEmpty(item.keyLabel);
        if (keyBox != null) keyBox.SetActive(hasKey);
        if (keyLabelText != null) keyLabelText.text = item.keyLabel;
        if (keyValueText != null) keyValueText.text = item.keyValue;
        if (keyNoteText != null) keyNoteText.text = item.keyNote;

        bool hasSections = item.sections != null && item.sections.Length > 0;
        bool perSectionUI = (sectionHeadingTexts != null && sectionHeadingTexts.Length > 0) ||
                            (sectionBodyTexts != null && sectionBodyTexts.Length > 0);

        if (hasSections && perSectionUI)
        {
            int slots = Mathf.Max(
                sectionHeadingTexts != null ? sectionHeadingTexts.Length : 0,
                sectionBodyTexts != null ? sectionBodyTexts.Length : 0);

            for (int i = 0; i < slots; i++)
            {
                bool has = i < item.sections.Length;

                if (sectionHeadingTexts != null && i < sectionHeadingTexts.Length && sectionHeadingTexts[i] != null)
                {
                    sectionHeadingTexts[i].gameObject.SetActive(has);
                    if (has) sectionHeadingTexts[i].text = item.sections[i].heading;
                }
                if (sectionBodyTexts != null && i < sectionBodyTexts.Length && sectionBodyTexts[i] != null)
                {
                    sectionBodyTexts[i].gameObject.SetActive(has);
                    if (has) sectionBodyTexts[i].text = item.sections[i].body;
                }
            }
        }
        else if (hasSections)
        {
            // semua bagian digabung ke satu teks, judul bagian diberi warna
            string text = "";
            foreach (InspectSection sec in item.sections)
            {
                text += "<color=" + headingColorHex + "><b>" + sec.heading + "</b></color>\n" + sec.body + "\n\n";
            }
            if (descriptionText != null) descriptionText.text = text.TrimEnd();
        }
        else
        {
            if (descriptionText != null) descriptionText.text = item.description;
        }
    }

    void Update()
    {
        Vector2 pos, delta;
        bool down, held, up;
        bool has = ZetcilPointerInput.Read(out pos, out delta, out down, out held, out up);

        float pinch;
        bool pinching = ZetcilPointerInput.TryGetPinch(out pinch);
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

        float scroll = ZetcilPointerInput.GetScroll();
        if (Mathf.Abs(scroll) > 0.01f) zoom += Mathf.Sign(scroll) * scrollStep;

        if (has && !pinching)
        {
            if (down) dragging = !ZetcilPointerInput.IsOverUI();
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

    public void ZoomIn()  { zoom = Mathf.Clamp(zoom + buttonZoomStep, minZoom, maxZoom); }
    public void ZoomOut() { zoom = Mathf.Clamp(zoom - buttonZoomStep, minZoom, maxZoom); }

    // === Tutup scene inspect, kembali ke AR ===
    public void Close()
    {
        ZetcilInspectData.Current = null;
        if (SceneManager.sceneCount > 1)
            SceneManager.UnloadSceneAsync(gameObject.scene);
        else
            Debug.Log("Scene Inspect dijalankan sendiri (tanpa scene AR), jadi tombol Tutup tidak melakukan apa-apa.");
    }
}