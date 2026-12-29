using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace CsUi;

/// <summary>
/// Characters as small cards that stand in a row, each printed in its own color. The chosen one is held up. The vanilla
/// images stay, because vanilla swaps and animates them.
/// </summary>
[HarmonyPatch(typeof(NCharacterSelectButton))]
internal static class CharacterCards
{
    // Matches character_select_button.tscn.
    private static readonly Vector2 ButtonSize = new(100f, 148f);
    private static readonly Vector2 HolderPosition = new(6f, 9f);

    private const float CardScale = 1.087f;
    private const float PrintHeight = 86f;
    private const float HeldScale = 1.26f;
    private const float HoverScale = 1.1f;
    private const float FallTime = 0.5f;
    private const float LockSize = 46f * CardScale;
    private const float PlayersTop = 150f;
    private const float PlayersHeight = 26f;

    private static readonly Vector2 CardSize = SmallCard.Size * CardScale;
    private static readonly Vector2 CardPosition = (ButtonSize - CardSize) / 2f;
    private static readonly Color LockedColor = new("44555c");
    private static readonly Color RandomColor = new("e2cb1c");
    private static readonly Shader Portrait = Skin.LoadShader("portrait_print");
    private static readonly Shader Halo = Skin.LoadShader("card_halo");
    private static readonly StringName FlatColor = "flat_color";
    private static readonly Func<NClickableControl, bool> IsFocused = AccessTools.MethodDelegate<Func<NClickableControl, bool>>(
        AccessTools.PropertyGetter(typeof(NClickableControl), "IsFocused"));

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCharacterSelectButton._Ready))]
    private static void BeforeReady(NCharacterSelectButton __instance)
    {
        // Cards grow upwards when they are held up.
        __instance.PivotOffset = new Vector2(ButtonSize.X / 2f, ButtonSize.Y);
        if (__instance.GetParent() is Container row)
        {
            // Containers reset the size of their children when they arrange them.
            row.SortChildren += () =>
            {
                if (GodotObject.IsInstanceValid(__instance) && __instance.IsSelected)
                {
                    __instance.Scale = Vector2.One * HeldScale;
                }
            };
        }

        TextureRect mask = __instance.GetNode<TextureRect>("MarginContainer/Mask");
        mask.ClipChildren = CanvasItem.ClipChildrenMode.Disabled;
        mask.Texture = null;
        Vector2 print = new(CardSize.X, PrintHeight * CardScale);
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        ShaderMaterial portrait = new() { Shader = Portrait };
        portrait.SetShaderParameter("size", print);
        icon.Material = portrait;
        PlacePrint(icon, print);
        PlacePrint(__instance.GetNode<TextureRect>("%IconAdd"), print);

        __instance.GetNode<CanvasItem>("%Shadow").Visible = false;
        PrintHalo(__instance.GetNode<TextureRect>("%OutlineLocal"), own: 1f, others: 0f);
        PrintHalo(__instance.GetNode<TextureRect>("%OutlineRemote"), own: 0f, others: 1f);
        PrintHalo(__instance.GetNode<TextureRect>("%OutlineMixed"), own: 1f, others: 1f);

        Vector2 middle = CardPosition + SmallCard.PrintMiddle * CardScale;
        TextureRect padlock = __instance.GetNode<TextureRect>("%Lock");
        padlock.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        padlock.Scale = Vector2.One;
        padlock.Size = Vector2.One * LockSize;
        padlock.Position = middle - padlock.Size / 2f;
        Padlock.Print(padlock);
        padlock.Modulate = Colors.White;
#if !GAME_111
        Control rotating = __instance.GetNode<Control>("%Rotating");
        rotating.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        rotating.Position = middle - rotating.Size / 2f;
#endif

        Control players = __instance.GetNode<Control>("%PlayerIconContainer");
        players.Position = new Vector2(0f, PlayersTop);
        players.Size = new Vector2(ButtonSize.X, PlayersHeight);
    }

    private static void PlacePrint(TextureRect image, Vector2 print)
    {
        image.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        image.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        image.StretchMode = image.Material is ShaderMaterial
            ? TextureRect.StretchModeEnum.Scale
            : TextureRect.StretchModeEnum.KeepAspectCovered;
        image.Scale = Vector2.One;
        image.Position = CardPosition - HolderPosition;
        image.Size = print;
        image.PivotOffset = print / 2f;
    }

    private static void PrintHalo(TextureRect outline, float own, float others)
    {
        ShaderMaterial halo = new() { Shader = Halo };
        halo.SetShaderParameter("size", CardSize);
        halo.SetShaderParameter("own", own);
        halo.SetShaderParameter("others", others);
        PaperWidgets.Blank(outline);
        outline.Material = halo;
        outline.SelfModulate = Colors.White;
        outline.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        outline.Scale = Vector2.One;
        outline.Position = CardPosition - HolderPosition;
        outline.Size = CardSize;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.Init))]
    private static void AfterInit(NCharacterSelectButton __instance, TextureRect ____icon) => Print(__instance, ____icon);

