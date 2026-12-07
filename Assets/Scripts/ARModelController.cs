using System.Collections.Generic;
using UnityEngine;
using Vuforia;

/// <summary>
/// Mengatur model 3D di atas Active Anchor.
///
/// Tugas script ini:
/// 1. Saat sebuah marker menjadi Active Anchor, MarineLifeContainer
///    dipindahkan (re-parent) menjadi anak Image Target tersebut,
///    sehingga semua model mengikuti posisi dan arah marker.
/// 2. Hanya SATU model yang aktif, yaitu biota yang sedang dipilih.
/// 3. Model hanya terlihat saat tracking anchor VALID.
///    Kalau marker hilang, container disembunyikan.
/// 4. Pilihan biota TIDAK ikut hilang: saat marker kembali valid,
///    biota yang terakhir dipilih tampil lagi.
///
/// Script ini bergantung pada MarkerTrackingManager (di GameManager).
/// </summary>
public class ARModelController : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Boleh dikosongkan. Kalau kosong, dicari otomatis di scene.")]
    [SerializeField] private MarkerTrackingManager trackingManager;

    [Tooltip("Drag MarineLifeContainer dari Hierarchy ke sini.")]
    [SerializeField] private Transform marineLifeContainer;

    [Header("Uji tanpa UI (hanya saat Play Mode)")]
    [Tooltip("0 = tidak ada. 1 sampai 10 = biota sesuai urutan resmi (lihat tabel).")]
    [Range(0, 10)]
    [SerializeField] private int previewIndex = 0;

    // Urutan resmi 10 biota. Nama harus sama dengan nama anak MarineLifeContainer.
    // "Stringray" (ejaan marker) dan "Stingray" (ejaan FBX) dianggap sama.
    private static readonly string[] OfficialOrder =
    {
        "Clownfish", "SeaTurtle", "Dolphin", "Octopus", "Starfish",
        "Jellyfish", "Stingray", "ReefShark", "Seahorse", "CoralReef"
    };

    private readonly Dictionary<string, GameObject> models =
        new Dictionary<string, GameObject>();

    private string selectedKey = "";   // biota yang dipilih terakhir
    private int appliedPreview = 0;
    private bool hasAnchor;

    public string SelectedName { get; private set; } = "";

    private void Awake()
    {
        if (marineLifeContainer == null)
        {
            GameObject found = GameObject.Find("MarineLifeContainer");
            if (found != null) marineLifeContainer = found.transform;
        }

        if (marineLifeContainer == null)
        {
            Debug.LogError("[ARModelController] MarineLifeContainer tidak ditemukan.");
            return;
        }

        // Daftarkan semua anak container sebagai model, lalu matikan semuanya
        foreach (Transform child in marineLifeContainer)
        {
            models[Normalize(child.name)] = child.gameObject;
            child.gameObject.SetActive(false);
        }

        marineLifeContainer.gameObject.SetActive(false);
        Debug.Log("[ARModelController] Jumlah model terdaftar: " + models.Count);
    }

    private void Start()
    {
        if (trackingManager == null)
            trackingManager = FindFirstObjectByType<MarkerTrackingManager>();

        if (trackingManager == null)
        {
            Debug.LogError("[ARModelController] MarkerTrackingManager tidak ditemukan.");
            return;
        }

        trackingManager.AnchorSet += OnAnchorSet;
        trackingManager.AnchorCleared += OnAnchorCleared;
        trackingManager.AnchorValidityChanged += OnAnchorValidityChanged;
    }

    private void OnDestroy()
    {
        if (trackingManager == null) return;
        trackingManager.AnchorSet -= OnAnchorSet;
        trackingManager.AnchorCleared -= OnAnchorCleared;
        trackingManager.AnchorValidityChanged -= OnAnchorValidityChanged;
    }

    private void Update()
    {
        // Untuk pengujian: ubah "Preview Index" di Inspector saat Play Mode
        if (previewIndex != appliedPreview)
        {
            appliedPreview = previewIndex;
            if (previewIndex == 0) ClearSelection();
            else ShowBiotaByIndex(previewIndex - 1);
        }
    }

    // ---------- Event dari MarkerTrackingManager ----------

    private void OnAnchorSet(ObserverBehaviour anchor)
    {
        if (marineLifeContainer == null) return;

        // Jadikan container anak dari Image Target, lalu reset transform lokalnya
        marineLifeContainer.SetParent(anchor.transform, false);
        marineLifeContainer.localPosition = Vector3.zero;
        marineLifeContainer.localRotation = Quaternion.identity;
        marineLifeContainer.localScale = Vector3.one;

        hasAnchor = true;
        Refresh();
    }

    private void OnAnchorCleared()
    {
        if (marineLifeContainer == null) return;

        hasAnchor = false;
        marineLifeContainer.SetParent(null);   // lepas dari marker lama
        Refresh();
    }

    private void OnAnchorValidityChanged(bool valid)
    {
        Refresh();
    }

    // ---------- Fungsi publik (nanti dipanggil tombol UI) ----------

    /// <summary>Pilih biota berdasarkan nama, misalnya "Dolphin".</summary>
    public void ShowBiota(string biotaName)
    {
        string key = Normalize(biotaName);
        if (!models.ContainsKey(key))
        {
            Debug.LogWarning("[ARModelController] Biota tidak ditemukan: " + biotaName);
            return;
        }

        selectedKey = key;
        SelectedName = models[key].name;
        Debug.Log("[ARModelController] Biota dipilih: " + SelectedName);
        Refresh();
    }

    /// <summary>Pilih biota berdasarkan urutan resmi (0 sampai 9).</summary>
    public void ShowBiotaByIndex(int index)
    {
        if (index < 0 || index >= OfficialOrder.Length)
        {
            Debug.LogWarning("[ARModelController] Index di luar rentang: " + index);
            return;
        }
        ShowBiota(OfficialOrder[index]);
    }

    /// <summary>Batalkan pilihan, tidak ada model yang tampil.</summary>
    public void ClearSelection()
    {
        selectedKey = "";
        SelectedName = "";
        Refresh();
    }

    // ---------- Internal ----------

    private void Refresh()
    {
        if (marineLifeContainer == null) return;

        // Model hanya tampil kalau ada anchor DAN tracking-nya valid
        bool show = hasAnchor && trackingManager != null && trackingManager.IsAnchorValid;
        marineLifeContainer.gameObject.SetActive(show);

        // Hanya model terpilih yang aktif
        foreach (KeyValuePair<string, GameObject> pair in models)
            pair.Value.SetActive(pair.Key == selectedKey);

        if (show) EnsureRenderersEnabled();
    }

    // DefaultObserverEventHandler (bawaan Vuforia) mematikan Renderer anak-anak
    // Image Target saat marker hilang. Kita nyalakan lagi agar model tidak
    // tetap tak terlihat setelah container berpindah ke marker lain.
    private void EnsureRenderersEnabled()
    {
        foreach (Renderer r in marineLifeContainer.GetComponentsInChildren<Renderer>(true))
            r.enabled = true;
    }

    private static string Normalize(string name)
    {
        return name.Replace("Stringray", "Stingray").Replace("stringray", "stingray").ToLowerInvariant();
    }
}
