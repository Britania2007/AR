using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengisi halaman Informasi dengan data biota yang sedang dipilih.
///
/// Sumber data:
/// - biota yang dipilih  : ARModelController.SelectedName
/// - isi informasi       : BiotaInfoManager (dari biota_data.json)
///
/// Halaman diisi ulang setiap kali panelnya diaktifkan (OnEnable),
/// jadi selalu sesuai dengan pilihan terakhir.
/// </summary>
public class InformationController : MonoBehaviour
{
    [Header("Teks")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI scientificText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI bodyText;

    [Header("Gambar dan scroll")]
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private ScrollRect scrollRect;

    [Tooltip("10 thumbnail sesuai urutan resmi (Clownfish ... CoralReef).")]
    [SerializeField] private Sprite[] thumbnails;

    // Urutan resmi 10 biota (sama dengan ARModelController)
    private static readonly string[] Keys =
    {
        "Clownfish", "SeaTurtle", "Dolphin", "Octopus", "Starfish",
        "Jellyfish", "Stingray", "ReefShark", "Seahorse", "CoralReef"
    };

    private ARModelController arController;
    private BiotaInfoManager infoManager;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (arController == null) arController = FindFirstObjectByType<ARModelController>();
        if (infoManager == null) infoManager = FindFirstObjectByType<BiotaInfoManager>();

        string selected = arController != null ? arController.SelectedName : "";

        if (string.IsNullOrEmpty(selected))
        {
            ShowMessage("Belum ada biota dipilih",
                "Kembali ke Home, tekan <b>Pilih Biota</b>, lalu pilih satu biota.");
            return;
        }

        BiotaInfo info = infoManager != null ? infoManager.GetInfo(selected) : null;
        if (info == null)
        {
            ShowMessage(selected, "Data biota tidak ditemukan.");
            return;
        }

        SetText(titleText, info.namaIndonesia);
        SetText(scientificText, info.namaIlmiah);
        SetText(statusText, string.IsNullOrEmpty(info.statusIUCN) ? "" : "Status IUCN: " + info.statusIUCN);
        SetText(bodyText, BuildBody(info));
        SetThumbnail(selected);
        ScrollToTop();
    }

    // ---------- Internal ----------

    private static string BuildBody(BiotaInfo i)
    {
        StringBuilder sb = new StringBuilder();
        AddSection(sb, "Deskripsi", i.deskripsi);
        AddSection(sb, "Habitat", i.habitat);
        AddSection(sb, "Fakta Menarik", i.faktaMenarik);
        AddSection(sb, "Ancaman", i.ancaman);
        AddSection(sb, "Cara Melindungi", i.caraMelindungi);
        if (!string.IsNullOrEmpty(i.sumber))
            sb.Append("<size=70%><color=#9FC7D6>Sumber: ").Append(i.sumber).Append("</color></size>");
        return sb.ToString();
    }

    private static void AddSection(StringBuilder sb, string heading, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        sb.Append("<b><color=#1CA7C9>").Append(heading).Append("</color></b>\n")
          .Append(text).Append("\n\n");
    }

    private void ShowMessage(string title, string message)
    {
        SetText(titleText, title);
        SetText(scientificText, "");
        SetText(statusText, "");
        SetText(bodyText, message);
        if (thumbnailImage != null) thumbnailImage.enabled = false;
        ScrollToTop();
    }

    private void SetThumbnail(string selected)
    {
        if (thumbnailImage == null) return;

        thumbnailImage.enabled = false;
        if (thumbnails == null) return;

        for (int k = 0; k < Keys.Length && k < thumbnails.Length; k++)
        {
            if (string.Equals(Keys[k], selected, System.StringComparison.OrdinalIgnoreCase))
            {
                thumbnailImage.sprite = thumbnails[k];
                thumbnailImage.enabled = thumbnails[k] != null;
                return;
            }
        }
    }

    private void ScrollToTop()
    {
        if (scrollRect == null || scrollRect.content == null) return;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private static void SetText(TextMeshProUGUI t, string value)
    {
        if (t != null) t.text = value ?? "";
    }
}
