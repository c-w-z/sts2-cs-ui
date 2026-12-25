using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Events.Custom.CrystalSphere;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The crystal sphere stays a painting, which the player looks up at from the table: <see cref="LookingUp"/>. What belongs
/// to the player is paper in front of it: the instructions are a sheet, the two kinds of divination are strips with an
/// aspect, and the fortune teller speaks on a slip.
/// </summary>
[HarmonyPatch]
internal static class CrystalSphere
{
    private const float ButtonHeight = 80f;
    private const float TileSize = 66f;
    private const float TileTilt = -4f;
    private const float IconShare = 0.74f;
    private const float PlatePadding = 22f;

    // Vanilla puts the button that skips the rewards at this part of the height of the screen. The column ends above its
    // pill, and the count is below it.
    private const float SkipRow = 764f / 1080f;
    private const float SkipTop = 24f;
    private const float SkipBottom = 88f;
    private const float SkipGap = 12f;
    private const float ColumnHeight = 649f;
    private const int ColumnSeparation = 14;
    private const float DescriptionHeight = 360f;
    private const float CountHeight = 41f;
    private const float PlateRise = 8f;

    // Vanilla grows the bubble to this size.
    private const float BubbleScale = 0.75f;
    private static readonly Vector2 SlipSize = new(330f, 150f);

    private static readonly Color DivinationColor = new("a452f2");
    private static readonly Color CountColor = new("9fdfe2");
    private static readonly Color RoomTint = new(0.62f, 0.76f, 0.8f);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCrystalSphereScreen), nameof(NCrystalSphereScreen._Ready))]
    private static void BeforeReady(NCrystalSphereScreen __instance)
    {
        CanvasItem painting = __instance.GetNode<CanvasItem>("%Bg");
        painting.SelfModulate = RoomTint;
        LookingUp.Lay(__instance, painting.GetIndex() + 1);

        Control instructions = __instance.GetNode<Control>("%Instructions");
        instructions.GetNode<CanvasItem>("NinePatchRect").Visible = false;
        ColorRect sheet = Paper.Make();
        instructions.AddChild(sheet);
        instructions.MoveChild(sheet, 0);
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        RichTextLabel title = instructions.GetNode<RichTextLabel>("%InstructionsTitle");
        title.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        title.Material = EventOptions.Text;
        // Becomes ink through the material.
        title.AddThemeColorOverride("default_color", new Color("505050"));
        RichTextLabel description = instructions.GetNode<RichTextLabel>("%InstructionsDescription");
        description.CustomMinimumSize = new Vector2(0f, DescriptionHeight);
        Paper.PrintText(description);

        RichTextLabel count = __instance.GetNode<RichTextLabel>("%DivinationsLeft");
        count.AddThemeColorOverride("default_color", CountColor);
        count.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        count.AutowrapMode = TextServer.AutowrapMode.Off;
        Panel plate = new() { ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", Skin.Plate);
        count.AddChild(plate);
        Control column = __instance.GetNode<Control>("Ui/RightUi");
        column.AddThemeConstantOverride("separation", ColumnSeparation);
        (column.AnchorTop, column.AnchorBottom) = (SkipRow, SkipRow);
        // The button does not move up with the painting.
        column.OffsetBottom = LookingUp.Lift + SkipTop - SkipGap;
        column.OffsetTop = column.OffsetBottom - ColumnHeight;
        (count.AnchorLeft, count.AnchorTop, count.AnchorRight, count.AnchorBottom) = (1f, SkipRow, 1f, SkipRow);
        (count.OffsetLeft, count.OffsetRight) = (column.OffsetLeft + PlatePadding, column.OffsetRight);
        count.OffsetTop = LookingUp.Lift + SkipBottom + SkipGap + PlateRise;
        count.OffsetBottom = count.OffsetTop + CountHeight;
        // The label is as wide as the screen allows, but the plate is only as wide as the text.
        count.Finished += () =>
        {
            plate.Position = new Vector2(-PlatePadding, -PlateRise);
            plate.Size = new Vector2(count.GetContentWidth() + PlatePadding * 2f, count.GetContentHeight() + PlateRise * 2f);
        };
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NDivinationButton), nameof(NDivinationButton._Ready))]
    private static void BeforeButtonReady(NDivinationButton __instance)
    {
        NDivinationButton button = __instance;
        button.CustomMinimumSize = button.CustomMinimumSize with { Y = ButtonHeight };
        TextureRect image = button.GetNode<TextureRect>("%ButtonImage");
        image.CustomMinimumSize = Vector2.Zero;
        image.Texture = Skin.BlankSquare;
        ShaderMaterial strip = new() { Shader = EventOptions.Slip };
        strip.SetShaderParameter("seed", button.GetIndex() + 1);
        strip.SetShaderParameter("rest_v", 0.8f);
        strip.SetShaderParameter("hover_v", 1f);
        // Vanilla reads both before it animates them.
        strip.SetShaderParameter("v", 0.8f);
        strip.SetShaderParameter("s", 0.9f);
        image.Material = strip;
        image.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        TextureRect light = button.GetNode<TextureRect>("%Outline");
        light.Texture = Skin.BlankSquare;
        light.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        light.Modulate = Colors.White;
        light.Material = EventOptions.Light;
        light.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.PivotOffset = tile.Size / 2f;
        tile.RotationDegrees = TileTilt;
        tile.Position = new Vector2(-18f, (ButtonHeight - TileSize) / 2f);
        button.AddChild(tile);
        button.MoveChild(tile, image.GetIndex() + 1);
        TextureRect icon = button.GetNode<TextureRect>("SizeIcon");
        icon.CustomMinimumSize = Vector2.Zero;
        icon.Reparent(tile, keepGlobalTransform: false);
        icon.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        icon.Size = tile.Size * IconShare;
        icon.Position = tile.Size * (1f - IconShare) / 2f;
        icon.Material = new ShaderMaterial { Shader = Skin.IconPrint };
        Aspects.Print(tile, icon, DivinationColor, Aspects.Pattern.Plain);
        tile.AddChild(Paper.MakeClip(new Vector2(TileSize - 28f, -18f)));

        MegaLabel label = button.GetNode<MegaLabel>("%Label");
        Paper.PrintTitle(label, Skin.Ink);
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        label.OffsetLeft = TileSize;
        label.OffsetRight = -22f;
        label.MaxFontSize = 28;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCrystalSphereDialogue), nameof(NCrystalSphereDialogue._Ready))]
    private static void BeforeDialogueReady(NCrystalSphereDialogue __instance)
    {
        RichTextLabel text = __instance.GetNode<RichTextLabel>("%Text");
        text.AddThemeColorOverride("default_color", Colors.White with { B = 0.9f });
        text.Modulate = Colors.White;
        Paper.PrintText(text);

        // The bubble keeps its place in the animation and carries a slip, which is upright although the bubble is not.
        Sprite2D bubble = __instance.GetNode<Sprite2D>("%Bubble");
        bubble.Texture = null;
        bubble.GetNode<CanvasItem>("Shadow").Visible = false;
        ColorRect slip = Paper.Make();
        slip.Size = SlipSize;
        slip.PivotOffset = SlipSize / 2f;
        slip.Position = -SlipSize / 2f;
        slip.Rotation = Mathf.Pi;
        slip.Scale = Vector2.One / BubbleScale;
        bubble.AddChild(slip);
        Control frame = __instance.GetNode<Control>("DialogueBox/MarginContainer");
        bubble.Position = frame.Position + frame.Size / 2f;
    }
}
