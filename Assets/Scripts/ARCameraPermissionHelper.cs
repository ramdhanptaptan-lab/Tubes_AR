using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Memastikan izin kamera Android (Camera Permission) diminta secara otomatis
/// saat aplikasi masuk ke scene AR (GameBoardAR) agar kamera ponsel dapat menyala dan memindai target Vuforia.
/// </summary>
public class ARCameraPermissionHelper : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitEarlyPermission()
    {
        RequestCameraPermission();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitSceneListener()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.Contains("AR") || scene.name.Contains("GameBoard"))
        {
            RequestCameraPermission();
        }
    }

    private void Awake()
    {
        RequestCameraPermission();
    }

    private void Start()
    {
        RequestCameraPermission();
    }

    public static void RequestCameraPermission()
    {
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
        }
#endif
    }
}
