using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Events;

namespace CsUi;

/// <summary>
/// The Ancients keep their painting, which the player looks up at from the table: <see cref="LookingUp"/>. What is said
/// lies in front of it on strips of paper, with the speaker as an aspect that is clipped to the side that the words come
/// from.
/// </summary>
[HarmonyPatch]
internal static class AncientPage
{
    private const float TileSize = 60f;
    private const float TileOverlap = 26f;
    private const float TileTilt = 4f;
    private const float IconShare = 0.78f;
    private const int NearTile = 44;
    private const int FarFromTile = 26;

    private const int Separation = 10;

    // The pill around the button that continues the dialogue.
    private const float PillPadding = 26f;
    private const float PillHeight = 58f;

    private const float NameOffset = -58f;

    // The name ends up in the upper left corner of the screen. The base of the player is in the lower one.
    private const float NameTop = 14f;
    private const float NameSpace = 8f;
    // Vanilla leaves half of it.
    private const float NameAlpha = 1.8f;

    private static readonly Color NameColor = new("f6f0de");
    private static readonly Color EpithetColor = new("9fdfe2");
    private static readonly StringName Pill = "pill";

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NAncientEventLayout), nameof(NAncientEventLayout._Ready))]
    private static void BeforeReady(NAncientEventLayout __instance)
    {
        LookingUp.Lay(__instance, __instance.GetChildCount());
        __instance.GetNode<Control>("%DialogueContainer").AddThemeConstantOverride("separation", Separation / 2);
        __instance.GetNode<Control>("%OptionsContainer").AddThemeConstantOverride("separation", Separation);

        Control container = __instance.GetNode<Control>("%FakeNextButtonContainer");
        HBoxContainer button = container.GetNode<HBoxContainer>("FakeNextButton");
        Label label = button.GetNode<Label>("Label");
        Paper.PrintTitle(label, Skin.Ink);
        label.Modulate = Colors.White;
        Control arrow = button.GetNode<Control>("Control/Arrow");
        arrow.Modulate = Skin.Ink;

        TextureRect pill = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        container.AddChild(pill);
        container.MoveChild(pill, 0);
        PaperButton.Print(pill, new Rect2(Vector2.Zero, Vector2.One));
        button.SortChildren += () =>
        {
            Control holder = button.GetNode<Control>("Control");
            float left = label.Visible ? label.Position.X : holder.Position.X;
            float right = holder.Position.X + holder.Size.X;
            pill.Position = button.Position + new Vector2(left - PillPadding, (button.Size.Y - PillHeight) / 2f);
            pill.Size = new Vector2(right - left + PillPadding * 1.5f, PillHeight);
            ((ShaderMaterial)pill.Material).SetShaderParameter(Pill, new Vector4(0f, 0f, pill.Size.X, pill.Size.Y));
        };
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NAncientDialogueLine), nameof(NAncientDialogueLine._Ready))]
    private static void AfterLineReady(
        NAncientDialogueLine __instance, AncientDialogueLine ____line, AncientEventModel ____ancient,
        CharacterModel ____character, Control ____iconNode)
    {
        bool isAncient = ____line.Speaker == AncientDialogueSpeaker.Ancient;
        MarginContainer strip = __instance.GetNode<MarginContainer>("%DialogueContainer");
        strip.GetNode<CanvasItem>("HBoxContainer").Visible = false;
        ColorRect paper = Paper.Make();
        strip.AddChild(paper);
        strip.MoveChild(paper, 0);

        Paper.PrintText(__instance.GetNode<RichTextLabel>("%Text"));
        MarginContainer text = __instance.GetNode<MarginContainer>("%TextContainer");
        // In languages that are read from right to left, the whole row is mirrored.
        bool isTileLeft = isAncient != __instance.IsLayoutRtl();
        text.AddThemeConstantOverride("margin_left", isTileLeft ? NearTile : FarFromTile);
        text.AddThemeConstantOverride("margin_right", isTileLeft ? FarFromTile : NearTile);
        text.AddThemeConstantOverride("margin_top", 14);
        text.AddThemeConstantOverride("margin_bottom", 16);

        // The tile lies on the edge of the strip. A z index would lift it above other screens.
        strip.ShowBehindParent = true;
        __instance.AddThemeConstantOverride("separation", -(int)TileOverlap);
        ____iconNode.CustomMinimumSize = Vector2.One * TileSize;
        ____iconNode.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        TextureRect icon = ____iconNode.GetNode<TextureRect>("Icon");
        Color color = Skin.Flat(isAncient ? ____ancient.DialogueColor : ____character.DialogueColor);
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.PivotOffset = tile.Size / 2f;
        tile.RotationDegrees = isTileLeft ? -TileTilt : TileTilt;
        ____iconNode.AddChild(tile);
        icon.GetNode<CanvasItem>("Outline").Visible = false;
        icon.Reparent(tile, keepGlobalTransform: false);
        icon.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        icon.Size = tile.Size * IconShare;
        icon.Position = tile.Size * (1f - IconShare) / 2f;
        // Faces are hard to recognize in one color.
        ((ShaderMaterial)tile.Material).SetShaderParameter("flat_color", color);
        ColorRect clip = Paper.MakeClip(new Vector2(isTileLeft ? TileSize - 24f : 2f, -14f));
        ____iconNode.AddChild(clip);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NAncientNameBanner), nameof(NAncientNameBanner._Ready))]
    private static void BeforeBannerReady(NAncientNameBanner __instance)
    {
        RichTextLabel name = __instance.GetNode<RichTextLabel>("%Title");
        name.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        name.AddThemeColorOverride("default_color", NameColor);
        // Fallback fonts for other scripts are taller and would touch the epithet.
        name.OffsetTop = NameOffset;
        name.OffsetBottom = NameOffset;
        name.AddThemeColorOverride("font_outline_color", Skin.Ink);
        Label epithet = __instance.GetNode<Label>("%Epithet");
        epithet.AddThemeColorOverride("font_color", EpithetColor);
        epithet.AddThemeColorOverride("font_outline_color", Skin.Ink);

        // Vanilla prints it smaller in the lower left corner after a while, which changes the theme of both labels.
        void MoveUp()
        {
            if (!__instance.IsInsideTree() || name.HorizontalAlignment != HorizontalAlignment.Left
                || epithet.HorizontalAlignment != HorizontalAlignment.Left)
            {
                return;
            }
            name.VerticalAlignment = VerticalAlignment.Top;
            epithet.VerticalAlignment = VerticalAlignment.Top;
            float height = name.GetThemeFont("normal_font").GetHeight(name.GetThemeFontSize("normal_font_size")) - NameSpace;
            name.Position = new Vector2(0f, -height);
            __instance.Position = __instance.Position with { Y = LookingUp.Lift + NameTop + height - epithet.Position.Y };
            name.SelfModulate = epithet.SelfModulate = new Color(1f, 1f, 1f, NameAlpha);
            KeepOutline(name);
            KeepOutline(epithet);
        }
        name.ThemeChanged += MoveUp;
        epithet.ThemeChanged += MoveUp;
    }

    private static void KeepOutline(Control label)
    {
        // Tells about a new theme again.
        if (label.GetThemeColor("font_outline_color") != Skin.Ink)
        {
            label.AddThemeColorOverride("font_outline_color", Skin.Ink);
        }
    }
}
