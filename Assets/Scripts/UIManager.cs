using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Vuforia;

// Vuforia juga punya class bernama "Image". Alias ini memastikan "Image"
// di script ini selalu berarti Image milik UI Unity.
using Image = UnityEngine.UI.Image;

/// <summary>
/// Mengatur halaman UI (versi 2).
///
/// Alur:
/// - Mulai di halaman Scanner (bingkai putih + chip "Mencari marker").
/// - Saat sebuah marker menjadi Active Anchor: bingkai dan chip berubah
///   menjadi "terdeteksi" sebentar, lalu pindah ke halaman Home.
/// - Di halaman selain Scanner, saat tracking anchor tidak valid muncul
///   banner "Marker hilang" (bingkai merah + chip + pesan).
///
/// UI memakai Canvas Screen Space - Overlay, jadi TIDAK ikut bergerak
/// mengikuti marker. Kamera AR tetap terlihat di belakang UI.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Boleh dikosongkan. Kalau kosong, dicari otomatis di scene.")]
    [SerializeField] private MarkerTrackingManager trackingManager;

    [Header("Halaman")]
    [SerializeField] private GameObject scannerPanel;
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject biotaSelectionPanel;
    [SerializeField] private GameObject informationPanel;
    [SerializeField] private GameObject trackingLostBanner;

    [Header("Visual Scanner")]
    [SerializeField] private Image scanFrameImage;
    [SerializeField] private Image statusChipImage;
    [SerializeField] private Sprite frameSearching;
    [SerializeField] private Sprite frameFound;
    [SerializeField] private Sprite chipSearching;
    [SerializeField] private Sprite chipFound;
    [Tooltip("Lama tampilan 'terdeteksi' sebelum pindah ke Home (detik).")]
    [SerializeField] private float foundDelaySeconds = 0.8f;

    private enum Page { Scanner, Home, BiotaSelection, Information }
    private Page currentPage = Page.Scanner;
    private Coroutine foundRoutine;

    private void Start()
    {
        if (trackingManager == null)
            trackingManager = FindFirstObjectByType<MarkerTrackingManager>();

        if (trackingManager != null)
        {
            trackingManager.AnchorSet += OnAnchorSet;
            trackingManager.AnchorCleared += OnAnchorCleared;
            trackingManager.AnchorValidityChanged += OnAnchorValidityChanged;
        }
        else
        {
            Debug.LogError("[UIManager] MarkerTrackingManager tidak ditemukan.");
        }

        ShowScanner();
    }

    private void OnDestroy()
    {
        if (trackingManager == null) return;
        trackingManager.AnchorSet -= OnAnchorSet;
        trackingManager.AnchorCleared -= OnAnchorCleared;
        trackingManager.AnchorValidityChanged -= OnAnchorValidityChanged;
    }

    // ---------- Event dari MarkerTrackingManager ----------

    private void OnAnchorSet(ObserverBehaviour anchor)
    {
        if (currentPage == Page.Scanner)
        {
            if (foundRoutine == null)
                foundRoutine = StartCoroutine(FoundThenHome());
        }
        else
        {
            Apply();
        }
    }

    private void OnAnchorCleared() { Apply(); }

    private void OnAnchorValidityChanged(bool valid) { Apply(); }

    private IEnumerator FoundThenHome()
    {
        SetScannerVisual(true);   // bingkai biru + chip "Marker terdeteksi"
        yield return new WaitForSeconds(foundDelaySeconds);
        foundRoutine = null;
        ShowHome();
    }

    // ---------- Fungsi publik (dipanggil tombol UI) ----------

    public void ShowScanner()
    {
        if (foundRoutine != null)
        {
            StopCoroutine(foundRoutine);
            foundRoutine = null;
        }
        currentPage = Page.Scanner;
        SetScannerVisual(false);
        Apply();
    }

    public void ShowHome()
    {
        currentPage = Page.Home;
        Apply();
    }

    public void ShowBiotaSelection()
    {
        currentPage = Page.BiotaSelection;
        Apply();
    }

    public void ShowInformation()
    {
        currentPage = Page.Information;
        Apply();
    }

    /// <summary>Ganti anchor ke marker lain yang sedang terlihat.</summary>
    public void SwitchAnchor()
    {
        if (trackingManager != null) trackingManager.SwitchAnchor();
    }

    /// <summary>Keluar dari aplikasi (di Editor: menghentikan Play Mode).</summary>
    public void QuitApp()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Internal ----------

    private void SetScannerVisual(bool found)
    {
        if (scanFrameImage != null)
        {
            Sprite f = found ? frameFound : frameSearching;
            if (f != null) scanFrameImage.sprite = f;
        }
        if (statusChipImage != null)
        {
            Sprite c = found ? chipFound : chipSearching;
            if (c != null)
            {
                statusChipImage.sprite = c;
                statusChipImage.SetNativeSize();
            }
        }
    }

    private void Apply()
    {
        SetActive(scannerPanel, currentPage == Page.Scanner);
        SetActive(homePanel, currentPage == Page.Home);
        SetActive(biotaSelectionPanel, currentPage == Page.BiotaSelection);
        SetActive(informationPanel, currentPage == Page.Information);

        // Banner "marker hilang" tidak tampil di Scanner dan di halaman Informasi
        // (halaman Informasi menutup kamera, jadi bannernya tidak berguna di sana)
        bool lost = currentPage != Page.Scanner
                    && currentPage != Page.Information
                    && trackingManager != null
                    && !trackingManager.IsAnchorValid;
        SetActive(trackingLostBanner, lost);
    }

    private static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
