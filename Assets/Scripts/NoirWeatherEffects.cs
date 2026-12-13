using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efek cuaca noir acak dengan jeda:
/// 1. Kilat petir putih + suara petir (AudioManager.PlaySFX)
/// 2. Lampu jendela gedung berkedip acak (menyala, kedap-kedip, padam, ulang)
/// </summary>
public class NoirWeatherEffects : MonoBehaviour
{
    [Header("Efek Petir (Random State + Jeda)")]
    public Image lightningFlashOverlay;
    public Image lightningBoltImage;
    public AudioClip thunderClip;
    public float minLightningDelay = 6f;
    public float maxLightningDelay = 14f;

    [Header("Efek Lampu Jendela Gedung (Random State + Jeda)")]
    public Image windowLightOverlay;
    public float minSteadyDuration = 2.5f;
    public float maxSteadyDuration = 7f;
    public float minOffDuration = 1.5f;
    public float maxOffDuration = 4.5f;

    private void OnEnable()
    {
        if (lightningFlashOverlay != null) SetAlpha(lightningFlashOverlay, 0f);
        if (lightningBoltImage != null) SetAlpha(lightningBoltImage, 0f);

        StartCoroutine(LightningRoutine());
        StartCoroutine(WindowFlickerRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator LightningRoutine()
    {
        yield return new WaitForSecondsRealtime(Random.Range(2f, 5f));

        while (true)
        {
            if (lightningBoltImage != null)
            {
                RectTransform rt = lightningBoltImage.rectTransform;
                float randX = Random.Range(-380f, 380f);
                rt.anchoredPosition = new Vector2(randX, rt.anchoredPosition.y);
                rt.localScale = new Vector3(Random.value > 0.5f ? 1f : -1f, 1f, 1f);
            }

            // Kilat pertama (tajam & putih)
            SetAlpha(lightningFlashOverlay, 0.58f);
            SetAlpha(lightningBoltImage, 0.95f);
            yield return new WaitForSecondsRealtime(0.06f);

            SetAlpha(lightningFlashOverlay, 0.08f);
            SetAlpha(lightningBoltImage, 0.15f);
            yield return new WaitForSecondsRealtime(0.07f);

            // Kilat kedua + suara petir
            SetAlpha(lightningFlashOverlay, 0.42f);
            SetAlpha(lightningBoltImage, 0.85f);
            if (thunderClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(thunderClip);
            }
            yield return new WaitForSecondsRealtime(0.08f);

            // Fade out
            float t = 0f;
            const float fadeDur = 0.40f;
            while (t < fadeDur)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / fadeDur);
                SetAlpha(lightningFlashOverlay, 0.42f * k);
                SetAlpha(lightningBoltImage, 0.85f * k * k);
                yield return null;
            }

            SetAlpha(lightningFlashOverlay, 0f);
            SetAlpha(lightningBoltImage, 0f);

            // Jeda sebelum petir berikutnya
            yield return new WaitForSecondsRealtime(Random.Range(minLightningDelay, maxLightningDelay));
        }
    }

    private IEnumerator WindowFlickerRoutine()
    {
        if (windowLightOverlay == null) yield break;

        while (true)
        {
            // State 1: Lampu menyala stabil
            SetAlpha(windowLightOverlay, 0.85f);
            yield return new WaitForSecondsRealtime(Random.Range(minSteadyDuration, maxSteadyDuration));

            // State 2: Lampu kedap-kedip cepat
            int flickers = Random.Range(2, 5);
            for (int i = 0; i < flickers; i++)
            {
                SetAlpha(windowLightOverlay, Random.Range(0.05f, 0.25f));
                yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.10f));
                SetAlpha(windowLightOverlay, Random.Range(0.70f, 0.95f));
                yield return new WaitForSecondsRealtime(Random.Range(0.05f, 0.14f));
            }

            // State 3: Lampu mati sementara (atau redup) dengan jeda acak
            bool stayOff = Random.value > 0.35f;
            if (stayOff)
            {
                SetAlpha(windowLightOverlay, 0f);
                yield return new WaitForSecondsRealtime(Random.Range(minOffDuration, maxOffDuration));
            }
        }
    }

    private static void SetAlpha(Image img, float a)
    {
        if (img == null) return;
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}
