using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Efek interaktif bergaya Persona 5 x Noir untuk tombol menu:
/// - Geser tajam ke kiri + sedikit scale & rotasi saat di-hover/tekan
/// - Swap sprite & warna teks secara kontras (Cream <-> Noir/Crimson)
/// </summary>
public class PersonaNoirButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Motion Settings")]
    public RectTransform motionTarget;
    public Vector2 hoverOffset = Vector2.zero;
    public float hoverScale = 1.05f;
    public float hoverTiltDelta = 0f;
    public float snapSpeed = 18f;

    [Header("Visual Swap (Opsional)")]
    public Image targetImage;
    public Sprite normalSprite;
    public Sprite hoverSprite;
    public TMP_Text mainLabel;
    public Color normalTextColor = new Color(0.094f, 0.094f, 0.106f, 1f);
    public Color hoverTextColor = new Color(0.929f, 0.902f, 0.839f, 1f);

    private RectTransform _rt;
    private Vector2 _baseAnchoredPos;
    private Vector3 _baseScale;
    private float _baseRotZ;
    private bool _initialized;
    private bool _isHovered;
    private bool _isPressed;
    private float _lastSfxTime = -1f;

    private void Awake()
    {
        CaptureBaseTransform();
    }

    private void OnEnable()
    {
        CaptureBaseTransform();
        ResetImmediate();
    }

    private void CaptureBaseTransform()
    {
        if (_initialized) return;
        _rt = motionTarget != null ? motionTarget : GetComponent<RectTransform>();
        if (_rt != null)
        {
            _baseAnchoredPos = _rt.anchoredPosition;
            _baseScale = _rt.localScale;
            _baseRotZ = _rt.localEulerAngles.z;
            if (_baseRotZ > 180f) _baseRotZ -= 360f;
            _initialized = true;
        }
    }

    private void Update()
    {
        if (!_initialized || _rt == null) return;

        Vector2 targetPos = _baseAnchoredPos + (_isHovered ? hoverOffset : Vector2.zero);
        float scaleMult = _isPressed ? 0.98f : (_isHovered ? hoverScale : 1f);
        Vector3 targetScale = _baseScale * scaleMult;
        float targetRot = _baseRotZ + (_isHovered ? hoverTiltDelta : 0f);

        float t = 1f - Mathf.Exp(-snapSpeed * Time.unscaledDeltaTime);
        if (Vector2.SqrMagnitude(_rt.anchoredPosition - targetPos) > 0.001f)
            _rt.anchoredPosition = Vector2.Lerp(_rt.anchoredPosition, targetPos, t);
        else
            _rt.anchoredPosition = targetPos;

        if (Vector3.SqrMagnitude(_rt.localScale - targetScale) > 0.00001f)
            _rt.localScale = Vector3.Lerp(_rt.localScale, targetScale, t);
        else
            _rt.localScale = targetScale;

        Quaternion targetQuat = Quaternion.Euler(0f, 0f, targetRot);
        if (Quaternion.Angle(_rt.localRotation, targetQuat) > 0.01f)
            _rt.localRotation = Quaternion.Lerp(_rt.localRotation, targetQuat, t);
        else
            _rt.localRotation = targetQuat;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_isHovered) return;
        _isHovered = true;
        ApplyVisualState(true);
        if (GetComponent<ButtonHoverSound>() == null && AudioManager.Instance != null && Time.unscaledTime - _lastSfxTime > 0.08f)
        {
            _lastSfxTime = Time.unscaledTime;
            AudioManager.Instance.PlayHoverSFX();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        _isPressed = false;
        ApplyVisualState(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isPressed = false;
    }

    private void ApplyVisualState(bool hovered)
    {
        if (targetImage != null && normalSprite != null && hoverSprite != null)
        {
            targetImage.sprite = hovered ? hoverSprite : normalSprite;
        }
        if (mainLabel != null)
        {
            mainLabel.color = hovered ? hoverTextColor : normalTextColor;
        }
    }

    private void ResetImmediate()
    {
        _isHovered = false;
        _isPressed = false;
        if (_rt != null)
        {
            _rt.anchoredPosition = _baseAnchoredPos;
            _rt.localScale = _baseScale;
            _rt.localRotation = Quaternion.Euler(0f, 0f, _baseRotZ);
        }
        ApplyVisualState(false);
    }
}
