using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

// Letakkan file ini di folder Assets/Editor.
// Menu: Zetcil > Buat Scene Inspect Item
// Membuat scene "InspectItem" lengkap (kamera, lampu, UI bergaya kartu krem) dan
// menambahkannya ke Build Settings.
public static class ZetcilInspectSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/InspectItem.unity";

    private static readonly Color Cream = new Color32(237, 230, 214, 255);
    private static readonly Color Ink   = new Color32(15, 15, 18, 255);
    private static readonly Color Gold  = new Color32(176, 128, 32, 255);
    private static readonly Color Dark  = new Color32(14, 15, 19, 255);

    [MenuItem("Zetcil/Buat Scene Inspect Item")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Panggung 3D (jauh dari scene AR) ----------
        GameObject stage = new GameObject("InspectStage");
        stage.transform.position = new Vector3(0f, -5000f, 0f);

        GameObject camGO = new GameObject("InspectCamera");
        camGO.transform.SetParent(stage.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 0f, -3f);
        Camera cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Dark;
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 30f;
        cam.depth = 100f;
        camGO.AddComponent<AudioListener>();

        GameObject lightGO = new GameObject("KeyLight");
        lightGO.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
        Light light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = new Color(1f, 0.96f, 0.9f);

        // ---------- EventSystem ----------
        GameObject esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        InputSystemUIInputModule module = esGO.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        esGO.AddComponent<StandaloneInputModule>();
#endif

        // ---------- Canvas ----------
        GameObject canvasGO = new GameObject("CanvasInspect", typeof(RectTransform));
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        Transform root = canvasGO.transform;

        // Tombol kembali (kiri atas)
        Button btnClose = MakeButton("BtnTutup", root, new Vector2(0f, 1f),
            new Vector2(40f, -40f), new Vector2(264f, 107f), FindSprite("Btn_Kembali"), "KEMBALI");

        // Bar judul (nama item)
        RectTransform titleBar = Rect("TitleBar", root, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(330f, -40f), new Vector2(900f, 107f));
        Fill(titleBar, Cream, true);
        TextMeshProUGUI title = Label(titleBar, "TitleText", "NAMA ITEM", 48f, Ink,
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold, new Vector2(30f, 0f), new Vector2(-30f, 0f));

        // Kartu keterangan (kanan)
        RectTransform card = Rect("InfoCard", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-60f, -20f), new Vector2(760f, 760f));
        Fill(card, Cream, true);

        RectTransform header = Rect("InfoHeader", card, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 90f));
        Fill(header, Gold, false);
        Label(header, "HeaderText", "KETERANGAN ITEM", 40f, Cream,
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold, new Vector2(30f, 0f), new Vector2(-30f, 0f));

        RectTransform descRect = Rect("DescriptionArea", card, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI desc = Label(descRect, "DescriptionText", "Keterangan akan tampil di sini.", 36f, Ink,
            TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(36f, 36f), new Vector2(-36f, -120f));
        desc.enableAutoSizing = true;
        desc.fontSizeMin = 24f;
        desc.fontSizeMax = 38f;

        // Petunjuk dan tombol zoom (kiri bawah)
        RectTransform hint = Rect("HintText", root, new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(0f, 0f), new Vector2(40f, 150f), new Vector2(900f, 60f));
        Label(hint, "Hint", "GESER: PUTAR   |   CUBIT / SCROLL: ZOOM", 30f, Cream,
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold, Vector2.zero, Vector2.zero);

        Button btnZoomOut = MakeButton("BtnZoomOut", root, new Vector2(0f, 0f),
            new Vector2(40f, 40f), new Vector2(207f, 80f), FindSprite("Btn_ZoomOut"), "-");
        Button btnZoomIn = MakeButton("BtnZoomIn", root, new Vector2(0f, 0f),
            new Vector2(267f, 40f), new Vector2(207f, 80f), FindSprite("Btn_ZoomIn"), "+");

        // ---------- Manager ----------
        GameObject mgrGO = new GameObject("InspectSceneManager");
        ZetcilInspectScene mgr = mgrGO.AddComponent<ZetcilInspectScene>();
        mgr.stageRoot = stage.transform;
        mgr.inspectCamera = cam;
        mgr.titleText = title;
        mgr.descriptionText = desc;
        mgr.closeButton = btnClose;
        mgr.zoomInButton = btnZoomIn;
        mgr.zoomOutButton = btnZoomOut;
        mgr.localEventSystem = esGO;

        // ---------- Simpan dan daftarkan ke Build Settings ----------
        EditorSceneManager.SaveScene(scene, ScenePath);

        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath))
        {
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        EditorUtility.DisplayDialog("Selesai",
            "Scene InspectItem dibuat di " + ScenePath +
            " dan sudah ditambahkan ke Build Settings.\n\nTekan Play untuk melihat tampilannya.", "OK");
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

    private static Image Fill(RectTransform rt, Color color, bool shadow)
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
        return img;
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

    private static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos,
        Vector2 size, Sprite sprite, string fallbackLabel)
    {
        RectTransform rt = Rect(name, parent, anchor, anchor, anchor, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        if (sprite != null)
        {
            img.sprite = sprite;
            img.color = Color.white;
        }
        else
        {
            img.color = Cream;
            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = Color.black;
            sh.effectDistance = new Vector2(6f, -6f);
            Label(rt, "Label", fallbackLabel, 40f, Ink, TextAlignmentOptions.Center,
                FontStyles.Bold, Vector2.zero, Vector2.zero);
        }
        return btn;
    }

    private static Sprite FindSprite(string spriteName)
    {
        foreach (string guid in AssetDatabase.FindAssets(spriteName + " t:Sprite"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == spriteName)
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return null;
    }
}