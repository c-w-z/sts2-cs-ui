using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.TreasureRooms;

namespace CsUi;

/// <summary>
/// A chest on the table of the run, instead of the painted one of the act. It is still the vanilla button. The lock is
/// the aspect of Knock, which opens things.
/// </summary>
internal sealed class TreasureChest
{
    // On the table: half of the extent, and the heights of the body and the lid.
    private const float HalfWidth = 172f;
    private const float HalfDepth = 88f;
    private const float BodyHeight = 104f;
    private const float LidHeight = 40f;

    // Where the open lid ends, above and behind the body.
    private const float LidReach = 170f;
    private const float LidLean = 60f;

    // Room for the light and the shadow.
    private const float Margin = 44f;
    private const float OpenTime = 0.5f;
    private static readonly Vector2 HotkeyGap = new(14f, -52f);

    private static readonly NodePath OpenPart = "shader_parameter/open";
    private static readonly StringName Lit = "lit";
    private static readonly StringName Origin = "origin";
    private static readonly StringName AreaSize = "size";
    private static readonly StringName Footprint = "footprint";
    private static readonly Shader Look = Skin.LoadShader("treasure_chest");
    private static readonly Texture2D Key = LicensedArt.Load("knock");
    private static readonly ConditionalWeakTable<NTreasureButton, TreasureChest> Chests = new();

    private readonly NTreasureButton _button;
    private readonly ColorRect _chest;
    private readonly ShaderMaterial _material = new() { Shader = Look };

    public TreasureChest(NTreasureButton button)
    {
        _button = button;
        button.GetNode<CanvasItem>("%ChestVisual").Visible = false;
        button.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _material.SetShaderParameter("heights", new Vector2(BodyHeight, LidHeight));
        _material.SetShaderParameter("glyph", Key);
        // A property has to have a value before it can be tweened.
        _material.SetShaderParameter("open", 0f);
        _chest = new ColorRect
        {
            Name = "CsUiChest",
            Material = _material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        button.AddChild(_chest);
        button.MoveChild(_chest, 0);
        button.Released += _ => Open();
        Chests.Add(button, this);
    }

    public static TreasureChest? Of(NTreasureButton button) =>
        Chests.TryGetValue(button, out TreasureChest? chest) ? chest : null;

    /// <summary>Puts the middle of the foot at a place on the stage. The parent begins at the corner of the screen.</summary>
    public void Place(Vector2 stage, Vector2 screenMiddle)
    {
        float depth = TableView.DepthAt(stage.Y, 0f);
        float x = stage.X * TableView.UnitAt(stage.Y);
        float nearUnit = (depth - HalfDepth) / TableView.Focal;
        float left = (x - HalfWidth) / nearUnit;
        float right = (x + HalfWidth) / nearUnit;
        float near = TableView.RowAt(depth - HalfDepth, 0f);
        float closedTop = TableView.RowAt(depth + HalfDepth, BodyHeight + LidHeight);
        float openTop = TableView.RowAt(depth + HalfDepth + LidLean, BodyHeight + LidReach + LidHeight);

        Rect2 body = new(left, closedTop, right - left, near - closedTop);
        _button.Position = body.Position + screenMiddle;
        _button.Size = body.Size;
        _button.PivotOffset = body.Size / 2f;
        _button.GetNode<Control>("%HotkeyIcon").Position = new Vector2(body.Size.X, body.Size.Y) + HotkeyGap;

        Rect2 area = new Rect2(left, openTop, right - left, near - openTop).Grow(Margin);
        _chest.Position = area.Position - body.Position;
        _chest.Size = area.Size;
        _material.SetShaderParameter(Origin, area.Position);
        _material.SetShaderParameter(AreaSize, area.Size);
        _material.SetShaderParameter(Footprint, new Vector4(x, depth, HalfWidth, HalfDepth));
    }

    public void SetLit(bool isLit) => _material.SetShaderParameter(Lit, isLit ? 1f : 0f);

    private void Open() =>
        _chest.CreateTween()
            .TweenProperty(_material, OpenPart, 1f, OpenTime)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Back);
}

/// <summary>Vanilla shows an outline around the painted chest while it is pointed at.</summary>
[HarmonyPatch(typeof(NTreasureButton), nameof(NTreasureButton.UpdateChestSkin))]
internal static class TreasureChestPatch
{
    private static void Postfix(NTreasureButton __instance, bool showOutline) =>
        TreasureChest.Of(__instance)?.SetLit(showOutline);
}
