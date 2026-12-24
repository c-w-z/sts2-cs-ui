using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.Bestiary;
using MegaCrit.Sts2.Core.Rooms;

namespace CsUi;

/// <summary>
/// The bestiary: the monster is on show on a pedestal in front of a round window. A sheet of notes on the left tells what
/// it does, and the catalogue of all monsters is a window on the right, where a slip of paper marks the open page.
/// </summary>
[HarmonyPatch]
internal static class BestiaryTable
{
    // Where vanilla puts the arrow, measured from the chosen entry.
    private const float VanillaArrowLeft = -42f;
    private const float VanillaArrowTop = 119f;

    private const float ListTop = 8f;
    private const float ListWidth = 432f;
    private const float WindowTop = 58f;
    private const float WindowBottom = 34f;
    private const float WindowLeft = 456f;
    private const float WindowRight = 24f;
    private const float Head = 76f;
    private const float RowWidth = 372f;
    private const float RowHeight = 36f;
    private const float SlipSeed = 6f;
    private const float EmblemWidth = 50f;
    private const float EmblemIcon = 64f;

    private const float NoteWidth = 292f;
    private const float MoveTile = 40f;
    private const float SecondTile = 28f;
    private const float FilterTile = 56f;

    // The pedestal: how far the feet are below its upper edge, and half of its width.
    private const float FeetOnTop = 6f;
    private const float MinHalfWidth = 120f;
    private const float MaxHalfWidth = 300f;
    private const float WidthToHalf = 0.54f;

    private static readonly Shader Stage = Skin.LoadShader("specimen_stage");
    private static readonly StringName StageName = "CsUiStage";
    private static readonly StringName Feet = "feet";
    private static readonly StringName HalfWidth = "half_width";
    private static readonly Color Unseen = new("4d6c74");
    private static readonly Color PointedAt = new("7fe3e0", 0.16f);
    private static readonly Color CatalogueColor = new("a452f2");
    private static readonly Color Locked = new("6d7f93");
    private static readonly StringName State = "state";
    private static readonly StringName LitName = "CsUiLit";

