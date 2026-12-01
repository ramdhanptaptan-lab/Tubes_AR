using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pasang ke GameObject kosong "InspectManager" di scene AR.
// - Ketuk model (yang punya ZetcilInspectable) -> scene Inspect dimuat DI ATAS scene AR (additive)
// - UI AR yang terdaftar di hideWhileInspecting disembunyikan, lalu dimunculkan lagi saat inspect ditutup
// - Vuforia tetap berjalan, jadi kembali ke AR instan.
public class ZetcilSceneInspector : MonoBehaviour
{
    [Header("Kamera AR")]
    [Tooltip("Kosongkan untuk memakai Camera.main (ARCamera bertag MainCamera).")]
    public Camera arCamera;

    [Header("Scene Inspect")]
    public string inspectSceneName = "InspectItem";
    [Tooltip("UI/objek scene AR yang harus disembunyikan saat inspect (Canvasframe, ZoomManager, dst). JANGAN isi InspectManager ini sendiri.")]
    public List<GameObject> hideWhileInspecting = new List<GameObject>();

    [Header("Rotasi di Mode AR (opsional)")]
    public List<Transform> arRotateTargets = new List<Transform>();
    public float arRotateSpeed = 0.4f;

    [Header("Deteksi Ketukan")]
    public float tapMaxMove = 20f;
    public float tapMaxTime = 0.35f;

    private bool isInspecting;
    private readonly List<GameObject> hidden = new List<GameObject>();

    private Vector2 downPos;
    private float downTime;
    private bool downOverUI;
    private bool dragMoved;
    private ZetcilInspectable candidate;

    void Start()
    {
        if (arCamera == null) arCamera = Camera.main;
    }

    void OnEnable()  { SceneManager.sceneUnloaded += OnSceneUnloaded; }
    void OnDisable() { SceneManager.sceneUnloaded -= OnSceneUnloaded; }

    void Update()
    {
        if (isInspecting) return;

        Vector2 pos, delta;
        bool down, held, up;
        if (!ZetcilPointerInput.Read(out pos, out delta, out down, out held, out up)) return;

        if (down)
        {
            downOverUI = ZetcilPointerInput.IsOverUI();
            downPos = pos;
            downTime = Time.unscaledTime;
            dragMoved = false;
            candidate = downOverUI ? null : RaycastItem(pos);
        }

        float pinch;
        bool pinching = ZetcilPointerInput.TryGetPinch(out pinch);

        if (held && !downOverUI && !pinching)
        {
            if ((pos - downPos).magnitude > tapMaxMove) dragMoved = true;

            if (dragMoved && !ZetcilManipulable.AnySelected)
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

    // === Buka scene inspect untuk item tertentu ===
    public void Open(ZetcilInspectable item)
    {
        if (isInspecting || item == null) return;

        if (!Application.CanStreamedLevelBeLoaded(inspectSceneName))
        {
            Debug.LogError("Scene '" + inspectSceneName + "' belum ada di File > Build Settings > Scenes In Build.");
            return;
        }

        ZetcilInspectData.Current = item;

        hidden.Clear();
        foreach (GameObject go in hideWhileInspecting)
        {
            if (go != null && go.activeSelf)
            {
                go.SetActive(false);
                hidden.Add(go);
            }
        }

        candidate = null;
        isInspecting = true;
        SceneManager.LoadSceneAsync(inspectSceneName, LoadSceneMode.Additive);
    }

    // Dipanggil otomatis saat scene inspect ditutup
    private void OnSceneUnloaded(Scene scene)
    {
        if (!isInspecting || scene.name != inspectSceneName) return;

        foreach (GameObject go in hidden)
        {
            if (go != null) go.SetActive(true);
        }
        hidden.Clear();
        isInspecting = false;
    }
}