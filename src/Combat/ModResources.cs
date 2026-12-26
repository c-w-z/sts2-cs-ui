using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// The resources that other mods add with RitsuLib. It does not have to be installed, so everything here goes through
/// reflection, and a counter that does not look as expected stays the way it is.
/// </summary>
[HarmonyPatch]
internal static class ModResources
{
    private const string Library = "STS2-RitsuLib";
    private const string CounterName = "NSecondaryResourceCounter";
    private const string RowName = "NSecondaryResourceCounterRow";
    private const string CostName = "NSecondaryResourceCardCostUi";
    private const string Resources = "STS2RitsuLib.Combat.SecondaryResources.";
    private const string FreePlay = "STS2RitsuLib.Cards.FreePlay.FreePlayBindingRegistry";

    // Mods are loaded in any order, but all of them before the first card is shown.
    private static readonly Lazy<bool> IsInstalled = new(() =>
        AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name!.StartsWith(Library)));

    /// <summary>Calls back for every resource with a counter, also for those that appear later in the fight.</summary>
    public static void Find(NCombatUi ui, Player player, Action<EnergyKind> add)
    {
        if (IsInstalled.Value)
        {
            FindIn(ui, node =>
            {
                if (Counter.Read(node, player) is { } counter)
                {
                    add(counter.MakeKind(ui));
                }
            });
        }
    }

    private static void FindIn(Node node, Action<Control> found)
    {
        string name = node.GetType().Name;
        if (name == CounterName)
        {
            found((Control)node);
            return;
        }
        foreach (Node child in node.GetChildren())
        {
            FindIn(child, found);
        }
        // A row makes its counters when their resources are first gained. They are empty until they are ready.
        if (name == RowName && node.GetChildCount() > 0)
        {
            node.GetChild(0).ChildEnteredTree += child => Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(child) && child.IsInsideTree())
                {
                    FindIn(child, found);
                }
            }).CallDeferred();
        }
    }

    // Mods put these costs where they look right on a vanilla card. Here they follow the stars.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last - 100)]
    [HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
    private static void AfterUpdateVisuals(NCard __instance) => PlaceCosts(__instance);

    /// <summary>Puts what a card costs in these resources into a column with its stars.</summary>
    public static void PlaceCosts(NCard card)
    {
        if (!IsInstalled.Value || !card.IsNodeReady())
        {
            return;
        }
        Control star = card.GetNode<Control>("%StarIcon");
        float size = star.Size.Y * star.Scale.Y;
        Vector2 middle = star.Position + star.PivotOffset + new Vector2(0f, star.Visible ? size : 0f);
        foreach (Control cost in star.GetParent().GetChildren().OfType<Control>())
        {
            if (cost.GetType().Name == CostName && cost.Visible)
            {
                cost.PivotOffset = cost.Size / 2f;
                cost.Scale = Vector2.One * size / cost.Size.Y;
                cost.Position = middle - cost.PivotOffset;
                middle.Y += size;
            }
        }
    }

    /// <summary>What a counter of RitsuLib shows.</summary>
    private sealed class Counter
    {
        private readonly Control _node;
        private readonly string _id;
        private readonly Texture2D? _icon;
        private readonly Func<int> _amount;
        private readonly FieldInfo _max;
        private readonly Func<int, int?, string>? _format;
        private readonly Func<CardModel, bool, AbstractModel?, object> _plan;
        private readonly Func<CardModel, bool> _isFree;

        private Counter(Control node, Player player)
        {
            Type type = node.GetType();
            Assembly library = type.Assembly;
            object definition = Get(node, Field(type, "_definition"));
            object style = Get(node, Field(type, "_style"));
            _node = node;
            _id = (string)Get(definition, Property(definition.GetType(), "Id"));
            _icon = (Texture2D?)Property(IconOf(node).GetType(), "Texture").GetValue(IconOf(node));
            _max = Field(type, "_maxAmount");
            _format = (Func<int, int?, string>?)Property(style.GetType(), "FormatAmount").GetValue(style);
            Func<Player, string, int> get = Method(library, Resources + "SecondaryResourceCmd", "Get", typeof(Player), typeof(string))
                .CreateDelegate<Func<Player, string, int>>();
            _amount = () => get(player, _id);
            _plan = Method(library, Resources + "SecondaryResourcePaymentResolver", "Plan",
                typeof(CardModel), typeof(bool), typeof(AbstractModel)).CreateDelegate<Func<CardModel, bool, AbstractModel?, object>>();
            _isFree = Method(library, FreePlay, "IsCardFreeForUpcomingPlay", typeof(CardModel))
                .CreateDelegate<Func<CardModel, bool>>();
        }

        /// <summary>Null for a version of RitsuLib that this mod does not know.</summary>
        public static Counter? Read(Control node, Player player)
        {
            try
            {
                return new Counter(node, player);
            }
            catch (Exception exception) when (exception is MissingMemberException or InvalidCastException or ArgumentException)
            {
                GD.PushWarning($"CsUi: a resource keeps the counter of its mod. {exception.Message}");
                return null;
            }
        }

        public EnergyKind MakeKind(NCombatUi ui)
        {
            // The icon has the tip, and is often larger than the counter or next to it.
            Control icon = IconOf(_node);
            (icon.Position, icon.Size) = (Vector2.Zero, SmallCard.Size);
            _node.Modulate = Colors.Transparent;
            return new EnergyKind(ui, _node, SmallCard.Size, () => _icon, _amount, Print, CostOf);
        }

        private string Print(int amount)
        {
            int? max = (int?)_max.GetValue(_node);
            return _format?.Invoke(amount, max) ?? (max == null ? $"{amount}" : $"{amount}/{max}");
        }

        private int CostOf(CardModel card)
        {
            object plan = _plan(card, _isFree(card), null);
            int cost = 0;
            foreach (object line in (IEnumerable)Get(plan, Property(plan.GetType(), "Lines")))
            {
                Type type = line.GetType();
                if ((string)Get(line, Property(type, "ResourceId")) == _id && !(bool)Get(line, Property(type, "IsFree")))
                {
                    cost += (int)Get(line, Property(type, "AmountToSpend"));
                }
            }
            return cost;
        }

        private static Control IconOf(Control node) => (Control)Get(node, Field(node.GetType(), "_icon"));

        private static object Get(object owner, MemberInfo member) =>
            (member is FieldInfo field ? field.GetValue(owner) : ((PropertyInfo)member).GetValue(owner))
            ?? throw new MissingMemberException(owner.GetType().Name, member.Name);

        private static FieldInfo Field(Type type, string name) =>
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingMemberException(type.Name, name);

        private static PropertyInfo Property(Type type, string name) =>
            type.GetProperty(name) ?? throw new MissingMemberException(type.Name, name);

        private static MethodInfo Method(Assembly library, string type, string name, params Type[] arguments) =>
            library.GetType(type)?.GetMethod(name, arguments) ?? throw new MissingMemberException(type, name);
    }
}
