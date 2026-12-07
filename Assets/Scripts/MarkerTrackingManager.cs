using System;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;

/// <summary>
/// Mengelola 11 Image Target dan menentukan "Active Anchor".
///
/// Aturan:
/// 1. Marker pertama yang berstatus TRACKED menjadi Active Anchor.
/// 2. Selama anchor masih dipertahankan, marker lain TIDAK bisa merebutnya.
/// 3. Jika anchor hilang (bukan TRACKED), IsAnchorValid langsung false
///    (model harus disembunyikan), lalu ditunggu "lostGraceSeconds" detik.
/// 4. Jika anchor kembali dalam waktu itu, kembali valid.
///    Jika tidak, anchor dilepas, lalu marker lain yang sedang valid
///    (kalau ada) menjadi anchor baru.
/// 5. Pengguna bisa mengganti anchor sengaja lewat SwitchAnchor().
/// </summary>
public class MarkerTrackingManager : MonoBehaviour
{
    [Header("Pengaturan")]
    [Tooltip("Waktu tunggu (detik) sebelum anchor yang hilang dilepas.")]
    [SerializeField] private float lostGraceSeconds = 1.5f;

    [Tooltip("Jika true, status EXTENDED_TRACKED juga dianggap valid.")]
    [SerializeField] private bool allowExtendedTracked = false;

    // ---- Data yang bisa dibaca script lain ----
    public ObserverBehaviour ActiveAnchor { get; private set; }
    public bool IsAnchorValid { get; private set; }

    // ---- Event untuk script lain ----
    public event Action<ObserverBehaviour> AnchorSet;       // anchor baru ditetapkan
    public event Action AnchorCleared;                      // anchor dilepas
    public event Action<bool> AnchorValidityChanged;        // tracking anchor valid/tidak

    // Menyimpan apakah tiap marker sedang valid
    private readonly Dictionary<ObserverBehaviour, bool> markerValid =
        new Dictionary<ObserverBehaviour, bool>();

    private bool countingLost;
    private float lostTimer;

    private void Start()
    {
        // Cari HANYA Image Target di scene.
        // (ObserverBehaviour biasa ikut menangkap objek lain milik Vuforia
        //  di ARCamera, yang membuat ARCamera salah menjadi anchor.)
        ImageTargetBehaviour[] observers = FindObjectsByType<ImageTargetBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (ObserverBehaviour observer in observers)
        {
            markerValid[observer] = false;
            observer.OnTargetStatusChanged += OnTargetStatusChanged;
        }

        Debug.Log("[MarkerTrackingManager] Jumlah marker terdaftar: " + observers.Length);
    }

    private void OnDestroy()
    {
        foreach (ObserverBehaviour observer in markerValid.Keys)
        {
            if (observer != null)
                observer.OnTargetStatusChanged -= OnTargetStatusChanged;
        }
    }

    private bool IsValidStatus(TargetStatus status)
    {
        if (status.Status == Status.TRACKED) return true;
        if (allowExtendedTracked && status.Status == Status.EXTENDED_TRACKED) return true;
        return false;
    }

    private void OnTargetStatusChanged(ObserverBehaviour observer, TargetStatus status)
    {
        bool valid = IsValidStatus(status);
        markerValid[observer] = valid;

        // Belum ada anchor, marker ini valid -> jadikan anchor
        if (ActiveAnchor == null)
        {
            if (valid) SetAnchor(observer);
            return;
        }

        // Perubahan status pada marker yang sedang menjadi anchor
        if (observer == ActiveAnchor)
        {
            if (valid)
            {
                countingLost = false;
                SetAnchorValid(true);
            }
            else
            {
                // Sembunyikan model segera, lalu mulai hitung mundur pelepasan
                SetAnchorValid(false);
                countingLost = true;
                lostTimer = 0f;
            }
        }
        // Marker lain berubah status: diabaikan (anchor terkunci)
    }

    private void Update()
    {
        if (!countingLost || ActiveAnchor == null) return;

        lostTimer += Time.deltaTime;
        if (lostTimer >= lostGraceSeconds)
        {
            ClearAnchor();
        }
    }

    private void SetAnchor(ObserverBehaviour observer)
    {
        ActiveAnchor = observer;
        countingLost = false;
        Debug.Log("[MarkerTrackingManager] Active Anchor = " + observer.gameObject.name);
        AnchorSet?.Invoke(observer);
        SetAnchorValid(true);
    }

    private void SetAnchorValid(bool valid)
    {
        if (IsAnchorValid == valid) return;
        IsAnchorValid = valid;
        Debug.Log("[MarkerTrackingManager] Anchor valid = " + valid);
        AnchorValidityChanged?.Invoke(valid);
    }

    private void ClearAnchor()
    {
        Debug.Log("[MarkerTrackingManager] Anchor dilepas: " + ActiveAnchor.gameObject.name);
        ActiveAnchor = null;
        countingLost = false;
        SetAnchorValid(false);
        AnchorCleared?.Invoke();

        // Kalau ada marker lain yang sedang valid, pakai sebagai anchor baru
        ObserverBehaviour next = FindOtherValidMarker(null);
        if (next != null) SetAnchor(next);
    }

    /// <summary>
    /// Ganti anchor secara sengaja ke marker lain yang sedang terlihat.
    /// Dipanggil dari tombol UI nanti.
    /// </summary>
    public void SwitchAnchor()
    {
        ObserverBehaviour other = FindOtherValidMarker(ActiveAnchor);
        if (other == null)
        {
            Debug.Log("[MarkerTrackingManager] Tidak ada marker lain yang terlihat.");
            return;
        }
        SetAnchor(other);
    }

    private ObserverBehaviour FindOtherValidMarker(ObserverBehaviour exclude)
    {
        foreach (KeyValuePair<ObserverBehaviour, bool> pair in markerValid)
        {
            if (pair.Value && pair.Key != exclude) return pair.Key;
        }
        return null;
    }
}
