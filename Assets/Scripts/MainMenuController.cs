using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Menu Buttons")]
    [SerializeField] private Button btnStart;
    [SerializeField] private Button btnGuide;
    [SerializeField] private Button btnAbout;
    [SerializeField] private Button btnSettings;
    [SerializeField] private Button btnQuit;

    [Header("Pop-up Modals")]
    [SerializeField] private GameObject modalPanduan;
    [SerializeField] private GameObject modalAbout;
    [SerializeField] private GameObject modalSettings;
    [SerializeField] private Button btnClosePanduan;
    [SerializeField] private Button btnCloseAbout;
    [SerializeField] private Button btnCloseSettings;

    [Header("Audio Settings Controls")]
    [SerializeField] private Slider sliderBGM;
    [SerializeField] private Slider sliderSFX;
    [SerializeField] private Toggle toggleMute;

    [Header("Target Gameplay / AR Scene")]
    [SerializeField] private string gameplaySceneName = "GameBoardAR";
    private void Awake()
    {
        // Pastikan orientasi layar selalu Landscape di MainMenu
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;

        // Hubungkan event klik tombol Menu Utama
        if (btnStart != null) btnStart.onClick.AddListener(OnStartClicked);
        if (btnGuide != null) btnGuide.onClick.AddListener(OnGuideClicked);
        if (btnAbout != null) btnAbout.onClick.AddListener(OnAboutClicked);
        if (btnSettings != null) btnSettings.onClick.AddListener(OnSettingsClicked);
        if (btnQuit != null) btnQuit.onClick.AddListener(OnQuitClicked);

        // Hubungkan event klik tombol Close Modal
        if (btnClosePanduan != null) btnClosePanduan.onClick.AddListener(() => CloseModal(modalPanduan));
        if (btnCloseAbout != null) btnCloseAbout.onClick.AddListener(() => CloseModal(modalAbout));
        if (btnCloseSettings != null) btnCloseSettings.onClick.AddListener(() => CloseModal(modalSettings));

        // Hubungkan event kontrol audio
        if (sliderBGM != null) sliderBGM.onValueChanged.AddListener(OnBGMVolumeChanged);
        if (sliderSFX != null) sliderSFX.onValueChanged.AddListener(OnSFXVolumeChanged);
        if (toggleMute != null) toggleMute.onValueChanged.AddListener(OnMuteToggled);

        // Otomatis pasang efek suara hover ke semua tombol
        AddHoverSound(btnStart);
        AddHoverSound(btnGuide);
        AddHoverSound(btnAbout);
        AddHoverSound(btnSettings);
        AddHoverSound(btnQuit);
        AddHoverSound(btnClosePanduan);
        AddHoverSound(btnCloseAbout);
        AddHoverSound(btnCloseSettings);
    }

    private void AddHoverSound(Button btn)
    {
        if (btn != null && btn.GetComponent<ButtonHoverSound>() == null)
        {
            btn.gameObject.AddComponent<ButtonHoverSound>();
        }
    }

    private void Start()
    {
        // Pastikan semua modal tertutup di awal
        if (modalPanduan != null) modalPanduan.SetActive(false);
        if (modalAbout != null) modalAbout.SetActive(false);
        if (modalSettings != null) modalSettings.SetActive(false);

        // Inisialisasi slider dari pengaturan tersimpan
        if (AudioManager.Instance != null)
        {
            if (sliderBGM != null) sliderBGM.value = AudioManager.Instance.GetBGMVolume();
            if (sliderSFX != null) sliderSFX.value = AudioManager.Instance.GetSFXVolume();
            if (toggleMute != null) toggleMute.isOn = AudioManager.Instance.IsMuted();
        }
    }

    public void OnStartClicked()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClickSFX();
        Debug.Log("[MainMenu] Memulai Game / Menuju Scene AR...");

        // Minta izin kamera Android sebelum masuk ke scene AR
        ARCameraPermissionHelper.RequestCameraPermission();

        SceneFadeTransition.LoadScene(gameplaySceneName);
    }

    public void OnGuideClicked()
    {
        OpenModal(modalPanduan);
    }

    public void OnAboutClicked()
    {
        OpenModal(modalAbout);
    }

    public void OnSettingsClicked()
    {
        // Pastikan posisi slider selalu sinkron saat modal pengaturan dibuka
        if (AudioManager.Instance != null)
        {
            if (sliderBGM != null) sliderBGM.value = AudioManager.Instance.GetBGMVolume();
            if (sliderSFX != null) sliderSFX.value = AudioManager.Instance.GetSFXVolume();
            if (toggleMute != null) toggleMute.isOn = AudioManager.Instance.IsMuted();
        }
        OpenModal(modalSettings);
    }

    public void OnQuitClicked()
    {
        Debug.Log("[MainMenu] Keluar dari aplikasi.");
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    private void OpenModal(GameObject modal)
    {
        if (modal != null)
        {
            modal.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayModalOpenSFX();
        }
    }

    private void CloseModal(GameObject modal)
    {
        if (modal != null)
        {
            ModalPoliceTapeReveal.CloseModal(modal);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayModalCloseSFX();
        }
    }

    private float _lastSFXPreviewTime = 0f;

    private void OnBGMVolumeChanged(float volume)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetBGMVolume(volume);
    }

    private void OnSFXVolumeChanged(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(volume);
            // Berikan feedback audio instan saat slider SFX digeser
            if (Time.unscaledTime - _lastSFXPreviewTime > 0.12f)
            {
                AudioManager.Instance.PlayClickSFX();
                _lastSFXPreviewTime = Time.unscaledTime;
            }
        }
    }

    private void OnMuteToggled(bool isMuted)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetMute(isMuted);
    }
}