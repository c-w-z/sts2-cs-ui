using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace CsUi;

/// <summary>The tab of this mod in the settings. Every row is a paginator, which controllers can use as well.</summary>
[HarmonyPatch]
internal static class ModTab
{
    private static readonly StringName ResetName = "CsUiReset";
    private static readonly Vector2 PagesSize = new(324f, 64f);

    private static readonly AccessTools.FieldRef<NPaginator, List<string>> Options =
        AccessTools.FieldRefAccess<NPaginator, List<string>>("_options");
    private static readonly AccessTools.FieldRef<NPaginator, MegaLabel> Value =
        AccessTools.FieldRefAccess<NPaginator, MegaLabel>("_label");
    private static readonly Action<NSettingsTabManager, NSettingsTab> SwitchTo =
        AccessTools.MethodDelegate<Action<NSettingsTabManager, NSettingsTab>>(
            AccessTools.Method(typeof(NSettingsTabManager), "SwitchTabTo"));

    private static readonly ConditionalWeakTable<NPaginator, Row> Rows = new();

    /// <summary>A setting, with its options in the order of their indices.</summary>
    private sealed record Row(string Title, string[] Options, Func<int> Get, Action<int> Set)
    {
        public Row(string title, string[] options, SavedChoice choice) : this(title, options, () => choice.Index, choice.Set)
        {
        }
    }

