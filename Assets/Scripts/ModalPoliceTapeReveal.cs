using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Animasi pembukaan modal:
/// 1. Garis polisi (P5_ModalSlash, P5_ModalRazor) nge-roll dari ujung kiri ke ujung kanan
///    (pakai Image.Filled untuk Simple sprite, atau sizeDelta.x untuk Tiled/solid).
/// 2. Setelah garis polisi selesai nge-roll, folder (DialogBox / DossierFrame + P5_DropShadow) baru pop-up.
/// Mempertahankan posisi/rotasi/skala asli yang sudah disesuaikan user di scene.
/// </summary>
public class ModalPoliceTapeReveal : MonoBehaviour
{
    [Header("Durasi Animasi (Detik)")]
    [SerializeField] private float tapeDuration = 0.34f;
    [SerializeField] private float tapeStagger = 0.08f;
    [SerializeField] private float folderDelay = 0.30f;
    [SerializeField] private float folderDuration = 0.24f;

    private struct TapeState
    {
        public RectTransform rt;
        public Image img;
        public Image.Type origType;
        public bool useFill;
        public Vector2 basePos;
        public float fullWidth;
        public float fullHeight;
    }

    private struct FolderState
    {
        public RectTransform rt;
        public CanvasGroup cg;
        public Vector2 basePos;
        public Vector3 baseScale;
    }

    private readonly List<TapeState> _tapes = new List<TapeState>();
    private readonly List<FolderState> _folders = new List<FolderState>();
    private Image _backdropImg;
    private float _baseBackdropAlpha = 0.93f;
    private bool _captured;
    private bool _isClosing;
    private Coroutine _animRoutine;

    public static void CloseModal(GameObject modal)
    {
        if (modal == null) return;
        ModalPoliceTapeReveal reveal = modal.GetComponent<ModalPoliceTapeReveal>();
        if (reveal != null && modal.activeInHierarchy)
        {
            reveal.CloseWithAnimation();
        }
        else
        {
            modal.SetActive(false);
        }
    }

    public void CloseWithAnimation()
    {
        if (!gameObject.activeInHierarchy || _isClosing) return;
        CaptureOriginalStates();
        if (_animRoutine != null) StopCoroutine(_animRoutine);
        _animRoutine = StartCoroutine(PlayCloseRoutine());
    }

