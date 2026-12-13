using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility untuk menyiapkan UI Panduan Dinamis (dari API) dan Modal Usulan Peraturan di scene MainMenu.
/// Semua objek dibuat nyata di Hierarchy agar bebas diatur posisi, ukuran, font, dan warnanya di Scene View.
/// </summary>
[InitializeOnLoad]
public static class RulesAndProposalUISetup
{
    private static readonly Color ColorPaper = new Color(0.984f, 0.953f, 0.863f, 1f);
    private static readonly Color ColorCream = new Color(0.929f, 0.902f, 0.839f, 1f);
    private static readonly Color ColorCrimson = new Color(0.757f, 0.071f, 0.122f, 1f);
    private static readonly Color ColorInk = new Color(0.094f, 0.094f, 0.106f, 1f);
    private static readonly Color ColorMuted = new Color(0.392f, 0.416f, 0.451f, 1f);

    static RulesAndProposalUISetup()
    {
        EditorApplication.delayCall += TryAutoSetup;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += TryAutoSetup;
    }

    private static void TryAutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name != "MainMenu") return;

        // Bersihkan sisa objek Feedback lama kalau masih ada
        GameObject oldBtn = GameObject.Find("Btn_Feedback");
        if (oldBtn != null) Object.DestroyImmediate(oldBtn);
        GameObject oldModal = GameObject.Find("Modal_Feedback");
        if (oldModal != null) Object.DestroyImmediate(oldModal);

        if (GameObject.Find("Btn_Usulan") != null && GameObject.Find("Modal_Usulan") != null && GameObject.Find("PanduanDynamicBox") != null)
            return;

        SetupUI();
    }

    [MenuItem("FORENSIC 00:00/Setup Rules & Proposal UI in MainMenu")]
    public static void SetupUI()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name != "MainMenu")
        {
            Debug.LogWarning("[RulesAndProposalUISetup] Buka scene MainMenu terlebih dahulu.");
            return;
        }

        Canvas mainCanvas = FindMainMenuCanvas();
        if (mainCanvas == null) return;

        Transform menuPanel = FindMainMenuPanel(mainCanvas.transform);
        if (menuPanel == null) return;

        TMP_Text sampleText = mainCanvas.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset sharedFont = sampleText != null ? sampleText.font : TMP_Settings.defaultFontAsset;

        // 1. Setup Panel Panduan Dinamis di dalam Modal_Panduan (menggantikan aturan statis lama)
        SetupDynamicPanduan(mainCanvas.transform, sharedFont, out TMP_Text protocolTxt, out TMP_Text ruleTitleTxt, out TMP_Text ruleBodyTxt, out TMP_Text syncStatusTxt, out Button[] tabButtons);

        // 2. Setup Tombol "Usulan Aturan" di MenuPanel (pakai Blank_Cream tanpa teks baked-in)
        Button btnUsulan = EnsureUsulanButton(menuPanel, sharedFont);

        // 3. Setup Modal Usulan di MainMenuCanvas
        GameObject modalUsulan = EnsureUsulanModal(
            mainCanvas.transform,
            sharedFont,
            out Button btnClose,
            out Button btnCancel,
            out TMP_Dropdown ruleDropdown,
            out TMP_InputField nameInput,
            out TMP_InputField suggestionInput,
            out TMP_Text statusText,
            out Button submitButton,
            out TMP_Text submitLabel
        );

        // 4. Pasang & hubungkan RulesAndProposalManager
        RulesAndProposalManager manager = mainCanvas.GetComponent<RulesAndProposalManager>();
        if (manager == null) manager = mainCanvas.gameObject.AddComponent<RulesAndProposalManager>();

        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("panduanProtocolText").objectReferenceValue = protocolTxt;
        so.FindProperty("panduanRuleTitleText").objectReferenceValue = ruleTitleTxt;
        so.FindProperty("panduanRuleBodyText").objectReferenceValue = ruleBodyTxt;
        so.FindProperty("panduanSyncStatusText").objectReferenceValue = syncStatusTxt;

        SerializedProperty tabsProp = so.FindProperty("panduanTabButtons");
        tabsProp.arraySize = tabButtons.Length;
        for (int i = 0; i < tabButtons.Length; i++)
        {
            tabsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabButtons[i];
        }

        so.FindProperty("btnUsulan").objectReferenceValue = btnUsulan;
        so.FindProperty("modalUsulan").objectReferenceValue = modalUsulan;
        so.FindProperty("btnCloseUsulan").objectReferenceValue = btnClose;
        so.FindProperty("btnCancelUsulan").objectReferenceValue = btnCancel;
        so.FindProperty("ruleDropdown").objectReferenceValue = ruleDropdown;
        so.FindProperty("playerNameInput").objectReferenceValue = nameInput;
        so.FindProperty("suggestionInput").objectReferenceValue = suggestionInput;
        so.FindProperty("formStatusText").objectReferenceValue = statusText;
        so.FindProperty("submitButton").objectReferenceValue = submitButton;
        so.FindProperty("submitButtonLabel").objectReferenceValue = submitLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(active);
        Debug.Log("[RulesAndProposalUISetup] Panel Panduan API & Form Usulan berhasil dibuat di MainMenu!");
    }

    private static void SetupDynamicPanduan(
        Transform canvasTransform,
        TMP_FontAsset sharedFont,
        out TMP_Text protocolTxt,
        out TMP_Text ruleTitleTxt,
        out TMP_Text ruleBodyTxt,
        out TMP_Text syncStatusTxt,
        out Button[] tabButtons)
    {
        protocolTxt = null;
        ruleTitleTxt = null;
        ruleBodyTxt = null;
        syncStatusTxt = null;
        tabButtons = new Button[0];

        Transform modalPanduan = canvasTransform.Find("Modal_Panduan");
        if (modalPanduan == null) return;

        // Nonaktifkan gambar peraturan statis lama agar tidak pernah menumpuk
        string[] oldStaticNames = { "Isi_Cerita", "Isi_Persiapan", "Isi_Penjelasan", "Isi_Cara", "Isi_Menang" };
        foreach (string sName in oldStaticNames)
        {
            Transform oldObj = FindRecursive(modalPanduan, sName);
            if (oldObj != null) oldObj.gameObject.SetActive(false);
        }

        // Ambil 5 tombol tab Panduan
        string[] tabNames = { "Btn_Cerita", "Btn_Persiapan", "Btn_Penjelasan", "Btn_Cara", "Btn_Menang/kalah" };
        List<Button> foundTabs = new List<Button>();
        foreach (string tName in tabNames)
        {
            Transform t = FindRecursive(modalPanduan, tName);
            if (t != null && t.TryGetComponent<Button>(out Button b))
                foundTabs.Add(b);
        }
        tabButtons = foundTabs.ToArray();

        // Gunakan SDF Font Asset asli di disk agar tersimpan permanen di scene
        TMP_FontAsset displayFont = Resources.Load<TMP_FontAsset>("Font/Barlow_Condensed/BarlowCondensed-Black SDF") ?? sharedFont;
        TMP_FontAsset monoFont = Resources.Load<TMP_FontAsset>("Font/Bebas_Neue/BebasNeue-Regular SDF") ?? sharedFont;
        TMP_FontAsset bodyFont = TMP_Settings.defaultFontAsset ?? sharedFont;

        Transform dialogBox = modalPanduan.Find("DialogBox") ?? modalPanduan;

        // Hapus PanduanDynamicBox lama di mana pun berada
        Transform oldBoxInDialog = dialogBox.Find("PanduanDynamicBox");
        if (oldBoxInDialog != null) Object.DestroyImmediate(oldBoxInDialog.gameObject);
        Transform oldBoxInModal = modalPanduan.Find("PanduanDynamicBox");
        if (oldBoxInModal != null) Object.DestroyImmediate(oldBoxInModal.gameObject);

        // Letakkan sebagai child paling akhir di DialogBox/Modal agar selalu rapi di atas area kertas kanan
        GameObject box = CreatePanel("PanduanDynamicBox", dialogBox, ColorPaper);
        box.transform.SetAsLastSibling();
        RectTransform boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0.32f, 0.08f);
        boxRt.anchorMax = new Vector2(0.95f, 0.88f);
        boxRt.offsetMin = Vector2.zero;
        boxRt.offsetMax = Vector2.zero;

        // PROTOKOL 0X / 05 (merah crimson, font mono)
        protocolTxt = CreateTMPText("ProtocolTag", box.transform, monoFont, "PROTOKOL 01 / 05", 14, FontStyles.Bold, ColorCrimson, TextAlignmentOptions.TopLeft);
        SetTopAnchored(protocolTxt.rectTransform, new Vector2(20f, -12f), new Vector2(-40f, 22f), true);

        // Judul besar uppercase (Barlow Condensed Black)
        ruleTitleTxt = CreateTMPText("RuleTitle", box.transform, displayFont, "MISTERI KAMAR 302", 30, FontStyles.Bold, ColorInk, TextAlignmentOptions.TopLeft);
        SetTopAnchored(ruleTitleTxt.rectTransform, new Vector2(20f, -38f), new Vector2(-40f, 40f), true);

        // Isi peraturan (auto-sizing aktif agar tidak pernah menabrak footer, tetap bisa diatur manual di Inspector)
        ruleBodyTxt = CreateTMPText("RuleBody", box.transform, bodyFont, "Menghubungkan ke server API peraturan...", 16, FontStyles.Normal, ColorInk, TextAlignmentOptions.TopLeft);
        ruleBodyTxt.lineSpacing = 2f;
        ruleBodyTxt.paragraphSpacing = 6f;
        ruleBodyTxt.enableAutoSizing = true;
        ruleBodyTxt.fontSizeMin = 11f;
        ruleBodyTxt.fontSizeMax = 16f;
        ruleBodyTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        ruleBodyTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        ruleBodyTxt.rectTransform.offsetMin = new Vector2(20f, 48f);
        ruleBodyTxt.rectTransform.offsetMax = new Vector2(-20f, -86f);

        // Footer ala Figma: PROTOTIPE AKADEMIK • ...
        syncStatusTxt = CreateTMPText("SyncStatus", box.transform, monoFont, "PROTOTIPE AKADEMIK • Menyinkronkan...", 12, FontStyles.Normal, ColorMuted, TextAlignmentOptions.BottomLeft);
        syncStatusTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        syncStatusTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
        syncStatusTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
        syncStatusTxt.rectTransform.anchoredPosition = new Vector2(0f, 10f);
        syncStatusTxt.rectTransform.sizeDelta = new Vector2(-40f, 22f);
    }

    private static TMP_FontAsset FindOrCreateFontAsset(string resourcePath, TMP_FontAsset fallback)
    {
        Font ttf = Resources.Load<Font>(resourcePath);
        if (ttf != null)
        {
            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(ttf);
            if (created != null) return created;
        }
        return fallback;
    }

    [MenuItem("FORENSIC 00:00/Kembalikan Tombol Menu Semula")]
    public static void RestoreOriginalMenuButtons()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name != "MainMenu") return;

        Canvas mainCanvas = FindMainMenuCanvas();
        if (mainCanvas == null) return;

        Transform menuPanel = FindMainMenuPanel(mainCanvas.transform);
        if (menuPanel == null) return;

        Sprite settingsSprite = LoadSprite("Assets/Sprites/Button/Pengaturan 1.png");
        Sprite devSprite = LoadSprite("Assets/Sprites/Button/Tim 1.png");

        Transform startTr = menuPanel.Find("Btn_Start");
        Vector2 btnSize = (startTr is RectTransform startRt) ? startRt.sizeDelta : new Vector2(392f, 63f);

        Transform settingsTr = FindRecursive(mainCanvas.transform, "Btn_Settings");
        if (settingsTr != null && settingsTr is RectTransform settingsRt)
        {
            settingsTr.SetParent(menuPanel, false);
            settingsRt.anchorMin = new Vector2(0.5f, 0.5f);
            settingsRt.anchorMax = new Vector2(0.5f, 0.5f);
            settingsRt.pivot = new Vector2(0.5f, 0.5f);
            settingsRt.sizeDelta = btnSize;
            if (settingsSprite != null && settingsTr.TryGetComponent<Image>(out Image img)) img.sprite = settingsSprite;
        }

        Transform devTr = FindRecursive(mainCanvas.transform, "Btn_dev");
        if (devTr != null && devTr is RectTransform devRt)
        {
            devTr.SetParent(menuPanel, false);
            devRt.anchorMin = new Vector2(0.5f, 0.5f);
            devRt.anchorMax = new Vector2(0.5f, 0.5f);
            devRt.pivot = new Vector2(0.5f, 0.5f);
            devRt.sizeDelta = btnSize;
            if (devSprite != null && devTr.TryGetComponent<Image>(out Image img)) img.sprite = devSprite;
        }

        Transform quitTr = menuPanel.Find("Btn_Quit");
        if (quitTr != null) quitTr.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(active);
        Debug.Log("[RulesAndProposalUISetup] Btn_Settings dan Btn_dev dikembalikan ke MenuPanel.");
    }

    private static void RedesignCornerButtons(Transform canvasTransform, Transform menuPanel)
    {
        Sprite gearSprite = LoadSprite("Assets/Sprites/Button/Icon_Gear.png");
        Sprite creditsSprite = LoadSprite("Assets/Sprites/Button/Icon_Credits.png");

        // Pindahkan Btn_Settings ke pojok kanan atas sebagai ikon Gear
        Transform settingsTr = FindRecursive(canvasTransform, "Btn_Settings");
        if (settingsTr != null && settingsTr is RectTransform settingsRt)
        {
            if (settingsTr.parent == menuPanel)
                settingsTr.SetParent(canvasTransform, false);

            settingsRt.anchorMin = new Vector2(1f, 1f);
            settingsRt.anchorMax = new Vector2(1f, 1f);
            settingsRt.pivot = new Vector2(1f, 1f);
            settingsRt.anchoredPosition = new Vector2(-24f, -20f);
            settingsRt.sizeDelta = new Vector2(52f, 52f);

            if (gearSprite != null && settingsTr.TryGetComponent<Image>(out Image img))
                img.sprite = gearSprite;

            TMP_Text txt = settingsTr.GetComponentInChildren<TMP_Text>(true);
            if (txt != null) txt.text = "";
        }

        // Pindahkan Btn_dev (Credits / Tim) ke sebelah Gear di pojok kanan atas
        Transform devTr = FindRecursive(canvasTransform, "Btn_dev");
        if (devTr != null && devTr is RectTransform devRt)
        {
            if (devTr.parent == menuPanel)
                devTr.SetParent(canvasTransform, false);

            devRt.anchorMin = new Vector2(1f, 1f);
            devRt.anchorMax = new Vector2(1f, 1f);
            devRt.pivot = new Vector2(1f, 1f);
            devRt.anchoredPosition = new Vector2(-86f, -20f);
            devRt.sizeDelta = new Vector2(52f, 52f);

            if (creditsSprite != null && devTr.TryGetComponent<Image>(out Image img))
                img.sprite = creditsSprite;

            TMP_Text txt = devTr.GetComponentInChildren<TMP_Text>(true);
            if (txt != null) txt.text = "";
        }
    }

    private static Sprite LoadSprite(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Button EnsureUsulanButton(Transform menuPanel, TMP_FontAsset fallbackFont)
    {
        Transform existing = menuPanel.Find("Btn_Usulan");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Transform templateBtn = menuPanel.Find("Btn_Start") ?? menuPanel.Find("Btn_Guide");
        GameObject btnObj = Object.Instantiate(templateBtn.gameObject, menuPanel);
        btnObj.name = "Btn_Usulan";

        Transform quitBtn = menuPanel.Find("Btn_Quit");
        if (quitBtn != null) btnObj.transform.SetSiblingIndex(quitBtn.GetSiblingIndex());

        // Pakai Blank_Cream agar tidak ada teks PNG lama yang menumpuk
        Sprite blankSprite = LoadSprite("Assets/Sprites/Button/Blank_Cream.png");
        if (blankSprite != null && btnObj.TryGetComponent<Image>(out Image btnImg))
        {
            btnImg.sprite = blankSprite;
            btnImg.color = Color.white;
        }

        TMP_FontAsset displayFont = Resources.Load<TMP_FontAsset>("Font/Barlow_Condensed/BarlowCondensed-Black SDF") ?? fallbackFont;
        TMP_Text label = btnObj.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = "USULAN ATURAN";
            if (displayFont != null) label.font = displayFont;
            label.fontSize = 24f;
            label.fontStyle = FontStyles.Bold;
            label.color = ColorInk;
            label.alignment = TextAlignmentOptions.Center;
        }

        Button btn = btnObj.GetComponent<Button>();
        if (btn.GetComponent<ButtonHoverSound>() == null) btn.gameObject.AddComponent<ButtonHoverSound>();
        return btn;
    }

    private static GameObject EnsureUsulanModal(
        Transform canvasTransform,
        TMP_FontAsset sharedFont,
        out Button btnClose,
        out Button btnCancel,
        out TMP_Dropdown ruleDropdown,
        out TMP_InputField nameInput,
        out TMP_InputField suggestionInput,
        out TMP_Text statusText,
        out Button submitButton,
        out TMP_Text submitLabel)
    {
        Transform existing = canvasTransform.Find("Modal_Usulan");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Transform modalSettings = canvasTransform.Find("Modal_Settings");
        GameObject modalObj;
        Transform dialogBox;

        if (modalSettings != null)
        {
            modalObj = Object.Instantiate(modalSettings.gameObject, canvasTransform);
            modalObj.name = "Modal_Usulan";
            modalObj.SetActive(false);
            dialogBox = modalObj.transform.Find("DialogBox");

            List<GameObject> toDestroy = new List<GameObject>();
            foreach (Transform child in modalObj.transform)
            {
                if (child.name == "DialogBox") continue;
                if (child.name == "Btn_CloseSettings")
                {
                    child.name = "Btn_CloseUsulan";
                    continue;
                }
                toDestroy.Add(child.gameObject);
            }
            if (dialogBox != null)
            {
                foreach (Transform child in dialogBox) toDestroy.Add(child.gameObject);
            }
            foreach (GameObject go in toDestroy) Object.DestroyImmediate(go);

            Transform closeTr = modalObj.transform.Find("Btn_CloseUsulan");
            btnClose = closeTr != null ? closeTr.GetComponent<Button>() : null;
        }
        else
        {
            modalObj = CreatePanel("Modal_Usulan", canvasTransform, new Color(0.059f, 0.059f, 0.071f, 0.88f));
            StretchFull(modalObj.GetComponent<RectTransform>());
            modalObj.SetActive(false);

            GameObject box = CreatePanel("DialogBox", modalObj.transform, ColorPaper);
            RectTransform boxRt = box.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(760f, 520f);
            dialogBox = box.transform;
            btnClose = null;
        }

        Transform formRoot = dialogBox != null ? dialogBox : modalObj.transform;
        if (formRoot is RectTransform formRt && (formRt.rect.width < 600f || formRt.rect.height < 420f))
        {
            formRt.anchorMin = new Vector2(0.5f, 0.5f);
            formRt.anchorMax = new Vector2(0.5f, 0.5f);
            formRt.sizeDelta = new Vector2(760f, 520f);
        }

        GameObject formContainer = new GameObject("UsulanFormContainer", typeof(RectTransform));
        formContainer.transform.SetParent(formRoot, false);
        StretchFull(formContainer.GetComponent<RectTransform>(), 32f);

        TMP_Text title = CreateTMPText("Title_Usulan", formContainer.transform, sharedFont, "USULAN PERUBAHAN PERATURAN", 26, FontStyles.Bold, ColorInk, TextAlignmentOptions.TopLeft);
        SetTopAnchored(title.rectTransform, Vector2.zero, new Vector2(-50f, 36f), true);

        TMP_Text subtitle = CreateTMPText("Subtitle_Usulan", formContainer.transform, sharedFont, "Pilih peraturan dari daftar resmi, lalu kirim saran Anda ke admin web.", 14, FontStyles.Normal, ColorMuted, TextAlignmentOptions.TopLeft);
        SetTopAnchored(subtitle.rectTransform, new Vector2(0f, -38f), new Vector2(0f, 24f), true);

        TMP_Text lblRule = CreateTMPText("Label_Rule", formContainer.transform, sharedFont, "PERATURAN YANG DIKOMENTARI", 13, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        SetTopLeft(lblRule.rectTransform, new Vector2(0f, -76f), new Vector2(340f, 20f));
        ruleDropdown = CreateDropdown("Dropdown_Rule", formContainer.transform, sharedFont, new Vector2(0f, -98f), new Vector2(340f, 44f));

        TMP_Text lblName = CreateTMPText("Label_Name", formContainer.transform, sharedFont, "NAMA PEMAIN (OPSIONAL)", 13, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        SetTopLeft(lblName.rectTransform, new Vector2(360f, -76f), new Vector2(315f, 20f));
        nameInput = CreateInputField("Input_PlayerName", formContainer.transform, sharedFont, "Nama Anda (boleh kosong)...", new Vector2(360f, -98f), new Vector2(315f, 44f), false);

        TMP_Text lblMsg = CreateTMPText("Label_Suggestion", formContainer.transform, sharedFont, "ISI USULAN / KRITIK (WAJIB, MIN. 10 KARAKTER)", 13, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        SetTopAnchored(lblMsg.rectTransform, new Vector2(0f, -158f), new Vector2(0f, 20f), true);
        suggestionInput = CreateInputField("Input_Suggestion", formContainer.transform, sharedFont, "Tulis usulan perbaikan aturan di sini...", new Vector2(0f, -180f), new Vector2(0f, 165f), true);
        suggestionInput.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 1f);

        statusText = CreateTMPText("StatusText", formContainer.transform, sharedFont, "", 14, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        statusText.rectTransform.anchorMin = new Vector2(0f, 0f);
        statusText.rectTransform.anchorMax = new Vector2(1f, 0f);
        statusText.rectTransform.pivot = new Vector2(0f, 0f);
        statusText.rectTransform.anchoredPosition = new Vector2(0f, 58f);
        statusText.rectTransform.sizeDelta = new Vector2(0f, 36f);

        GameObject cancelObj = CreatePanel("Btn_CancelUsulan", formContainer.transform, ColorCream);
        RectTransform cancelRt = cancelObj.GetComponent<RectTransform>();
        cancelRt.anchorMin = Vector2.zero;
        cancelRt.anchorMax = Vector2.zero;
        cancelRt.pivot = Vector2.zero;
        cancelRt.sizeDelta = new Vector2(140f, 46f);
        btnCancel = cancelObj.AddComponent<Button>();
        TMP_Text cancelTxt = CreateTMPText("Label", cancelObj.transform, sharedFont, "BATAL", 16, FontStyles.Bold, ColorInk, TextAlignmentOptions.Center);
        StretchFull(cancelTxt.rectTransform);

        GameObject submitObj = CreatePanel("Btn_SubmitProposal", formContainer.transform, ColorCrimson);
        RectTransform submitRt = submitObj.GetComponent<RectTransform>();
        submitRt.anchorMin = new Vector2(1f, 0f);
        submitRt.anchorMax = new Vector2(1f, 0f);
        submitRt.pivot = new Vector2(1f, 0f);
        submitRt.sizeDelta = new Vector2(220f, 46f);
        submitButton = submitObj.AddComponent<Button>();
        submitLabel = CreateTMPText("Label", submitObj.transform, sharedFont, "KIRIM USULAN", 18, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(submitLabel.rectTransform);

        return modalObj;
    }

    private static Canvas FindMainMenuCanvas()
    {
        GameObject go = GameObject.Find("MainMenuCanvas");
        if (go != null && go.TryGetComponent<Canvas>(out Canvas c)) return c;
        return Object.FindAnyObjectByType<Canvas>();
    }

    private static Transform FindMainMenuPanel(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "MenuPanel" && t.Find("Btn_Start") != null) return t;
        }
        return null;
    }

    private static Transform FindRecursive(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }
        return null;
    }

    private static TMP_InputField CreateInputField(string name, Transform parent, TMP_FontAsset font, string placeholderText, Vector2 pos, Vector2 size, bool multiline)
    {
        GameObject root = CreatePanel(name, parent, ColorCream);
        SetTopLeft(root.GetComponent<RectTransform>(), pos, size);

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(root.transform, false);
        RectTransform taRt = textArea.GetComponent<RectTransform>();
        StretchFull(taRt, 10f);

        TMP_Text placeholder = CreateTMPText("Placeholder", textArea.transform, font, placeholderText, 14, FontStyles.Italic, ColorMuted, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
        StretchFull(placeholder.rectTransform);

        TMP_Text textComp = CreateTMPText("Text", textArea.transform, font, "", 14, FontStyles.Normal, ColorInk, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
        StretchFull(textComp.rectTransform);

        TMP_InputField input = root.AddComponent<TMP_InputField>();
        input.textViewport = taRt;
        input.textComponent = textComp;
        input.placeholder = placeholder;
        input.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
        input.characterLimit = multiline ? 2000 : 100;
        return input;
    }

    private static TMP_Dropdown CreateDropdown(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 size)
    {
        GameObject root = CreatePanel(name, parent, ColorCream);
        SetTopLeft(root.GetComponent<RectTransform>(), pos, size);

        TMP_Text caption = CreateTMPText("Label", root.transform, font, "Memuat aturan...", 14, FontStyles.Bold, ColorInk, TextAlignmentOptions.Left);
        StretchFull(caption.rectTransform, 12f);

        TMP_Text arrow = CreateTMPText("Arrow", root.transform, font, "▼", 12, FontStyles.Bold, ColorInk, TextAlignmentOptions.Right);
        StretchFull(arrow.rectTransform, 12f);

        GameObject template = CreatePanel("Template", root.transform, ColorPaper);
        RectTransform tplRt = template.GetComponent<RectTransform>();
        tplRt.anchorMin = new Vector2(0f, 0f);
        tplRt.anchorMax = new Vector2(1f, 0f);
        tplRt.pivot = new Vector2(0.5f, 1f);
        tplRt.anchoredPosition = Vector2.zero;
        tplRt.sizeDelta = new Vector2(0f, 160f);

        GameObject viewport = CreatePanel("Viewport", template.transform, ColorPaper);
        viewport.AddComponent<Mask>().showMaskGraphic = true;
        StretchFull(viewport.GetComponent<RectTransform>());

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = new Vector2(0f, 36f);

        GameObject item = CreatePanel("Item", content.transform, ColorCream);
        RectTransform itemRt = item.GetComponent<RectTransform>();
        itemRt.anchorMin = new Vector2(0f, 0.5f);
        itemRt.anchorMax = new Vector2(1f, 0.5f);
        itemRt.sizeDelta = new Vector2(0f, 36f);
        item.AddComponent<Toggle>();

        TMP_Text itemLabel = CreateTMPText("Item Label", item.transform, font, "Option", 14, FontStyles.Normal, ColorInk, TextAlignmentOptions.Left);
        StretchFull(itemLabel.rectTransform, 10f);

        ScrollRect scroll = template.AddComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        template.SetActive(false);

        TMP_Dropdown dropdown = root.AddComponent<TMP_Dropdown>();
        dropdown.template = tplRt;
        dropdown.captionText = caption;
        dropdown.itemText = itemLabel;
        return dropdown;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color bgColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bgColor;
        return go;
    }

    private static TMP_Text CreateTMPText(string name, Transform parent, TMP_FontAsset font, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static void SetTopLeft(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void SetTopAnchored(RectTransform rt, Vector2 pos, Vector2 size, bool stretchHorizontal)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(stretchHorizontal ? 1f : 0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void StretchFull(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }
}
