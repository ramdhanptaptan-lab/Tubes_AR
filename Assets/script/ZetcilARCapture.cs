using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fitur tombol FOTO (screenshot AR) dan tombol KEMBALI.
// Pasang ke GameObject kosong (misal "ARCaptureManager"), lalu isi kolom di Inspector.
// Hasil foto: kamera + objek AR TANPA frame dan tombol (UI disembunyikan sesaat).
//
// REVISI: kompatibel dengan Vuforia. Vuforia meninggalkan render target webcam (640x480)
// dalam keadaan aktif, yang membuat CaptureScreenshotAsTexture gagal. Script ini
// mengembalikan render target ke layar utama, dan punya cara cadangan lewat file sementara.
public class ZetcilARCapture : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Parent semua UI frame + tombol. Disembunyikan sesaat saat memotret.")]
    public GameObject uiRoot;
    [Tooltip("Image putih layar penuh untuk efek kilat (opsional).")]
    public Image flashImage;
    [Tooltip("Teks notifikasi 'Foto tersimpan' (opsional).")]
    public TMP_Text toastText;

    [Header("Capture")]
    public string filePrefix = "AR_Photo";
    [Range(50, 100)] public int jpgQuality = 90;

    [Header("Back Button")]
    [Tooltip("Isi nama scene tujuan. Kosongkan untuk menutup aplikasi.")]
    public string backSceneName = "";

    private CanvasGroup uiGroup;
    private bool isCapturing;

    void Awake()
    {
        if (uiRoot != null)
        {
            uiGroup = uiRoot.GetComponent<CanvasGroup>();
            if (uiGroup == null) uiGroup = uiRoot.AddComponent<CanvasGroup>();
        }
        if (flashImage != null) SetAlpha(flashImage, 0f);
        if (toastText != null) toastText.gameObject.SetActive(false);
    }

    // === Dipanggil dari OnClick tombol FOTO ===
    public void TakePhoto()
    {
        if (!isCapturing) StartCoroutine(CaptureRoutine());
    }

    // === Dipanggil dari OnClick tombol KEMBALI ===
    public void GoBack()
    {
        if (!string.IsNullOrEmpty(backSceneName))
            SceneFadeTransition.LoadScene(backSceneName);
        else
            Application.Quit();
    }

    private IEnumerator CaptureRoutine()
    {
        isCapturing = true;

        // sembunyikan UI supaya tidak ikut terfoto
        SetUIVisible(false);

        yield return new WaitForEndOfFrame();

        byte[] data = null;
        string ext = "jpg";

        // --- Cara 1: ambil tekstur dari layar utama ---
        // Kembalikan render target ke layar (Vuforia meninggalkan target 640x480 aktif).
        RenderTexture.active = null;
        Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
        if (tex != null)
        {
            if (tex.width > 16 && tex.height > 16)
                data = tex.EncodeToJPG(jpgQuality);
            Destroy(tex);
        }

        // --- Cara 2 (cadangan): simpan ke file sementara lalu baca ---
        if (data == null)
        {
            string tempPath = Path.Combine(Application.persistentDataPath, "ar_capture_temp.png");
            if (File.Exists(tempPath)) File.Delete(tempPath);

            ScreenCapture.CaptureScreenshot(tempPath);

            float wait = 0f;
            while (!File.Exists(tempPath) && wait < 3f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f); // beri waktu file selesai ditulis

            if (File.Exists(tempPath))
            {
                try
                {
                    data = File.ReadAllBytes(tempPath);
                    ext = "png";
                    File.Delete(tempPath);
                }
                catch (Exception e)
                {
                    Debug.LogError("Gagal membaca screenshot sementara: " + e.Message);
                }
            }
        }

        // tampilkan UI lagi
        SetUIVisible(true);

        if (data != null && data.Length > 0)
        {
            string fileName = filePrefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            bool ok = SaveImage(data, fileName, ext);
            StartCoroutine(FlashRoutine());
            ShowToast(ok ? "Foto tersimpan" : "Gagal menyimpan foto");
        }
        else
        {
            Debug.LogError("Pengambilan gambar gagal (kedua cara).");
            ShowToast("Gagal mengambil foto");
        }

        isCapturing = false;
    }

    private void SetUIVisible(bool visible)
    {
        if (uiGroup == null) return;
        uiGroup.alpha = visible ? 1f : 0f;
        uiGroup.blocksRaycasts = visible;
    }

    private bool SaveImage(byte[] imageBytes, string fileName, string ext)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (var factory = new AndroidJavaClass("android.graphics.BitmapFactory"))
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            {
                sbyte[] data = (sbyte[])(Array)imageBytes;
                using (var bitmap = factory.CallStatic<AndroidJavaObject>("decodeByteArray", data, 0, data.Length))
                {
                    string result = media.CallStatic<string>("insertImage", resolver, bitmap, fileName, "AR Capture");
                    return !string.IsNullOrEmpty(result);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Gagal simpan ke galeri: " + e.Message);
            return false;
        }
#else
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "AR Captures");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, fileName + "." + ext);
            File.WriteAllBytes(path, imageBytes);
            Debug.Log("Foto tersimpan: " + path);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Gagal simpan foto: " + e.Message);
            return false;
        }
#endif
    }

    private IEnumerator FlashRoutine()
    {
        if (flashImage == null) yield break;
        SetAlpha(flashImage, 0.8f);
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(flashImage, Mathf.Lerp(0.8f, 0f, t / 0.25f));
            yield return null;
        }
        SetAlpha(flashImage, 0f);
    }

    private void ShowToast(string message)
    {
        if (toastText == null) return;
        StopCoroutine("ToastRoutine");
        toastText.text = message;
        StartCoroutine("ToastRoutine");
    }

    private IEnumerator ToastRoutine()
    {
        toastText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2f);
        toastText.gameObject.SetActive(false);
    }

    private static void SetAlpha(Image img, float a)
    {
        Color c = img.color; c.a = a; img.color = c;
    }
}