    /// <summary>The entry whose name is printed on the slip.</summary>
    private static NBestiaryEntry? _marked;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NBestiary), nameof(NBestiary._Ready))]
    private static void BeforeScreen(NBestiary __instance)
    {
        ShaderMaterial material = new() { Shader = Stage };
        ColorRect stage = new() { Name = StageName, Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(stage);
        __instance.MoveChild(stage, 0);
        stage.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        stage.Resized += Fit;
        Fit();
        CatalogueWall.Hang(__instance, __instance);

        PrintCatalogue(__instance);
        PrintNotes(__instance.GetNode<Control>("%MoveContainer"), __instance.GetNode<Label>("%MoveHeader"));
        PrintNotes(__instance.GetNode<Control>("%StatsContainer"), __instance.GetNode<Label>("StatsContainer/VBoxContainer/StatsHeader"));
        RichTextLabel stats = __instance.GetNode<RichTextLabel>("%StatisticsFull");
        Paper.PrintText(stats);
        __instance.GetNode<Control>("%MoveList").AddThemeConstantOverride("separation", 2);
        PrintName(__instance);
        PrintQuote(__instance);
        PrintNotice(__instance.GetNode<Control>("%UnderConstruction"));

        void Fit() => material.SetShaderParameter("size", stage.Size);
    }

    private static void PrintCatalogue(NBestiary screen)
    {
        ColorRect window = SettingsWindow.MakeWindow(Head, CatalogueColor, RecordParts.BookGlyph);
        Control sidebar = screen.GetNode<Control>("%Sidebar");
        screen.AddChild(window);
        screen.MoveChild(window, sidebar.GetIndex());
        window.AnchorLeft = 1f;
        window.AnchorRight = 1f;
        window.AnchorBottom = 1f;
        window.OffsetLeft = -WindowLeft - WindowRight;
        window.OffsetRight = -WindowRight;
        window.OffsetTop = WindowTop;
        window.OffsetBottom = -WindowBottom;
        string title = new LocString("main_menu_ui", "COMPENDIUM_BESTIARY.title").GetFormattedText();
        window.AddChild(RecordParts.MakeTitle(title, 34, new Rect2(60f, 6f, WindowLeft - 80f, Head - 12f)));

        sidebar.CustomMinimumSize = Vector2.Zero;
        sidebar.OffsetLeft = -WindowRight - ListWidth;
        sidebar.OffsetRight = -WindowRight;
        sidebar.OffsetTop = WindowTop + Head + 3f;
        sidebar.OffsetBottom = -WindowBottom - 6f;
        sidebar.ClipContents = true;
        Control content = sidebar.GetNode<Control>("Content");
        content.AddThemeConstantOverride("margin_top", (int)ListTop);
        content.AddThemeConstantOverride("margin_bottom", 24);
        Control scrollbar = sidebar.GetNode<Control>("Scrollbar");
        scrollbar.OffsetLeft = -54f;
        scrollbar.OffsetRight = -4f;
        scrollbar.OffsetTop = 26f;
        scrollbar.OffsetBottom = -26f;

        // Vanilla slides the arrow to the chosen entry, and the slip goes with it.
        TextureRect arrow = sidebar.GetNode<TextureRect>("%SelectionArrow");
        arrow.SelfModulate = Colors.Transparent;
        arrow.Modulate = Colors.White with { A = 0f };
        ColorRect slip = Paper.Make();
        // The edge of this seed has no missing bits, which would look like dirt on a slip this low.
        ((ShaderMaterial)slip.Material).SetShaderParameter("seed", SlipSeed);
        arrow.AddChild(slip);
        slip.Position = new Vector2(-VanillaArrowLeft, ListTop - VanillaArrowTop - 1f);
        slip.Size = new Vector2(RowWidth, RowHeight + 2f);
    }

    /// <summary>A sheet behind one of the two lists on the left. Vanilla moves and fades the lists.</summary>
    private static void PrintNotes(Control list, Label header)
    {
        list.CustomMinimumSize = new Vector2(NoteWidth, 0f);
        Control layer = RecordParts.AddLayer(list);
        RecordParts.Spread(layer, Paper.Make(), 28f, 26f, 26f, 26f);
        ColorRect clip = Paper.MakeClip(new Vector2(-6f, -44f));
        layer.AddChild(clip);
        Paper.PrintTitle(header, Skin.Ink);
        header.AddThemeConstantOverride("line_spacing", 0);
        header.CustomMinimumSize = new Vector2(0f, 48f);
        header.VerticalAlignment = VerticalAlignment.Top;
        ColorRect line = Paper.MakeLine(new Rect2(0f, 0f, 0f, 0f));
        header.AddChild(line);
        line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        line.OffsetTop = -8f;
        line.OffsetBottom = -6f;
    }

    private static void PrintName(NBestiary screen)
    {
        RichTextLabel name = screen.GetNode<RichTextLabel>("%MonsterName");
        SettingsWindow.PrintLight(name, SettingsWindow.Title);
        name.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        name.AddThemeColorOverride("font_outline_color", Skin.Ink);
        name.AddThemeConstantOverride("outline_size", 10);
        ColorRect strip = new()
        {
            Material = VerbWindow.MakeTitleStrip(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ShowBehindParent = true,
        };
        name.AddChild(strip);
        strip.SetAnchorsPreset(Control.LayoutPreset.Center);
        strip.OffsetLeft = -330f;
        strip.OffsetRight = 330f;
        strip.OffsetTop = -34f;
        strip.OffsetBottom = 38f;
    }

    /// <summary>What a character says about the monster, on a slip with the character's tile.</summary>
    private static void PrintQuote(NBestiary screen)
    {
        Control bubble = screen.GetNode<Control>("%DialogueContainer");
        screen.GetNode<CanvasItem>("%Bubble").Visible = false;
        screen.GetNode<CanvasItem>("%DialogueTail").Visible = false;
        Control layer = RecordParts.AddLayer(bubble);
        RecordParts.Spread(layer, Paper.Make(), 0f, 0f, 0f, 0f);
        RichTextLabel text = screen.GetNode<RichTextLabel>("%DialogueText");
        Paper.PrintText(text);
        Control margins = screen.GetNode<Control>("%TextContainer");
        margins.AddThemeConstantOverride("margin_left", 26);
        margins.AddThemeConstantOverride("margin_top", 14);
        margins.AddThemeConstantOverride("margin_bottom", 14);

        Control holder = screen.GetNode<Control>("%CharacterIcon");
        holder.CustomMinimumSize = new Vector2(64f, 64f);
        holder.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        ColorRect tile = Aspects.MakeTile(64f);
        holder.AddChild(tile);
        holder.MoveChild(tile, 0);
        TextureRect icon = screen.GetNode<TextureRect>("%Icon");
        icon.GetNode<CanvasItem>("%Outline").Visible = false;
        icon.Material = SmallCard.IconPrint(MainColor.Neutral);
        icon.OffsetLeft = icon.OffsetTop = 7f;
        icon.OffsetRight = icon.OffsetBottom = -7f;
    }

    private static void PrintNotice(Control sign)
    {
        sign.Material = SmallCard.IconPrint(new Color("e2cb1c"));
        RichTextLabel label = sign.GetNode<RichTextLabel>("%Label");
        ColorRect slip = Paper.Make();
        slip.ShowBehindParent = true;
        sign.AddChild(slip);
        sign.MoveChild(slip, 0);
        slip.Position = new Vector2(-10f, -4f);
        slip.Size = new Vector2(label.Position.X + label.GetContentWidth() + 34f, 60f);
        label.AddThemeColorOverride("default_color", Paper.Warning);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryLabelDivider), nameof(NBestiaryLabelDivider._Ready))]
    private static void AfterHeading(MegaRichTextLabel ____nameLabel)
    {
        ____nameLabel.Modulate = Colors.White;
        ____nameLabel.OffsetBottom = -12f;
        ____nameLabel.AddThemeFontSizeOverride("normal_font_size", 28);
        ____nameLabel.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        SettingsWindow.PrintLight(____nameLabel, SettingsWindow.Title);
        Control heading = ____nameLabel.GetParent<Control>();
        heading.AddChild(new ColorRect
        {
            Color = new Color("a88c5c", 0.7f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(0f, 56f),
            Size = new Vector2(RowWidth - 14f, 1.5f),
        });
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryEntry), nameof(NBestiaryEntry._Ready))]
    private static void AfterEntry(NBestiaryEntry __instance, MegaRichTextLabel ____label, Control ____highlight)
    {
        __instance.CustomMinimumSize = new Vector2(RowWidth, RowHeight);
        __instance.AddThemeConstantOverride("separation", 0);
        ____label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        ____label.SelfModulate = __instance.IsDiscovered ? SettingsWindow.Text : Unseen;

        // The whole row lights up instead of the name.
        ____highlight.Visible = false;
        ColorRect lit = new()
        {
            Name = LitName,
            Color = PointedAt,
            Visible = false,
            ShowBehindParent = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = new Vector2(RowWidth, RowHeight),
        };
        Control holder = new() { CustomMinimumSize = new Vector2(EmblemWidth, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(holder);
        __instance.MoveChild(holder, 0);
        holder.AddChild(lit);

        TextureRect icon = new()
        {
            Texture = IconOf(__instance.Entry),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * EmblemIcon,
            Position = new Vector2(24f - EmblemIcon / 2f, (RowHeight - EmblemIcon) / 2f),
        };
        holder.AddChild(icon);
        MapEmblems.PrintOnBar(icon, __instance.Entry.roomType switch
        {
            RoomType.Boss => MapPointType.Boss,
            RoomType.Elite => MapPointType.Elite,
            RoomType.Event => MapPointType.Unknown,
            _ => MapPointType.Monster,
        });
        if (!__instance.IsDiscovered)
        {
            ((ShaderMaterial)icon.GetNode<ColorRect>("CsUiEmblem").Material).SetShaderParameter(State, 0);
        }
    }

    private static Texture2D? IconOf(BestiaryEntry entry)
    {
        string name = entry.roomType switch
        {
            RoomType.Boss or RoomType.Elite => "map_elite",
            RoomType.Event => "map_unknown",
            _ => "map_monster",
        };
        return PreloadManager.Cache.GetTexture2D(ImageHelper.GetImagePath($"atlases/ui_atlas.sprites/map/icons/{name}.tres"));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryEntry), "OnFocus")]
    private static void AfterEntryFocus(NBestiaryEntry __instance, MegaRichTextLabel ____label, Tween? ____tween) =>
        LightEntry(__instance, ____label, ____tween, isLit: true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryEntry), "OnUnfocus")]
    private static void AfterEntryUnfocus(NBestiaryEntry __instance, MegaRichTextLabel ____label, Tween? ____tween) =>
        LightEntry(__instance, ____label, ____tween, isLit: false);

    private static void LightEntry(NBestiaryEntry entry, MegaRichTextLabel label, Tween? tween, bool isLit)
    {
        tween?.Kill();
        label.Scale = Vector2.One;
        label.GetNode<CanvasItem>("%Highlight").Visible = false;
        if (entry.GetChild(0).GetNodeOrNull<CanvasItem>(new NodePath(LitName)) is { } lit)
        {
            lit.Visible = isLit;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiary), "SelectMonster")]
    private static void AfterSelect(
        NBestiary __instance, NBestiaryEntry entry, MegaRichTextLabel ____monsterNameLabel, NBestiaryLayout? ____currentLayout, Control ____moveList,
        Control ____moveContainer)
    {
        if (_marked != null && GodotObject.IsInstanceValid(_marked))
        {
            Mark(_marked, SettingsWindow.Text);
        }
        _marked = entry;
        Mark(entry, Skin.Ink);

        // Vanilla stops the tween that should show the name.
        ____monsterNameLabel.SelfModulate = Colors.White;
        ____monsterNameLabel.Position = ____monsterNameLabel.Position with { Y = 88f };

        List<NCreature> creatures = entry.IsDiscovered && ____currentLayout != null && GodotObject.IsInstanceValid(____currentLayout)
            ? ____currentLayout.GetCreatures().ToList()
            : [];
        MonsterModel? monster = creatures.Count > 0 ? creatures[0].Entity.Monster : null;
        // The layouts of special monsters bring their own ground.
        PlacePedestal(__instance, ____currentLayout is NBestiaryLayoutDefault ? creatures : []);
        foreach (Node child in ____moveList.GetChildren())
        {
            if (child is NBestiaryMoveButton button)
            {
                PrintMove(button, monster);
            }
        }

        // The list keeps the height of the longest one that it had, and the sheet would keep it too.
        ____moveContainer.OffsetTop = ____moveContainer.OffsetBottom = 0f;
    }

    private static void Mark(NBestiaryEntry entry, Color color) => entry.GetNode<CanvasItem>("%Label").SelfModulate = color;

    private static void PlacePedestal(NBestiary screen, List<NCreature> creatures)
    {
        ShaderMaterial stage = (ShaderMaterial)screen.GetNode<CanvasItem>(new NodePath(StageName)).Material;
        if (creatures.Count == 0)
        {
            stage.SetShaderParameter(HalfWidth, 0f);
            return;
        }
        Transform2D toStage = screen.GetGlobalTransform().AffineInverse();
        float left = float.MaxValue;
        float right = float.MinValue;
        float bottom = float.MinValue;
        foreach (NCreature creature in creatures)
        {
            Transform2D place = toStage * creature.GetGlobalTransform();
            float half = creature.Hitbox.Size.X * place.Scale.X / 2f;
            left = Mathf.Min(left, place.Origin.X - half);
            right = Mathf.Max(right, place.Origin.X + half);
            bottom = Mathf.Max(bottom, place.Origin.Y);
        }
        stage.SetShaderParameter(Feet, new Vector2((left + right) / 2f, bottom - FeetOnTop) - screen.Size / 2f);
        stage.SetShaderParameter(HalfWidth, Mathf.Clamp((right - left) * WidthToHalf, MinHalfWidth, MaxHalfWidth));
    }

    /// <summary>A move with the aspects of what the monster intends with it.</summary>
    private static void PrintMove(NBestiaryMoveButton button, MonsterModel? monster)
    {
        Control animator = button.GetNode<Control>("%ButtonAnimator");
        if (animator.HasNode("CsUiLayer"))
        {
            return;
        }
        animator.AddThemeConstantOverride("margin_left", (int)MoveTile + 14);
        Label label = button.GetNode<Label>("%Label");
        Paper.PrintTitle(label, new Color("1b4545"));
        label.AddThemeFontSizeOverride("font_size", 27);

        Control layer = RecordParts.AddLayer(animator);
        ColorRect lit = new()
        {
            Name = LitName,
            Color = new Color("34b0b0", 0.24f),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        RecordParts.Spread(layer, lit, MoveTile + 22f, 0f, 8f, 0f);

        float x = -MoveTile - 14f;
        float size = MoveTile;
        foreach (string aspect in AspectsOf(button.Move, monster))
        {
            string icon = aspect switch
            {
                "debuff_strong" => "intent_debuff",
                "status" => "intent_status_card",
                "attack" => "attack/intent_attack_3",
                _ => "intent_" + aspect,
            };
            (Color color, Aspects.Pattern pattern) = IntentAspects.LooksOf(aspect);
            Texture2D texture = PreloadManager.Cache.GetTexture2D(ImageHelper.GetImagePath($"atlases/intent_atlas.sprites/{icon}.tres"));
            ColorRect tile = RecordParts.MakeAspect(texture, size, color, pattern);
            bool isFirst = size == MoveTile;
            Control home = isFirst ? layer : label;
            home.AddChild(tile);
            tile.SetAnchorsPreset(isFirst ? Control.LayoutPreset.CenterLeft : Control.LayoutPreset.CenterRight);
            tile.OffsetLeft = x;
            tile.OffsetRight = x + size;
            tile.OffsetTop = -size / 2f;
            tile.OffsetBottom = size / 2f;
            x = isFirst ? 12f : x + size + 5f;
            size = SecondTile;
        }
    }

    private static IEnumerable<string> AspectsOf(BestiaryMonsterMove move, MonsterModel? monster)
    {
        if (move.stateId is { } state && monster?.MoveStateMachine is { } machine
            && machine.States.TryGetValue(state, out MonsterState? found) && found is MoveState { Intents.Count: > 0 } known)
        {
            return known.Intents.Select(intent => NameOf(intent.IntentType)).Distinct();
        }
        // The other moves only have a name.
        foreach ((string key, string aspect) in ActionAspects)
        {
            if (move.displayName == new LocString("bestiary", key).GetRawText())
            {
                return [aspect];
            }
        }
        return [move.displayName == new LocString("monsters", "GENERIC.moves.STUNNED.title").GetRawText() ? "stun" : "unknown"];
    }

    private static readonly (string Key, string Aspect)[] ActionAspects =
    [
        ("ACTION_NAME.attack", "attack"),
        ("ACTION_NAME.cast", "buff"),
        ("ACTION_NAME.die", "death_blow"),
        ("ACTION_NAME.hurt", "debuff"),
        ("ACTION_NAME.revive", "heal"),
        ("ACTION_NAME.stun", "stun"),
    ];

    private static string NameOf(IntentType intent) => intent switch
    {
        IntentType.Attack => "attack",
        IntentType.Buff => "buff",
        IntentType.Debuff => "debuff",
        IntentType.DebuffStrong => "debuff_strong",
        IntentType.Defend => "defend",
        IntentType.Escape => "escape",
        IntentType.Heal => "heal",
        IntentType.Summon => "summon",
        IntentType.Sleep => "sleep",
        IntentType.Stun => "stun",
        IntentType.StatusCard => "status",
        IntentType.CardDebuff => "card_debuff",
        IntentType.DeathBlow => "death_blow",
        _ => "unknown",
    };

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryMoveButton), "OnFocus")]
    private static void AfterMoveFocus(Control ____buttonAnimator) => LightMove(____buttonAnimator, isLit: true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryMoveButton), "OnUnfocus")]
    private static void AfterMoveUnfocus(Control ____buttonAnimator) => LightMove(____buttonAnimator, isLit: false);

    private static void LightMove(Control animator, bool isLit)
    {
        if (animator.GetNodeOrNull<CanvasItem>("CsUiLayer/CsUiLit") is { } lit)
        {
            lit.Visible = isLit;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiary), "UpdateDialogueBubbleStyle")]
    private static void AfterQuote(NBestiaryCharacterFilter ____currentFilter, TextureRect ____iconTexture, Control ____characterIcon)
    {
        if (____currentFilter.character is { } character)
        {
            Aspects.Print((CanvasItem)____characterIcon.GetChild(0), ____iconTexture, ColorOf(character), Aspects.Pattern.Rays);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NBestiaryCharacterFilter), nameof(NBestiaryCharacterFilter._Ready))]
    private static void BeforeFilter(NBestiaryCharacterFilter __instance)
    {
        Color color = __instance.character is { } character ? ColorOf(character) : MainColor.Neutral;
        TextureRect image = __instance.GetNode<TextureRect>("%Image");
        image.GetNode<CanvasItem>("%Shadow").Visible = false;
        ShaderMaterial print = SmallCard.IconPrint(color);
        print.SetShaderParameter("inset", 0.8f);
        print.SetShaderParameter("middle", Vector2.One * FilterTile / 2f);
        image.Material = print;
        ColorRect tile = Aspects.MakeTile(FilterTile);
        tile.ShowBehindParent = true;
        image.AddChild(tile);
        Aspects.Print(tile, image, color, Aspects.Pattern.Rays);
    }

    /// <summary>Vanilla dims the filters that are not chosen in the shader that the print replaced.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryCharacterFilter), "OnToggle")]
    private static void AfterToggle(NBestiaryCharacterFilter __instance, TextureRect ____image) => ShadeFilter(__instance, ____image);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryCharacterFilter), "SetLockedState")]
    private static void AfterLocked(NBestiaryCharacterFilter __instance, TextureRect ____image) => ShadeFilter(__instance, ____image);

    private static void ShadeFilter(NBestiaryCharacterFilter filter, TextureRect image)
    {
        if (image.GetNodeOrNull<ColorRect>("CsUiAspect") is not { } tile)
        {
            return;
        }
        Color color = filter.IsLocked ? Locked : filter.character is { } character ? ColorOf(character) : MainColor.Neutral;
        Aspects.Print(tile, image, color, filter.IsSelected ? Aspects.Pattern.Rays : Aspects.Pattern.Plain);
        image.SelfModulate = Colors.White;
        image.Modulate = filter.IsLocked ? new Color(0.5f, 0.55f, 0.6f, 0.75f) : filter.IsSelected ? Colors.White : new Color(0.74f, 0.74f, 0.74f);
    }

    private static Color ColorOf(CharacterModel character) => Skin.Flat(character.CardPool.DeckEntryCardColor);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NBestiaryModeButton), nameof(NBestiaryModeButton._Ready))]
    private static void BeforeMode(NBestiaryModeButton __instance)
    {
        Rect2 pill = new(0f, 0f, 260f, 58f);
        PaperButton.Print(__instance.GetNode<TextureRect>("Image"), pill);
        PaperButton.PrintLabel(__instance.GetNode<Label>("%ModeLabel"), pill.GrowIndividual(-26f, 0f, -26f, 0f));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryModeButton), "OnFocus")]
    private static void AfterModeFocus(NBestiaryModeButton __instance) => LightMode(__instance, 1.35f);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBestiaryModeButton), "OnUnfocus")]
    private static void AfterModeUnfocus(NBestiaryModeButton __instance) => LightMode(__instance, 1f);

    private static void LightMode(NBestiaryModeButton button, float light) =>
        ((ShaderMaterial)button.GetNode<TextureRect>("Image").Material).SetShaderParameter(PaperWidgets.V, light);
}
