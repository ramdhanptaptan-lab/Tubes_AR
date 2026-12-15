using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Umpan balik visual + SFX otomatis di layar HP saat kartu AR di-scan (Vuforia OnTargetFound)
/// maupun saat aksi serang dipicu (TriggerAttackFeedback).
/// </summary>
public class ARCardScanFeedback : MonoBehaviour
{
    public static ARCardScanFeedback Instance { get; private set; }

    private Image _flashOverlay;
    private RectTransform _reticleFrame;
    private Graphic[] _reticleLines;
    private CanvasGroup _toastGroup;
    private TMP_Text _toastText;
    private Coroutine _activeRoutine;
    private float _lastScanTime = -10f;

    private static bool _hookedSceneLoad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        if (!_hookedSceneLoad)
        {
            _hookedSceneLoad = true;
            SceneManager.sceneLoaded += (_, __) => AutoInstallInARScene();
        }
        AutoInstallInARScene();
    }

    private static void AutoInstallInARScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != "GameBoardAR" && sceneName != "Gameplay") return;
        if (FindAnyObjectByType<ARCardScanFeedback>() != null) return;

        GameObject go = new GameObject("_ARCardScanFeedback");
        go.AddComponent<ARCardScanFeedback>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildOverlayUI();
    }

    private void Start()
    {
        HookVuforiaTargets();
    }

    private void HookVuforiaTargets()
    {
        var allBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var mb in allBehaviours)
        {
            if (mb == null || mb.GetType().Name != "DefaultObserverEventHandler") continue;
            var evtField = mb.GetType().GetField("OnTargetFound");
            if (evtField != null && evtField.GetValue(mb) is UnityEngine.Events.UnityEvent unityEvt)
            {
                string targetName = mb.gameObject.name;
                unityEvt.AddListener(() => TriggerScanFeedback(targetName));
            }
        }
    }

    public void TriggerScanFeedback(string cardName = "")
    {
        if (Time.unscaledTime - _lastScanTime < 0.75f) return;
        _lastScanTime = Time.unscaledTime;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayScanSuccessSFX();
        }

        string label = string.IsNullOrEmpty(cardName) ? "KARTU TERDETEKSI" : $"TERDETEKSI // {cardName.ToUpper()}";
        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        _activeRoutine = StartCoroutine(PlayPulseRoutine(new Color(0.95f, 0.97f, 1f, 0.45f), new Color(0.878f, 0.647f, 0.149f, 1f), label));
    }

    public void TriggerAttackFeedback(string label = "SERANGAN DILANCARKAN!")
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayAttackSFX();
        }

        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        _activeRoutine = StartCoroutine(PlayPulseRoutine(new Color(0.85f, 0.08f, 0.14f, 0.50f), new Color(0.85f, 0.08f, 0.14f, 1f), label));
    }

    private IEnumerator PlayPulseRoutine(Color flashCol, Color accentCol, string label)
    {
        if (_toastText != null) _toastText.text = label;

        float dur = 0.75f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);

            if (_flashOverlay != null)
            {
                Color c = flashCol;
                c.a = flashCol.a * (1f - Mathf.SmoothStep(0f, 1f, p * 1.4f));
                _flashOverlay.color = c;
            }

            if (_reticleFrame != null && _reticleLines != null)
            {
                float s = Mathf.Lerp(1.18f, 0.96f, Mathf.SmoothStep(0f, 1f, p));
                _reticleFrame.localScale = new Vector3(s, s, 1f);
                Color rc = accentCol;
                rc.a = 1f - Mathf.Pow(p, 2f);
                foreach (var g in _reticleLines) if (g != null) g.color = rc;
            }

            if (_toastGroup != null)
            {
                _toastGroup.alpha = p < 0.2f ? (p / 0.2f) : (1f - Mathf.Clamp01((p - 0.65f) / 0.35f));
            }

            yield return null;
        }

        if (_flashOverlay != null) _flashOverlay.color = Color.clear;
        if (_reticleLines != null) foreach (var g in _reticleLines) if (g != null) g.color = Color.clear;
        if (_toastGroup != null) _toastGroup.alpha = 0f;
        _activeRoutine = null;
    }

    private void BuildOverlayUI()
    {
        GameObject canvasGo = new GameObject("ARFeedbackCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        Canvas cv = canvasGo.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 200;

        CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);

        // Flash overlay
        GameObject flashGo = new GameObject("ScanFlash", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(canvasGo.transform, false);
        _flashOverlay = flashGo.GetComponent<Image>();
        _flashOverlay.color = Color.clear;
        _flashOverlay.raycastTarget = false;
        Stretch(flashGo.GetComponent<RectTransform>());

        // Reticle pulse border (4 thin lines, center stays clear)
        GameObject retGo = new GameObject("ScanReticle", typeof(RectTransform));
        retGo.transform.SetParent(canvasGo.transform, false);
        _reticleFrame = retGo.GetComponent<RectTransform>();
        _reticleFrame.anchorMin = new Vector2(0.14f, 0.14f);
        _reticleFrame.anchorMax = new Vector2(0.86f, 0.86f);
        _reticleFrame.offsetMin = Vector2.zero;
        _reticleFrame.offsetMax = Vector2.zero;

        _reticleLines = new Graphic[4];
        Vector2[] aMin = { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
        Vector2[] aMax = { new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        Vector2[] sDel = { new Vector2(0f, 6f), new Vector2(0f, 6f), new Vector2(6f, 0f), new Vector2(6f, 0f) };
        for (int i = 0; i < 4; i++)
        {
            GameObject ln = new GameObject("Line_" + i, typeof(RectTransform), typeof(Image));
            ln.transform.SetParent(retGo.transform, false);
            Image img = ln.GetComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = false;
            RectTransform lrt = ln.GetComponent<RectTransform>();
            lrt.anchorMin = aMin[i];
            lrt.anchorMax = aMax[i];
            lrt.sizeDelta = sDel[i];
            _reticleLines[i] = img;
        }

        // Toast pill top-center
        GameObject toastGo = new GameObject("ScanToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        toastGo.transform.SetParent(canvasGo.transform, false);
        toastGo.GetComponent<Image>().color = new Color(0.06f, 0.06f, 0.08f, 0.90f);
        toastGo.GetComponent<Image>().raycastTarget = false;
        _toastGroup = toastGo.GetComponent<CanvasGroup>();
        _toastGroup.alpha = 0f;
        _toastGroup.blocksRaycasts = false;
        RectTransform tRt = toastGo.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.5f, 1f);
        tRt.anchorMax = new Vector2(0.5f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -34f);
        tRt.sizeDelta = new Vector2(460f, 52f);

        GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(toastGo.transform, false);
        _toastText = txtGo.GetComponent<TextMeshProUGUI>();
        _toastText.font = Resources.Load<TMP_FontAsset>("Font/Barlow_Condensed/BarlowCondensed-Black SDF") ?? TMP_Settings.defaultFontAsset;
        _toastText.fontSize = 24f;
        _toastText.fontStyle = FontStyles.Bold;
        _toastText.color = new Color(0.98f, 0.95f, 0.86f, 1f);
        _toastText.alignment = TextAlignmentOptions.Center;
        _toastText.raycastTarget = false;
        Stretch(_toastText.rectTransform);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
