using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashSequenceController : MonoBehaviour
{
    [Header("Logo Canvas Groups (Urutan Tampil)")]
    [SerializeField] private CanvasGroup publisherLogo;
    [SerializeField] private CanvasGroup developerLogo;
    [SerializeField] private CanvasGroup clientLogo;

    [Header("Durasi Animasi (Detik)")]
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float displayDuration = 1.2f;
    [SerializeField] private float fadeOutDuration = 0.6f;

    [Header("Target Scene Berikutnya")]
    [SerializeField] private string nextSceneName = "MainMenu";

    private void Awake()
    {
        // Kunci layar agar hanya berjalan dalam mode Landscape
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
    }

    private void Start()
    {
        // Pastikan semua logo transparan di awal
        if (publisherLogo != null) publisherLogo.alpha = 0f;
        if (developerLogo != null) developerLogo.alpha = 0f;
        if (clientLogo != null) clientLogo.alpha = 0f;

        StartCoroutine(PlaySplashSequence());
    }

    private IEnumerator PlaySplashSequence()
    {
        // 1. Tampilkan Logo Publisher (Telkom University)
        if (publisherLogo != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(publisherLogo, 0f, 1f, fadeInDuration));
            yield return new WaitForSeconds(displayDuration);
            yield return StartCoroutine(FadeCanvasGroup(publisherLogo, 1f, 0f, fadeOutDuration));
        }

        // 2. Tampilkan Logo Developer (Team Logo)
        if (developerLogo != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(developerLogo, 0f, 1f, fadeInDuration));
            yield return new WaitForSeconds(displayDuration);
            yield return StartCoroutine(FadeCanvasGroup(developerLogo, 1f, 0f, fadeOutDuration));
        }

        // 3. Tampilkan Logo Client / Partner
        if (clientLogo != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(clientLogo, 0f, 1f, fadeInDuration));
            yield return new WaitForSeconds(displayDuration);
            yield return StartCoroutine(FadeCanvasGroup(clientLogo, 1f, 0f, fadeOutDuration));
        }

        // Pindah otomatis ke scene MainMenu dengan fade transition
        SceneFadeTransition.LoadScene(nextSceneName);
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        float elapsed = 0f;
        cg.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        cg.alpha = to;
    }
}