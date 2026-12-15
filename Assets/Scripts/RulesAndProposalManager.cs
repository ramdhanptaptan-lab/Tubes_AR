using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Single Source of Truth Client di MainMenu Unity:
/// 1. Mengambil daftar peraturan resmi via GET /api/rules (dengan fallback cache PlayerPrefs saat offline).
/// 2. Mengisi konten teks Panel Panduan secara dinamis sesuai layout Figma (PROTOKOL 0X / 05, Judul, Isi).
/// 3. Mengisi TMP_Dropdown pada Form Usulan dengan judul peraturan dari API & mengirim usulan via POST /api/proposals.
/// </summary>
public class RulesAndProposalManager : MonoBehaviour
{
    private const string PREF_CACHED_RULES = "FORENSIC_CACHED_RULES_JSON";

    [Header("Konfigurasi API Laravel")]
    [SerializeField] private string apiBaseUrl = "http://kelompok21.202.10.47.91.sslip.io";

    [Header("Panel Panduan Dinamis (Dari GET /api/rules)")]
    [SerializeField] private TMP_Text panduanProtocolText;
    [SerializeField] private TMP_Text panduanRuleTitleText;
    [SerializeField] private TMP_Text panduanRuleBodyText;
    [SerializeField] private TMP_Text panduanSyncStatusText;
    [SerializeField] private Button[] panduanTabButtons;

    [Header("Form Usulan Peraturan (POST /api/proposals)")]
    [SerializeField] private Button btnUsulan;
    [SerializeField] private GameObject modalUsulan;
    [SerializeField] private Button btnCloseUsulan;
    [SerializeField] private Button btnCancelUsulan;
    [SerializeField] private TMP_Dropdown ruleDropdown;
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private TMP_InputField suggestionInput;
    [SerializeField] private TMP_Text formStatusText;
    [SerializeField] private Button submitButton;
    [SerializeField] private TMP_Text submitButtonLabel;

    private static readonly Color ColorCrimson = new Color(0.757f, 0.071f, 0.122f, 1f);
    private static readonly Color ColorInk = new Color(0.094f, 0.094f, 0.106f, 1f);
    private static readonly Color ColorMuted = new Color(0.392f, 0.416f, 0.451f, 1f);
    private static readonly Color ColorSuccess = new Color(0.082f, 0.455f, 0.251f, 1f);

    private readonly List<RuleItem> _rules = new List<RuleItem>();
    private int _activeRuleIndex = 0;
    private bool _isSubmitting = false;
    private bool _wasPanduanVisible = false;
    private bool _isFetchingRules = false;

    private void Awake()
    {
        if (btnUsulan != null)
        {
            btnUsulan.onClick.RemoveListener(OpenProposalModal);
            btnUsulan.onClick.AddListener(OpenProposalModal);
            if (btnUsulan.GetComponent<ButtonHoverSound>() == null)
                btnUsulan.gameObject.AddComponent<ButtonHoverSound>();
        }

        if (btnCloseUsulan != null)
        {
            btnCloseUsulan.onClick.RemoveListener(CloseProposalModal);
            btnCloseUsulan.onClick.AddListener(CloseProposalModal);
        }

        if (btnCancelUsulan != null)
        {
            btnCancelUsulan.onClick.RemoveListener(CloseProposalModal);
            btnCancelUsulan.onClick.AddListener(CloseProposalModal);
        }

        if (submitButton != null)
        {
            submitButton.onClick.RemoveListener(OnSubmitProposalClicked);
            submitButton.onClick.AddListener(OnSubmitProposalClicked);
        }

        if (panduanTabButtons != null)
        {
            for (int i = 0; i < panduanTabButtons.Length; i++)
            {
                int idx = i;
                if (panduanTabButtons[i] != null)
                {
                    panduanTabButtons[i].onClick.AddListener(() => ShowRuleInPanduan(idx));
                }
            }
        }
    }

    private void Start()
    {
        if (modalUsulan != null) modalUsulan.SetActive(false);
        SetFormStatus("", ColorInk);

        // Muat cache lokal dulu agar langsung tampil, lalu sinkronkan dengan API server
        LoadRulesFromCache();
        StartCoroutine(FetchRulesFromServer());
    }

    private void Update()
    {
        bool isPanduanVisible = panduanRuleBodyText != null && panduanRuleBodyText.gameObject.activeInHierarchy;
        if (isPanduanVisible && !_wasPanduanVisible)
        {
            RefreshRulesFromServer();
        }
        _wasPanduanVisible = isPanduanVisible;
    }

    public void RefreshRulesFromServer()
    {
        if (!_isFetchingRules)
        {
            StartCoroutine(FetchRulesFromServer());
        }
    }

