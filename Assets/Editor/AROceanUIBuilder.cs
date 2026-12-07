#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Membangun UI AR Ocean Explorer dengan satu klik:
///   menu  Tools > AR Ocean > Bangun UI
///
/// Yang dibuat (semua anak Canvas):
///   ScannerPanel, HomePanel, BiotaSelectionPanel, TrackingLostBanner
/// lalu menyambungkan UIManager dan semua tombol.
///
/// Aset desain dibaca dari folder Assets/UI (sub-folder mana pun):
///   Scan_Frame_01/02/03, Chip_Searching/Found/Lost, Logo, dan 10 thumbnail
///   biota (nama file mengandung "_img"). Bentuk tombol (rounded rectangle)
///   dibuat otomatis oleh script ini dan bisa diganti sprite desain Figma nanti.
///
/// Aman dijalankan berulang: panel lama dengan nama sama dihapus lalu dibuat ulang.
/// </summary>
public static class AROceanUIBuilder
{
    // Urutan resmi 10 biota (sama dengan ARModelController)
    private static readonly string[] BiotaNames =
    {
        "Clownfish", "Sea Turtle", "Dolphin", "Octopus", "Starfish",
        "Jellyfish", "Stingray", "Reef Shark", "Seahorse", "Coral Reef"
    };

    private static readonly string[][] ThumbKeys =
    {
        new[] { "clownfish" }, new[] { "seaturtle" }, new[] { "dolphin" },
        new[] { "octopus" }, new[] { "starfish" }, new[] { "jellyfish" },
        new[] { "stringray", "stingray" }, new[] { "reefshark" },
        new[] { "seahorse" }, new[] { "coralreef" }
    };

    private static readonly List<string> missing = new List<string>();

    // Palet dari aset Anggota 2
    private static readonly Color Navy = Hex("0B3C5D");
    private static readonly Color Cyan = Hex("1CA7C9");
    private static readonly Color White = Color.white;

    [MenuItem("Tools/AR Ocean/Bangun UI")]
    public static void Build()
    {
        missing.Clear();

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("AR Ocean", "Canvas tidak ditemukan di scene.", "OK");
            return;
        }
        RectTransform canvasRt = canvas.GetComponent<RectTransform>();

        // ----- Canvas: Overlay + Scale With Screen Size 1080x1920 -----
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        // ----- Bersihkan panel lama -----
        foreach (string n in new[] { "ScannerPanel", "HomePanel", "BiotaSelectionPanel", "TrackingLostBanner" })
        {
            Transform old = canvas.transform.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        Transform oldStatus = canvas.transform.Find("StatusText");
        if (oldStatus != null) oldStatus.gameObject.SetActive(false);

        // ----- Aset -----
        Sprite round = GetRoundedRect();
        Sprite frame1 = LoadSprite("Scan_Frame_01");
        Sprite frame2 = LoadSprite("Scan_Frame_02");
        Sprite frame3 = LoadSprite("Scan_Frame_03");
        Sprite chipSearching = LoadSprite("Chip_Searching");
        Sprite chipFound = LoadSprite("Chip_Found");
        Sprite chipLost = LoadSprite("Chip_Lost");
        Sprite logo = LoadSprite("Logo");

        Vector2 top = new Vector2(0.5f, 1f);
        Vector2 bottom = new Vector2(0.5f, 0f);
        Vector2 middle = new Vector2(0.5f, 0.5f);

        // =============== ScannerPanel ===============
        RectTransform scanner = NewRect("ScannerPanel", canvasRt);
        Stretch(scanner);

        RectTransform scanFrame = NewRect("ScanFrame", scanner);
        Place(scanFrame, middle, new Vector2(0, 60), new Vector2(732, 732));
        Image scanFrameImg = AddImage(scanFrame, frame1, White, false, false);

        RectTransform chip = NewRect("StatusChip", scanner);
        Place(chip, top, new Vector2(0, -190), SizeOf(chipSearching, new Vector2(378, 99)));
        Image chipImg = AddImage(chip, chipSearching, White, false, false);

        RectTransform pill = NewRect("InstructionPill", scanner);
        Place(pill, bottom, new Vector2(0, 230), new Vector2(900, 130));
        AddImage(pill, round, WithAlpha(Navy, 0.85f), false, true);
        TextMeshProUGUI instr = AddText(pill, "Text", "Arahkan kamera ke salah satu marker",
            42, White, TextAlignmentOptions.Center, FontStyles.Normal);
        Stretch(instr.rectTransform);

        // =============== HomePanel ===============
        RectTransform home = NewRect("HomePanel", canvasRt);
        Stretch(home);

        RectTransform logoRt = NewRect("Logo", home);
        Place(logoRt, new Vector2(0, 1), new Vector2(60, -90), new Vector2(100, 100));
        AddImage(logoRt, logo, White, false, false);

        TextMeshProUGUI title = AddText(home, "Title", "AR Ocean Explorer", 54, White,
            TextAlignmentOptions.Left, FontStyles.Bold);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(185, -100), new Vector2(800, 90));

