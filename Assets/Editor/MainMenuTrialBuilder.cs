using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Membangun eksperimen UI Main Menu bergaya Persona 5 x L.A. Noire di scene MainMenu_Trial.unity
/// tanpa menyentuh scene MainMenu.unity asli.
/// </summary>
[InitializeOnLoad]
public static class MainMenuTrialBuilder
{
    private static readonly Color ColorNoir = new Color(0.059f, 0.059f, 0.071f, 1f);
    private static readonly Color ColorSlateSlash = new Color(0.11f, 0.12f, 0.15f, 0.90f);
    private static readonly Color ColorCrimson = new Color(0.757f, 0.071f, 0.122f, 1f);
    private static readonly Color ColorCream = new Color(0.929f, 0.902f, 0.839f, 1f);
    private static readonly Color ColorGold = new Color(0.878f, 0.647f, 0.149f, 1f);
    private static readonly Color ColorInk = new Color(0.094f, 0.094f, 0.106f, 1f);
    private static readonly Color ColorMuted = new Color(0.55f, 0.57f, 0.61f, 1f);

    static MainMenuTrialBuilder()
    {
        EditorApplication.delayCall += TryAutoBuildIfEmpty;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += TryAutoBuildIfEmpty;
    }

    private static void TryAutoBuildIfEmpty()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid()) return;

        // Jangan pernah menimpa MainMenuCanvas yang sudah ada / sudah disesuaikan user.
        if (GameObject.Find("MainMenuCanvas") != null) return;

        if (active.name == "MainMenu_Trial")
        {
            BuildTrialScene();
        }
    }

    [MenuItem("FORENSIC 00:00/Export MainMenu Package (.unitypackage)")]
    public static void ExportMainMenuPackage()
    {
        string savePath = EditorUtility.SaveFilePanel(
            "Export MainMenu Update Package",
            "",
            "MainMenu_Update",
            "unitypackage"
        );
        if (string.IsNullOrEmpty(savePath)) return;

        var paths = new List<string>();
        void AddIfExists(string p)
        {
            if (System.IO.File.Exists(p) || System.IO.Directory.Exists(p))
                paths.Add(p);
        }

        AddIfExists("Assets/Scenes/MainMenu.unity");
        AddIfExists("Assets/Scripts");
        AddIfExists("Assets/script/ZetcilARCapture.cs");
        AddIfExists("Assets/Sprites");
        AddIfExists("Assets/Audio/SFX");
        AddIfExists("Assets/Resources/Font");

        AssetDatabase.ExportPackage(
            paths.ToArray(),
            savePath,
            ExportPackageOptions.Recurse | ExportPackageOptions.Interactive
        );
    }

    [MenuItem("FORENSIC 00:00/Rebuild Persona 5 x LA Noire in MainMenu_Trial")]
    public static void OpenAndBuildTrialScene()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name != "MainMenu_Trial")
        {
            string trialPath = "Assets/Scenes/MainMenu_Trial.unity";
            if (!System.IO.File.Exists(trialPath))
            {
                Debug.LogError("[MainMenuTrialBuilder] Assets/Scenes/MainMenu_Trial.unity tidak ditemukan.");
                return;
            }
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(trialPath, OpenSceneMode.Single);
        }
        BuildTrialScene();
    }

    [MenuItem("FORENSIC 00:00/Apply Persona 5 x LA Noire to MainMenu (Main)")]
    public static void OpenAndApplyToMainMenu()
    {
        string mainMenuPath = "Assets/Scenes/MainMenu.unity";
        if (!System.IO.File.Exists(mainMenuPath))
        {
            Debug.LogError("[MainMenuTrialBuilder] Assets/Scenes/MainMenu.unity tidak ditemukan.");
            return;
        }

        string backupPath = "Assets/Scenes/MainMenu_Backup.unity";
        if (!System.IO.File.Exists(backupPath))
        {
            System.IO.File.Copy(mainMenuPath, backupPath);
            AssetDatabase.Refresh();
            Debug.Log("[MainMenuTrialBuilder] Backup scene asli dibuat di Assets/Scenes/MainMenu_Backup.unity");
        }

        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name != "MainMenu")
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Single);
        }

        BuildIntoActiveScene(isMainMenu: true);
    }

    private static void BuildTrialScene()
    {
        Scene trialScene = SceneManager.GetActiveScene();
        if (!trialScene.IsValid() || trialScene.name != "MainMenu_Trial") return;
        BuildIntoActiveScene(isMainMenu: false);
    }

    private static void BuildIntoActiveScene(bool isMainMenu)
    {
        Scene targetScene = SceneManager.GetActiveScene();
        if (!targetScene.IsValid()) return;

        GameObject preservedPanduan = null, preservedAbout = null, preservedSettings = null;
        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            if (root.name != "MainMenuCanvas") continue;
            if (isMainMenu)
            {
                if (preservedPanduan == null)
                {
                    Transform p = root.transform.Find("Modal_Panduan");
                    if (p != null) { p.SetParent(null, false); preservedPanduan = p.gameObject; }
                }
                if (preservedAbout == null)
                {
                    Transform a = root.transform.Find("Modal_Tim");
                    if (a != null) { a.SetParent(null, false); preservedAbout = a.gameObject; }
                }
                if (preservedSettings == null)
                {
                    Transform s = root.transform.Find("Modal_Settings");
                    if (s != null) { s.SetParent(null, false); preservedSettings = s.gameObject; }
                }
            }
            Object.DestroyImmediate(root);
        }

        Camera cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            SceneManager.MoveGameObjectToScene(camGo, targetScene);
            cam = camGo.GetComponent<Camera>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColorNoir;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, targetScene);
        }

        // Load real on-disk SDF font assets agar tersimpan permanen di scene
        TMP_FontAsset bodyFont = TMP_Settings.defaultFontAsset;
        TMP_FontAsset displayFont = Resources.Load<TMP_FontAsset>("Font/Barlow_Condensed/BarlowCondensed-Black SDF") ?? bodyFont;
        TMP_FontAsset monoFont = Resources.Load<TMP_FontAsset>("Font/Bebas_Neue/BebasNeue-Regular SDF") ?? displayFont;

        // Load sprites
        Sprite hospitalBg = LoadSprite("Assets/Sprites/Background.png");
        Texture rainTex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Sprites/Image/rain_texture.png");
        Sprite bladePrimary = LoadSprite("Assets/Sprites/P5Noir/P5_Blade_Primary.png");
        Sprite bladeSecondary = LoadSprite("Assets/Sprites/P5Noir/P5_Blade_Secondary.png");
        Sprite bladeSecondaryHover = LoadSprite("Assets/Sprites/P5Noir/P5_Blade_Secondary_Hover.png");
        Sprite titleBadge = LoadSprite("Assets/Sprites/P5Noir/P5_Title_Badge.png");
        Sprite gearSprite = LoadSprite("Assets/Sprites/P5Noir/P5_Corner_Gear.png");
        Sprite pillSprite = LoadSprite("Assets/Sprites/P5Noir/P5_Corner_Pill.png");
        Sprite lightningBolt = LoadSprite("Assets/Sprites/P5Noir/P5_LightningBolt.png");
        Sprite flameLogo = LoadSprite("Assets/Sprites/LogoTeam.png");
        AudioClip thunderClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_thunder.wav");

        // 1. Root Canvas (1920 x 1080)
        GameObject canvasObj = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        new GameObject("P5_Build_v6").transform.SetParent(canvasObj.transform, false);
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 2. L.A. Noire Backdrop + Petir + Hospital Clock Tower + Lampu Jendela + RainEffect
        GameObject skyBg = CreateImage("NoirSky", canvasObj.transform, null, ColorNoir);
        StretchFull(skyBg.GetComponent<RectTransform>());
        skyBg.GetComponent<Image>().raycastTarget = false;

        GameObject boltObj = CreateImage("P5_LightningBolt", canvasObj.transform, lightningBolt, new Color(0.95f, 0.98f, 1f, 0f));
        RectTransform boltRt = boltObj.GetComponent<RectTransform>();
        boltRt.anchorMin = new Vector2(0.5f, 1f);
        boltRt.anchorMax = new Vector2(0.5f, 1f);
        boltRt.pivot = new Vector2(0.5f, 1f);
        boltRt.anchoredPosition = new Vector2(-120f, -20f);
        boltRt.sizeDelta = new Vector2(240f, 540f);
        boltObj.GetComponent<Image>().preserveAspect = true;
        boltObj.GetComponent<Image>().raycastTarget = false;

        GameObject hospitalObj = CreateImage("HospitalNoirArt", canvasObj.transform, hospitalBg, Color.white);
        RectTransform hospRt = hospitalObj.GetComponent<RectTransform>();
        StretchFull(hospRt);
        hospRt.anchoredPosition = new Vector2(-110f, -20f);
        hospitalObj.GetComponent<Image>().preserveAspect = true;
        hospitalObj.GetComponent<Image>().raycastTarget = false;

        GameObject winDark = CreateImage("WindowDarkCover", hospitalObj.transform, null, new Color(0.055f, 0.06f, 0.075f, 0.96f));
        RectTransform wdRt = winDark.GetComponent<RectTransform>();
        wdRt.anchorMin = new Vector2(0.254f, 0.405f);
        wdRt.anchorMax = new Vector2(0.280f, 0.468f);
        wdRt.offsetMin = Vector2.zero;
        wdRt.offsetMax = Vector2.zero;
        winDark.GetComponent<Image>().raycastTarget = false;

        GameObject winGlow = CreateImage("WindowLightOverlay", hospitalObj.transform, null, new Color(0.94f, 0.71f, 0.16f, 0.85f));
        RectTransform wgRt = winGlow.GetComponent<RectTransform>();
        wgRt.anchorMin = new Vector2(0.254f, 0.405f);
        wgRt.anchorMax = new Vector2(0.280f, 0.468f);
        wgRt.offsetMin = Vector2.zero;
        wgRt.offsetMax = Vector2.zero;
        winGlow.GetComponent<Image>().raycastTarget = false;

        GameObject flashObj = CreateImage("LightningFlashOverlay", canvasObj.transform, null, new Color(0.92f, 0.96f, 1f, 0f));
        StretchFull(flashObj.GetComponent<RectTransform>());
        flashObj.GetComponent<Image>().raycastTarget = false;

        NoirWeatherEffects weather = canvasObj.AddComponent<NoirWeatherEffects>();
        weather.lightningFlashOverlay = flashObj.GetComponent<Image>();
        weather.lightningBoltImage = boltObj.GetComponent<Image>();
        weather.thunderClip = thunderClip;
        weather.windowLightOverlay = winGlow.GetComponent<Image>();

        GameObject rainObj = new GameObject("EfekHujan", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(RainEffect));
        rainObj.transform.SetParent(canvasObj.transform, false);
        StretchFull(rainObj.GetComponent<RectTransform>());
        RawImage rainRaw = rainObj.GetComponent<RawImage>();
        rainRaw.raycastTarget = false;
        if (rainTex != null) rainRaw.texture = rainTex;

        // 3. Persona 5 Diagonal Slash Backdrop di sisi kanan layar
        GameObject slashBackdrop = CreateImage("P5_DiagonalSlashBackdrop", canvasObj.transform, null, ColorSlateSlash);
        RectTransform slashRt = slashBackdrop.GetComponent<RectTransform>();
        slashRt.anchorMin = new Vector2(1f, 0.5f);
        slashRt.anchorMax = new Vector2(1f, 0.5f);
        slashRt.pivot = new Vector2(0.5f, 0.5f);
        slashRt.anchoredPosition = new Vector2(-290f, 0f);
        slashRt.sizeDelta = new Vector2(760f, 1600f);
        slashRt.localRotation = Quaternion.Euler(0f, 0f, -12f);
        slashBackdrop.GetComponent<Image>().raycastTarget = false;

        GameObject crimsonRazor = CreateImage("P5_CrimsonRazorLine", canvasObj.transform, null, ColorCrimson);
        RectTransform razorRt = crimsonRazor.GetComponent<RectTransform>();
        razorRt.anchorMin = new Vector2(1f, 0.5f);
        razorRt.anchorMax = new Vector2(1f, 0.5f);
        razorRt.pivot = new Vector2(0.5f, 0.5f);
        razorRt.anchoredPosition = new Vector2(-672f, 0f);
        razorRt.sizeDelta = new Vector2(6f, 1600f);
        razorRt.localRotation = Quaternion.Euler(0f, 0f, -12f);
        crimsonRazor.GetComponent<Image>().raycastTarget = false;

        GameObject goldRazor = CreateImage("P5_GoldRazorLine", canvasObj.transform, null, new Color(ColorGold.r, ColorGold.g, ColorGold.b, 0.55f));
        RectTransform goldRt = goldRazor.GetComponent<RectTransform>();
        goldRt.anchorMin = new Vector2(1f, 0.5f);
        goldRt.anchorMax = new Vector2(1f, 0.5f);
        goldRt.pivot = new Vector2(0.5f, 0.5f);
        goldRt.anchoredPosition = new Vector2(-686f, 0f);
        goldRt.sizeDelta = new Vector2(2f, 1600f);
        goldRt.localRotation = Quaternion.Euler(0f, 0f, -12f);
        goldRazor.GetComponent<Image>().raycastTarget = false;

        // 4. Judul Bertumpuk FORENSIC / 00:00 (Kiri Atas)
        GameObject titleGroup = new GameObject("TitleGroup_NoirP5", typeof(RectTransform), typeof(FloatingTitleEffect));
        titleGroup.transform.SetParent(canvasObj.transform, false);
        RectTransform tgRt = titleGroup.GetComponent<RectTransform>();
        tgRt.anchorMin = new Vector2(0f, 1f);
        tgRt.anchorMax = new Vector2(0f, 1f);
        tgRt.pivot = new Vector2(0f, 1f);
        tgRt.anchoredPosition = new Vector2(88f, -64f);
        tgRt.sizeDelta = new Vector2(560f, 290f);

        TMP_Text caseTag = CreateTMP("CaseTag", titleGroup.transform, monoFont, "CASEFILE // INSTALASI FORENSIK • 02:45 WIB", 16f, FontStyles.Bold, ColorGold, TextAlignmentOptions.Left);
        SetTopLeft(caseTag.rectTransform, new Vector2(4f, 0f), new Vector2(540f, 24f));

        TMP_Text forensicShadow = CreateTMP("FORENSIC_Shadow", titleGroup.transform, monoFont, "FORENSIC", 122f, FontStyles.Bold, new Color(0f, 0f, 0f, 0.85f), TextAlignmentOptions.Left);
        SetTopLeft(forensicShadow.rectTransform, new Vector2(5f, -29f), new Vector2(520f, 118f));

        TMP_Text forensicTxt = CreateTMP("FORENSIC_Main", titleGroup.transform, monoFont, "FORENSIC", 122f, FontStyles.Bold, ColorCream, TextAlignmentOptions.Left);
        SetTopLeft(forensicTxt.rectTransform, new Vector2(0f, -24f), new Vector2(520f, 118f));

        TMP_Text zeroShadow = CreateTMP("Zero_Shadow", titleGroup.transform, monoFont, "00:00", 112f, FontStyles.Bold, new Color(0f, 0f, 0f, 0.85f), TextAlignmentOptions.Left);
        SetTopLeft(zeroShadow.rectTransform, new Vector2(5f, -133f), new Vector2(420f, 108f));

        TMP_Text zeroTxt = CreateTMP("Text_0000", titleGroup.transform, monoFont, "00:00", 112f, FontStyles.Bold, ColorCrimson, TextAlignmentOptions.Left);
        SetTopLeft(zeroTxt.rectTransform, new Vector2(0f, -128f), new Vector2(420f, 108f));
        zeroTxt.gameObject.AddComponent<GlitchTextEffect>();

        TMP_Text subTxt = CreateTMP("Subtitle", titleGroup.transform, monoFont, "THE CASEFILES  //  TACTILE NOIR INVESTIGATION", 18f, FontStyles.Bold, new Color(0.85f, 0.83f, 0.78f, 0.9f), TextAlignmentOptions.Left);
        SetTopLeft(subTxt.rectTransform, new Vector2(4f, -242f), new Vector2(540f, 28f));

        // 5. Persona 5 Staggered Diagonal Menu Stack (Kanan Tengah — 4 Tombol Utama)
        GameObject menuPanel = new GameObject("MenuPanel", typeof(RectTransform));
        menuPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform mpRt = menuPanel.GetComponent<RectTransform>();
        mpRt.anchorMin = new Vector2(1f, 0.5f);
        mpRt.anchorMax = new Vector2(1f, 0.5f);
        mpRt.pivot = new Vector2(1f, 0.5f);
        mpRt.anchoredPosition = new Vector2(-84f, -30f);
        mpRt.sizeDelta = new Vector2(620f, 540f);

        if (flameLogo != null)
        {
            GameObject logoObj = CreateImage("Logo_FlameSpin", menuPanel.transform, flameLogo, Color.white);
            RectTransform lRt = logoObj.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(1f, 0.5f);
            lRt.anchorMax = new Vector2(1f, 0.5f);
            lRt.pivot = new Vector2(0.5f, 0.5f);
            lRt.anchoredPosition = new Vector2(-265f, 292f);
            lRt.sizeDelta = new Vector2(118f, 118f);
            logoObj.GetComponent<Image>().preserveAspect = true;
            logoObj.GetComponent<Image>().raycastTarget = false;
            logoObj.AddComponent<SpinLogoEffect>();
        }

        Button btnStart = CreateP5BladeButton(
            "Btn_Start", menuPanel.transform, bladePrimary, bladePrimary,
            displayFont, monoFont, "01", "MULAI SCAN AR",
            new Vector2(0f, 165f), new Vector2(540f, 92f), -2.4f,
            Color.white, ColorGold, ColorGold
        );

        Button btnGuide = CreateP5BladeButton(
            "Btn_Guide", menuPanel.transform, bladeSecondary, bladeSecondaryHover,
            displayFont, monoFont, "02", "PANDUAN BERMAIN",
            new Vector2(-24f, 52f), new Vector2(500f, 80f), -1.8f,
            ColorInk, ColorCream, Color.white
        );

        Button btnUsulan = CreateP5BladeButton(
            "Btn_Usulan", menuPanel.transform, bladeSecondary, bladeSecondaryHover,
            displayFont, monoFont, "03", "USULAN ATURAN",
            new Vector2(-48f, -52f), new Vector2(500f, 80f), -2.2f,
            ColorInk, ColorCream, Color.white
        );

        Button btnQuit = CreateP5BladeButton(
            "Btn_Quit", menuPanel.transform, bladeSecondary, bladeSecondaryHover,
            displayFont, monoFont, "04", "KELUAR",
            new Vector2(-72f, -156f), new Vector2(470f, 78f), -1.4f,
            ColorInk, ColorCream, Color.white
        );

        // 6. Pojok Kanan Atas: Utility Cluster (Credits Kecil + Tombol Gear)
        GameObject topUtility = new GameObject("TopRightUtility", typeof(RectTransform));
        topUtility.transform.SetParent(canvasObj.transform, false);
        RectTransform tuRt = topUtility.GetComponent<RectTransform>();
        tuRt.anchorMin = new Vector2(1f, 1f);
        tuRt.anchorMax = new Vector2(1f, 1f);
        tuRt.pivot = new Vector2(1f, 1f);
        tuRt.anchoredPosition = new Vector2(-48f, -36f);
        tuRt.sizeDelta = new Vector2(340f, 68f);

        GameObject devObj = CreateImage("Btn_dev", topUtility.transform, pillSprite, Color.white);
        RectTransform devRt = devObj.GetComponent<RectTransform>();
        devRt.anchorMin = new Vector2(1f, 0.5f);
        devRt.anchorMax = new Vector2(1f, 0.5f);
        devRt.pivot = new Vector2(1f, 0.5f);
        devRt.anchoredPosition = new Vector2(-86f, 0f);
        devRt.sizeDelta = new Vector2(196f, 58f);
        Button btnDev = devObj.AddComponent<Button>();
        TMP_Text devLbl = CreateTMP("Label", devObj.transform, displayFont, "TIM PENGEMBANG", 20f, FontStyles.Bold, ColorCream, TextAlignmentOptions.Center);
        StretchFull(devLbl.rectTransform);
        AddSubtleCornerHover(devObj, devLbl, ColorCream, ColorGold);

        GameObject gearObj = CreateImage("Btn_Settings", topUtility.transform, gearSprite, Color.white);
        RectTransform gearRt = gearObj.GetComponent<RectTransform>();
        gearRt.anchorMin = new Vector2(1f, 0.5f);
        gearRt.anchorMax = new Vector2(1f, 0.5f);
        gearRt.pivot = new Vector2(1f, 0.5f);
        gearRt.anchoredPosition = Vector2.zero;
        gearRt.sizeDelta = new Vector2(68f, 58f);
        Button btnSettings = gearObj.AddComponent<Button>();
        AddSubtleCornerHover(gearObj, null, ColorCream, ColorGold);

        // 7. Kiri Bawah: Footer Noir Tipis
        TMP_Text footerNoir = CreateTMP("FooterTicker", canvasObj.transform, monoFont, "TELKOM UNIVERSITY  •  AR × PWI × MOBILE  •  3–6 PEMAIN / 20–30 MENIT", 14f, FontStyles.Normal, ColorMuted, TextAlignmentOptions.BottomLeft);
        footerNoir.rectTransform.anchorMin = new Vector2(0f, 0f);
        footerNoir.rectTransform.anchorMax = new Vector2(0f, 0f);
        footerNoir.rectTransform.pivot = new Vector2(0f, 0f);
        footerNoir.rectTransform.anchoredPosition = new Vector2(88f, 34f);
        footerNoir.rectTransform.sizeDelta = new Vector2(780f, 24f);
        footerNoir.raycastTarget = false;

        // 8. Siapkan Modal & _AudioManager
        GameObject modalPanduan = null, modalAbout = null, modalSettings = null;
        Button btnClosePanduan = null, btnCloseAbout = null, btnCloseSettings = null;
        Slider sliderBgm = null, sliderSfx = null;
        Toggle toggleMute = null;

        if (isMainMenu)
        {
            if (preservedPanduan != null)
            {
                preservedPanduan.transform.SetParent(canvasObj.transform, false);
                preservedPanduan.SetActive(false);
                modalPanduan = preservedPanduan;
            }
            if (preservedAbout != null)
            {
                preservedAbout.transform.SetParent(canvasObj.transform, false);
                preservedAbout.SetActive(false);
                modalAbout = preservedAbout;
            }
            if (preservedSettings != null)
            {
                preservedSettings.transform.SetParent(canvasObj.transform, false);
                preservedSettings.SetActive(false);
                modalSettings = preservedSettings;
            }
            ExtractModalControls(
                modalPanduan, modalAbout, modalSettings,
                out btnClosePanduan, out btnCloseAbout, out btnCloseSettings,
                out sliderBgm, out sliderSfx, out toggleMute
            );
        }
        else
        {
            CopyModalsAndAudioFromMainMenu(
                targetScene,
                canvasObj.transform,
                out modalPanduan,
                out modalAbout,
                out modalSettings,
                out btnClosePanduan,
                out btnCloseAbout,
                out btnCloseSettings,
                out sliderBgm,
                out sliderSfx,
                out toggleMute
            );
        }

        // 9. Hubungkan MainMenuController
        MainMenuController mmc = canvasObj.AddComponent<MainMenuController>();
        SerializedObject soMmc = new SerializedObject(mmc);
        soMmc.FindProperty("btnStart").objectReferenceValue = btnStart;
        soMmc.FindProperty("btnGuide").objectReferenceValue = btnGuide;
        soMmc.FindProperty("btnAbout").objectReferenceValue = btnDev;
        soMmc.FindProperty("btnSettings").objectReferenceValue = btnSettings;
        soMmc.FindProperty("btnQuit").objectReferenceValue = btnQuit;
        soMmc.FindProperty("modalPanduan").objectReferenceValue = modalPanduan;
        soMmc.FindProperty("modalAbout").objectReferenceValue = modalAbout;
        soMmc.FindProperty("modalSettings").objectReferenceValue = modalSettings;
        soMmc.FindProperty("btnClosePanduan").objectReferenceValue = btnClosePanduan;
        soMmc.FindProperty("btnCloseAbout").objectReferenceValue = btnCloseAbout;
        soMmc.FindProperty("btnCloseSettings").objectReferenceValue = btnCloseSettings;
        soMmc.FindProperty("sliderBGM").objectReferenceValue = sliderBgm;
        soMmc.FindProperty("sliderSFX").objectReferenceValue = sliderSfx;
        soMmc.FindProperty("toggleMute").objectReferenceValue = toggleMute;
        soMmc.ApplyModifiedPropertiesWithoutUndo();

        // 10. Hubungkan RulesAndProposalManager & terapkan gaya Persona 5 ke semua modal
        WireRulesAndProposalsInTrial(canvasObj, btnUsulan, bodyFont, displayFont, monoFont, bladePrimary, bladeSecondary, bladeSecondaryHover);
        StyleModalsPersona5(modalPanduan, modalAbout, modalSettings, btnClosePanduan, btnCloseAbout, btnCloseSettings, displayFont, monoFont);

        EditorSceneManager.MarkSceneDirty(targetScene);
        EditorSceneManager.SaveScene(targetScene);
        Debug.Log($"[MainMenuTrialBuilder] UI Persona 5 x L.A. Noire berhasil dibangun di {targetScene.name}.unity!");
    }

    private static void ExtractModalControls(
        GameObject modalPanduan,
        GameObject modalAbout,
        GameObject modalSettings,
        out Button btnClosePanduan,
        out Button btnCloseAbout,
        out Button btnCloseSettings,
        out Slider sliderBgm,
        out Slider sliderSfx,
        out Toggle toggleMute)
    {
        btnClosePanduan = null;
        btnCloseAbout = null;
        btnCloseSettings = null;
        sliderBgm = null;
        sliderSfx = null;
        toggleMute = null;

        if (modalPanduan != null)
        {
            Transform cp = FindRecursive(modalPanduan.transform, "Btn_CloseAbout") ?? FindRecursive(modalPanduan.transform, "Btn_Kembali");
            if (cp == null)
            {
                foreach (Button b in modalPanduan.GetComponentsInChildren<Button>(true))
                {
                    if (b.name.Contains("Close") || b.name.Contains("Kembali")) { cp = b.transform; break; }
                }
            }
            if (cp != null) btnClosePanduan = cp.GetComponent<Button>();
        }
        if (modalAbout != null)
        {
            Transform ct = FindRecursive(modalAbout.transform, "Btn_CloseTIm");
            if (ct != null) btnCloseAbout = ct.GetComponent<Button>();
        }
        if (modalSettings != null)
        {
            Transform cs = FindRecursive(modalSettings.transform, "Btn_CloseSettings");
            if (cs != null) btnCloseSettings = cs.GetComponent<Button>();
            Transform sBgm = FindRecursive(modalSettings.transform, "SliderBGM");
            if (sBgm != null) sliderBgm = sBgm.GetComponent<Slider>();
            Transform sSfx = FindRecursive(modalSettings.transform, "SliderSFX");
            if (sSfx != null) sliderSfx = sSfx.GetComponent<Slider>();
            Transform tMute = FindRecursive(modalSettings.transform, "Toggle");
            if (tMute != null) toggleMute = tMute.GetComponent<Toggle>();
        }
    }

    private static Button CreateP5BladeButton(
        string name,
        Transform parent,
        Sprite normalSpr,
        Sprite hoverSpr,
        TMP_FontAsset displayFont,
        TMP_FontAsset monoFont,
        string indexCode,
        string title,
        Vector2 anchoredPos,
        Vector2 size,
        float rotZ,
        Color normalTextCol,
        Color hoverTextCol,
        Color indexCol)
    {
        GameObject go = CreateImage(name, parent, null, new Color(0f, 0f, 0f, 0f));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

        Button btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;

        GameObject visual = CreateImage("Visual", go.transform, normalSpr, Color.white);
        StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().raycastTarget = false;

        TMP_Text idxTxt = CreateTMP("Index", visual.transform, monoFont, indexCode, 22f, FontStyles.Bold, indexCol, TextAlignmentOptions.Center);
        idxTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        idxTxt.rectTransform.anchorMax = new Vector2(0f, 1f);
        idxTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
        idxTxt.rectTransform.anchoredPosition = new Vector2(14f, 3f);
        idxTxt.rectTransform.sizeDelta = new Vector2(68f, 0f);
        idxTxt.raycastTarget = false;

        TMP_Text lbl = CreateTMP("Label", visual.transform, displayFont, title, 34f, FontStyles.Bold, normalTextCol, TextAlignmentOptions.Left);
        lbl.characterSpacing = 4f;
        lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
        lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
        lbl.rectTransform.offsetMin = new Vector2(106f, 8f);
        lbl.rectTransform.offsetMax = new Vector2(-28f, -4f);
        lbl.raycastTarget = false;

        PersonaNoirButtonEffect fx = go.AddComponent<PersonaNoirButtonEffect>();
        fx.motionTarget = visual.GetComponent<RectTransform>();
        fx.hoverOffset = new Vector2(-22f, 3f);
        fx.hoverScale = 1.06f;
        fx.hoverTiltDelta = 1.5f;
        fx.targetImage = visual.GetComponent<Image>();
        fx.normalSprite = normalSpr;
        fx.hoverSprite = hoverSpr;
        fx.mainLabel = lbl;
        fx.normalTextColor = normalTextCol;
        fx.hoverTextColor = hoverTextCol;

        return btn;
    }

    private static void AddSubtleCornerHover(GameObject go, TMP_Text label, Color normalCol, Color hoverCol)
    {
        PersonaNoirButtonEffect fx = go.AddComponent<PersonaNoirButtonEffect>();
        fx.hoverOffset = Vector2.zero;
        fx.hoverScale = 1.06f;
        fx.hoverTiltDelta = 0f;
        fx.mainLabel = label;
        fx.normalTextColor = normalCol;
        fx.hoverTextColor = hoverCol;
    }

    private static void CopyModalsAndAudioFromMainMenu(
        Scene trialScene,
        Transform targetCanvas,
        out GameObject modalPanduan,
        out GameObject modalAbout,
        out GameObject modalSettings,
        out Button btnClosePanduan,
        out Button btnCloseAbout,
        out Button btnCloseSettings,
        out Slider sliderBgm,
        out Slider sliderSfx,
        out Toggle toggleMute)
    {
        modalPanduan = null;
        modalAbout = null;
        modalSettings = null;
        btnClosePanduan = null;
        btnCloseAbout = null;
        btnCloseSettings = null;
        sliderBgm = null;
        sliderSfx = null;
        toggleMute = null;

        string backupPath = "Assets/Scenes/MainMenu_Backup.unity";
        string mainMenuPath = System.IO.File.Exists(backupPath) ? backupPath : "Assets/Scenes/MainMenu.unity";
        if (!System.IO.File.Exists(mainMenuPath)) return;

        Scene srcScene = EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Additive);
        try
        {
            foreach (GameObject root in srcScene.GetRootGameObjects())
            {
                if (root.name == "_AudioManager" && GameObject.Find("_AudioManager") == null)
                {
                    GameObject audioCopy = Object.Instantiate(root);
                    audioCopy.name = "_AudioManager";
                    SceneManager.MoveGameObjectToScene(audioCopy, trialScene);
                }
                else if (root.name == "MainMenuCanvas")
                {
                    Transform srcPanduan = root.transform.Find("Modal_Panduan");
                    if (srcPanduan != null)
                    {
                        modalPanduan = Object.Instantiate(srcPanduan.gameObject, targetCanvas);
                        modalPanduan.name = "Modal_Panduan";
                        modalPanduan.SetActive(false);
                        Transform cp = FindRecursive(modalPanduan.transform, "Btn_CloseAbout") ?? FindRecursive(modalPanduan.transform, "Btn_Kembali");
                        if (cp == null)
                        {
                            foreach (Button b in modalPanduan.GetComponentsInChildren<Button>(true))
                            {
                                if (b.name.Contains("Close") || b.name.Contains("Kembali")) { cp = b.transform; break; }
                            }
                        }
                        if (cp != null) btnClosePanduan = cp.GetComponent<Button>();
                    }

                    Transform srcTim = root.transform.Find("Modal_Tim");
                    if (srcTim != null)
                    {
                        modalAbout = Object.Instantiate(srcTim.gameObject, targetCanvas);
                        modalAbout.name = "Modal_Tim";
                        modalAbout.SetActive(false);
                        Transform ct = FindRecursive(modalAbout.transform, "Btn_CloseTIm");
                        if (ct != null) btnCloseAbout = ct.GetComponent<Button>();
                    }

                    Transform srcSettings = root.transform.Find("Modal_Settings");
                    if (srcSettings != null)
                    {
                        modalSettings = Object.Instantiate(srcSettings.gameObject, targetCanvas);
                        modalSettings.name = "Modal_Settings";
                        modalSettings.SetActive(false);
                        Transform cs = FindRecursive(modalSettings.transform, "Btn_CloseSettings");
                        if (cs != null) btnCloseSettings = cs.GetComponent<Button>();

                        Transform sBgm = FindRecursive(modalSettings.transform, "SliderBGM");
                        if (sBgm != null) sliderBgm = sBgm.GetComponent<Slider>();
                        Transform sSfx = FindRecursive(modalSettings.transform, "SliderSFX");
                        if (sSfx != null) sliderSfx = sSfx.GetComponent<Slider>();
                        Transform tMute = FindRecursive(modalSettings.transform, "Toggle");
                        if (tMute != null) toggleMute = tMute.GetComponent<Toggle>();
                    }
                }
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(srcScene, true);
        }
    }

    private static void WireRulesAndProposalsInTrial(
        GameObject canvasObj,
        Button btnUsulan,
        TMP_FontAsset bodyFont,
        TMP_FontAsset displayFont,
        TMP_FontAsset monoFont,
        Sprite bladePrimary,
        Sprite bladeSecondary,
        Sprite bladeSecondaryHover)
    {
        Transform modalPanduan = canvasObj.transform.Find("Modal_Panduan");
        TMP_Text protocolTxt = null, ruleTitleTxt = null, ruleBodyTxt = null, syncStatusTxt = null;
        List<Button> tabBtns = new List<Button>();

        if (modalPanduan != null)
        {
            string[] oldStatic = { "Isi_Cerita", "Isi_Persiapan", "Isi_Penjelasan", "Isi_Cara", "Isi_Menang" };
            foreach (string s in oldStatic)
            {
                Transform t = FindRecursive(modalPanduan, s);
                if (t != null) t.gameObject.SetActive(false);
            }

            string[] tabNames = { "Btn_Cerita", "Btn_Persiapan", "Btn_Penjelasan", "Btn_Cara", "Btn_Menang/kalah" };
            foreach (string tn in tabNames)
            {
                Transform t = FindRecursive(modalPanduan, tn);
                if (t != null && t.TryGetComponent<Button>(out Button b)) tabBtns.Add(b);
            }

            Transform dialogBox = modalPanduan.Find("DialogBox") ?? modalPanduan;
            Transform oldDyn = dialogBox.Find("PanduanDynamicBox");
            if (oldDyn != null) Object.DestroyImmediate(oldDyn.gameObject);

            GameObject box = CreateImage("PanduanDynamicBox", dialogBox, null, new Color(0.984f, 0.953f, 0.863f, 1f));
            box.transform.SetAsLastSibling();
            RectTransform boxRt = box.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.32f, 0.08f);
            boxRt.anchorMax = new Vector2(0.95f, 0.88f);
            boxRt.offsetMin = Vector2.zero;
            boxRt.offsetMax = Vector2.zero;

            GameObject topBar = CreateImage("P5_TopAccent", box.transform, null, ColorCrimson);
            SetTopStretch(topBar.GetComponent<RectTransform>(), Vector2.zero, new Vector2(0f, 5f));

            protocolTxt = CreateTMP("ProtocolTag", box.transform, monoFont, "PROTOKOL 01 / 05", 14f, FontStyles.Bold, ColorCrimson, TextAlignmentOptions.TopLeft);
            SetTopStretch(protocolTxt.rectTransform, new Vector2(20f, -12f), new Vector2(-40f, 22f));

            ruleTitleTxt = CreateTMP("RuleTitle", box.transform, displayFont, "MISTERI KAMAR 302", 30f, FontStyles.Bold, ColorInk, TextAlignmentOptions.TopLeft);
            SetTopStretch(ruleTitleTxt.rectTransform, new Vector2(20f, -38f), new Vector2(-40f, 40f));

            ruleBodyTxt = CreateTMP("RuleBody", box.transform, bodyFont, "Menghubungkan ke server API peraturan...", 16f, FontStyles.Normal, ColorInk, TextAlignmentOptions.TopLeft);
            ruleBodyTxt.lineSpacing = 2f;
            ruleBodyTxt.paragraphSpacing = 6f;
            ruleBodyTxt.enableAutoSizing = true;
            ruleBodyTxt.fontSizeMin = 11f;
            ruleBodyTxt.fontSizeMax = 16f;
            ruleBodyTxt.rectTransform.anchorMin = Vector2.zero;
            ruleBodyTxt.rectTransform.anchorMax = Vector2.one;
            ruleBodyTxt.rectTransform.offsetMin = new Vector2(20f, 48f);
            ruleBodyTxt.rectTransform.offsetMax = new Vector2(-20f, -86f);

            syncStatusTxt = CreateTMP("SyncStatus", box.transform, monoFont, "PROTOTIPE AKADEMIK • Menyinkronkan...", 12f, FontStyles.Normal, ColorMuted, TextAlignmentOptions.BottomLeft);
            syncStatusTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            syncStatusTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            syncStatusTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            syncStatusTxt.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            syncStatusTxt.rectTransform.sizeDelta = new Vector2(-40f, 22f);
        }

        GameObject modalUsulan = BuildTrialUsulanModal(
            canvasObj.transform, bodyFont, displayFont, monoFont,
            bladePrimary, bladeSecondary, bladeSecondaryHover,
            out Button btnClose, out Button btnCancel,
            out TMP_Dropdown dropdown, out TMP_InputField nameIn, out TMP_InputField suggIn,
            out TMP_Text statusTxt, out Button submitBtn, out TMP_Text submitLbl
        );

        RulesAndProposalManager mgr = canvasObj.AddComponent<RulesAndProposalManager>();
        SerializedObject so = new SerializedObject(mgr);
        so.FindProperty("panduanProtocolText").objectReferenceValue = protocolTxt;
        so.FindProperty("panduanRuleTitleText").objectReferenceValue = ruleTitleTxt;
        so.FindProperty("panduanRuleBodyText").objectReferenceValue = ruleBodyTxt;
        so.FindProperty("panduanSyncStatusText").objectReferenceValue = syncStatusTxt;

        SerializedProperty tp = so.FindProperty("panduanTabButtons");
        tp.arraySize = tabBtns.Count;
        for (int i = 0; i < tabBtns.Count; i++) tp.GetArrayElementAtIndex(i).objectReferenceValue = tabBtns[i];

        so.FindProperty("btnUsulan").objectReferenceValue = btnUsulan;
        so.FindProperty("modalUsulan").objectReferenceValue = modalUsulan;
        so.FindProperty("btnCloseUsulan").objectReferenceValue = btnClose;
        so.FindProperty("btnCancelUsulan").objectReferenceValue = btnCancel;
        so.FindProperty("ruleDropdown").objectReferenceValue = dropdown;
        so.FindProperty("playerNameInput").objectReferenceValue = nameIn;
        so.FindProperty("suggestionInput").objectReferenceValue = suggIn;
        so.FindProperty("formStatusText").objectReferenceValue = statusTxt;
        so.FindProperty("submitButton").objectReferenceValue = submitBtn;
        so.FindProperty("submitButtonLabel").objectReferenceValue = submitLbl;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject BuildTrialUsulanModal(
        Transform canvasTransform,
        TMP_FontAsset bodyFont,
        TMP_FontAsset displayFont,
        TMP_FontAsset monoFont,
        Sprite bladePrimary,
        Sprite bladeSecondary,
        Sprite bladeSecondaryHover,
        out Button btnClose,
        out Button btnCancel,
        out TMP_Dropdown ruleDropdown,
        out TMP_InputField nameInput,
        out TMP_InputField suggestionInput,
        out TMP_Text statusText,
        out Button submitButton,
        out TMP_Text submitLabel)
    {
        Color paper = new Color(0.984f, 0.953f, 0.863f, 1f);
        Color manila = new Color(0.784f, 0.616f, 0.329f, 1f);

        GameObject modal = CreateImage("Modal_Usulan", canvasTransform, null, new Color(0.03f, 0.03f, 0.045f, 0.90f));
        StretchFull(modal.GetComponent<RectTransform>());
        modal.SetActive(false);

        GameObject frame = CreateImage("DossierFrame", modal.transform, null, manila);
        RectTransform frRt = frame.GetComponent<RectTransform>();
        frRt.anchorMin = new Vector2(0.5f, 0.5f);
        frRt.anchorMax = new Vector2(0.5f, 0.5f);
        frRt.sizeDelta = new Vector2(840f, 570f);

        ApplyPersona5BackdropAndFrame(modal, frame.transform, displayFont, monoFont, "PROPOSAL // API", "USULAN PERATURAN", -1.2f, ColorCrimson);

        GameObject inner = CreateImage("PaperBody", frame.transform, null, paper);
        StretchFull(inner.GetComponent<RectTransform>(), 6f);

        Sprite kembaliSpr = LoadSprite("Assets/Sprites/Kembali 1.png");
        GameObject closeGo = CreateImage("Btn_CloseUsulan", frame.transform, kembaliSpr, kembaliSpr != null ? Color.white : ColorCream);
        RectTransform cRt = closeGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(0f, 1f);
        cRt.pivot = new Vector2(0f, 0f);
        cRt.anchoredPosition = new Vector2(6f, 14f);
        cRt.sizeDelta = new Vector2(186f, 64f);
        closeGo.GetComponent<Image>().preserveAspect = true;
        btnClose = closeGo.AddComponent<Button>();
        if (kembaliSpr == null)
        {
            TMP_Text kTxt = CreateTMP("Label", closeGo.transform, displayFont, "KEMBALI", 22f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Center);
            StretchFull(kTxt.rectTransform);
        }
        AddModalButtonHover(closeGo, null, Color.white, Color.white, 1.04f, 0f, Vector2.zero);

        GameObject container = new GameObject("FormContainer", typeof(RectTransform));
        container.transform.SetParent(inner.transform, false);
        StretchFull(container.GetComponent<RectTransform>(), 32f);

        TMP_Text title = CreateTMP("Title", container.transform, displayFont, "USULAN PERUBAHAN PERATURAN", 32f, FontStyles.Bold, ColorInk, TextAlignmentOptions.TopLeft);
        SetTopStretch(title.rectTransform, Vector2.zero, new Vector2(0f, 40f));

        TMP_Text sub = CreateTMP("Sub", container.transform, bodyFont, "Pilih peraturan dari daftar resmi, lalu kirim saran Anda ke admin web.", 15f, FontStyles.Normal, ColorMuted, TextAlignmentOptions.TopLeft);
        SetTopStretch(sub.rectTransform, new Vector2(0f, -42f), new Vector2(0f, 24f));

        TMP_Text l1 = CreateTMP("LblRule", container.transform, displayFont, "PERATURAN YANG DIKOMENTARI", 16f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        SetTopLeft(l1.rectTransform, new Vector2(0f, -80f), new Vector2(360f, 22f));
        ruleDropdown = BuildSimpleDropdown("Dropdown_Rule", container.transform, bodyFont, new Vector2(0f, -106f), new Vector2(360f, 46f));

        TMP_Text l2 = CreateTMP("LblName", container.transform, displayFont, "NAMA PEMAIN (OPSIONAL)", 16f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        SetTopLeft(l2.rectTransform, new Vector2(394f, -80f), new Vector2(360f, 22f));
        nameInput = BuildSimpleInput("Input_PlayerName", container.transform, bodyFont, "Nama Anda...", new Vector2(394f, -106f), new Vector2(360f, 46f), false);

        TMP_Text l3 = CreateTMP("LblSugg", container.transform, displayFont, "ISI USULAN / KRITIK (WAJIB, MIN. 10 KARAKTER)", 16f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        SetTopStretch(l3.rectTransform, new Vector2(0f, -168f), new Vector2(0f, 22f));
        suggestionInput = BuildSimpleInput("Input_Suggestion", container.transform, bodyFont, "Tulis usulan perbaikan aturan di sini...", new Vector2(0f, -194f), new Vector2(0f, 180f), true, true);

        statusText = CreateTMP("StatusText", container.transform, bodyFont, "", 15f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        statusText.rectTransform.anchorMin = new Vector2(0f, 0f);
        statusText.rectTransform.anchorMax = new Vector2(1f, 0f);
        statusText.rectTransform.pivot = new Vector2(0f, 0f);
        statusText.rectTransform.anchoredPosition = new Vector2(0f, 64f);
        statusText.rectTransform.sizeDelta = new Vector2(0f, 34f);

        GameObject cancelGo = CreateImage("Btn_CancelUsulan", container.transform, bladeSecondary, bladeSecondary != null ? Color.white : ColorCream);
        RectTransform canRt = cancelGo.GetComponent<RectTransform>();
        canRt.anchorMin = Vector2.zero;
        canRt.anchorMax = Vector2.zero;
        canRt.pivot = Vector2.zero;
        canRt.sizeDelta = new Vector2(180f, 54f);
        canRt.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
        btnCancel = cancelGo.AddComponent<Button>();
        TMP_Text cancelLbl = CreateTMP("Label", cancelGo.transform, displayFont, "BATAL", 22f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Center);
        StretchFull(cancelLbl.rectTransform);
        PersonaNoirButtonEffect canFx = cancelGo.AddComponent<PersonaNoirButtonEffect>();
        canFx.targetImage = cancelGo.GetComponent<Image>();
        canFx.normalSprite = bladeSecondary;
        canFx.hoverSprite = bladeSecondaryHover;
        canFx.mainLabel = cancelLbl;
        canFx.normalTextColor = ColorInk;
        canFx.hoverTextColor = Color.white;
        canFx.hoverOffset = Vector2.zero;
        canFx.hoverScale = 1.04f;
        canFx.hoverTiltDelta = 0f;

        GameObject subGo = CreateImage("Btn_SubmitProposal", container.transform, bladePrimary, bladePrimary != null ? Color.white : ColorCrimson);
        RectTransform subRt = subGo.GetComponent<RectTransform>();
        subRt.anchorMin = new Vector2(1f, 0f);
        subRt.anchorMax = new Vector2(1f, 0f);
        subRt.pivot = new Vector2(1f, 0f);
        subRt.sizeDelta = new Vector2(260f, 58f);
        subRt.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
        submitButton = subGo.AddComponent<Button>();
        submitLabel = CreateTMP("Label", subGo.transform, displayFont, "KIRIM USULAN", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(submitLabel.rectTransform);
        PersonaNoirButtonEffect subFx = subGo.AddComponent<PersonaNoirButtonEffect>();
        subFx.targetImage = subGo.GetComponent<Image>();
        subFx.normalSprite = bladePrimary;
        subFx.hoverSprite = bladePrimary;
        subFx.mainLabel = submitLabel;
        subFx.normalTextColor = Color.white;
        subFx.hoverTextColor = ColorGold;
        subFx.hoverOffset = Vector2.zero;
        subFx.hoverScale = 1.04f;
        subFx.hoverTiltDelta = 0f;

        return modal;
    }

    private static void StyleModalsPersona5(
        GameObject modalPanduan,
        GameObject modalAbout,
        GameObject modalSettings,
        Button btnClosePanduan,
        Button btnCloseAbout,
        Button btnCloseSettings,
        TMP_FontAsset displayFont,
        TMP_FontAsset monoFont)
    {
        if (modalPanduan != null)
        {
            Transform db = modalPanduan.transform.Find("DialogBox") ?? modalPanduan.transform;
            ApplyPersona5BackdropAndFrame(modalPanduan, db, displayFont, monoFont, "", "", -1.0f, ColorCrimson, false);

            string[] tabNames = { "Btn_Cerita", "Btn_Persiapan", "Btn_Penjelasan", "Btn_Cara", "Btn_Menang/kalah" };
            Transform tabContainer = null;
            Transform firstTab = FindRecursive(modalPanduan.transform, tabNames[0]);
            if (firstTab != null) tabContainer = firstTab.parent;
            if (tabContainer != null)
            {
                RectTransform tcRt = tabContainer.GetComponent<RectTransform>();
                if (tcRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(tcRt);
                VerticalLayoutGroup vlg = tabContainer.GetComponent<VerticalLayoutGroup>();
                if (vlg != null) vlg.enabled = false;
            }

            float[] xOffsets = { 4f, 7f, 4f, 7f, 4f };
            float[] tilts = { 0.6f, -0.5f, 0.6f, -0.5f, 0.5f };
            for (int i = 0; i < tabNames.Length; i++)
            {
                Transform t = FindRecursive(modalPanduan.transform, tabNames[i]);
                if (t == null) continue;
                RectTransform rt = t.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition += new Vector2(xOffsets[i], 0f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, tilts[i]);
                }
                AddModalButtonHover(t.gameObject, null, Color.white, Color.white, 1.06f, 0f, Vector2.zero);
            }
            if (btnClosePanduan != null)
                AddModalButtonHover(btnClosePanduan.gameObject, null, Color.white, Color.white, 1.04f, 0f, Vector2.zero);
        }

        if (modalSettings != null)
        {
            Transform db = modalSettings.transform.Find("DialogBox");
            if (db == null)
            {
                foreach (Transform child in modalSettings.transform)
                {
                    if (child.GetComponent<Image>() != null) { db = child; break; }
                }
            }
            ApplyPersona5BackdropAndFrame(modalSettings, db, displayFont, monoFont, "SYSTEM // CONFIG", "PENGATURAN", -1.4f, ColorCrimson);
            if (btnCloseSettings != null)
                AddModalButtonHover(btnCloseSettings.gameObject, null, Color.white, Color.white, 1.04f, 0f, Vector2.zero);
        }

        if (modalAbout != null)
        {
            Transform db = modalAbout.transform.Find("DialogBox");
            if (db == null)
            {
                foreach (Transform child in modalAbout.transform)
                {
                    if (child.GetComponent<Image>() != null) { db = child; break; }
                }
            }
            ApplyPersona5BackdropAndFrame(modalAbout, db, displayFont, monoFont, "ARCHIVE // CREW", "TIM PENGEMBANG", 1.2f, ColorGold);
            if (btnCloseAbout != null)
                AddModalButtonHover(btnCloseAbout.gameObject, null, Color.white, Color.white, 1.04f, 0f, Vector2.zero);
        }
    }

    private static void ApplyPersona5BackdropAndFrame(
        GameObject modal,
        Transform dialogBox,
        TMP_FontAsset displayFont,
        TMP_FontAsset monoFont,
        string tagCode,
        string headerTitle,
        float tiltZ,
        Color accentColor,
        bool showRibbon = true)
    {
        if (modal == null) return;

        Image bgImg = modal.GetComponent<Image>();
        if (bgImg != null) bgImg.color = new Color(0.03f, 0.03f, 0.045f, 0.93f);

        string[] oldDecor = { "P5_ModalSlash", "P5_ModalRazor", "P5_DropShadow", "P5_ModalHeaderRibbon" };
        foreach (string dn in oldDecor)
        {
            Transform old = FindRecursive(modal.transform, dn);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        GameObject slash = CreateImage("P5_ModalSlash", modal.transform, null, new Color(ColorCrimson.r, ColorCrimson.g, ColorCrimson.b, 0.85f));
        slash.transform.SetAsFirstSibling();
        RectTransform sRt = slash.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.5f, 0.5f);
        sRt.anchorMax = new Vector2(0.5f, 0.5f);
        sRt.sizeDelta = new Vector2(2600f, 180f);
        sRt.localRotation = Quaternion.Euler(0f, 0f, -14f);
        slash.GetComponent<Image>().raycastTarget = false;

        GameObject razor = CreateImage("P5_ModalRazor", modal.transform, null, ColorGold);
        razor.transform.SetSiblingIndex(1);
        RectTransform rRt = razor.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0.5f, 0.5f);
        rRt.anchorMax = new Vector2(0.5f, 0.5f);
        rRt.anchoredPosition = new Vector2(0f, -96f);
        rRt.sizeDelta = new Vector2(2600f, 5f);
        rRt.localRotation = Quaternion.Euler(0f, 0f, -14f);
        razor.GetComponent<Image>().raycastTarget = false;

        if (dialogBox == null) return;

        RectTransform dbRt = dialogBox.GetComponent<RectTransform>();
        if (dbRt != null)
        {
            dbRt.localRotation = Quaternion.Euler(0f, 0f, tiltZ);

            GameObject shadow = CreateImage("P5_DropShadow", modal.transform, null, new Color(0f, 0f, 0f, 0.92f));
            shadow.transform.SetSiblingIndex(dialogBox.GetSiblingIndex());
            RectTransform shRt = shadow.GetComponent<RectTransform>();
            shRt.anchorMin = dbRt.anchorMin;
            shRt.anchorMax = dbRt.anchorMax;
            shRt.pivot = dbRt.pivot;
            shRt.anchoredPosition = dbRt.anchoredPosition + new Vector2(14f, -14f);
            shRt.sizeDelta = dbRt.sizeDelta;
            shRt.localScale = dbRt.localScale;
            shRt.localRotation = dbRt.localRotation;
            shadow.GetComponent<Image>().raycastTarget = false;
        }

        if (!showRibbon) return;

        GameObject ribbon = CreateImage("P5_ModalHeaderRibbon", dialogBox, null, ColorInk);
        ribbon.transform.SetAsLastSibling();
        RectTransform rbRt = ribbon.GetComponent<RectTransform>();
        rbRt.anchorMin = new Vector2(0.5f, 1f);
        rbRt.anchorMax = new Vector2(0.5f, 1f);
        rbRt.pivot = new Vector2(0.5f, 0.5f);
        rbRt.anchoredPosition = new Vector2(0f, 10f);
        rbRt.sizeDelta = new Vector2(380f, 40f);
        rbRt.localRotation = Quaternion.Euler(0f, 0f, 1.6f);
        ribbon.GetComponent<Image>().raycastTarget = false;

        GameObject ribbonAccent = CreateImage("P5_RibbonAccent", ribbon.transform, null, accentColor);
        RectTransform raRt = ribbonAccent.GetComponent<RectTransform>();
        raRt.anchorMin = new Vector2(0f, 0f);
        raRt.anchorMax = new Vector2(0f, 1f);
        raRt.pivot = new Vector2(0f, 0.5f);
        raRt.sizeDelta = new Vector2(10f, 0f);
        ribbonAccent.GetComponent<Image>().raycastTarget = false;

        TMP_Text tagTxt = CreateTMP("Tag", ribbon.transform, monoFont, tagCode, 14f, FontStyles.Bold, ColorGold, TextAlignmentOptions.Left);
        tagTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        tagTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        tagTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
        tagTxt.rectTransform.anchoredPosition = new Vector2(20f, 0f);
        tagTxt.rectTransform.sizeDelta = new Vector2(140f, 30f);
        tagTxt.raycastTarget = false;

        TMP_Text titleTxt = CreateTMP("Title", ribbon.transform, displayFont, headerTitle, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        titleTxt.characterSpacing = 2f;
        titleTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleTxt.rectTransform.offsetMin = new Vector2(162f, 2f);
        titleTxt.rectTransform.offsetMax = new Vector2(-12f, -2f);
        titleTxt.raycastTarget = false;
    }

    private static void AddModalButtonHover(
        GameObject go,
        TMP_Text label,
        Color normalCol,
        Color hoverCol,
        float scale,
        float tiltDelta,
        Vector2? offset = null)
    {
        if (go == null || go.GetComponent<PersonaNoirButtonEffect>() != null) return;
        PersonaNoirButtonEffect fx = go.AddComponent<PersonaNoirButtonEffect>();
        fx.hoverOffset = offset ?? Vector2.zero;
        fx.hoverScale = scale;
        fx.hoverTiltDelta = tiltDelta;
        fx.mainLabel = label;
        fx.normalTextColor = normalCol;
        fx.hoverTextColor = hoverCol;
    }

    private static TMP_InputField BuildSimpleInput(string name, Transform parent, TMP_FontAsset font, string placeholder, Vector2 pos, Vector2 size, bool multi, bool stretchWidth = false)
    {
        GameObject root = CreateImage(name, parent, null, ColorCream);
        if (stretchWidth)
            SetTopStretch(root.GetComponent<RectTransform>(), pos, size);
        else
            SetTopLeft(root.GetComponent<RectTransform>(), pos, size);

        GameObject ta = new GameObject("Text Area", typeof(RectTransform));
        ta.transform.SetParent(root.transform, false);
        RectTransform taRt = ta.GetComponent<RectTransform>();
        StretchFull(taRt, 12f);

        TMP_Text ph = CreateTMP("Placeholder", ta.transform, font, placeholder, 16f, FontStyles.Italic, ColorMuted, multi ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
        StretchFull(ph.rectTransform);
        TMP_Text tx = CreateTMP("Text", ta.transform, font, "", 16f, FontStyles.Normal, ColorInk, multi ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
        tx.overflowMode = TextOverflowModes.Truncate;
        StretchFull(tx.rectTransform);

        TMP_InputField inp = root.AddComponent<TMP_InputField>();
        inp.textViewport = taRt;
        inp.textComponent = tx;
        inp.placeholder = ph;
        inp.customCaretColor = true;
        inp.caretColor = ColorInk;
        inp.selectionColor = new Color(ColorCrimson.r, ColorCrimson.g, ColorCrimson.b, 0.25f);
        inp.lineType = multi ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
        return inp;
    }

    private static TMP_Dropdown BuildSimpleDropdown(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 size)
    {
        Color paper = new Color(0.984f, 0.953f, 0.863f, 1f);
        GameObject root = CreateImage(name, parent, null, ColorCream);
        SetTopLeft(root.GetComponent<RectTransform>(), pos, size);

        TMP_Text cap = CreateTMP("Label", root.transform, font, "Memuat aturan...", 15f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        StretchFull(cap.rectTransform, 12f);
        StretchFull(CreateTMP("Arrow", root.transform, font, "▼", 12f, FontStyles.Bold, ColorInk, TextAlignmentOptions.Right).rectTransform, 12f);

        GameObject tpl = CreateImage("Template", root.transform, null, paper);
        RectTransform tplRt = tpl.GetComponent<RectTransform>();
        tplRt.anchorMin = new Vector2(0f, 0f);
        tplRt.anchorMax = new Vector2(1f, 0f);
        tplRt.pivot = new Vector2(0.5f, 1f);
        tplRt.sizeDelta = new Vector2(0f, 160f);

        GameObject vp = CreateImage("Viewport", tpl.transform, null, paper);
        vp.AddComponent<Mask>().showMaskGraphic = true;
        StretchFull(vp.GetComponent<RectTransform>());

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(vp.transform, false);
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.sizeDelta = new Vector2(0f, 38f);

        GameObject item = CreateImage("Item", content.transform, null, ColorCream);
        RectTransform iRt = item.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(1f, 0.5f);
        iRt.sizeDelta = new Vector2(0f, 38f);
        item.AddComponent<Toggle>();

        TMP_Text itemLbl = CreateTMP("Item Label", item.transform, font, "Option", 15f, FontStyles.Normal, ColorInk, TextAlignmentOptions.Left);
        StretchFull(itemLbl.rectTransform, 10f);

        ScrollRect sr = tpl.AddComponent<ScrollRect>();
        sr.viewport = vp.GetComponent<RectTransform>();
        sr.content = cRt;
        sr.horizontal = false;
        tpl.SetActive(false);

        TMP_Dropdown dd = root.AddComponent<TMP_Dropdown>();
        dd.template = tplRt;
        dd.captionText = cap;
        dd.itemText = itemLbl;
        return dd;
    }

    private static Sprite LoadSprite(string assetPath)
    {
        if (!System.IO.File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject CreateImage(string name, Transform parent, Sprite spr, Color col)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = spr;
        img.color = col;
        return go;
    }

    private static TMP_Text CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color col, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = col;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Transform FindRecursive(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }
        return null;
    }

    private static void SetTopLeft(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void SetTopStretch(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void StretchFull(RectTransform rt, float pad = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }
}
