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
    private const float FadeTime = 0.3f;

    // The slow glow, which stops while the verb is pointed at.
    private const float FaintLight = 0.08f;
    private const float StrongLight = 0.5f;
    private const float BreathTime = 1.3f;

    private const float NameGap = 4f;
    private static readonly Vector2 NameSize = new(420f, 38f);
    private static readonly Vector2 HotkeyGap = new(-34f, -52f);

    private static readonly ConditionalWeakTable<NTreasureButton, TreasureVerb> Verbs = new();

    private readonly NTreasureButton _button;
    private readonly LyingVerb _verb;
    private readonly MegaLabel _name;
    private Tween? _breath;
    private bool _isUsed;

    public TreasureVerb(NTreasureButton button)
    {
        _button = button;
        button.GetNode<CanvasItem>("%ChestVisual").Visible = false;
        button.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _verb = new LyingVerb(button, "CsUiVerb", LicensedArt.Knock.Color) { Ground = LicensedArt.Knock.Ground };
        _verb.Print(LicensedArt.Knock.MakeInk(), 1f);
        _name = _verb.AddName(new LocString("map", "LEGEND_TREASURE.title").GetFormattedText(), NameSize, NameGap, 27, 16);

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
        Rect2 disc = _verb.Place(stage, Radius);
        _button.Position = disc.Position + screenMiddle;
        _button.Size = disc.Size + new Vector2(0f, NameGap + NameSize.Y);
        _button.PivotOffset = disc.Size / 2f;
        _button.GetNode<Control>("%HotkeyIcon").Position = disc.Size + HotkeyGap;
    }

    public void SetLit(bool isLit)
    {
        _breath?.Kill();
        if (isLit || _isUsed)
        {
            _verb.Light = isLit ? 1f : 0f;
        }
        else
        {
            Breathe();
        }
    }

    /// <summary>Shows that there is nothing left to open.</summary>
    public void Close()
    {
        _verb.Spend();
        _verb.CloseRing(false);
    }

    private void Use()
    {
        _isUsed = true;
        SetLit(false);
        _name.CreateTween().TweenProperty(_name, "modulate:a", 0f, FadeTime);
        _verb.CloseRing(true);
    }

    private void Breathe()
    {
        _verb.Light = FaintLight;
        Callable glow = Callable.From<float>(light => _verb.Light = light);
        _breath = _button.CreateTween().SetLoops();
        _breath.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _breath.TweenMethod(glow, FaintLight, StrongLight, BreathTime);
        _breath.TweenMethod(glow, StrongLight, FaintLight, BreathTime);
    }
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