        Button pilihBiota = NewButton(home, "PilihBiotaButton", "Pilih Biota",
            bottom, new Vector2(-225, 330), new Vector2(435, 120), Cyan, Navy, round);
        Button informasi = NewButton(home, "InformationButton", "Informasi",
            bottom, new Vector2(225, 330), new Vector2(435, 120), Cyan, Navy, round);
        Button gantiAnchor = NewButton(home, "SwitchAnchorButton", "Ganti Anchor",
            bottom, new Vector2(-225, 170), new Vector2(435, 120), Navy, White, round);
        Button keluar = NewButton(home, "QuitButton", "Keluar",
            bottom, new Vector2(225, 170), new Vector2(435, 120), Navy, White, round);

        // =============== BiotaSelectionPanel ===============
        RectTransform selection = NewRect("BiotaSelectionPanel", canvasRt);
        Stretch(selection);

        RectTransform sheet = NewRect("Sheet", selection);
        sheet.anchorMin = new Vector2(0, 0);
        sheet.anchorMax = new Vector2(1, 0);
        sheet.pivot = new Vector2(0.5f, 0);
        sheet.anchoredPosition = Vector2.zero;
        sheet.sizeDelta = new Vector2(0, 840);
        AddImage(sheet, round, WithAlpha(Navy, 0.94f), true, true);

        TextMeshProUGUI selTitle = AddText(sheet, "Title", "Pilih Biota", 56, White,
            TextAlignmentOptions.Left, FontStyles.Bold);
        Place(selTitle.rectTransform, new Vector2(0, 1), new Vector2(50, -40), new Vector2(600, 90));

        Button kembali = NewButton(sheet, "BackButton", "Kembali",
            new Vector2(1, 1), new Vector2(-50, -40), new Vector2(280, 90),
            WithAlpha(White, 0.18f), White, round);

        RectTransform grid = NewRect("Grid", sheet);
        Place(grid, top, new Vector2(0, -170), new Vector2(1006, 514));
        GridLayoutGroup glg = grid.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(190, 250);
        glg.spacing = new Vector2(14, 14);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 5;
        glg.childAlignment = TextAnchor.UpperLeft;

        Button[] cards = new Button[BiotaNames.Length];
        Sprite[] thumbSprites = new Sprite[BiotaNames.Length];
        for (int i = 0; i < BiotaNames.Length; i++)
        {
            RectTransform card = NewRect("Card_" + (i + 1).ToString("00") + "_" + BiotaNames[i].Replace(" ", ""), grid);
            Image cardImg = AddImage(card, round, WithAlpha(White, 0.12f), true, true);
            Button cardBtn = card.gameObject.AddComponent<Button>();
            cardBtn.targetGraphic = cardImg;
            cards[i] = cardBtn;

            RectTransform thumb = NewRect("Thumb", card);
            Place(thumb, top, new Vector2(0, -10), new Vector2(170, 170));
            thumbSprites[i] = LoadThumb(i);
            AddImage(thumb, thumbSprites[i], White, false, false);

            TextMeshProUGUI nm = AddText(card, "Name", BiotaNames[i], 26, White,
                TextAlignmentOptions.Center, FontStyles.Bold);
            Place(nm.rectTransform, bottom, new Vector2(0, 8), new Vector2(186, 60));
        }

        // =============== InformationPanel ===============
        RectTransform info = NewRect("InformationPanel", canvasRt);
        Stretch(info);
        Image infoBg = AddImage(info, LoadSprite("BG_Content"), White, true, false);
        infoBg.preserveAspect = false;   // memenuhi layar, tanpa pinggiran transparan

        Button infoBack = NewButton(info, "BackButton", "Kembali",
            new Vector2(0, 1), new Vector2(50, -90), new Vector2(280, 90),
            WithAlpha(White, 0.18f), White, round);

        RectTransform infoThumbRt = NewRect("Thumbnail", info);
        Place(infoThumbRt, top, new Vector2(0, -230), new Vector2(360, 360));
        Image infoThumb = AddImage(infoThumbRt, null, White, false, false);
        infoThumb.enabled = false;

        TextMeshProUGUI infoTitle = AddText(info, "Title", "", 64, White,
            TextAlignmentOptions.Center, FontStyles.Bold);
        Place(infoTitle.rectTransform, top, new Vector2(0, -620), new Vector2(960, 90));