    private IEnumerator FetchRulesFromServer()
    {
        _isFetchingRules = true;
        if (panduanSyncStatusText != null)
            panduanSyncStatusText.text = "PROTOTIPE AKADEMIK • Menyinkronkan peraturan dari server...";

        string endpoint = apiBaseUrl.TrimEnd('/') + "/api/rules";
        using (UnityWebRequest req = UnityWebRequest.Get(endpoint))
        {
            req.SetRequestHeader("Accept", "application/json");
            req.timeout = 10;

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && req.responseCode == 200)
            {
                string json = req.downloadHandler.text;
                if (TryParseAndApplyRules(json))
                {
                    PlayerPrefs.SetString(PREF_CACHED_RULES, json);
                    PlayerPrefs.Save();

                    if (panduanSyncStatusText != null)
                        panduanSyncStatusText.text = "PROTOTIPE AKADEMIK • Sumber: Server API (Sinkron)";
                }
            }
            else
            {
                if (panduanSyncStatusText != null)
                    panduanSyncStatusText.text = _rules.Count > 0
                        ? "PROTOTIPE AKADEMIK • Mode Offline (Cache Lokal)"
                        : "PROTOTIPE AKADEMIK • Server belum terhubung";
            }
        }
        _isFetchingRules = false;
    }

    private void LoadRulesFromCache()
    {
        string cached = PlayerPrefs.GetString(PREF_CACHED_RULES, "");
        if (!string.IsNullOrEmpty(cached) && TryParseAndApplyRules(cached))
        {
            if (panduanSyncStatusText != null)
                panduanSyncStatusText.text = "PROTOTIPE AKADEMIK • Memuat dari cache lokal...";
        }
        else if (_rules.Count == 0)
        {
            _rules.Add(new RuleItem
            {
                id = 0,
                rule_code = "R-01",
                title = "MISTERI KAMAR 302",
                description = "Hubungkan perangkat ke server Laravel untuk memuat peraturan terbaru dari database."
            });
            ApplyRulesToUI();
        }
    }

    private bool TryParseAndApplyRules(string json)
    {
        try
        {
            RulesApiResponse parsed = JsonUtility.FromJson<RulesApiResponse>(json);
            if (parsed != null && parsed.data != null && parsed.data.Count > 0)
            {
                _rules.Clear();
                _rules.AddRange(parsed.data);
                ApplyRulesToUI();
                return true;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RulesSync] Gagal parse JSON rules: " + e.Message);
        }
        return false;
    }

    private void ApplyRulesToUI()
    {
        ShowRuleInPanduan(_activeRuleIndex);
        PopulateProposalDropdown();
    }

    public void ShowRuleInPanduan(int index)
    {
        if (_rules.Count == 0) return;

        _activeRuleIndex = Mathf.Clamp(index, 0, _rules.Count - 1);
        RuleItem r = _rules[_activeRuleIndex];

        if (panduanProtocolText != null)
            panduanProtocolText.text = $"PROTOKOL {(_activeRuleIndex + 1):00} / {_rules.Count:00}";

        if (panduanRuleTitleText != null)
            panduanRuleTitleText.text = r.title.ToUpperInvariant();

        if (panduanRuleBodyText != null)
            panduanRuleBodyText.text = FormatFigmaRichText(r.description);
    }

    private static string FormatFigmaRichText(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";

        string[] lines = raw.Replace("\r\n", "\n").Split('\n');
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line))
            {
                sb.Append('\n');
                continue;
            }

            // Highlight sub-judul bernomor seperti "01 BERGERAK", "1. Pilih...", "01 / MISSION", "TUGAS INVESTIGASI", "MENANG / ..."
            if (IsFigmaSubheading(line))
            {
                sb.Append("<color=#18181b><b>").Append(line).Append("</b></color>");
            }
            else
            {
                sb.Append(line);
            }

            if (i < lines.Length - 1) sb.Append('\n');
        }

        return sb.ToString();
    }

    private static bool IsFigmaSubheading(string line)
    {
        if (line.Length > 55) return false;
        if (line.StartsWith("01 ") || line.StartsWith("02 ") || line.StartsWith("03 ") || line.StartsWith("04 ")) return true;
        if (line.StartsWith("1. ") || line.StartsWith("2. ") || line.StartsWith("3. ") || line.StartsWith("4. ")) return true;
        if (line.StartsWith("MENANG") || line.StartsWith("KALAH") || line.StartsWith("TUGAS INVESTIGASI")) return true;
        return false;
    }

    private void PopulateProposalDropdown()
    {
        if (ruleDropdown == null) return;

        ruleDropdown.ClearOptions();
        List<string> options = new List<string>();
        foreach (RuleItem r in _rules)
        {
            options.Add($"{r.rule_code}: {r.title}");
        }
        options.Add("Umum / Peraturan Baru");

        ruleDropdown.AddOptions(options);
        ruleDropdown.value = 0;
        ruleDropdown.RefreshShownValue();
    }

    public void OpenProposalModal()
    {
        if (modalUsulan == null) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayModalOpenSFX();

        PopulateProposalDropdown();
        SetFormStatus("", ColorInk);
        modalUsulan.SetActive(true);

        StartCoroutine(FetchRulesFromServer());
    }

    public void CloseProposalModal()
    {
        if (modalUsulan == null) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayModalCloseSFX();

        ModalPoliceTapeReveal.CloseModal(modalUsulan);
    }

    private void OnSubmitProposalClicked()
    {
        if (_isSubmitting) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClickSFX();

        string playerName = playerNameInput != null ? playerNameInput.text.Trim() : "";
        string suggestion = suggestionInput != null ? suggestionInput.text.Trim() : "";

        if (string.IsNullOrEmpty(suggestion))
        {
            SetFormStatus("Isi usulan wajib diisi terlebih dahulu.", ColorCrimson);
            return;
        }

        if (suggestion.Length < 10)
        {
            SetFormStatus($"Isi usulan minimal 10 karakter (saat ini {suggestion.Length} karakter).", ColorCrimson);
            return;
        }

        int? selectedRuleId = null;
        if (ruleDropdown != null && ruleDropdown.value >= 0 && ruleDropdown.value < _rules.Count)
        {
            int candidateId = _rules[ruleDropdown.value].id;
            if (candidateId > 0) selectedRuleId = candidateId;
        }

        StartCoroutine(SendProposalCoroutine(selectedRuleId, playerName, suggestion));
    }

    private IEnumerator SendProposalCoroutine(int? ruleId, string playerName, string suggestion)
    {
        SetSubmittingState(true);
        SetFormStatus("Mengirim usulan ke server...", ColorMuted);

        string json = BuildProposalJson(ruleId, playerName, suggestion);
        string endpoint = apiBaseUrl.TrimEnd('/') + "/api/proposals";

        using (UnityWebRequest req = new UnityWebRequest(endpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            req.timeout = 12;

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && (req.responseCode == 200 || req.responseCode == 201))
            {
                SetFormStatus("Usulan berhasil dikirim! Admin akan meninjau di web.", ColorSuccess);
                if (suggestionInput != null) suggestionInput.text = "";
                if (playerNameInput != null) playerNameInput.text = "";

                yield return new WaitForSeconds(1.1f);
                CloseProposalModal();
            }
            else
            {
                string err = ExtractErrorMessage(req.downloadHandler != null ? req.downloadHandler.text : "", req.error);
                SetFormStatus("Gagal mengirim usulan: " + err, ColorCrimson);
            }
        }

        SetSubmittingState(false);
    }

    private static string BuildProposalJson(int? ruleId, string playerName, string suggestion)
    {
        string rulePart = ruleId.HasValue ? ruleId.Value.ToString() : "null";
        string namePart = string.IsNullOrEmpty(playerName) ? "null" : $"\"{EscapeJson(playerName)}\"";
        string suggPart = $"\"{EscapeJson(suggestion)}\"";
        return $"{{\"rule_id\":{rulePart},\"player_name\":{namePart},\"suggestion\":{suggPart}}}";
    }

    private static string EscapeJson(string s)
    {
        return s.Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "");
    }

    private void SetSubmittingState(bool submitting)
    {
        _isSubmitting = submitting;
        if (submitButton != null) submitButton.interactable = !submitting;
        if (submitButtonLabel != null) submitButtonLabel.text = submitting ? "MENGIRIM..." : "KIRIM USULAN";
    }

    private void SetFormStatus(string msg, Color color)
    {
        if (formStatusText == null) return;
        formStatusText.text = msg;
        formStatusText.color = color;
    }

    private static string ExtractErrorMessage(string body, string fallbackError)
    {
        if (!string.IsNullOrEmpty(body))
        {
            try
            {
                ApiErrorResponse parsed = JsonUtility.FromJson<ApiErrorResponse>(body);
                if (parsed != null && !string.IsNullOrEmpty(parsed.message))
                    return parsed.message;
            }
            catch { }
        }
        return string.IsNullOrEmpty(fallbackError) ? "Koneksi ke server gagal." : fallbackError;
    }

    [Serializable]
    private class RulesApiResponse
    {
        public string status;
        public int count;
        public List<RuleItem> data;
    }

    [Serializable]
    private class RuleItem
    {
        public int id;
        public string rule_code;
        public string title;
        public string description;
    }

    [Serializable]
    private class ApiErrorResponse
    {
        public string message;
    }
}
