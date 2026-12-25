using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The players at the rest site as blocks on the table. The vanilla characters stay as the places where effects appear
/// and where other players can be targeted, but their paintings are not shown.
/// </summary>
[HarmonyPatch(typeof(NRestSiteCharacter))]
internal static class RestSeats
{
    private const float Row = -300f;
    private const float Pitch = 250f;

    // Matches the base of the player that lies on the table between fights.
    private static readonly Vector2 OwnPlace = new(-738f, 262f);

    private static readonly ConditionalWeakTable<NRestSiteCharacter, RestSeat> Seats = new();

    public static List<RestSeat> Take(NRestSiteRoom room)
    {
        List<RestSeat> seats = new();
        int others = room.Characters.Count(character => !LocalContext.IsMe(character.Player));
        int index = 0;
        foreach (NRestSiteCharacter character in room.Characters)
        {
            bool isMe = LocalContext.IsMe(character.Player);
            Vector2 place = isMe ? OwnPlace : new Vector2((index++ - (others - 1) / 2f) * Pitch, Row);
            RestSeat seat = new(character, place, isMe);
            seats.Add(seat);
            Seats.Add(character, seat);
        }
        return seats;
    }

    /// <summary>Vanilla shows what a player points at in a painted thought bubble.</summary>
    [HarmonyPrefix]
    [HarmonyPatch("RefreshThoughtBubbleVfx")]
    private static bool InsteadOfThought(
        NRestSiteCharacter __instance,
        RestSiteOption? ____selectingRestSiteOption,
        RestSiteOption? ____hoveredRestSiteOption)
    {
        if (!Seats.TryGetValue(__instance, out RestSeat? seat))
        {
            return true;
        }
        seat.ShowThought(____selectingRestSiteOption ?? ____hoveredRestSiteOption);
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NRestSiteCharacter.ShowSelectedRestSiteOption))]
    private static bool InsteadOfSelected(NRestSiteCharacter __instance, RestSiteOption option)
    {
        if (!Seats.TryGetValue(__instance, out RestSeat? seat))
        {
            return true;
        }
        seat.ShowChoice(option);
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    private static void AfterFocus(NRestSiteCharacter __instance, NSelectionReticle ____selectionReticle) =>
        SetLit(__instance, ____selectionReticle.IsSelected);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRestSiteCharacter.Deselect))]
    private static void AfterDeselect(NRestSiteCharacter __instance) => SetLit(__instance, false);

    private static void SetLit(NRestSiteCharacter character, bool isLit)
    {
        if (Seats.TryGetValue(character, out RestSeat? seat))
        {
            seat.SetLit(isLit);
        }
    }
}

/// <summary>
/// The block of one player. The option that the player points at is a small tile on its corner. Once it is chosen, the
/// tile stays there and the ring is closed. The own player already has a block, so only the tile is added next to it.
/// </summary>
internal sealed class RestSeat
{
    private const float Radius = 66f;
    private const float PictureSize = 76f;
    private const float TileSize = 54f;
    // Of the picture on the tile, inside of its frame.
    private const float TilePart = 0.83f;
    private static readonly Vector2 TileOffset = new(44f, 28f);
    private static readonly Vector2 OwnTileOffset = new(122f, 16f);
    private static readonly Vector2 NameSize = new(220f, 26f);

    private const float RingTime = 0.45f;
    // A pointer that crosses the gap between two options does not make the tile flicker.
    private const float Patience = 0.5f;
    private const float FadeTime = 0.2f;

    private static readonly Color NameColor = new("8fbcc4");
    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Lit = "lit";
    private static readonly NodePath Ring = "shader_parameter/health";

    private readonly Control _container;
    private readonly Control _things;
    private readonly Control _hitbox;
    private readonly Vector2 _place;
    private readonly Vector2 _tileOffset;
    private readonly StoneBlock? _block;
    private readonly Node2D? _top;
    private readonly Label? _name;
    private readonly Node2D _mark = new() { Name = "CsUiChoice", Modulate = Colors.Transparent };
    private readonly ColorRect _tile = Aspects.MakeTile(TileSize);
    private readonly TextureRect _picture = RestPrint.MakePicture();
    private RestSiteOption? _shown;
    private bool _hasChosen;
    private Tween? _fade;

