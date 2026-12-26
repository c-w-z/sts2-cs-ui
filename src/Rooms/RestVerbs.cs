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
    // How wide the tile of the block looks, in radii of its disc.
    private const float TilePart = 0.83f;

    private const float NameGap = 4f;
    private const float NameHeight = 36f;
    private const int LargestName = 26;
    private const int SmallestName = 14;
    private const float RingTime = 0.45f;
    private const float FaintLight = 0.3f;

    private static readonly Color Spent = new("3b4a4d");
    private static readonly Color NameColor = new("9fdfe2");
    private static readonly Color SpentName = new("7f9a9c");
    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Health = "health";
    private static readonly StringName Lit = "lit";
    private static readonly NodePath Ring = "shader_parameter/health";

    private readonly NRestSiteButton _button;
    private readonly StoneBlock _block = new("CsUiVerb", MainColor.Neutral);
    // Unlike a control, this keeps a shear.
    private readonly Node2D _top = new() { Name = "CsUiTop" };
    private readonly TextureRect _picture = RestPrint.MakePicture();
    private readonly MegaLabel _name;
    private RestPrint? _print;
    private float _tile;
    private bool _isSpent;
    private bool _isBusy;
    private Tween? _ring;

    public RestVerb(NRestSiteButton button)
    {
        _button = button;
        button.GetNode<CanvasItem>("%Visuals").Visible = false;
        button.CustomMinimumSize = Vector2.Zero;
        _block.Material.SetShaderParameter(Health, Vector4.Zero);
        _block.Material.SetShaderParameter("health_color", new Color("b8f5fa"));
        button.AddChild(_block.Node);
        button.MoveChild(_block.Node, 0);
        button.AddChild(_top);
        button.MoveChild(_top, 1);
        _top.AddChild(_picture);

        _name = button.GetNode<MegaLabel>("%Label");
        Paper.PrintTitle(_name, NameColor);
        _name.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _name.VerticalAlignment = VerticalAlignment.Center;
        _name.MaxFontSize = LargestName;
        _name.MinFontSize = SmallestName;
    }

    /// <summary>The middle of the top of the block on the screen.</summary>
    public Vector2 Middle => _top.GlobalPosition;

    public void Print(RestSiteOption option)
    {
        _isSpent = !option.IsEnabled;
        RestPrint print = RestPrint.Of(option);
        _print = print;
        print.On(_picture, _tile, _isSpent);
        _block.Material.SetShaderParameter(FlatColor, _isSpent ? Spent : print.Color);
        _name.AddThemeColorOverride("font_color", _isSpent ? SpentName : NameColor);
    }

    /// <summary>
    /// Lays the verb down with the middle of its top at a place on the stage. The origin of the parent is at
    /// <paramref name="parent"/> on the stage.
    /// </summary>
    public void Place(Vector2 stage, float radius, float nameWidth, Vector2 parent)
    {
        Rect2 disc = _block.Place(stage, radius, Vector2.Zero);
        _block.Node.Position -= disc.Position;
        _button.Position = disc.Position - parent;
        _button.Size = disc.Size + new Vector2(0f, NameGap + NameHeight);

        Vector2 scale = TableView.Lying(1f, stage.Y);
        _top.Transform = new Transform2D(
            new Vector2(scale.X, 0f), new Vector2(TableView.ShearAt(stage) * scale.Y, scale.Y), stage - disc.Position);
        if (_tile != radius * TilePart)
        {
            _tile = radius * TilePart;
            _print?.On(_picture, _tile, _isSpent);
        }

        Vector2 nameSize = new(nameWidth, NameHeight);
        if (_name.Size != nameSize)
        {
            _name.Size = nameSize;
            _name.SetTextAutoSize(_name.Text);
        }
        _name.Position = _block.Front - disc.Position + new Vector2(-nameWidth / 2f, NameGap);
    }

    public void SetLit(bool isLit) =>
        _block.Material.SetShaderParameter(Lit, isLit ? (_isSpent ? FaintLight : 1f) : 0f);

    public void SetBusy(bool isBusy)
    {
        if (_isBusy == isBusy)
        {
            return;
        }
        _isBusy = isBusy;
        _ring?.Kill();
        _ring = _block.Node.CreateTween();
        _ring.TweenProperty(_block.Material, Ring, isBusy ? new Vector4(1f, 1f, 0f, 1f) : Vector4.Zero, RingTime);
    }
}