        TextMeshProUGUI infoSci = AddText(info, "ScientificName", "", 38, Cyan,
            TextAlignmentOptions.Center, FontStyles.Italic);
        Place(infoSci.rectTransform, top, new Vector2(0, -715), new Vector2(960, 60));

        TextMeshProUGUI infoStatus = AddText(info, "Status", "", 34, White,
            TextAlignmentOptions.Center, FontStyles.Normal);
        Place(infoStatus.rectTransform, top, new Vector2(0, -785), new Vector2(960, 110));

        // Area gulir untuk isi informasi
        RectTransform scrollRt = NewRect("Scroll", info);
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(60, 70);
        scrollRt.offsetMax = new Vector2(-60, -910);
        AddImage(scrollRt, null, new Color(0, 0, 0, 0), true, false);
        ScrollRect scroll = scrollRt.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = NewRect("Viewport", scrollRt);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI infoBody = AddText(viewport, "Content", "", 36, White,
            TextAlignmentOptions.TopLeft, FontStyles.Normal);
        RectTransform bodyRt = infoBody.rectTransform;
        bodyRt.anchorMin = new Vector2(0, 1);
        bodyRt.anchorMax = new Vector2(1, 1);
        bodyRt.pivot = new Vector2(0.5f, 1);
        bodyRt.anchoredPosition = Vector2.zero;
        bodyRt.sizeDelta = Vector2.zero;
        ContentSizeFitter fitter = bodyRt.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = bodyRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        InformationController infoCtrl = info.gameObject.AddComponent<InformationController>();
        SerializedObject icSo = new SerializedObject(infoCtrl);
        icSo.FindProperty("titleText").objectReferenceValue = infoTitle;
        icSo.FindProperty("scientificText").objectReferenceValue = infoSci;
        icSo.FindProperty("statusText").objectReferenceValue = infoStatus;
        icSo.FindProperty("bodyText").objectReferenceValue = infoBody;
        icSo.FindProperty("thumbnailImage").objectReferenceValue = infoThumb;
        icSo.FindProperty("scrollRect").objectReferenceValue = scroll;
        SerializedProperty thumbsProp = icSo.FindProperty("thumbnails");
        thumbsProp.arraySize = thumbSprites.Length;
        for (int t = 0; t < thumbSprites.Length; t++)
            thumbsProp.GetArrayElementAtIndex(t).objectReferenceValue = thumbSprites[t];
        icSo.ApplyModifiedPropertiesWithoutUndo();

        // =============== TrackingLostBanner ===============
        RectTransform lost = NewRect("TrackingLostBanner", canvasRt);
        Stretch(lost);

        RectTransform lostFrame = NewRect("LostFrame", lost);
        Place(lostFrame, middle, new Vector2(0, 60), new Vector2(732, 732));
        AddImage(lostFrame, frame3, White, false, false);

        RectTransform lostChip = NewRect("LostChip", lost);
        Place(lostChip, top, new Vector2(0, -190), SizeOf(chipLost, new Vector2(342, 99)));
        AddImage(lostChip, chipLost, White, false, false);

        RectTransform lostPill = NewRect("LostMessage", lost);
        Place(lostPill, top, new Vector2(0, -320), new Vector2(900, 110));
        AddImage(lostPill, round, WithAlpha(Navy, 0.85f), false, true);
        TextMeshProUGUI lostText = AddText(lostPill, "Text", "Arahkan kamera kembali ke marker",
            40, White, TextAlignmentOptions.Center, FontStyles.Normal);
        Stretch(lostText.rectTransform);

        // Awal: hanya Scanner yang aktif (UIManager juga mengatur ini saat Play)
        scanner.gameObject.SetActive(true);
        home.gameObject.SetActive(false);
        selection.gameObject.SetActive(false);
        info.gameObject.SetActive(false);
        lost.gameObject.SetActive(false);

