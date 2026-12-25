using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The top bar as the status bar of Cultist Simulator: who and where the player is, aspects with numbers in dark grooves,
/// and pills of paper. It is as tall as in vanilla, and other parts of the mod take things off it during a fight.
/// </summary>
[HarmonyPatch]
internal static class StatusBar
{
    private const float TileSize = 46f;
    private const float PortraitSize = 62f;
    private const float IconScale = 0.7f;

    private static readonly Color NumberColor = new("f3efe2");
    private static readonly Color SubtitleColor = new("88a09f");
    private static readonly Color GoldColor = new("e3bd1e");
    private static readonly Color FloorColor = new("3fbfa6");
    private static readonly Color BossColor = new("f08aa0");

    private static readonly Vector2 PillSize = new(70f, 48f);
    private static readonly StringName FlatColor = "flat_color";

    private static readonly Shader SlotShader = Skin.LoadShader("bar_slot");
    private static readonly Shader ButtonIconShader = Skin.LoadShader("bar_icon");
    private static readonly ShaderMaterial RelicSlot = MakeSlot(30f, 31f, isOutline: true);
    private static readonly ShaderMaterial PotionSlot = MakeSlot(26f, 25f, isOutline: false);
    private static readonly StyleBoxFlat Groove = MakeGroove(new Color(0f, 0f, 0f, 0.5f), Colors.Transparent);
    private static readonly StyleBoxFlat Tray = MakeGroove(new Color(0f, 0.01f, 0.015f, 0.45f), new Color("1d3d40"));
    private static readonly StyleBoxFlat FullTray = MakeGroove(new Color(0.6f, 0.15f, 0.13f, 0.5f), new Color("f2606a"));

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTopBar), nameof(NTopBar._Ready))]
    private static void BeforeReady(NTopBar __instance)
    {
        // It is much wider than what is in it, and would take clicks from what lies below.
        __instance.GetNode<Control>("LeftAlignedStuff").MouseFilter = Control.MouseFilterEnum.Ignore;
        // So do the ones around the potions, which lie elsewhere on the table.
        Control potions = __instance.GetNode<Control>("%PotionContainer");
        foreach (Control part in new[] { potions.GetParent<Control>(), potions, potions.GetNode<Control>("MarginContainer"), potions.GetNode<Control>("MarginContainer/PotionHolders") })
        {
            part.MouseFilter = Control.MouseFilterEnum.Ignore;
        }
        TextureRect background = __instance.GetNode<TextureRect>("%BgImage");
        background.Texture = Skin.BlankSlab;
        background.StretchMode = TextureRect.StretchModeEnum.Scale;
        background.Material = new ShaderMaterial { Shader = Skin.LoadShader("status_bar") };

        Control portrait = __instance.GetNode<Control>("%TopBarPortraitTip");
        portrait.GetNode<CanvasItem>("Bg").SelfModulate = Colors.Transparent;
        AddTile(portrait, PortraitSize);
        portrait.MoveChild(portrait.GetNode("CsUiAspect"), 0);

        PrintNumber(__instance.GetNode<Label>("%HpLabel"));
        PrintNumber(__instance.GetNode<Label>("%GoldLabel"));
        PrintNumber(__instance.GetNode<Label>("%FloorNumLabel"));
        LicensedArt.CoverWithHealth(__instance.GetNode<TextureRect>("%TopBarHp/HpIcon"), TileSize);
        PutOnTile(__instance.GetNode<TextureRect>("%TopBarGold/GoldIcon"), GoldColor, Aspects.Pattern.Rays);
        PutOnTile(__instance.GetNode<TextureRect>("%FloorIcon/FloorIconPositioner/FloorInfoIcon"), FloorColor, Aspects.Pattern.Plain);

        Label popup = __instance.GetNode<Label>("%GoldPopup");
        PrintLight(popup, GoldColor);
        popup.AddThemeColorOverride("font_outline_color", Skin.Ink);
        popup.AddThemeConstantOverride("outline_size", 10);

        LayTray(__instance.GetNode<NinePatchRect>("%PotionContainer/PotionBg"), Tray);
        LayTray(__instance.GetNode<NinePatchRect>("%PotionContainer/PotionErrorBg"), FullTray);
        PrintTimer(__instance.GetNode("%TimerContainer"));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
    private static void AfterInitialize(NTopBar __instance, IRunState runState)
    {
        MegaCrit.Sts2.Core.Entities.Players.Player player = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(runState)!;
        PrintTile(
            __instance.PortraitTip.GetNode<ColorRect>("CsUiAspect"),
            Skin.Flat(player.Character.NameColor).Darkened(0.35f),
            Aspects.Pattern.Circle);
        // Modifiers and the map of the shortest game mode need the space.
        if (runState.Modifiers.Count > 0 || !__instance.Map.Visible)
        {
            return;
        }
        VBoxContainer who = new()
        {
            Name = "CsUiWho",
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(0f, 74f),
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
        };
        who.AddThemeConstantOverride("separation", -4);
        Font font = __instance.GetNode<Label>("%HpLabel").GetThemeFont("font");
        who.AddChild(MakeLine("Name", player.Character.Title.GetFormattedText(), font, 25, NumberColor));
        who.AddChild(MakeLine("Act", runState.Act.Title.GetFormattedText(), font, 18, SubtitleColor));
        __instance.LeftContainer.AddChild(who);
        __instance.LeftContainer.MoveChild(who, 1);
    }

    private static Label MakeLine(string name, string text, Font font, int size, Color color)
    {
        Label line = new() { Name = name, Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeFontOverride("font", font);
        PrintLight(line, color);
        line.AddThemeFontSizeOverride("font_size", size);
        return line;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarBossIcon), nameof(NTopBarBossIcon.RefreshBossIcon))]
    private static void AfterBossIcon(
        NTopBarBossIcon __instance,
        IRunState ____runState,
        TextureRect ____bossIcon,
        TextureRect? ____secondBossIcon)
    {
        PrintRoom(____bossIcon, Aspects.Pattern.Rays, BossColor);
        if (____secondBossIcon != null)
        {
            // Two tiles lie next to each other.
            bool isShown = ____secondBossIcon.Visible;
            ____secondBossIcon.Position = new Vector2(TileSize + 4f, (____bossIcon.Size.Y - ____secondBossIcon.Size.Y) / 2f);
            PrintRoom(____secondBossIcon, Aspects.Pattern.Rays, BossColor);
            __instance.AddThemeConstantOverride("margin_right", isShown ? (int)TileSize + 8 : 4);
        }
        // The name of the act changes together with its boss.
        if (__instance.GetNodeOrNull<Label>("../../CsUiWho/Act") is { } act)
        {
            act.Text = ____runState.Act.Title.GetFormattedText();
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarRoomIcon), "UpdateIcon")]
    private static void AfterRoomIcon(TextureRect ____roomIcon) => PrintRoom(____roomIcon, Aspects.Pattern.Circle, MainColor.Neutral);

    /// <summary>Icons without a color of their own are printed on the plain one.</summary>
    private static void PrintRoom(TextureRect icon, Aspects.Pattern pattern, Color plain)
    {
        icon.GetNode<CanvasItem>("Outline").SelfModulate = Colors.Transparent;
        if (icon.Texture == null)
        {
            return;
        }
        if (icon.GetNodeOrNull("CsUiAspect") == null)
        {
            PutOnTile(icon, plain, pattern);
        }
        Color color = ColorOf(icon.Texture);
        Aspects.Print(icon.GetNode<ColorRect>("CsUiAspect"), icon, color == MainColor.Neutral ? plain : color, pattern);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarModifier), nameof(NTopBarModifier._Ready))]
    private static void AfterModifier(TextureRect ____icon) =>
        PutOnTile(____icon, ColorOf(____icon.Texture), Aspects.Pattern.Plain);

    // Reading a whole atlas back is too slow.
    private static Color ColorOf(Texture2D icon) => icon is AtlasTexture ? MainColor.Neutral : MainColor.Of(icon);

    /// <summary>Prints an icon on a tile in its middle, wherever the layout puts it.</summary>
    private static void PutOnTile(TextureRect icon, Color color, Aspects.Pattern pattern)
    {
        ColorRect tile = AddTile(icon, TileSize);
        tile.ShowBehindParent = true;
        PrintIcon(icon, IconScale);
        Aspects.Print(tile, icon, color, pattern);
    }

    private static void PrintTile(ColorRect tile, Color color, Aspects.Pattern pattern)
    {
        ShaderMaterial material = (ShaderMaterial)tile.Material;
        material.SetShaderParameter(FlatColor, color);
        material.SetShaderParameter("pattern", (int)pattern);
    }

    private static ColorRect AddTile(Control parent, float size)
    {
        ColorRect tile = Aspects.MakeTile(size);
        parent.AddChild(tile);
        PutInMiddle(tile, Vector2.One * size);
        return tile;
    }

    private static void PutInMiddle(Control part, Vector2 size)
    {
        part.SetAnchorsPreset(Control.LayoutPreset.Center);
        part.OffsetLeft = -size.X / 2f;
        part.OffsetTop = -size.Y / 2f;
        part.OffsetRight = size.X / 2f;
        part.OffsetBottom = size.Y / 2f;
    }

    private static void PrintIcon(TextureRect icon, float scale, Shader? shader = null)
    {
        ShaderMaterial print = new() { Shader = shader ?? Skin.IconPrint };
        print.SetShaderParameter("inset", scale);
        icon.Material = print;
        void FindMiddle() => print.SetShaderParameter("middle", icon.Size / 2f);
        FindMiddle();
        icon.Resized += FindMiddle;
    }

    /// <summary>A number in a groove that starts at the tile before it.</summary>
    private static void PrintNumber(Label number)
    {
        PrintLight(number, NumberColor);
        AddPanel(number, Groove, new Vector4(-10f, 22f, 8f, -23f));
    }

    private static void PrintLight(Label label, Color color)
    {
        label.ApplyLocaleFontSubstitution(FontType.Bold, "font");
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        label.AddThemeConstantOverride("outline_size", 0);
    }

    private static void PrintTimer(Node timer)
    {
        TextureRect icon = timer.GetNode<TextureRect>("TimerIcon");
        LicensedArt.Time.Cover(icon, TileSize);
        Label label = timer.GetNode<Label>("TimerLabel");
        PrintLight(label, NumberColor);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        AddPanel(label, Skin.Plate, new Vector4(2f, 21f, -6f, -22f));
    }

    private static void LayTray(NinePatchRect background, StyleBoxFlat style)
    {
        background.SelfModulate = Colors.Transparent;
        AddPanel(background, style, new Vector4(0f, 2f, 0f, -2f));
    }

    private static void AddPanel(Control parent, StyleBoxFlat style, Vector4 offsets)
    {
        Panel panel = new() { Name = "CsUiPanel", ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(panel);
        panel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        panel.OffsetLeft = offsets.X;
        panel.OffsetTop = offsets.Y;
        panel.OffsetRight = offsets.Z;
        panel.OffsetBottom = offsets.W;
    }

    private static StyleBoxFlat MakeGroove(Color fill, Color border)
    {
        StyleBoxFlat groove = new() { BgColor = fill, BorderColor = border };
        groove.SetCornerRadiusAll(7);
        groove.SetBorderWidthAll(border.A > 0f ? 2 : 0);
        return groove;
    }

    private static ShaderMaterial MakeSlot(float middle, float halfSize, bool isOutline)
    {
        ShaderMaterial slot = new() { Shader = SlotShader };
        slot.SetShaderParameter("middle", Vector2.One * middle);
        slot.SetShaderParameter("half_size", halfSize);
        slot.SetShaderParameter("is_outline", isOutline ? 1f : 0f);
        return slot;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPotionHolder), nameof(NPotionHolder._Ready))]
    private static void BeforePotionHolder(NPotionHolder __instance)
    {
        TextureRect empty = __instance.GetNode<TextureRect>("%EmptyIcon");
        empty.Texture = Skin.BlankSquare;
        empty.Material = PotionSlot;
    }

    /// <summary>Relics on the bar lie in dark slots, like the things on the desk in BOOK OF HOURS.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicInventoryHolder), nameof(NRelicInventoryHolder._Ready))]
    private static void AfterRelicHolder(NRelicInventoryHolder __instance) => __instance.Relic.Outline.Material = RelicSlot;

    /// <summary>The name of the player moved the gold, but vanilla has a fixed place for what is added to it.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTopBarGold), "UpdateGoldAnim")]
    private static void BeforeGoldChange(NTopBarGold __instance, bool ____alreadyRunning, MegaLabel ____goldLabel, MegaLabel ____goldPopupLabel)
    {
        if (!____alreadyRunning && __instance.Visible)
        {
            float right = ____goldLabel.GlobalPosition.X + ____goldLabel.Size.X;
            ____goldPopupLabel.GlobalPosition = ____goldPopupLabel.GlobalPosition with { X = right - ____goldPopupLabel.Size.X };
        }
    }

    // The buttons.

    private static readonly Func<NTopBarButton, bool> IsScreenOpen =
        AccessTools.MethodDelegate<Func<NTopBarButton, bool>>(AccessTools.PropertyGetter(typeof(NTopBarButton), "IsScreenOpen"));

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTopBarButton), nameof(NTopBarButton._Ready))]
    private static void BeforeButton(NTopBarButton __instance) => PrintButton(__instance);

    // Buttons with their own _Ready use this instead.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTopBarButton), "InitTopBarButton")]
    private static void BeforeSpecialButton(NTopBarButton __instance) => PrintButton(__instance);

    private static void PrintButton(NTopBarButton button)
    {
        if (button.GetNode("Control/Icon") is not TextureRect icon)
        {
            return;
        }
        PrintIcon(icon, 0.62f, ButtonIconShader);
        ((ShaderMaterial)icon.Material).SetShaderParameter(FlatColor, button switch
        {
            NTopBarMapButton => new Color("dfa93e"),
            NTopBarDeckButton => new Color("f2606a"),
            _ => new Color("4d8f97"),
        });

        // The pill lies still while vanilla turns the icon.
        TextureRect pill = new() { Name = "CsUiPill", MouseFilter = Control.MouseFilterEnum.Ignore };
        PaperButton.Print(pill, new Rect2(Vector2.Zero, PillSize));
        Control holder = button.GetNode<Control>("Control");
        holder.AddChild(pill);
        holder.MoveChild(pill, 0);
        PutInMiddle(pill, PillSize);

        if (button is NTopBarDeckButton)
        {
            // Leaves room for the number.
            icon.Position += new Vector2(-9f, 0f);
            PrintCount(button.GetNode<MegaLabel>("DeckCardCount"));
        }
    }

    private static void PrintCount(MegaLabel count)
    {
        PrintLight(count, NumberColor);
        count.MinFontSize = 14;
        count.MaxFontSize = 19;
        count.OffsetLeft = -39f;
        count.OffsetTop = -34f;
        count.OffsetRight = -1f;
        count.OffsetBottom = -6f;
        count.HorizontalAlignment = HorizontalAlignment.Center;
        count.VerticalAlignment = VerticalAlignment.Center;
        AddPanel(count, Skin.Plate, new Vector4(0f, 3f, 0f, -2f));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarButton), "OnFocus")]
    private static void AfterFocus(NTopBarButton __instance) => Light(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarButton), "OnUnfocus")]
    private static void AfterUnfocus(NTopBarButton __instance) => Light(__instance, false);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarButton), "UpdateScreenOpen")]
    private static void AfterScreenChange(NTopBarButton __instance) => Light(__instance, false);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarMapButton), nameof(NTopBarMapButton.StartOscillation))]
    private static void AfterMapOpens(NTopBarMapButton __instance) => Light(__instance, false);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBarMapButton), nameof(NTopBarMapButton.StopOscillation))]
    private static void AfterMapCloses(NTopBarMapButton __instance) => Light(__instance, false);

    /// <summary>The button of an open screen stays cyan, like the speed that the clock runs at.</summary>
    private static void Light(NTopBarButton button, bool isPointedAt)
    {
        if (button.GetNodeOrNull<TextureRect>("Control/CsUiPill") is not { } pill)
        {
            return;
        }
        bool isOpen = IsScreenOpen(button) || (button is NTopBarMapButton && NMapScreen.Instance is { IsOpen: true });
        ((ShaderMaterial)pill.Material).SetShaderParameter("v", isOpen ? 1.4f : isPointedAt ? 1.25f : 1f);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBlitzTopBarMapPoint), nameof(NBlitzTopBarMapPoint._Ready))]
    private static void AfterBlitzPoint(NBlitzTopBarMapPoint __instance, TextureRect ____icon, TextureRect ____outline)
    {
        ____outline.Visible = false;
        MapEmblems.PrintOnBar(____icon, __instance.Point.PointType);
    }
}
