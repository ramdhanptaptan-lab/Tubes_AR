using UnityEngine;

// Satu bagian keterangan: judul kecil + isi.
[System.Serializable]
public class InspectSection
{
    public string heading = "KORBAN";
    [TextArea(2, 8)]
    public string body = "";
}

// Pasang ke ROOT model 3D (anak dari Image Target).
// Berisi isi yang tampil di scene Inspect. Tampilan scene-nya sama untuk semua kartu,
// hanya isi di sini yang berbeda.
// Collider untuk deteksi ketukan dibuat otomatis kalau model belum punya.
public class ZetcilInspectable : MonoBehaviour
{
    [Header("Judul")]
    public string itemName = "Nama Item";
    [Tooltip("Judul di bar atas scene Inspect, misal 'KASUS 06: GENSET KAMAR MAYAT'. Kosong = pakai Item Name.")]
    public string caseTitle = "";

    [Header("Kotak Kunci (opsional, kotak hitam di kartu)")]
    public string keyLabel = "";
    public string keyValue = "";
    public string keyNote = "";

    [Header("Bagian Keterangan")]
    public InspectSection[] sections = new InspectSection[0];

    [Header("Keterangan Sederhana (dipakai bila Bagian Keterangan kosong)")]
    [TextArea(4, 12)]
    public string description = "Keterangan item ditulis di sini.";

    [Header("Tampilan di Scene Inspect")]
    [Tooltip("Sudut awal model saat layar inspect dibuka (derajat).")]
    public Vector3 inspectStartRotation = new Vector3(10f, -25f, 0f);

    void Awake()
    {
        EnsureCollider();
    }

    private void EnsureCollider()
    {
        if (GetComponentInChildren<Collider>(true) != null) return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        box.center = transform.InverseTransformPoint(b.center);

        Vector3 s = transform.lossyScale;
        box.size = new Vector3(
            b.size.x / Mathf.Max(0.0001f, Mathf.Abs(s.x)),
            b.size.y / Mathf.Max(0.0001f, Mathf.Abs(s.y)),
            b.size.z / Mathf.Max(0.0001f, Mathf.Abs(s.z)));
    }
}