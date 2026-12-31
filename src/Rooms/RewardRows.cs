using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The rewards of a fight are the results in the window of a verb. Every reward is a small card on its side. Scrolling
/// and taking them stays vanilla.
/// </summary>
[HarmonyPatch]
internal static class RewardRows
{
    private const float Width = 600f;
    private const float Height = 600f;
    private const float Foot = 50f;
    private const float RowWidth = 500f;
    private const float PrintWidth = 104f;
    private const float IconSize = 66f;

    private static readonly Color FightColor = new("f2606a");
    // Next to the middle of the rows, at their right end, where the text rarely reaches.
    private static readonly Vector2 ClipPlace = new(200f, 24f);
    private static readonly Color LinkedColor = new(0.012f, 0.03f, 0.04f, 0.85f);
    private static readonly Shader Row = Skin.LoadShader("reward_row");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRewardsScreen), nameof(NRewardsScreen._Ready))]
    private static void BeforeScreen(NRewardsScreen __instance)
    {
        Control window = __instance.GetNode<Control>("Rewards");
        window.OffsetLeft = -Width / 2f;
        window.OffsetRight = Width / 2f;
        window.OffsetTop = -Height / 2f;
        window.OffsetBottom = Height / 2f;
        TextureRect background = window.GetNode<TextureRect>("Background");
        background.Texture = null;
        ColorRect panel = VerbWindow.Open(background, foot: Foot);
        VerbWindow.HangTile(panel, ResourceLoader.Load<Texture2D>("res://images/ui/run_history/treasure.png"), FightColor, PictureKind.Icon);

        TextureRect banner = background.GetNode<TextureRect>("Banner");
        banner.Texture = null;
        banner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        Label header = banner.GetNode<Label>("%HeaderLabel");
        VerbWindow.PrintTitle(header);
        header.HorizontalAlignment = HorizontalAlignment.Left;
        header.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        header.Position = new Vector2(64f, 0f);
        header.Size = new Vector2(Width - 90f, VerbWindow.TitleHeight - 8f);

        // Vanilla scrolls the rows between fixed places in this mask. Its height also has to stay.
        TextureRect mask = window.GetNode<TextureRect>("%RewardContainerMask");
        mask.Texture = null;
        mask.ClipChildren = CanvasItem.ClipChildrenMode.Disabled;
        mask.ClipContents = true;
        mask.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        mask.Position = new Vector2(2f, VerbWindow.TitleHeight);
        mask.Size = new Vector2(Width - 4f, Height - VerbWindow.TitleHeight - Foot);
        Control rows = mask.GetNode<Control>("%RewardsContainer");
        rows.Position = new Vector2((mask.Size.X - RowWidth) / 2f, rows.Position.Y);

        Control scrollbar = window.GetNode<Control>("%Scrollbar");
        scrollbar.OffsetTop = VerbWindow.TitleHeight + 30f;
        scrollbar.OffsetBottom = -Foot - 20f;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRewardButton), nameof(NRewardButton._Ready))]
    private static void BeforeRow(NRewardButton __instance)
    {
        // Linked rewards are a little narrower than others.
        __instance.CustomMinimumSize += new Vector2(RowWidth - 402f, 0f);

        TextureRect background = __instance.GetNode<TextureRect>("%Background");
        background.Texture = Skin.BlankSquare;
        ShaderMaterial material = new() { Shader = Row };
        // Vanilla reads this before it sets it.
        material.SetShaderParameter("v", 0.9f);
        background.Material = material;

        Control icon = __instance.GetNode<Control>("%Icon");
        icon.OffsetLeft = (PrintWidth - IconSize) / 2f;
        icon.OffsetRight = icon.OffsetLeft + IconSize;
        icon.OffsetTop = -IconSize / 2f;
        icon.OffsetBottom = IconSize / 2f;
        icon.PivotOffset = Vector2.One * IconSize / 2f;

        MarginContainer text = __instance.GetNode<MarginContainer>("LabelContainer");
        text.OffsetLeft = PrintWidth + 18f;
        text.OffsetRight = -14f;
        RichTextLabel label = text.GetNode<RichTextLabel>("%Label");
        Paper.PrintText(label, Skin.InkText);
        label.SetBold("normal_font");
        label.AddThemeFontSizeOverride("normal_font_size", 27);

        // The bright border shows the focus.
        __instance.GetNode<CanvasItem>("%SelectionReticle").Visible = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRewardButton), "Reload")]
    private static void AfterReload(
        NRewardButton __instance, TextureRect ____background, Control ____iconContainer, MegaRichTextLabel ____label)
    {
        if (__instance.Reward == null || ____iconContainer.GetChildCount() == 0)
        {
            return;
        }
        Control icon = ____iconContainer.GetChild<Control>(____iconContainer.GetChildCount() - 1);
        (Color color, Ground ground) = (MainColor.Neutral, Ground.Sunburst);
        if (icon is NPotion potion)
        {
            Ware ware = Ware.Of(potion.Model);
            (color, ground) = (ware.Color, ware.Ground);
            potion.Image.Material = ware.MakePrint();
            potion.Outline.Modulate = Skin.Ink;
            potion.Scale = Vector2.One;
            potion.Position = (____iconContainer.Size - potion.Size) / 2f;
        }
        else if (icon is TextureRect { Texture: { } texture } picture)
        {
            icon.Position = Vector2.Zero;
            switch (__instance.Reward)
            {
                case RelicReward:
                    Ware ware = Ware.OfRelic(texture);
                    (color, ground) = (ware.Color, ware.Ground);
                    icon.Material = ware.MakePrint();
                    break;
                case GoldReward:
                    (color, ground) = (Coin.Color, Ground.Planks);
                    (picture.Texture, picture.Material) = (Skin.BlankSquare, Coin.MakePrint(color));
                    break;
                default:
                    color = MainColor.Of(texture);
                    icon.Material = SmallCard.IconPrint(color, PictureKind.Icon);
                    break;
            }
        }
        ShaderMaterial material = (ShaderMaterial)____background.Material;
        material.SetShaderParameter("flat_color", color);
        material.SetShaderParameter("ground", (int)ground);
    }

    /// <summary>Rewards of which only one can be taken are clipped together.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NLinkedRewardSet), "Reload")]
    private static void AfterLinked(NLinkedRewardSet __instance, Control ____chainsContainer)
    {
        if (!__instance.IsNodeReady())
        {
            return;
        }
        __instance.GetNode<ColorRect>("ColorRect").Color = LinkedColor;
        foreach (Node child in ____chainsContainer.GetChildren())
        {
            if (child is TextureRect { Texture: not null } chain)
            {
                chain.Texture = null;
                ColorRect clip = Paper.MakeClip(ClipPlace);
                clip.Scale = Vector2.One * 1.4f;
                chain.AddChild(clip);
            }
        }
    }
}