#if !GAME_111
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.InitAsRandom))]
    private static void AfterInitAsRandom(NCharacterSelectButton __instance, TextureRect ____icon) => Print(__instance, ____icon);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.InitAsRotating))]
    private static void AfterInitAsRotating(NCharacterSelectButton __instance, TextureRect ____icon) => Print(__instance, ____icon);
#endif

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.DebugUnlock))]
    private static void AfterDebugUnlock(NCharacterSelectButton __instance, TextureRect ____icon) => Print(__instance, ____icon);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.UnlockIfPossible))]
    private static void AfterUnlock(NCharacterSelectButton __instance, TextureRect ____icon) => Print(__instance, ____icon);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.LockForAnimation))]
    private static void AfterLock(NCharacterSelectButton __instance, TextureRect ____icon) =>
        Print(__instance, ____icon, looksLocked: true);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectButton.AnimateUnlock))]
    private static void AfterAnimateUnlock(NCharacterSelectButton __instance, TextureRect ____icon, ref Task __result)
    {
        __result = PrintAfter(__result);

        async Task PrintAfter(Task unlocking)
        {
            await unlocking;
            Print(__instance, ____icon);
        }
    }

    /// <summary>A character looks locked for a moment longer than it is, while it is being unlocked.</summary>
    private static void Print(NCharacterSelectButton button, TextureRect icon, bool looksLocked = false)
    {
        CharacterModel character = button.Character;
        // Mods may use the same image for both states.
        bool isLocked = button.IsLocked || looksLocked;
        string name = isLocked
            ? new LocString("main_menu_ui", "CHARACTER_SELECT.locked.title").GetFormattedText()
            : NameOf(character);
        Color color = isLocked ? LockedColor : button.IsRandom ? RandomColor : ColorOf(character);

        Control holder = button.GetNode<Control>("MarginContainer/Control");
        Control card = MakeCard(holder, icon.Texture, name, color, isLocked ? Ground.Sealed : Ground.Reason);
        card.Scale = Vector2.One * CardScale;
        card.Position = ButtonSize / 2f - HolderPosition - SmallCard.Size / 2f;
        SmallCard.SetBorder(card, button.IsSelected);
        ShaderMaterial portrait = (ShaderMaterial)icon.Material;
        portrait.SetShaderParameter(FlatColor, color);
        portrait.SetShaderParameter("cover", isLocked ? 0f : 1f);
    }

    /// <summary>The upright card of a character that is not a button, in place of one that the parent already has.</summary>
    public static Control MakeCard(Control parent, CharacterModel character)
    {
        Color color = ColorOf(character);
        Control card = MakeCard(parent, character.CharacterSelectIcon, NameOf(character), color, Ground.Reason);
        Vector2 print = new(SmallCard.Size.X, PrintHeight);
        ShaderMaterial portrait = new() { Shader = Portrait };
        portrait.SetShaderParameter("size", print);
        portrait.SetShaderParameter(FlatColor, color);
        card.AddChild(new TextureRect
        {
            Texture = character.CharacterSelectIcon,
            Material = portrait,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = print,
        });
        return card;
    }

    private static string NameOf(CharacterModel character) =>
        new LocString("characters", character.CharacterSelectTitle).GetFormattedText();

    private static Color ColorOf(CharacterModel character) => Skin.Flat(character.CardPool.DeckEntryCardColor);

    private static Control MakeCard(Control parent, Texture2D icon, string name, Color color, Ground ground)
    {
        if (WareCard.In(parent) is { } old)
        {
            parent.RemoveChild(old);
            old.QueueFree();
        }
        Control card = WareCard.Make(parent, icon, name, ground);
        card.GetNode<CanvasItem>("CsUiIcon").Visible = false;
        ((ShaderMaterial)card.GetNode<ColorRect>("CsUiCard").Material).SetShaderParameter(FlatColor, color);
        return card;
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    private static void AfterFocus(NCharacterSelectButton __instance) => SetBorder(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch("OnUnfocus")]
    private static void AfterUnfocus(NCharacterSelectButton __instance, ref Tween? ____hoverTween)
    {
        SetBorder(__instance, __instance.IsSelected);
        Lower(__instance, __instance.IsSelected ? HeldScale : 1f, ref ____hoverTween);
    }

    [HarmonyPostfix]
    [HarmonyPatch("RefreshState")]
    private static void AfterRefreshState(NCharacterSelectButton __instance, ref Tween? ____hoverTween)
    {
        bool isLit = __instance.IsSelected || IsFocused(__instance);
        SetBorder(__instance, isLit);
        if (__instance.IsSelected)
        {
            // Cards are picked up at once and put down slowly.
            __instance.Scale = Vector2.One * HeldScale;
        }
        else
        {
            Lower(__instance, isLit ? HoverScale : 1f, ref ____hoverTween);
        }
    }

    private static void SetBorder(NCharacterSelectButton button, bool hasBorder)
    {
        if (WareCard.In(button.GetNode("MarginContainer/Control")) is { } card)
        {
            SmallCard.SetBorder(card, hasBorder);
        }
    }

    // Takes the place of the vanilla tween, which also puts down the card that is chosen.
    private static void Lower(NCharacterSelectButton button, float scale, ref Tween? tween)
    {
        tween?.Kill();
        tween = null;
        if (button.Scale.X != scale)
        {
            tween = button.CreateTween();
            tween.TweenProperty(button, "scale", Vector2.One * scale, FallTime)
                .SetEase(Tween.EaseType.Out)
                .SetTrans(Tween.TransitionType.Expo);
        }
    }
}