        // =============== UIManager + sambungan ===============
        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        if (ui == null)
        {
            GameObject go = new GameObject("UIManager");
            ui = go.AddComponent<UIManager>();
        }

        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("scannerPanel").objectReferenceValue = scanner.gameObject;
        so.FindProperty("homePanel").objectReferenceValue = home.gameObject;
        so.FindProperty("biotaSelectionPanel").objectReferenceValue = selection.gameObject;
        so.FindProperty("informationPanel").objectReferenceValue = info.gameObject;
        so.FindProperty("trackingLostBanner").objectReferenceValue = lost.gameObject;
        so.FindProperty("scanFrameImage").objectReferenceValue = scanFrameImg;
        so.FindProperty("statusChipImage").objectReferenceValue = chipImg;
        so.FindProperty("frameSearching").objectReferenceValue = frame1;
        so.FindProperty("frameFound").objectReferenceValue = frame2;
        so.FindProperty("chipSearching").objectReferenceValue = chipSearching;
        so.FindProperty("chipFound").objectReferenceValue = chipFound;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(pilihBiota.onClick, ui.ShowBiotaSelection);
        UnityEventTools.AddPersistentListener(gantiAnchor.onClick, ui.SwitchAnchor);
        UnityEventTools.AddPersistentListener(keluar.onClick, ui.QuitApp);
        UnityEventTools.AddPersistentListener(kembali.onClick, ui.ShowHome);
        UnityEventTools.AddPersistentListener(informasi.onClick, ui.ShowInformation);
        UnityEventTools.AddPersistentListener(infoBack.onClick, ui.ShowHome);

        ARModelController ar = Object.FindFirstObjectByType<ARModelController>();
        if (ar == null)
        {
            missing.Add("ARModelController (komponen di GameManager) tidak ditemukan, kartu biota belum tersambung");
        }
        else
        {
            for (int i = 0; i < cards.Length; i++)
            {
                UnityEventTools.AddIntPersistentListener(cards[i].onClick, ar.ShowBiotaByIndex, i);
                UnityEventTools.AddPersistentListener(cards[i].onClick, ui.ShowHome);
            }
        }

        // BiotaInfoManager di GameManager (otomatis kalau belum ada) dan cek data JSON
        GameObject infoHost = ar != null ? ar.gameObject : ui.gameObject;
        if (Object.FindFirstObjectByType<BiotaInfoManager>() == null)
            infoHost.AddComponent<BiotaInfoManager>();
        if (AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/biota_data.json") == null)
            missing.Add("Assets/Resources/biota_data.json belum ada, halaman Informasi akan kosong");

        EditorUtility.SetDirty(ui);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);

        string report = missing.Count == 0
            ? "UI selesai dibangun. Simpan scene (Ctrl+S) lalu coba Play."
            : "UI dibangun, tapi ada yang belum lengkap:\n- " + string.Join("\n- ", missing);
        Debug.Log("[AROceanUIBuilder] " + report);
        EditorUtility.DisplayDialog("AR Ocean", report, "OK");
    }

    // ---------------- Pembantu pembuatan UI ----------------

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Anchor dan pivot disamakan supaya posisi mudah dibayangkan
    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool raycast, bool sliced)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        if (sliced && sprite != null) img.type = Image.Type.Sliced;
        else img.preserveAspect = true;
        return img;
    }

    private static TextMeshProUGUI AddText(RectTransform parent, string name, string text,
        float size, Color color, TextAlignmentOptions align, FontStyles style)
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        return t;
    }

    private static Button NewButton(RectTransform parent, string name, string label,
        Vector2 anchor, Vector2 pos, Vector2 size, Color fill, Color textColor, Sprite round)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, anchor, pos, size);
        Image img = AddImage(rt, round, fill, true, true);
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        TextMeshProUGUI t = AddText(rt, "Label", label, 44, textColor,
            TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(t.rectTransform);
        return btn;
    }

    private static Vector2 SizeOf(Sprite s, Vector2 fallback)
    {
        return s != null ? new Vector2(s.rect.width, s.rect.height) : fallback;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    private static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    // ---------------- Aset ----------------

    // Mengubah file gambar menjadi Sprite (kalau belum) lalu memuatnya
    private static Sprite SpriteAt(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite LoadSprite(string fileNameNoExt)
    {
        foreach (string guid in AssetDatabase.FindAssets(fileNameNoExt + " t:Texture2D", new[] { "Assets/UI" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == fileNameNoExt) return SpriteAt(p);
        }
        missing.Add("Aset tidak ditemukan di Assets/UI: " + fileNameNoExt);
        return null;
    }

    private static Sprite LoadThumb(int index)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string fn = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
            if (!fn.Contains("_img")) continue;
            foreach (string key in ThumbKeys[index])
                if (fn.Contains(key)) return SpriteAt(p);
        }
        missing.Add("Thumbnail tidak ditemukan: " + BiotaNames[index]);
        return null;
    }

    // Rounded rectangle putih 128x128, 9-slice. Warna diatur lewat Image.color.
    private static Sprite GetRoundedRect()
    {
        const string path = "Assets/UI/Generated/RoundedRect.png";
        if (!File.Exists(path))
        {
            Directory.CreateDirectory("Assets/UI/Generated");
            const int size = 128;
            const int radius = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(radius, radius, radius, radius);
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
