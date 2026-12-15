using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Transisi layar hitam halus (Fade Out -> LoadScene -> Fade In) untuk setiap pergantian scene.
/// Otomatis aktif via RuntimeInitializeOnLoadMethod (DontDestroyOnLoad).
/// </summary>
public class SceneFadeTransition : MonoBehaviour
{
    private static SceneFadeTransition _instance;

    [SerializeField] private float fadeOutDuration = 0.35f;
    [SerializeField] private float fadeInDuration = 0.40f;
    [SerializeField] private Color fadeColor = new Color(0.04f, 0.04f, 0.05f, 1f);

    private Image _fadeImage;
    private bool _isTransitioning;
    private Coroutine _activeFade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    private static SceneFadeTransition EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindAnyObjectByType<SceneFadeTransition>();
        if (_instance == null)
        {
            GameObject go = new GameObject("_SceneFadeTransition");
            _instance = go.AddComponent<SceneFadeTransition>();
        }
        return _instance;
    }

    public static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        EnsureInstance().StartFadeAndLoad(sceneName);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void BuildOverlay()
    {
        GameObject canvasGo = new GameObject("FadeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        Canvas cv = canvasGo.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 9999;

        GameObject imgGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(canvasGo.transform, false);
        _fadeImage = imgGo.GetComponent<Image>();
        _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        _fadeImage.raycastTarget = false;

        RectTransform rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void StartFadeAndLoad(string sceneName)
    {
        if (_isTransitioning) return;
        if (_activeFade != null) StopCoroutine(_activeFade);
        _activeFade = StartCoroutine(FadeOutAndLoadRoutine(sceneName));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        if (_activeFade != null) StopCoroutine(_activeFade);
        _activeFade = StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeOutAndLoadRoutine(string sceneName)
    {
        _isTransitioning = true;
        if (_fadeImage != null) _fadeImage.raycastTarget = true;
        yield return FadeAlpha(GetCurrentAlpha(), 1f, fadeOutDuration);
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator FadeInRoutine()
    {
        SetAlpha(1f);
        if (_fadeImage != null) _fadeImage.raycastTarget = true;
        yield return FadeAlpha(1f, 0f, fadeInDuration);
        if (_fadeImage != null) _fadeImage.raycastTarget = false;
        _isTransitioning = false;
        _activeFade = null;
    }

    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        float t = 0f;
        SetAlpha(from);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float smooth = p * p * (3f - 2f * p);
            SetAlpha(Mathf.Lerp(from, to, smooth));
            yield return null;
        }
        SetAlpha(to);
    }

    private float GetCurrentAlpha() => _fadeImage != null ? _fadeImage.color.a : 0f;

    private void SetAlpha(float a)
    {
        if (_fadeImage == null) return;
        Color c = fadeColor;
        c.a = a;
        _fadeImage.color = c;
    }
}
