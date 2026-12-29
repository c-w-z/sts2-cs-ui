using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>
/// Stands creatures on verb blocks. The rim of the disc under a block is the creature's health bar, and the block lights
/// up instead of the vanilla corner brackets when the creature is targeted. The pointer finds the creature on its disc too.
/// </summary>
[HarmonyPatch]
internal static class CreatureBases
{
    private const float MinRadius = 92f;
    private const float MaxRadius = 168f;
    private const float WidthToRadius = 0.42f;
    private const float RadiusPadding = 26f;

    /// <summary>Every player has the same block, whatever the character looks like.</summary>
    public const float PlayerRadius = 130f;

    // Summons of mods are small and many. They take the room that others leave.
    private const float MinSummonRadius = 54f;
    private const float SmallestSummonRadius = 42f;
    private const float SummonDisplayScale = 0.76f;

    // The part of the width of the disc where the pointer finds the creature. The corners around a disc are not part of it.
    private const float TouchWidth = 0.86f;

    // Discs of neighbors shrink until they are this far apart.
    private const float Gap = 22f;

    /// <summary>The feet stand a little in front of the middle of the block.</summary>
    public const float FeetForward = 10f;

    // The health plate needs some width even on small discs.
    private const float MinHalfDisplay = 84f;

    // The resting height of the state display below the creature's feet.
    private const float DisplayY = 7f;

    private static readonly NodePath LitProperty = "material:shader_parameter/lit";
    private static readonly Color EnemyColor = new("d5cba8");

    private static readonly List<Base> Bases = new();
    private static bool _isDirty;
    private static bool _isArranging;

    private sealed class Base
    {
        public required NCreature Creature { get; init; }

        /// <summary>The vanilla state display. Other mods may put it into a node of their own.</summary>
        public required NCreatureStateDisplay Display { get; init; }
        public required StoneBlock Block { get; init; }
        public required HealthRing Ring { get; init; }

        /// <summary>What the vanilla state display is laid out for: a strip as wide as the disc.</summary>
        public required Control Bounds { get; init; }

        /// <summary>Lies over the disc. It is a child of the vanilla hitbox, which gets everything that the pointer does here.</summary>
        public required Control Touch { get; init; }

        public bool IsSummon => Creature.Entity is { PetOwner: not null, Monster: not Osty };

        /// <summary>The front of the disc, in the creature's coordinates.</summary>
        public float Front { get; set; }
        public bool IsLeaving { get; set; }

        public bool IsAlive => GodotObject.IsInstanceValid(Creature) && Creature.IsInsideTree()
            && GodotObject.IsInstanceValid(Block.Node) && Block.Node.IsInsideTree();
    }

    /// <summary>Only for rooms with a table. Pets that fly or only accompany their owner have no base.</summary>
    public static void Add(NCombatRoom room, NCreature creature)
    {
        Creature entity = creature.Entity;
        if (Find(creature) != null || TablePatch.TableOf(room) is not { } table
#if GAME_111
            || entity.Monster is { IsHealthBarVisible: false })
#else
            || entity.Monster is Wuppy or { IsInteractable: false })
#endif
        {
            return;
        }

        StoneBlock block = new("CsUiBase", ColorOf(creature));
        block.Material.SetShaderParameter("occupied", 1f);
        block.Material.SetShaderParameter("lit", 0f);
        table.AddChild(block.Node);
        Control bounds = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        creature.AddChild(bounds);
        Control touch = new() { Name = "CsUiTouch", MouseFilter = Control.MouseFilterEnum.Pass };
        creature.Hitbox.AddChild(touch);
        Base slab = new()
        {
            Creature = creature,
            Display = creature.GetNode<NCreatureStateDisplay>("%HealthBar"),
            Block = block,
            Ring = new HealthRing(creature.GetNode<NHealthBar>("%HealthBar/%HealthBar"), block.Material),
            Bounds = bounds,
            Touch = touch,
        };
        Bases.Add(slab);

