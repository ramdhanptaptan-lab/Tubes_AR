using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Letakkan file ini di folder Assets/Editor (BUKAN di Assets/script).
// Menu: Zetcil > Buat Panel Info Samping (model terpilih)
// 1. Pilih model kartu Trias di Hierarchy (anak dari Image Target)
// 2. Jalankan menu ini
// Hasil: kartu info bergaya krem di sisi kanan layar, terhubung ke ZetcilManipulable.
public static class ZetcilSideInfoBuilder
{
    private static readonly Color Cream = new Color32(237, 230, 214, 255);
    private static readonly Color Ink   = new Color32(15, 15, 18, 255);
    private static readonly Color Gold  = new Color32(176, 128, 32, 255);

    [MenuItem("Zetcil/Buat Panel Info Samping (model terpilih)")]
    public static void Build()
    {
        GameObject model = Selection.activeGameObject;
        if (model == null || !model.scene.IsValid())
        {
            EditorUtility.DisplayDialog("Pilih model dulu",
                "Klik model kartu Trias di Hierarchy (anak dari Image Target), lalu jalankan menu ini lagi.", "OK");
            return;
        }

        ZetcilManipulable m = model.GetComponent<ZetcilManipulable>();
        if (m == null) m = Undo.AddComponent<ZetcilManipulable>(model);

        Transform parent = FindOrCreateParent();
        string suffix = model.name;

        // ---------- Kartu info (kanan, tengah) ----------
        RectTransform card = Rect("InfoCard_" + suffix, parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-60f, 0f), new Vector2(560f, 600f));
        Fill(card, Cream, true);

        RectTransform header = Rect("Header", card, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 80f));
        Fill(header, Gold, false);
        Label(header, "HeaderText", "INFORMASI", 38f, Cream, TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold, new Vector2(30f, 0f), new Vector2(-30f, 0f));

        RectTransform titleArea = Rect("TitleArea", card, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(0f, 100f));
        TextMeshProUGUI title = Label(titleArea, "TitleText", "NAMA ITEM", 44f, Ink,
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold, new Vector2(30f, 0f), new Vector2(-30f, 0f));
        title.enableAutoSizing = true;
        title.fontSizeMin = 28f;
        title.fontSizeMax = 44f;

        RectTransform descArea = Rect("DescArea", card, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        descArea.offsetMin = new Vector2(0f, 100f);
        descArea.offsetMax = new Vector2(0f, -200f);
        TextMeshProUGUI desc = Label(descArea, "DescriptionText", "Keterangan item.", 32f, Ink,
            TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(30f, 0f), new Vector2(-30f, 0f));
        desc.enableAutoSizing = true;
        desc.fontSizeMin = 22f;
        desc.fontSizeMax = 34f;

        RectTransform hint = Rect("HintBar", card, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 80f));
        Fill(hint, Ink, false);
        TextMeshProUGUI hintText = Label(hint, "HintText", "KETUK MODEL UNTUK MEMUTAR & ZOOM", 24f, Cream,
            TextAlignmentOptions.Center, FontStyles.Bold, new Vector2(16f, 0f), new Vector2(-16f, 0f));
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 16f;
        hintText.fontSizeMax = 24f;

        // ---------- Hubungkan ke komponen ----------
        m.infoPanel = card.gameObject;
        m.titleText = title;
        m.descriptionText = desc;
        m.hintText = hintText;

        EditorUtility.SetDirty(m);
        EditorSceneManager.MarkSceneDirty(model.scene);
        Selection.activeGameObject = model;

        EditorUtility.DisplayDialog("Selesai",
            "Panel info dibuat: " + card.name +
            "\n\nIsi Item Name dan Description di komponen ZetcilManipulable pada model ini." +
            "\nPanel hanya tampil saat kartu terdeteksi (Play).", "OK");
    }

    private static Transform FindOrCreateParent()
    {
        GameObject uiRoot = GameObject.Find("UIRoot");
        if (uiRoot != null) return uiRoot.transform;

        GameObject existing = GameObject.Find("CanvasInfoSamping");
        if (existing != null) return existing.transform;

        GameObject canvasGO = new GameObject("CanvasInfoSamping", typeof(RectTransform));
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        return canvasGO.transform;
    }

    // ---------- Pembantu ----------
    private static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax,
        Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static void Fill(RectTransform rt, Color color, bool shadow)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (shadow)
        {
            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = Color.black;
            sh.effectDistance = new Vector2(6f, -6f);
        }
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string text, float size,
        Color color, TextAlignmentOptions align, FontStyles style, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        return tmp;
    }
}