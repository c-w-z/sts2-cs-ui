using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>
/// The health that the player gives to someone else at a rest site, as a small card instead of the vanilla arrow. It comes
/// out of the verb and is held by the pointer. Above the block of a player it shows how much it heals, and falls into it
/// once the player is chosen. Without a choice it goes back into the verb.
/// </summary>
internal sealed class MendingCard
{
    private const float SmallestScale = 0.3f;
    // Seconds until it is in the block or in the verb.
    private const float SinkTime = 0.28f;
    // From the middle of a block to the middle of the card above it, and from the verb while a controller has no target.
    private static readonly Vector2 AboveSeat = new(0f, -104f);
    private static readonly Vector2 AboveVerb = new(0f, -150f);
    private const float SeatScale = 1f;

    private readonly string _title;
    private readonly Vector2 _verb;
    private readonly bool _isHeldByPointer;
    private readonly Control _holder;
    private readonly SmallCard _card;
    private readonly SceneTree _tree;
    private Player? _shown;
    private Vector2 _at;
    private Vector2 _goal;
    private float _sinking = -1f;
    private RestSeat? _receiver;

    private MendingCard(MendRestSiteOption option, NRestSiteRoom room, bool isHeldByPointer)
    {
        _title = option.Title.GetFormattedText();
        _verb = RestVerbs.VerbOf(room.GetButtonForOption(option)!)!.Middle;
        _isHeldByPointer = isHeldByPointer;
        Glyph drawing = LicensedArt.Health;
        (_holder, _card) = FlyingCard.Make(
            RelicFrame.Of(NRun.Instance!.GlobalUi),
            "CsUiMending",
            ResourceLoader.Load<Font>(WareCard.FontPath),
            SmallCard.MakePicture(drawing));
        // It is under the pointer, which looks for a player.
        _holder.MouseFilter = Control.MouseFilterEnum.Ignore;
        Layers.Put(_holder, Layers.Held);
        _card.Print(_title, drawing.Color, drawing.Ground);
        _card.Put(_verb, Vector2.One * SmallestScale, 0f);
        _card.Pop();
        _tree = _holder.GetTree();
        _tree.ProcessFrame += Update;
        RestSeats.Invite(room, true);
        TaskHelper.RunSafely(WaitForChoice(room));
    }

    /// <summary>Takes the place of the arrow, which vanilla just started to draw.</summary>
    public static void Start(MendRestSiteOption option, bool usesController)
    {
        if (NRestSiteRoom.Instance is not { } room)
        {
            return;
        }
        NTargetManager.Instance.GetNode<CanvasItem>("TargetingArrow").Visible = false;
        if (!usesController)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        _ = new MendingCard(option, room, !usesController);
    }

    private static Player? PlayerOf(Node? node) => node switch
    {
        NRestSiteCharacter character => character.Player,
        NMultiplayerPlayerState plate => plate.Player,
        _ => null,
    };

    private async Task WaitForChoice(NRestSiteRoom room)
    {
        Node? chosen = await NTargetManager.Instance.SelectionFinished();
        if (GodotObject.IsInstanceValid(room))
        {
            RestSeats.Invite(room, false);
        }
        _receiver = chosen is NRestSiteCharacter character ? RestSeats.Of(character) : null;
        _goal = _receiver?.Middle ?? (chosen is Control plate ? plate.GetGlobalRect().GetCenter() : _verb);
        _sinking = 0f;
    }

    private void Update()
    {
        if (!GodotObject.IsInstanceValid(_holder) || !_holder.IsInsideTree())
        {
            _tree.ProcessFrame -= Update;
            return;
        }
        float delta = (float)_holder.GetProcessDeltaTime();
        if (_sinking >= 0f)
        {
            Sink(delta);
            return;
        }
        Node? target = TableDrag.Target;
        Show(PlayerOf(target));
        RestSeat? seat = target is NRestSiteCharacter character ? RestSeats.Of(character) : null;
        _at = seat != null ? seat.Middle + AboveSeat
            : _isHeldByPointer ? _holder.GetViewport().GetMousePosition()
            : target is Control plate ? plate.GetGlobalRect().GetCenter()
            : _verb + AboveVerb;
        _card.Carry(_at, Vector2.One * (seat != null ? SeatScale : SmallCard.LiftedScale), 0f, delta);
    }

    private void Show(Player? player)
    {
        if (_shown == player)
        {
            return;
        }
        _shown = player;
        Glyph drawing = LicensedArt.Health;
        string text = player == null ? _title : $"+{(int)MendRestSiteOption.GetHealAmount(player)}";
        _card.Print(text, drawing.Color, drawing.Ground);
    }

    private void Sink(float delta)
    {
        _sinking += delta;
        float way = Mathf.Min(_sinking / SinkTime, 1f);
        _card.Put(_at.Lerp(_goal, way * way), Vector2.One * Mathf.Lerp(SeatScale, SmallestScale, way), 0f);
        _holder.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(2f - 2f * way, 0f, 1f));
        if (way == 1f)
        {
            _receiver?.Flash();
            _tree.ProcessFrame -= Update;
            _holder.QueueFree();
        }
    }
}

[HarmonyPatch(typeof(NTargetManager), nameof(NTargetManager.StartTargeting), typeof(TargetType), typeof(Vector2),
    typeof(TargetMode), typeof(Func<bool>), typeof(Func<Node, bool>))]
internal static class MendingPatch
{
    private static void Postfix(TargetMode startingMode, Func<Node, bool>? nodeFilter)
    {
        // Only the option itself tells what the player aims with.
        if (nodeFilter?.Target is MendRestSiteOption option)
        {
            MendingCard.Start(option, startingMode == TargetMode.Controller);
        }
    }
}