/// <summary>
/// A row of characters that becomes smaller when other mods add more than there is room for. BaseLib and RitsuLib put
/// long rows into a strip that scrolls instead.
/// </summary>
[HarmonyPatch]
internal static class CharacterRow
{
    // Room for the card that is held up.
    private const int Gap = 26;

    // How far the card that is held up reaches over the edges of a strip.
    private const float Beside = 28f;
    private const float Above = 64f;
    private const float Below = 30f;

    private const float ArrowSize = 72f;
    private const string ArrowName = "RitsuScroll";
    private static readonly StringName WideStrip = "CsUiWide";

    /// <summary>The strip that another mod has put a row into.</summary>
    public static Control? StripOf(Container row) => row.GetParent() is Control { ClipContents: true } strip ? strip : null;

    /// <summary>Keeps the row centered on its lower edge and inside a width.</summary>
    public static void Fit(Container row, float width)
    {
        row.AddThemeConstantOverride("separation", Gap);
        row.GrowHorizontal = Control.GrowDirection.Both;
        row.Resized += Place;
        // The mods move the row while the screen gets ready.
        row.TreeEntered += () => Callable.From(Place).CallDeferred();
        Place();

        void Place()
        {
            if (!GodotObject.IsInstanceValid(row))
            {
                return;
            }
            if (StripOf(row) is { } strip)
            {
                row.GrowHorizontal = Control.GrowDirection.End;
                row.Scale = Vector2.One;
                Widen(strip);
                return;
            }
            row.PivotOffset = new Vector2(row.Size.X / 2f, row.Size.Y);
            row.Scale = Vector2.One * Mathf.Min(1f, width / row.Size.X);
        }
    }

    /// <summary>A strip is as high as the buttons, and would cut off the card that is held up.</summary>
    private static void Widen(Control strip)
    {
        if (strip.HasMeta(WideStrip))
        {
            return;
        }
        strip.SetMeta(WideStrip, true);
        // Godot resets the clipped area whenever it redraws the control.
        strip.Draw += () => RenderingServer.CanvasItemSetCustomRect(
            strip.GetCanvasItem(), true, new Rect2(Vector2.Zero, strip.Size).GrowIndividual(Beside, Above, Beside, Below));
        strip.QueueRedraw();
    }

    /// <summary>RitsuLib stretches the image of its arrows all the time, so the sign is on a child.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NGoldArrowButton), nameof(NGoldArrowButton._Ready))]
    private static void BeforeArrow(NGoldArrowButton __instance)
    {
        string name = __instance.Name;
        if (!name.StartsWith(ArrowName, StringComparison.Ordinal))
        {
            return;
        }
        TextureRect image = __instance.GetNode<TextureRect>("TextureRect");
        image.SelfModulate = Colors.Transparent;
        TextureRect sign = new()
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        PaperGlyph.Print(sign, name.EndsWith("Left", StringComparison.Ordinal) ? PaperGlyph.Sign.Left : PaperGlyph.Sign.Right);
        image.AddChild(sign);
        sign.SetAnchorsPreset(Control.LayoutPreset.Center);
        sign.OffsetLeft = sign.OffsetTop = -ArrowSize / 2f;
        sign.OffsetRight = sign.OffsetBottom = ArrowSize / 2f;
    }
}
