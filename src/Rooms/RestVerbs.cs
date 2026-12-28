using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The choices of the rest site are verbs that lie on the table. The vanilla buttons stay, without their pictures.
/// </summary>
[HarmonyPatch(typeof(NRestSiteButton))]
internal static class RestVerbs
{
    private static readonly ConditionalWeakTable<NRestSiteButton, RestVerb> Verbs = new();

    public static RestVerb? VerbOf(NRestSiteButton button) => Verbs.TryGetValue(button, out RestVerb? verb) ? verb : null;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NRestSiteButton._Ready))]
    private static void BeforeReady(NRestSiteButton __instance) => Verbs.Add(__instance, new RestVerb(__instance));

    [HarmonyPostfix]
    [HarmonyPatch("Reload")]
    private static void AfterReload(NRestSiteButton __instance, RestSiteOption? ____option)
    {
        if (____option != null)
        {
            VerbOf(__instance)?.Print(____option);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    private static void AfterFocus(NRestSiteButton __instance, Tween? ____currentTween)
    {
        // Vanilla grows the picture and moves the name.
        ____currentTween?.Kill();
        VerbOf(__instance)?.SetLit(true);
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnUnfocus")]
    private static void AfterUnfocus(NRestSiteButton __instance, Tween? ____currentTween)
    {
        ____currentTween?.Kill();
        VerbOf(__instance)?.SetLit(false);
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnPress")]
    private static void AfterPress(Tween? ____currentTween) => ____currentTween?.Kill();

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteButton.RefreshTextState))]
    private static void AfterRefresh(NRestSiteButton __instance, bool ____executingOption) =>
        VerbOf(__instance)?.SetBusy(____executingOption);
}

/// <summary>One option of the rest site as a stone block on the table. Its ring closes while the option is carried out.</summary>
internal sealed class RestVerb
{
    // On the cloth, where everything looks lower than it is.
    private const float NameGap = 6f;
    private const float NameHeight = 48f;

    /// <summary>What the name needs on the cloth in front of the disc.</summary>
    public const float NameRoom = NameGap + NameHeight;

    private const int LargestName = 34;
    private const int SmallestName = 18;
    private const float FaintLight = 0.3f;

    private static readonly Color SpentName = new("7f9a9c");

    private readonly NRestSiteButton _button;
    private readonly LyingVerb _verb;
    private readonly TextureRect _picture = RestPrint.MakePicture();
    private readonly MegaLabel _name;
    private RestPrint? _print;
    private float _tile;
    private bool _isSpent;

    public RestVerb(NRestSiteButton button)
    {
        _button = button;
        button.GetNode<CanvasItem>("%Visuals").Visible = false;
        button.CustomMinimumSize = Vector2.Zero;
        _verb = new LyingVerb(button, "CsUiVerb", MainColor.Neutral);
        _verb.Top.AddChild(_picture);

        _name = button.GetNode<MegaLabel>("%Label");
        Paper.PrintTitle(_name, Skin.LightTitle);
        _name.MaxFontSize = LargestName;
        _name.MinFontSize = SmallestName;
        _verb.PrintOnCloth(_name, NameGap);
    }

    /// <summary>The middle of the top of the block on the screen.</summary>
    public Vector2 Middle => _verb.Top.GlobalPosition;

    public void Print(RestSiteOption option)
    {
        _isSpent = !option.IsEnabled;
        RestPrint print = RestPrint.Of(option);
        _print = print;
        print.On(_picture, _tile, _isSpent);
        _verb.Ground = print.Ground;
        _verb.Color = _isSpent ? LyingVerb.Spent : print.Color;
        _name.AddThemeColorOverride("font_color", _isSpent ? SpentName : Skin.LightTitle);
    }

    /// <summary>
    /// Lays the verb down with the middle of its top at a place on the stage. The origin of the parent is at
    /// <paramref name="parent"/> on the stage.
    /// </summary>
    public void Place(Vector2 stage, float radius, float nameWidth, Vector2 parent)
    {
        Vector2 nameSize = new(nameWidth, NameHeight);
        if (_name.Size != nameSize)
        {
            _name.Size = nameSize;
            _name.SetTextAutoSize(_name.Text);
        }
        Rect2 disc = _verb.Place(stage, radius);
        _button.Position = disc.Position - parent;
        _button.Size = disc.Size + new Vector2(0f, NameRoom * TableView.FlatnessAt(stage.Y));

        if (_tile != radius * StoneBlock.TilePart)
        {
            _tile = radius * StoneBlock.TilePart;
            _print?.On(_picture, _tile, _isSpent);
        }
    }

    public void SetLit(bool isLit) => _verb.Light = isLit ? (_isSpent ? FaintLight : 1f) : 0f;

    public void SetBusy(bool isBusy) => _verb.CloseRing(isBusy);
}
