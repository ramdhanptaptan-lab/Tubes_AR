using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class AnimaticBackground : MonoBehaviour
{
    [Header("Kecepatan Geser UV Background")]
    [SerializeField] private Vector2 scrollSpeed = new Vector2(0.02f, 0.01f);

    [Header("Efek Pulse Skala Lembut (Animatic Feel)")]
    [SerializeField] private bool enableScalePulse = true;
    [SerializeField] private float pulseSpeed = 1f;
    [SerializeField] private float pulseMagnitude = 0.03f;

    private RawImage _rawImage;
    private Vector3 _initialScale;

    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();
        _initialScale = transform.localScale;
    }

    private void Update()
    {
        // 1. UV Scrolling untuk gambar bertekstur
        Rect uv = _rawImage.uvRect;
        uv.position += scrollSpeed * Time.deltaTime;
        _rawImage.uvRect = uv;

        // 2. Pulse animasi lembut (Ken Burns breathing effect)
        if (enableScalePulse)
        {
            float scaleFactor = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseMagnitude;
            transform.localScale = _initialScale * scaleFactor;
        }
    }
}