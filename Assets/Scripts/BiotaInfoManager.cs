using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Satu baris data biota (sama dengan kolom data_biota.csv).</summary>
[Serializable]
public class BiotaInfo
{
    public string key;
    public string namaIndonesia;
    public string namaIlmiah;
    public string deskripsi;
    public string habitat;
    public string faktaMenarik;
    public string ancaman;
    public string caraMelindungi;
    public string statusIUCN;
    public string sumber;
}

[Serializable]
internal class BiotaInfoList
{
    public BiotaInfo[] items;
}

/// <summary>
/// Menyimpan informasi 10 biota.
/// Data dibaca dari Assets/Resources/biota_data.json (hasil konversi
/// data_biota.csv dari Anggota 2, isinya tidak diubah).
///
/// Cara pakai dari script lain:
///   BiotaInfo info = biotaInfoManager.GetInfo("Dolphin");
///   ARModelController.SelectedName sudah berisi key yang cocok.
/// </summary>
public class BiotaInfoManager : MonoBehaviour
{
    [Tooltip("Boleh dikosongkan. Kalau kosong, dibaca dari Resources/biota_data.")]
    [SerializeField] private TextAsset biotaJson;

    private readonly Dictionary<string, BiotaInfo> byKey = new Dictionary<string, BiotaInfo>();

    public int Count => byKey.Count;

    private void Awake()
    {
        if (biotaJson == null)
            biotaJson = Resources.Load<TextAsset>("biota_data");

        if (biotaJson == null)
        {
            Debug.LogError("[BiotaInfoManager] biota_data.json tidak ditemukan di Assets/Resources.");
            return;
        }

        BiotaInfoList list = JsonUtility.FromJson<BiotaInfoList>(biotaJson.text);
        if (list == null || list.items == null)
        {
            Debug.LogError("[BiotaInfoManager] Format JSON tidak sesuai.");
            return;
        }

        foreach (BiotaInfo info in list.items)
            byKey[Normalize(info.key)] = info;

        Debug.Log("[BiotaInfoManager] Jumlah biota dimuat: " + byKey.Count);
    }

    /// <summary>Ambil info biota berdasarkan key (mis. "Dolphin"). null kalau tidak ada.</summary>
    public BiotaInfo GetInfo(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        byKey.TryGetValue(Normalize(key), out BiotaInfo info);
        return info;
    }

    // "Stringray" (ejaan marker) dan "Stingray" dianggap sama; spasi dan huruf besar diabaikan
    private static string Normalize(string key)
    {
        return key.Replace(" ", "").Replace("Stringray", "Stingray").Replace("stringray", "stingray").ToLowerInvariant();
    }
}