    private static bool _hookedSceneLoad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        if (!_hookedSceneLoad)
        {
            _hookedSceneLoad = true;
            SceneManager.sceneLoaded += (_, __) => AutoAttachToModals();
        }
        AutoAttachToModals();
    }

    private static void AutoAttachToModals()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != "MainMenu" && sceneName != "MainMenu_Trial") return;

        GameObject canvas = GameObject.Find("MainMenuCanvas");
        if (canvas == null) return;

        string[] modalNames = { "Modal_Panduan", "Modal_Usulan", "Modal_Settings", "Modal_Tim" };
        foreach (string mName in modalNames)
        {
            Transform t = canvas.transform.Find(mName);
            if (t != null && t.GetComponent<ModalPoliceTapeReveal>() == null)
            {
                t.gameObject.AddComponent<ModalPoliceTapeReveal>();
            }
        }
    }

    private void Awake()
    {
        CaptureOriginalStates();
    }

    private void OnEnable()
    {
        _isClosing = false;
        CaptureOriginalStates();
        if (_animRoutine != null) StopCoroutine(_animRoutine);
        _animRoutine = StartCoroutine(PlayRevealRoutine());
    }

    private void OnDisable()
    {
        _isClosing = false;
        if (_animRoutine != null)
        {
            StopCoroutine(_animRoutine);
            _animRoutine = null;
        }
        RestoreImmediate();
    }

    private void CaptureOriginalStates()
    {
        if (_captured) return;
        _captured = true;

        _backdropImg = GetComponent<Image>();
        if (_backdropImg != null)
        {
            _baseBackdropAlpha = _backdropImg.color.a > 0.01f ? _backdropImg.color.a : 0.93f;
        }

        _tapes.Clear();
        _folders.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            RectTransform rt = child.GetComponent<RectTransform>();
            if (rt == null) continue;

            string n = child.name;
            bool isTape = n == "P5_ModalSlash" || n == "P5_ModalRazor" ||
                          n.IndexOf("Police", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                          n.IndexOf("Tape", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                          n.IndexOf("Strip", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (isTape)
            {
                Image img = child.GetComponent<Image>();
                bool useFill = img != null && img.sprite != null && img.type == Image.Type.Simple;

                float w = rt.sizeDelta.x > 1f ? rt.sizeDelta.x : rt.rect.width;
                float h = rt.sizeDelta.y > 1f ? rt.sizeDelta.y : rt.rect.height;
                if (w < 10f) w = 2600f;
                if (h < 2f) h = 180f;

                if (!useFill)
                {
                    // Pindahkan pivot ke ujung kiri (0, 0.5) tanpa mengubah posisi di layar
                    Vector2 deltaPivot = new Vector2(0f, 0.5f) - rt.pivot;
                    Vector3 deltaPos = rt.localRotation * new Vector3(
                        deltaPivot.x * w * rt.localScale.x,
                        deltaPivot.y * h * rt.localScale.y,
                        0f
                    );
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition += (Vector2)deltaPos;
                }

                _tapes.Add(new TapeState
                {
                    rt = rt,
                    img = img,
                    origType = img != null ? img.type : Image.Type.Simple,
                    useFill = useFill,
                    basePos = rt.anchoredPosition,
                    fullWidth = w,
                    fullHeight = h
                });
            }
            else
            {
                CanvasGroup cg = child.GetComponent<CanvasGroup>();
                if (cg == null) cg = child.gameObject.AddComponent<CanvasGroup>();

                _folders.Add(new FolderState
                {
                    rt = rt,
                    cg = cg,
                    basePos = rt.anchoredPosition,
                    baseScale = rt.localScale
                });
            }
        }
    }

    private IEnumerator PlayRevealRoutine()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPoliceTapeSFX();
        }

        if (_backdropImg != null) SetImageAlpha(_backdropImg, 0f);

        for (int i = 0; i < _tapes.Count; i++)
        {
            var t = _tapes[i];
            if (t.useFill && t.img != null)
            {
                t.img.type = Image.Type.Filled;
                t.img.fillMethod = Image.FillMethod.Horizontal;
                t.img.fillOrigin = (int)Image.OriginHorizontal.Left;
                t.img.fillAmount = 0f;
            }
            else if (t.rt != null)
            {
                t.rt.sizeDelta = new Vector2(0f, t.fullHeight);
            }
        }

        foreach (var f in _folders)
        {
            f.rt.anchoredPosition = f.basePos + new Vector2(0f, -20f);
            f.rt.localScale = f.baseScale * 0.86f;
            f.cg.alpha = 0f;
        }

        float totalDuration = Mathf.Max(
            tapeDuration + Mathf.Max(0, _tapes.Count - 1) * tapeStagger,
            folderDelay + folderDuration
        );

        float elapsed = 0f;
        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (_backdropImg != null)
            {
                float bp = Mathf.Clamp01(elapsed / 0.20f);
                SetImageAlpha(_backdropImg, _baseBackdropAlpha * bp);
            }

            // 1. Garis polisi nge-roll dari ujung kiri ke ujung kanan
            for (int i = 0; i < _tapes.Count; i++)
            {
                var t = _tapes[i];
                float localT = Mathf.Clamp01((elapsed - i * tapeStagger) / Mathf.Max(0.01f, tapeDuration));
                float ease = 1f - Mathf.Pow(1f - localT, 3f);

                if (t.useFill && t.img != null)
                {
                    t.img.fillAmount = ease;
                }
                else if (t.rt != null)
                {
                    t.rt.sizeDelta = new Vector2(t.fullWidth * ease, t.fullHeight);
                }
            }

            // 2. Folder pop-up setelah garis polisi selesai nge-roll
            float fLocal = Mathf.Clamp01((elapsed - folderDelay) / Mathf.Max(0.01f, folderDuration));
            if (fLocal > 0f)
            {
                float fEase = EaseOutBack(fLocal);
                float fFade = Mathf.Clamp01(fLocal * 1.8f);
                foreach (var f in _folders)
                {
                    f.rt.anchoredPosition = Vector2.LerpUnclamped(f.basePos + new Vector2(0f, -20f), f.basePos, fEase);
                    f.rt.localScale = Vector3.LerpUnclamped(f.baseScale * 0.86f, f.baseScale, fEase);
                    f.cg.alpha = fFade;
                }
            }

            yield return null;
        }

        RestoreImmediate();
        _animRoutine = null;
    }

    private IEnumerator PlayCloseRoutine()
    {
        _isClosing = true;

        const float folderCloseDur = 0.18f;
        const float tapeDelay = 0.12f;
        const float tapeCloseDur = 0.26f;
        float totalDuration = tapeDelay + tapeCloseDur + Mathf.Max(0, _tapes.Count - 1) * tapeStagger;

        float elapsed = 0f;
        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            // 1. Folder / file menghilang duluan
            float fLocal = Mathf.Clamp01(elapsed / folderCloseDur);
            float fEase = fLocal * fLocal;
            foreach (var f in _folders)
            {
                if (f.rt != null)
                {
                    f.rt.anchoredPosition = Vector2.Lerp(f.basePos, f.basePos + new Vector2(0f, -16f), fEase);
                    f.rt.localScale = Vector3.Lerp(f.baseScale, f.baseScale * 0.88f, fEase);
                }
                if (f.cg != null) f.cg.alpha = 1f - fLocal;
            }

            // 2. Garis polisi menggulung balik setelah folder tertutup
            if (elapsed >= tapeDelay)
            {
                for (int i = 0; i < _tapes.Count; i++)
                {
                    var t = _tapes[i];
                    float localT = Mathf.Clamp01((elapsed - tapeDelay - i * tapeStagger) / tapeCloseDur);
                    float ease = 1f - Mathf.Pow(localT, 2f);

                    if (t.useFill && t.img != null)
                        t.img.fillAmount = ease;
                    else if (t.rt != null)
                        t.rt.sizeDelta = new Vector2(t.fullWidth * ease, t.fullHeight);
                }

                if (_backdropImg != null)
                {
                    float bp = 1f - Mathf.Clamp01((elapsed - tapeDelay) / tapeCloseDur);
                    SetImageAlpha(_backdropImg, _baseBackdropAlpha * bp);
                }
            }

            yield return null;
        }

        _isClosing = false;
        _animRoutine = null;
        gameObject.SetActive(false);
    }

    private void RestoreImmediate()
    {
        if (!_captured) return;
        if (_backdropImg != null) SetImageAlpha(_backdropImg, _baseBackdropAlpha);

        foreach (var t in _tapes)
        {
            if (t.useFill && t.img != null)
            {
                t.img.fillAmount = 1f;
                t.img.type = t.origType;
            }
            else if (t.rt != null)
            {
                t.rt.sizeDelta = new Vector2(t.fullWidth, t.fullHeight);
            }
        }
        foreach (var f in _folders)
        {
            if (f.rt != null)
            {
                f.rt.anchoredPosition = f.basePos;
                f.rt.localScale = f.baseScale;
            }
            if (f.cg != null) f.cg.alpha = 1f;
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    private static void SetImageAlpha(Image img, float a)
    {
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}