        creature.GetNode<Control>("%SelectionReticle").Visible = false;
        creature.ItemRectChanged += MarkDirty;
        creature.TreeExiting += () =>
        {
            Bases.Remove(slab);
            _isDirty = true;
            if (GodotObject.IsInstanceValid(block.Node))
            {
                block.Node.QueueFree();
            }
        };
        Arrange();
    }

    /// <summary>The radius of the disc for a creature with enough room.</summary>
    private static float RadiusFor(Base slab)
    {
        float radius = slab.Creature.Hitbox.Size.X * WidthToRadius + RadiusPadding;
        return slab.Creature.Entity.IsPlayer ? PlayerRadius
            : Mathf.Clamp(radius, slab.IsSummon ? MinSummonRadius : MinRadius, MaxRadius);
    }

    /// <summary>The color of a creature's verb: the pool color for players and their pets, bone for enemies.</summary>
    public static Color ColorOf(NCreature creature)
    {
        Creature entity = creature.Entity;
        return (entity.Player ?? entity.PetOwner) is { } player
            ? Skin.Flat(player.Character.CardPool.DeckEntryCardColor)
            : EnemyColor;
    }

    /// <summary>Runs every frame of a fight.</summary>
    public static void Update()
    {
        if (_isDirty)
        {
            Arrange();
        }
        foreach (Base slab in Bases)
        {
            if (!slab.IsAlive)
            {
                continue;
            }
            slab.Ring.Update();
            // Vanilla does this to creatures that cannot be chosen.
            slab.Touch.Visible = slab.Creature.Hitbox.MouseFilter != Control.MouseFilterEnum.Ignore;
            TableView.ShearInPlace(slab.Display.GetNode<Control>("%PowerContainer"));
            TableView.ShearInPlace(slab.Display.GetNode<Control>("%NameplateContainer"));
        }
    }

    /// <summary>Call this after moving creatures.</summary>
    public static void MarkDirty() => _isDirty = true;

    /// <summary>Puts every block under its creature's feet, with discs as large as their neighbors allow.</summary>
    private static void Arrange()
    {
        _isDirty = false;
        List<Base> standing = Bases.FindAll(slab => slab.IsAlive && !slab.IsLeaving);
        Vector2[] feet = new Vector2[standing.Count];
        float[] wanted = new float[standing.Count];
        for (int i = 0; i < standing.Count; i++)
        {
            Control body = standing[i].Creature.Hitbox;
            Transform2D toStage = ToStage(standing[i]);
            feet[i] = toStage * new Vector2(body.Position.X + body.Size.X / 2f, 0f);
            wanted[i] = RadiusFor(standing[i]) * toStage.Scale.X;
        }
        float[] radii = new float[standing.Count];
        Fit(isSummon: false);
        Fit(isSummon: true);

        _isArranging = true;
        for (int i = 0; i < standing.Count; i++)
        {
            Place(standing[i], feet[i] - new Vector2(0f, FeetForward), radii[i]);
        }
        _isArranging = false;

        // Nearer blocks cover farther ones.
        standing.Sort((a, b) => a.Block.Node.Position.Y.CompareTo(b.Block.Node.Position.Y));
        foreach (Base slab in standing)
        {
            slab.Block.Node.GetParent().MoveChild(slab.Block.Node, -1);
        }

        void Fit(bool isSummon)
        {
            for (int i = 0; i < standing.Count; i++)
            {
                if (standing[i].IsSummon != isSummon)
                {
                    continue;
                }
                float radius = wanted[i];
                for (int j = 0; j < standing.Count; j++)
                {
                    if (j == i || (standing[j].IsSummon && !isSummon))
                    {
                        continue;
                    }
                    Vector2 apart = feet[j] - feet[i];
                    apart.Y /= TableView.FlatnessAt(feet[i].Y);
                    float room = apart.Length() - Gap;
                    radius = Mathf.Min(radius, standing[j].IsSummon == isSummon
                        ? room * wanted[i] / (wanted[i] + wanted[j])
                        : room - radii[j]);
                }
                radii[i] = Mathf.Max(radius, isSummon ? SmallestSummonRadius : MinRadius * 0.5f);
            }
        }
    }

    private static void Place(Base slab, Vector2 feet, float radius)
    {
        Rect2 disc = slab.Block.Place(feet, radius, -slab.Block.Node.GetParent<Control>().Size / 2f);
        float half = slab.IsSummon ? radius : Mathf.Max(radius * 0.72f, MinHalfDisplay);
        Transform2D toCreature = ToStage(slab).AffineInverse();
        Vector2 front = slab.Block.Front;
        slab.Front = (toCreature * front).Y;
        slab.Bounds.Position = (toCreature * new Vector2(front.X - half, front.Y)) with { Y = 0f };
        slab.Bounds.Size = new Vector2(half * 2f * toCreature.Scale.X, 1f);
        Rect2 touch = slab.Creature.Hitbox.GetTransform().AffineInverse() * (toCreature
            * new Rect2(feet.X - radius * TouchWidth, disc.Position.Y, radius * TouchWidth * 2f, disc.Size.Y));
        (slab.Touch.Position, slab.Touch.Size) = (touch.Position, touch.Size);
        slab.Display.SetCreatureBounds(slab.Creature.Hitbox);
    }

    /// <summary>From a creature's coordinates to stage pixels, where it is drawn. The table moves and shakes with the creatures.</summary>
    private static Transform2D ToStage(Base slab)
    {
        Control table = slab.Block.Node.GetParent<Control>();
        Transform2D toTable = table.GetGlobalTransform().AffineInverse() * slab.Creature.GetGlobalTransform();
        return toTable.Translated(PlayerEntrance.OffsetOf(slab.Creature) - table.Size / 2f);
    }

    private static Base? Find(NCreature creature) => Bases.Find(slab => slab.Creature == creature && slab.IsAlive);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
    private static void AfterAddCreature(NCombatRoom __instance, Creature creature)
    {
        if (__instance.GetCreatureNode(creature) is { } node)
        {
            Add(__instance, node);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio")]
    private static void AfterAdjustCreatureScale(NCombatRoom __instance)
    {
        TablePatch.Center(__instance);
        MarkDirty();
    }

    // Runs whenever the size of a creature changes.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.SetCreatureBounds))]
    private static void BeforeSetCreatureBounds(NCreatureStateDisplay __instance, ref Control bounds)
    {
        if (Bases.Find(slab => slab.Display == __instance && slab.IsAlive) is not { } slab)
        {
            return;
        }
        if (!_isArranging)
        {
            MarkDirty();
        }
        bounds = slab.Bounds;

        // Numbers and icons keep their size on the screen when the camera moves back.
        Transform2D toStage = ToStage(slab);
        float unit = (slab.IsSummon ? SummonDisplayScale : 1f) / toStage.Scale.X;
        Vector2 lying = TableView.Lying(unit, toStage.Origin.Y);

        // The plate sits on the rim, in front of the block. Powers and the name follow below it.
        SetRow(__instance, "%HealthBar", slab.Front - HealthRing.PlateHeight / 2f);
        SetRow(__instance, "%PowerContainer", slab.Front + 26f * unit);
        SetRow(__instance, "%NameplateContainer", slab.Front + 32f * unit);
        __instance.GetNode<Control>("%PowerContainer").Scale = lying;
        Control nameplate = __instance.GetNode<Control>("%NameplateContainer");
        nameplate.PivotOffset = new Vector2(bounds.Size.X / 2f, 0f);
        nameplate.Scale = lying;
        slab.Ring.Lay(lying);
    }

    // Vanilla makes the bars of enemies wider than their bounds, but forgets the zoom when it moves them back to the middle.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.UpdateLayoutForCreatureBounds))]
    private static void AfterHealthBarLayout(NHealthBar __instance, Control bounds)
    {
        Control bar = __instance.HpBarContainer;
        float zoom = __instance.GetGlobalTransform().Scale.X;
        bar.GlobalPosition = bar.GlobalPosition with { X = Mathf.Lerp(bounds.GlobalPosition.X, bar.GlobalPosition.X, zoom) };
    }

    private static void SetRow(NCreatureStateDisplay display, NodePath path, float y)
    {
        Control part = display.GetNode<Control>(path);
        part.Position = part.Position with { Y = y - DisplayY };
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.ShowSingleSelectReticle))]
    private static void AfterShowReticle(NCreature __instance) => Light(__instance, 1f);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.HideSingleSelectReticle))]
    private static void AfterHideReticle(NCreature __instance, bool ____isInMultiselect)
    {
        if (!____isInMultiselect)
        {
            Light(__instance, 0f);
        }
    }

    private static void Light(NCreature creature, float lit)
    {
        if (Find(creature) is { } slab)
        {
            slab.Block.Node.CreateTween().TweenProperty(slab.Block.Node, LitProperty, lit, 0.15);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static void AfterStartDeathAnim(NCreature __instance, bool shouldRemove)
    {
        if (shouldRemove && Find(__instance) is { } slab)
        {
            slab.IsLeaving = true;
            slab.Block.Node.CreateTween().TweenProperty(slab.Block.Node, "modulate:a", 0f, 0.6);
        }
    }
}

/// <summary>
/// Shows a vanilla health bar as a ring. The vanilla strips stay in the tree, invisible, so that the previews of poison
/// and doom and the trail of damage keep their logic, and the ring copies what they show.
/// </summary>
internal sealed class HealthRing
{
    /// <summary>The height of the number plate before the table flattens it.</summary>
    public const float PlateHeight = 36f;

    private const int NumberSize = 27;
    private const float PlatePadding = 15f;

    private static readonly StringName Health = "health";
    private static readonly StringName HealthColor = "health_color";
    private static readonly StringName Guarded = "guarded";

    private readonly ShaderMaterial _material;
    private readonly Control _strips;
    private readonly Control _current;
    private readonly Control _poison;
    private readonly Control _doom;
    private readonly Control _trail;
    private readonly Control _blockOutline;
    private readonly Control _blockBadge;
    private readonly Label _number;
    private readonly Panel _plate;

    private Vector4 _shown = new(-1f, 0f, 0f, 0f);
    private Color _shownColor;
    private bool? _isGuarded;

    public HealthRing(NHealthBar bar, ShaderMaterial material)
    {
        _material = material;
        _strips = bar.GetNode<Control>("%HpForegroundContainer");
        _current = bar.GetNode<Control>("%HpForeground");
        _poison = bar.GetNode<Control>("%PoisonForeground");
        _doom = bar.GetNode<Control>("%DoomForeground");
        _trail = bar.GetNode<Control>("%HpMiddleground");
        _blockOutline = bar.GetNode<Control>("%BlockOutline");
        _blockBadge = bar.GetNode<Control>("%BlockContainer");
        _number = bar.GetNode<Label>("%HpLabel");

        Control container = bar.GetNode<Control>("%HpBarContainer");
        container.Size = container.Size with { Y = PlateHeight };
        container.GetNode<Control>("HpBackground").Visible = false;
        _strips.Visible = false;
        _blockOutline.SelfModulate = Colors.Transparent;
        _blockBadge.Position = _blockBadge.Position with { Y = (PlateHeight - _blockBadge.Size.Y) / 2f };
        // Vanilla overlaps the strips a little to hide the round ends of their texture.
        ((NinePatchRect)_poison).PatchMarginLeft = 0;
        ((NinePatchRect)_doom).PatchMarginRight = 0;

        _number.AddThemeFontSizeOverride("font_size", NumberSize);
        _plate = new Panel { ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _plate.AddThemeStyleboxOverride("panel", Skin.Plate);
        _number.AddChild(_plate);
    }

    public void Lay(Vector2 scale)
    {
        foreach (Control part in new[] { _number, _blockBadge })
        {
            part.PivotOffset = part.Size / 2f;
            part.Scale = scale;
        }
    }

    public void Update()
    {
        float width = Mathf.Max(_strips.Size.X, 1f);
        bool isPoisoned = _poison.Visible;
        // One of the strips is hidden when the poison or doom is lethal.
        bool isAlive = _current.Visible || isPoisoned || _doom.Visible;
        float current = !isAlive ? 0f : End(isPoisoned ? _poison : _current, width);
        Vector4 shown = new(
            current,
            _current.Visible ? End(_current, width) : 0f,
            _doom.Visible ? End(_doom, width) : 0f,
            _trail.Visible ? End(_trail, width) : 0f);
        if (!shown.IsEqualApprox(_shown))
        {
            _shown = shown;
            _material.SetShaderParameter(Health, shown);
        }
        if (_current.SelfModulate != _shownColor)
        {
            _shownColor = _current.SelfModulate;
            // Block has a ring of its own, so the health keeps its color.
            _material.SetShaderParameter(
                HealthColor, _shownColor == HealthBarPatches.Steel ? HealthBarPatches.Coral : _shownColor);
        }
        if (_blockOutline.Visible != _isGuarded)
        {
            _isGuarded = _blockOutline.Visible;
            _material.SetShaderParameter(Guarded, _blockOutline.Visible ? 1f : 0f);
        }

        float text = _number.GetThemeFont("font")
            .GetStringSize(_number.Text, HorizontalAlignment.Left, -1, _number.GetThemeFontSize("font_size")).X;
        Vector2 plate = new(text + PlatePadding * 2f, PlateHeight);
        _plate.Size = plate;
        _plate.Position = (_number.Size - plate) / 2f;
        TableView.ShearInPlace(_number);
        TableView.ShearInPlace(_blockBadge);
    }

    private static float End(Control strip, float width) => Math.Clamp((width + strip.OffsetRight) / width, 0f, 1f);
}
