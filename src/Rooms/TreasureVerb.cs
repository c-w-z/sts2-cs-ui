using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.TreasureRooms;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The verb of Knock, which opens things, in the place of the painted chest. It is still the vanilla button. It glows
/// slowly until it is used, and its ring closes while things come out of it.
/// </summary>
internal sealed class TreasureVerb
{
    /// <summary>The middle of its top, in stage pixels from the middle of the screen.</summary>
    public static readonly Vector2 Place = new(0f, -92f);

    private const float Radius = 148f;

    // How wide the tile of the block looks, in radii of its disc.
    private const float TilePart = 0.855f;
    private const float RingTime = 0.45f;
    private const float FadeTime = 0.3f;
    private const float SpentIcon = 0.35f;

    // The slow glow, which stops while the verb is pointed at.
    private const float FaintLight = 0.08f;
    private const float StrongLight = 0.5f;
    private const float BreathTime = 1.3f;

    private const float NameGap = 4f;
    private static readonly Vector2 NameSize = new(420f, 38f);
    private static readonly Vector2 HotkeyGap = new(-34f, -52f);

    private static readonly Color Spent = new("3b4a4d");
    private static readonly Color NameColor = new("9fdfe2");
    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Health = "health";
    private static readonly StringName Lit = "lit";
    private static readonly NodePath Ring = "shader_parameter/health";
    private static readonly ConditionalWeakTable<NTreasureButton, TreasureVerb> Verbs = new();

    private readonly NTreasureButton _button;
    private readonly StoneBlock _block = new("CsUiVerb", LicensedArt.Knock.Color);
    // Unlike a control, this keeps a shear.
    private readonly Node2D _top = new() { Name = "CsUiTop" };
    private readonly TextureRect _key;
    private readonly MegaLabel _name;
    private Tween? _breath;
    private bool _isUsed;

    public TreasureVerb(NTreasureButton button)
    {
        _button = button;
        button.GetNode<CanvasItem>("%ChestVisual").Visible = false;
        button.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _block.Material.SetShaderParameter(Health, Vector4.Zero);
        _block.Material.SetShaderParameter("health_color", new Color("b8f5fa"));
        _block.Material.SetShaderParameter("circled", 1f);
        button.AddChild(_block.Node);
        button.MoveChild(_block.Node, 0);
        button.AddChild(_top);
        button.MoveChild(_top, 1);

        Vector2 tile = Vector2.One * Radius * TilePart;
        _key = new TextureRect
        {
            Texture = Skin.BlankSquare,
            Material = LicensedArt.Knock.MakeInk(),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = tile,
            Position = -tile / 2f,
        };
        _top.AddChild(_key);

        _name = new MegaLabel
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = NameSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 28,
            MinFontSize = 16,
        };
        _name.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
        button.AddChild(_name);
        Paper.PrintTitle(_name, NameColor);
        _name.SetTextAutoSize(new LocString("map", "LEGEND_TREASURE.title").GetFormattedText());

        button.Released += _ => Use();
        Verbs.Add(button, this);
        Breathe();
    }

    public static TreasureVerb? Of(NTreasureButton button) =>
        Verbs.TryGetValue(button, out TreasureVerb? verb) ? verb : null;

    /// <summary>The parent begins at the corner of the screen.</summary>
    public void LieDown(Vector2 screenMiddle)
    {
        Vector2 stage = Place + new Vector2(TableView.PanAt(Place.Y), 0f);
        Rect2 disc = _block.Place(stage, Radius, Vector2.Zero);
        _block.Node.Position -= disc.Position;
        _button.Position = disc.Position + screenMiddle;
        _button.Size = disc.Size + new Vector2(0f, NameGap + NameSize.Y);
        _button.PivotOffset = disc.Size / 2f;
        Vector2 scale = TableView.Lying(1f, stage.Y);
        _top.Transform = new Transform2D(
            new Vector2(scale.X, 0f), new Vector2(TableView.ShearAt(stage) * scale.Y, scale.Y), stage - disc.Position);
        _name.Position = _block.Front - disc.Position + new Vector2(-NameSize.X / 2f, NameGap);
        _button.GetNode<Control>("%HotkeyIcon").Position = disc.Size + HotkeyGap;
    }

    public void SetLit(bool isLit)
    {
        _breath?.Kill();
        if (isLit || _isUsed)
        {
            SetLight(isLit ? 1f : 0f);
        }
        else
        {
            Breathe();
        }
    }

    /// <summary>Shows that there is nothing left to open.</summary>
    public void Close()
    {
        _block.Material.SetShaderParameter(FlatColor, Spent);
        _key.SelfModulate = new Color(1f, 1f, 1f, SpentIcon);
        _block.Node.CreateTween().TweenProperty(_block.Material, Ring, Vector4.Zero, RingTime);
    }

    private void Use()
    {
        _isUsed = true;
        SetLit(false);
        _name.CreateTween().TweenProperty(_name, "modulate:a", 0f, FadeTime);
        _block.Node.CreateTween().TweenProperty(_block.Material, Ring, new Vector4(1f, 1f, 0f, 1f), RingTime);
    }

    private void Breathe()
    {
        SetLight(FaintLight);
        _breath = _block.Node.CreateTween().SetLoops();
        _breath.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _breath.TweenMethod(Callable.From<float>(SetLight), FaintLight, StrongLight, BreathTime);
        _breath.TweenMethod(Callable.From<float>(SetLight), StrongLight, FaintLight, BreathTime);
    }

    private void SetLight(float light) => _block.Material.SetShaderParameter(Lit, light);
}

[HarmonyPatch(typeof(NTreasureButton))]
internal static class TreasureVerbPatches
{
    /// <summary>Vanilla shows an outline around the painted chest while it is pointed at.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NTreasureButton.UpdateChestSkin))]
    private static void AfterUpdateSkin(NTreasureButton __instance, bool showOutline) =>
        TreasureVerb.Of(__instance)?.SetLit(showOutline);

    /// <summary>The painted chest comes back when all relics are gone.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NTreasureButton.AnimIn))]
    private static void AfterAnimIn(NTreasureButton __instance) => TreasureVerb.Of(__instance)?.Close();
}
