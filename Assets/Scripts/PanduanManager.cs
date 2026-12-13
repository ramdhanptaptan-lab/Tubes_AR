using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengatur pergantian tab halaman dan gambar isi pada Modal Panduan Bermain.
/// </summary>
public class PanduanManager : MonoBehaviour
{
    [System.Serializable]
    public class TabPanduan
    {
        public string namaTab;
        public Button tombolTab;
        [Tooltip("Drag GameObject gambar isi dari Hierarchy (misal: Isi_Cerita, Isi_Persiapan, dll.)")]
        public GameObject gambarIsi;

        [Header("Opsional: Warna Tombol Aktif (Merah vs Normal)")]
        public Sprite spriteNormal;
        public Sprite spriteAktif;
    }

    [Header("Daftar 5 Tab Panduan")]
    [SerializeField] private List<TabPanduan> daftarTab = new List<TabPanduan>
    {
        new TabPanduan { namaTab = "01 Cerita" },
        new TabPanduan { namaTab = "02 Persiapan" },
        new TabPanduan { namaTab = "03 Penjelasan Kartu" },
        new TabPanduan { namaTab = "04 Cara Bermain" },
        new TabPanduan { namaTab = "05 Menang / Kalah" }
    };

    [Header("Tab Awal saat Modal Dibuka")]
    [SerializeField] private int defaultTabIndex = 0;

    [Header("Mode API Dinamis (Matikan Gambar Statis)")]
    [SerializeField] private bool useDynamicApiRules = true;

    private void Awake()
    {
        for (int i = 0; i < daftarTab.Count; i++)
        {
            int index = i;
            TabPanduan tab = daftarTab[i];
            if (tab.tombolTab != null)
            {
                tab.tombolTab.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayTabSwitchSFX();
                    PilihTab(index);
                });

                if (tab.tombolTab.GetComponent<ButtonHoverSound>() == null)
                {
                    tab.tombolTab.gameObject.AddComponent<ButtonHoverSound>();
                }
            }
        }
    }

    private void OnEnable()
    {
        PilihTab(defaultTabIndex);
    }

    /// <summary>
    /// Menampilkan gambar isi pada indeks yang dipilih dan menyembunyikan sisanya.
    /// </summary>
    public void PilihTab(int activeIndex)
    {
        if (daftarTab == null || daftarTab.Count == 0) return;

        int clampedIndex = Mathf.Clamp(activeIndex, 0, daftarTab.Count - 1);

        for (int i = 0; i < daftarTab.Count; i++)
        {
            TabPanduan tab = daftarTab[i];
            bool isActive = (i == clampedIndex);

            if (tab.gambarIsi != null)
            {
                tab.gambarIsi.SetActive(!useDynamicApiRules && isActive);
            }

            UpdateVisualTombol(tab, isActive);
        }
    }

    private void UpdateVisualTombol(TabPanduan tab, bool isActive)
    {
        if (tab.tombolTab == null || tab.tombolTab.image == null) return;

        Sprite targetSprite = isActive ? tab.spriteAktif : tab.spriteNormal;
        if (targetSprite != null)
        {
            tab.tombolTab.image.sprite = targetSprite;
        }
    }
}