    // The panels before this node are ready, and the window has not yet printed their rows.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsTabManager), nameof(NSettingsTabManager._Ready))]
    private static void AfterTabs(NSettingsTabManager __instance, Dictionary<NSettingsTab, NSettingsPanel> ____tabs)
    {
        if (__instance.GetNodeOrNull("%ScrollContainer/Mask/Clipper") is not { } panels
            || panels.GetNodeOrNull("GraphicsSettings/VBoxContainer/ResetGraphics") is not Control like)
        {
            return;
        }
        NSettingsPanel panel = new()
        {
            Name = "CsUiSettings",
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -506f,
            OffsetRight = 506f,
            OffsetTop = 24f,
            GrowHorizontal = Control.GrowDirection.Both,
        };
        VBoxContainer content = new()
        {
            Name = "VBoxContainer",
            CustomMinimumSize = new Vector2(1012f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
        };
        content.AddThemeConstantOverride("separation", 8);
        panel.AddChild(content);
        foreach (Row row in MakeRows())
        {
            NPaginator pages = MakePages();
            Rows.Add(pages, row);
            Options(pages).AddRange(row.Options);
            content.AddChild(MakeRow(like, row.Title, pages));
            content.AddChild(new ColorRect
            {
                CustomMinimumSize = new Vector2(0f, 2f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
        Control reset = (Control)like.GetNode("ResetGraphicsButton")
            .Duplicate((int)(Node.DuplicateFlags.Scripts | Node.DuplicateFlags.Groups));
        reset.Name = ResetName;
        content.AddChild(MakeRow(like, new LocString("settings_ui", "RESET_DEFAULT").GetFormattedText(), reset));
        panels.AddChild(panel);
        ShowAll(content);

        NSettingsTab tab = ResourceLoader.Load<PackedScene>("res://scenes/screens/settings_tab.tscn").Instantiate<NSettingsTab>();
        tab.Name = "CsUi";
        __instance.AddChild(tab);
        __instance.MoveChild(tab, __instance.GetNode("RightTabIcon").GetIndex());
        tab.SetLabel(ModName);
        tab.Connect(NClickableControl.SignalName.Released, Callable.From<NSettingsTab>(pressed => SwitchTo(__instance, pressed)));
        ____tabs.Add(tab, panel);
    }

    private static Control MakeRow(Control like, string title, Control value)
    {
        Control row = new MarginContainer { CustomMinimumSize = like.CustomMinimumSize };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            row.AddThemeConstantOverride(side, like.GetThemeConstant(side));
        }
        MegaRichTextLabel name = (MegaRichTextLabel)like.GetNode("Label").Duplicate();
        name.Text = title;
        row.AddChild(name);
        row.AddChild(value);
        return row;
    }

    // The scene has no script of its own, and every paginator of vanilla belongs to one setting.
    private static NPaginator MakePages()
    {
        Control scene = ResourceLoader.Load<PackedScene>("res://scenes/screens/paginator.tscn").Instantiate<Control>();
        NPaginator pages = new()
        {
            CustomMinimumSize = PagesSize,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            FocusMode = Control.FocusModeEnum.All,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        foreach (Node part in scene.GetChildren())
        {
            scene.RemoveChild(part);
            part.Owner = null;
            pages.AddChild(part);
        }
        // The paginator looks these up by their unique names.
        foreach (string label in new[] { "Label", "VfxLabel" })
        {
            Node node = pages.GetNode("LabelContainer/Mask/" + label);
            node.Owner = pages;
            node.UniqueNameInOwner = true;
        }
        scene.Free();
        return pages;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPaginator), "IndexChangeHelper")]
    private static void AfterPage(NPaginator __instance, int ____currentIndex)
    {
        if (Rows.TryGetValue(__instance, out Row? row))
        {
            row.Set(____currentIndex);
            Show(__instance, row);
        }
    }

    /// <summary>The button is a vanilla one, because they cannot be made without a setting of vanilla.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NResetGraphicsButton), "ResetSettingsAfterConfirmation")]
    private static bool BeforeReset(NResetGraphicsButton __instance, ref Task __result)
    {
        if (__instance.Name != ResetName)
        {
            return true;
        }
        CardStyles.Set(default);
        Lettering.Set(0);
        foreach (SavedChoice choice in new[] { WindowStyle.Size, WindowStyle.Text, WindowStyle.Cover, WindowStyle.Lean })
        {
            choice.Reset();
        }
        Filters.Reset();
        ShowAll(__instance.GetParent().GetParent());
        __result = Task.CompletedTask;
        return false;
    }

    private static void ShowAll(Node content)
    {
        foreach (NPaginator pages in content.GetChildren().SelectMany(row => row.GetChildren()).OfType<NPaginator>())
        {
            if (Rows.TryGetValue(pages, out Row? row))
            {
                Show(pages, row);
            }
        }
    }

    private static void Show(NPaginator pages, Row row)
    {
        int index = row.Get();
        pages.SetIndex(index);
        Value(pages).SetTextAutoSize(row.Options[index]);
    }

    /// <summary>The short name of this mod, for its tab and for its own choice of a font.</summary>
    private static string ModName => LocManager.Instance.Language is "zhs" or "zht" ? "密教 UI" : "Cultist UI";

    // Every language that players can choose in the game.
    private static Row[] MakeRows() => LocManager.Instance.Language switch
    {
        "zhs" => MakeRows(
            "卡牌样式", ["只换卡框", "单色滤镜", "原版卡面"],
            "出牌窗口：大小", "出牌窗口：文字说明", ["显示", "隐藏"],
            "出牌窗口：遮住角色", "不遮挡",
            "出牌窗口：倾斜", ["正对玩家", "微倾", "较倾", "贴着桌面"],
            "字体", "游戏原版",
            "滤镜：", ["遗物与药水", "状态与意图", "角色头像", "事件与房间", "地图图标", "地图首领", "其他图标"], ["关", "开"]),
        "zht" => MakeRows(
            "卡牌樣式", ["只換卡框", "單色濾鏡", "原版卡面"],
            "出牌視窗：大小", "出牌視窗：文字說明", ["顯示", "隱藏"],
            "出牌視窗：遮住角色", "不遮擋",
            "出牌視窗：傾斜", ["正對玩家", "微傾", "較傾", "貼著桌面"],
            "字型", "遊戲原版",
            "濾鏡：", ["遺物與藥水", "狀態與意圖", "角色頭像", "事件與房間", "地圖圖示", "地圖首領", "其他圖示"], ["關", "開"]),
        "jpn" => MakeRows(
            "カードスタイル", ["枠のみ変更", "単色", "オリジナル"],
            "カードウィンドウ：サイズ", "カードウィンドウ：テキスト", ["表示", "非表示"],
            "カードウィンドウ：キャラへの重なり", "なし",
            "カードウィンドウ：傾き", ["正面", "弱", "強", "平置き"],
            "フォント", "オリジナル",
            "フィルター：", ["レリックとポーション", "パワーと敵の意図", "キャラクター", "イベントと部屋", "マップのアイコン", "マップのボス", "その他のアイコン"], ["オフ", "オン"]),
        "kor" => MakeRows(
            "카드 스타일", ["테두리만", "단색 필터", "원본"],
            "카드 창: 크기", "카드 창: 텍스트", ["표시", "숨김"],
            "카드 창: 캐릭터 가림", "가리지 않음",
            "카드 창: 기울기", ["정면", "약하게", "강하게", "눕힘"],
            "글꼴", "원본",
            "필터: ", ["유물과 포션", "파워와 의도", "캐릭터", "이벤트와 방", "지도 아이콘", "지도 보스", "기타 아이콘"], ["끄기", "켜기"]),
        "deu" => MakeRows(
            "Kartenstil", ["Nur Rahmen", "Einfarbig", "Original"],
            "Kartenfenster: Größe", "Kartenfenster: Text", ["Anzeigen", "Verbergen"],
            "Kartenfenster: Verdeckt Figur", "Gar nicht",
            "Kartenfenster: Neigung", ["Aufrecht", "Leicht", "Stark", "Liegend"],
            "Schriftart", "Original",
            "Filter: ", ["Relikte und Tränke", "Kräfte und Absichten", "Charaktere", "Ereignisse und Räume", "Kartensymbole", "Bosse auf der Karte", "Andere Symbole"], ["Aus", "An"]),
        "fra" => MakeRows(
            "Style des cartes", ["Cadre seul", "Monochrome", "Original"],
            "Fenêtre de carte : taille", "Fenêtre de carte : texte", ["Affiché", "Masqué"],
            "Fenêtre de carte : couvre le personnage", "Jamais",
            "Fenêtre de carte : inclinaison", ["De face", "Légère", "Forte", "À plat"],
            "Police", "Originale",
            "Filtre : ", ["reliques et potions", "pouvoirs et intentions", "personnages", "événements et salles", "icônes de la carte", "boss sur la carte", "autres icônes"], ["Désactivé", "Activé"]),
        "ita" => MakeRows(
            "Stile delle carte", ["Solo cornice", "Monocolore", "Originale"],
            "Finestra della carta: dimensione", "Finestra della carta: testo", ["Mostrato", "Nascosto"],
            "Finestra della carta: copre il personaggio", "Mai",
            "Finestra della carta: inclinazione", ["Frontale", "Leggera", "Forte", "Sul tavolo"],
            "Carattere", "Originale",
            "Filtro: ", ["reliquie e pozioni", "poteri e intenti", "personaggi", "eventi e stanze", "icone della mappa", "boss sulla mappa", "altre icone"], ["Disattivo", "Attivo"]),
        "spa" => MakeRows(
            "Estilo de las cartas", ["Solo marco", "Monocromo", "Original"],
            "Ventana de carta: tamaño", "Ventana de carta: texto", ["Visible", "Oculto"],
            "Ventana de carta: tapa al personaje", "Nada",
            "Ventana de carta: inclinación", ["De frente", "Leve", "Fuerte", "En la mesa"],
            "Tipografía", "Original",
            "Filtro: ", ["reliquias y pociones", "poderes e intenciones", "personajes", "eventos y salas", "iconos del mapa", "jefes en el mapa", "otros iconos"], ["No", "Sí"]),
        "esp" => MakeRows(
            "Estilo de las cartas", ["Solo marco", "Monocromo", "Original"],
            "Ventana de carta: tamaño", "Ventana de carta: texto", ["Visible", "Oculto"],
            "Ventana de carta: tapa al personaje", "Nada",
            "Ventana de carta: inclinación", ["De frente", "Leve", "Fuerte", "En la mesa"],
            "Tipografía", "Original",
            "Filtro: ", ["reliquias y pociones", "poderes e intenciones", "personajes", "eventos y salas", "iconos del mapa", "jefes en el mapa", "otros iconos"], ["No", "Sí"]),
        "ptb" => MakeRows(
            "Estilo das Cartas", ["Só Moldura", "Uma Cor", "Original"],
            "Janela da Carta: Tamanho", "Janela da Carta: Texto", ["Exibir", "Ocultar"],
            "Janela da Carta: Cobre o Personagem", "Nada",
            "Janela da Carta: Inclinação", ["De Frente", "Leve", "Forte", "Na Mesa"],
            "Fonte", "Original",
            "Filtro: ", ["Relíquias e Poções", "Poderes e Intenções", "Personagens", "Eventos e Salas", "Ícones do Mapa", "Chefes no Mapa", "Outros Ícones"], ["Desligado", "Ligado"]),
        "pol" => MakeRows(
            "Styl kart", ["Tylko ramka", "Jednobarwny", "Oryginalny"],
            "Okno karty: rozmiar", "Okno karty: tekst", ["Widoczny", "Ukryty"],
            "Okno karty: zasłanianie postaci", "Brak",
            "Okno karty: nachylenie", ["Na wprost", "Lekkie", "Mocne", "Na stole"],
            "Czcionka", "Oryginalna",
            "Filtr: ", ["relikty i mikstury", "moce i zamiary", "postacie", "wydarzenia i pokoje", "ikony mapy", "bossowie na mapie", "inne ikony"], ["Wył.", "Wł."]),
        "rus" => MakeRows(
            "Стиль карт", ["Рамка", "Один цвет", "Оригинал"],
            "Окно карты: размер", "Окно карты: текст", ["Показан", "Скрыт"],
            "Окно карты: закрывает персонажа", "Нет",
            "Окно карты: наклон", ["Прямо", "Слабый", "Сильный", "На столе"],
            "Шрифт", "Оригинал",
            "Фильтр: ", ["реликвии и зелья", "эффекты и намерения", "персонажи", "события и комнаты", "значки карты", "боссы на карте", "другие значки"], ["Выкл.", "Вкл."]),
        "tur" => MakeRows(
            "Kart Stili", ["Çerçeve", "Tek Renk", "Orijinal"],
            "Kart Penceresi: Boyut", "Kart Penceresi: Metin", ["Göster", "Gizle"],
            "Kart Penceresi: Karakteri Kapatma", "Yok",
            "Kart Penceresi: Eğim", ["Dik", "Hafif", "Fazla", "Masada"],
            "Yazı Tipi", "Orijinal",
            "Filtre: ", ["Yadigarlar ve İksirler", "Güçler ve Niyetler", "Karakterler", "Olaylar ve Odalar", "Harita Simgeleri", "Haritadaki Bosslar", "Diğer Simgeler"], ["Kapalı", "Açık"]),
        "tha" => MakeRows(
            "รูปแบบการ์ด", ["เฉพาะกรอบ", "สีเดียว", "ต้นฉบับ"],
            "หน้าต่างการ์ด: ขนาด", "หน้าต่างการ์ด: ข้อความ", ["แสดง", "ซ่อน"],
            "หน้าต่างการ์ด: การบังตัวละคร", "ไม่บัง",
            "หน้าต่างการ์ด: ความเอียง", ["ตั้งตรง", "เล็กน้อย", "มาก", "ราบกับโต๊ะ"],
            "ฟอนต์", "ต้นฉบับ",
            "ฟิลเตอร์: ", ["เรลิกและโพชั่น", "พลังและเจตนา", "ตัวละคร", "เหตุการณ์และห้อง", "ไอคอนแผนที่", "บอสบนแผนที่", "ไอคอนอื่น"], ["ปิด", "เปิด"]),
        "ind" => MakeRows(
            "Gaya Kartu", ["Bingkai", "Satu Warna", "Asli"],
            "Jendela Kartu: Ukuran", "Jendela Kartu: Teks", ["Tampilkan", "Sembunyi"],
            "Jendela Kartu: Menutupi Karakter", "Tidak",
            "Jendela Kartu: Kemiringan", ["Tegak", "Sedikit", "Banyak", "Di Meja"],
            "Font", "Asli",
            "Filter: ", ["Relik dan Ramuan", "Kekuatan dan Niat", "Karakter", "Peristiwa dan Ruangan", "Ikon Peta", "Bos di Peta", "Ikon Lain"], ["Nonaktif", "Aktif"]),
        _ => MakeRows(
            "Card Style", ["Frame Only", "Single Color", "Vanilla"],
            "Card Window: Size", "Card Window: Text", ["Shown", "Hidden"],
            "Card Window: Covers Creature", "Nothing",
            "Card Window: Tilt", ["Upright", "Slight", "Strong", "On the Table"],
            "Font", "Vanilla",
            "Filter: ", ["Relics and Potions", "Powers and Intents", "Characters", "Events and Rooms", "Map Icons", "Map Bosses", "Other Icons"], ["Off", "On"]),
    };

    /// <summary>
    /// The options are in the order of the values that they set, and the filters in that of <see cref="PictureKind"/>.
    /// </summary>
    private static Row[] MakeRows(
        string style, string[] styles,
        string size, string text, string[] texts,
        string cover, string nothing,
        string tilt, string[] tilts,
        string font, string vanilla,
        string filter, string[] pictures, string[] states) =>
    [
        new Row(style, styles, () => (int)CardStyles.Current, index => CardStyles.Set((CardStyle)index)),
        new Row(size, ["60%", "70%", "80%", "90%", "100%", "110%", "120%"], WindowStyle.Size),
        new Row(text, texts, WindowStyle.Text),
        new Row(cover, [nothing, "20%", "35%", "50%", "65%"], WindowStyle.Cover),
        new Row(tilt, tilts, WindowStyle.Lean),
        new Row(font, [ModName, vanilla], () => Lettering.Index, Lettering.Set),
        .. Filters.Kinds.Zip(pictures, (kind, picture) =>
            new Row(filter + picture, states, () => Filters.IndexOf(kind), index => Filters.Set(kind, index))),
    ];
}