    public RestSeat(NRestSiteCharacter character, Vector2 place, bool isMe)
    {
        _container = character.GetParent<Control>();
        _place = place;
        _tileOffset = isMe ? OwnTileOffset : TileOffset;
        _things = character.GetNode<Control>("ControlRoot");
        // RitsuLib puts the painting of a character next to its hitbox.
        foreach (CanvasItem part in character.GetChildren().Concat(_things.GetChildren()).OfType<CanvasItem>())
        {
            part.Visible = part == _things || part == character.Hitbox;
        }
        character.Position = Vector2.Zero;
        // Effects keep their size, but what is on the table does not scale with the character.
        _things.Position = Vector2.Zero;
        _things.Scale = Vector2.One / character.GetGlobalTransform().Scale;
        _hitbox = character.Hitbox;
        _hitbox.SetAnchorsPreset(Control.LayoutPreset.TopLeft);

        if (!isMe)
        {
            _block = new StoneBlock("CsUiSeat", Skin.Flat(character.Player.Character.NameColor));
            _block.Material.SetShaderParameter("health", Vector4.Zero);
            _block.Material.SetShaderParameter("health_color", new Color("b8f5fa"));
            _things.AddChild(_block.Node);
            _top = new Node2D();
            _things.AddChild(_top);
            _top.AddChild(new TextureRect
            {
                Texture = character.Player.Character.IconTexture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = Vector2.One * PictureSize,
                Position = -Vector2.One * PictureSize / 2f,
            });
            _name = new Label
            {
                Text = PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform, character.Player.NetId),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = NameSize,
            };
            _name.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
            _name.AddThemeFontSizeOverride("font_size", 18);
            _things.AddChild(_name);
            Paper.PrintTitle(_name, NameColor);
        }

        _things.AddChild(_mark);
        _tile.Position = -Vector2.One * TileSize / 2f;
        _mark.AddChild(_tile);
        _mark.AddChild(_picture);
    }

    /// <summary>The middle of the screen is at this point of the parent of the characters.</summary>
    public void Place(Vector2 middle)
    {
        Vector2 stage = _place + new Vector2(TableView.PanAt(_place.Y), 0f);
        _container.Position = stage + middle;
        LieOn(_mark, stage + _tileOffset, stage);
        if (_block == null)
        {
            _hitbox.Size = Vector2.Zero;
            return;
        }
        Rect2 disc = _block.Place(stage, Radius, stage);
        LieOn(_top!, stage, stage);
        _hitbox.Position = disc.Position - stage;
        _hitbox.Size = disc.Size;
        _name!.Position = new Vector2(-NameSize.X / 2f, disc.End.Y - stage.Y + 2f);
    }

    private static void LieOn(Node2D thing, Vector2 at, Vector2 parent)
    {
        Vector2 scale = TableView.Lying(1f, at.Y);
        thing.Transform = new Transform2D(
            new Vector2(scale.X, 0f), new Vector2(TableView.ShearAt(at) * scale.Y, scale.Y), at - parent);
    }

    public void SetLit(bool isLit) => _block?.Material.SetShaderParameter(Lit, isLit ? 1f : 0f);

    public void ShowThought(RestSiteOption? option)
    {
        if (!_hasChosen)
        {
            Show(option);
        }
    }

    public void ShowChoice(RestSiteOption option)
    {
        _hasChosen = true;
        Show(option);
        _block?.Node.CreateTween().TweenProperty(_block.Material, Ring, new Vector4(1f, 1f, 0f, 1f), RingTime);
    }

    private void Show(RestSiteOption? option)
    {
        if (_shown == option)
        {
            return;
        }
        _shown = option;
        _fade?.Kill();
        if (option == null)
        {
            _fade = _mark.CreateTween();
            _fade.TweenInterval(Patience);
            _fade.TweenProperty(_mark, "modulate:a", 0f, FadeTime);
            return;
        }
        RestPrint print = RestPrint.Of(option);
        ((ShaderMaterial)_tile.Material).SetShaderParameter(FlatColor, print.Color);
        print.On(_picture, TileSize * TilePart);
        _mark.Modulate = Colors.White;
    }
}
