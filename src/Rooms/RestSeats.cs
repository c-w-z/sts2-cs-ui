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
/// The players at the rest site, who stand on blocks on the table. The vanilla characters stay as the places where effects
/// appear and where other players can be targeted, but their paintings are not shown.
/// </summary>
[HarmonyPatch(typeof(NRestSiteCharacter))]
internal static class RestSeats
{
    private const float Row = -290f;
    private const float Pitch = 250f;

    private static readonly ConditionalWeakTable<NRestSiteCharacter, RestSeat> Seats = new();

    public static RestSeat? Of(NRestSiteCharacter character) =>
        Seats.TryGetValue(character, out RestSeat? seat) ? seat : null;

    /// <summary>Shows that something can be given to the other players.</summary>
    public static void Invite(NRestSiteRoom room, bool isInvited)
    {
        foreach (NRestSiteCharacter character in room.Characters)
        {
            Of(character)?.Invite(isInvited);
        }
    }

    public static List<RestSeat> Take(NRestSiteRoom room)
    {
        List<RestSeat> seats = new();
        int others = room.Characters.Count(character => !LocalContext.IsMe(character.Player));
        int index = 0;
        foreach (NRestSiteCharacter character in room.Characters)
        {
            Vector2? place = LocalContext.IsMe(character.Player)
                ? null
                : new Vector2((index++ - (others - 1) / 2f) * Pitch, Row);
            RestSeat seat = new(character, place);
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

    private static void SetLit(NRestSiteCharacter character, bool isLit) => Of(character)?.SetLit(isLit);
}

/// <summary>
/// The block of one player, with the character on it. The option that the player points at is a small tile on its corner.
/// Once it is chosen, the tile stays there and the ring is closed. The own player already has a block, so only the tile is
/// added next to it.
/// </summary>
internal sealed class RestSeat
{
    // At the far side everyone is smaller than the own character, and below the edge of the table.
    private const float Scale = 0.75f;
    private const float Radius = 76f;
    private const float LargestHeight = 215f;
    private const float PicturePart = 1.346f;
    private const float TileSize = 54f;
    // Of the picture on the tile, inside of its frame.
    private const float TilePart = 0.83f;
    private static readonly Vector2 TileOffset = new(58f, 30f);
    // Next to the ring, which would cover it.
    private static readonly Vector2 OwnTileOffset = new(140f, 16f);
    // On the cloth, where everything looks lower than it is.
    private static readonly Vector2 NameSize = new(220f, 36f);
    private const float NameGap = 4f;

    // A pointer that crosses the gap between two options does not make the tile flicker.
    private const float Patience = 0.5f;
    private const float FadeTime = 0.2f;

    private const float InvitingLight = 0.4f;
    private const float FlashTime = 0.08f;
    private const float GlowTime = 0.6f;
    private const string HealingScene = "vfx_cross_heal";

    private readonly Control _container;
    private readonly Control _things;
    private readonly Control _hitbox;
    private readonly Vector2? _place;
    private readonly LyingVerb? _verb;
    private readonly StandingFigure? _figure;
    private readonly float _scale;
    private readonly Node2D _mark = new() { Name = "CsUiChoice", Modulate = Colors.Transparent };
    private readonly ColorRect _tile = Aspects.MakeTile(TileSize);
    private readonly TextureRect _picture = RestPrint.MakePicture();
    private RestSiteOption? _shown;
    private bool _hasChosen;
    private bool _isLit;
    private bool _isInvited;
    private Tween? _fade;
    private Tween? _flash;

    /// <summary>Without a place, it is the own player, whose block is the <see cref="PlayerToken"/>.</summary>
    public RestSeat(NRestSiteCharacter character, Vector2? place)
    {
        _container = character.GetParent<Control>();
        _place = place;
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

        if (place != null)
        {
            _verb = new LyingVerb(_things, "CsUiSeat", Skin.Flat(character.Player.Character.NameColor));
            _figure = StandingFigure.On(_verb, _things, character.Player);
            if (_figure == null)
            {
                _verb.Print(character.Player.Character.IconTexture, PicturePart);
            }
            else
            {
                _scale = Mathf.Min(Scale, Mathf.Min(Radius / _figure.Radius, LargestHeight / _figure.Height));
            }
            Label name = new()
            {
                Text = PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform, character.Player.NetId),
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = NameSize,
            };
            name.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
            name.AddThemeFontSizeOverride("font_size", 24);
            _verb.PrintOnCloth(name, NameGap);
            Paper.PrintTitle(name, Skin.LightText);
        }

        // Vanilla shows green crosses on whoever is healed by another player.
        character.ChildEnteredTree += child =>
        {
            if (child is CanvasItem effect && child.SceneFilePath.Contains(HealingScene))
            {
                effect.Visible = false;
                Flash();
            }
        };
        _things.AddChild(_mark);
        _tile.Position = -Vector2.One * TileSize / 2f;
        _mark.AddChild(_tile);
        _mark.AddChild(_picture);
    }

    /// <summary>The middle of the screen is at this point of the parent of the characters.</summary>
    public void Place(Vector2 middle)
    {
        Vector2 stage = _place ?? PlayerToken.AtWidth(middle.X * 2f);
        stage.X += TableView.PanAt(stage.Y);
        _container.Position = stage + middle;
        _mark.Transform = TableView.LyingAt(stage + (_verb == null ? OwnTileOffset : TileOffset)).Translated(-stage);
        if (_verb == null)
        {
            _hitbox.Size = Vector2.Zero;
            return;
        }
        Rect2 area = _verb.Place(stage, Radius, stage);
        area.Position -= stage;
        if (_figure != null)
        {
            _figure.Place(Vector2.Zero, _scale);
            area = area.Merge(_figure.Area);
        }
        _hitbox.Position = area.Position;
        _hitbox.Size = area.Size;
    }

    /// <summary>The middle of the top of the block on the screen.</summary>
    public Vector2 Middle => _verb?.Top.GlobalPosition ?? _container.GlobalPosition;

    public void SetLit(bool isLit)
    {
        _isLit = isLit;
        Shine();
    }

    public void Invite(bool isInvited)
    {
        _isInvited = isInvited;
        Shine();
    }

    /// <summary>Lights up for a moment, when something falls into it.</summary>
    public void Flash()
    {
        if (_verb == null)
        {
            return;
        }
        _flash?.Kill();
        Callable glow = Callable.From<float>(light => _verb.Light = light);
        _flash = _things.CreateTween();
        _flash.TweenMethod(glow, _verb.Light, 1f, FlashTime);
        _flash.TweenMethod(glow, 1f, 0f, GlowTime);
        _flash.TweenCallback(Callable.From(Shine));
    }

    private void Shine()
    {
        if (_verb != null)
        {
            _flash?.Kill();
            _verb.Light = _isLit ? 1f : _isInvited ? InvitingLight : 0f;
        }
    }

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
        _verb?.CloseRing(true);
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
        Aspects.Print(_tile, print.Color, print.Ground);
        print.On(_picture, TileSize * TilePart);
        _mark.Modulate = Colors.White;
    }
}
