#if GAME_111
global using NStandardMerchantRoom = MegaCrit.Sts2.Core.Nodes.Rooms.NMerchantRoom;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace CsUi;

/// <summary>
/// What version 0.115 of the game has and 0.111 does not, under the same names, so that the other files can be written
/// for 0.115. Delete this file together with <c>GAME_111</c> when the public version of the game has all of it.
/// </summary>
internal static class Game111
{
    private static readonly AccessTools.FieldRef<NPotionContainer, List<NPotionHolder>> PotionHolders =
        AccessTools.FieldRefAccess<NPotionContainer, List<NPotionHolder>>("_holders");

    private static readonly AccessTools.FieldRef<NTreasureRoomRelicCollection, List<NTreasureRoomRelicHolder>> RelicHolders =
        AccessTools.FieldRefAccess<NTreasureRoomRelicCollection, List<NTreasureRoomRelicHolder>>("_holdersInUse");
    private static readonly AccessTools.FieldRef<NMerchantInventory, NMerchantDialogue> Dialogue =
        AccessTools.FieldRefAccess<NMerchantInventory, NMerchantDialogue>("_merchantDialogue");

    private static readonly Action<NTopBar> LinkBar =
        AccessTools.MethodDelegate<Action<NTopBar>>(AccessTools.Method(typeof(NTopBar), "UpdateNavigation"));
    private static readonly Action<NPotionContainer> LinkPotions =
        AccessTools.MethodDelegate<Action<NPotionContainer>>(AccessTools.Method(typeof(NPotionContainer), "UpdateNavigation"));

    extension(NTopBar bar)
    {
        public void UpdateNavigation()
        {
            LinkBar(bar);
            LinkPotions(bar.PotionContainer);
        }

        public Container LeftContainer => bar.GetNode<Container>("LeftAlignedStuff");

        public Container RightContainer => bar.GetNode<Container>("RightAlignedStuff");

        public List<Control> GetAllNavigableElements() =>
        [
            .. new Control[] { bar.PortraitTip, bar.Hp, bar.Gold }
                .Concat(bar.PotionContainer.Holders)
                .Concat([bar.RoomIcon, bar.FloorIcon, bar.BossIcon])
                .Concat(bar.GetNode("%Modifiers").GetChildren().OfType<Control>())
                .Where(control => control.IsVisibleInTree()),
        ];
    }

    extension(NPotionContainer container)
    {
        public IReadOnlyList<NPotionHolder> Holders => PotionHolders(container);
    }

    extension(NPotionPopup)
    {
        public static bool CanEnableUseButton(PotionUsage usage, bool canUseInCombatNow, bool passesCustomUsabilityCheck) =>
            passesCustomUsabilityCheck && (usage == PotionUsage.AnyTime || (usage == PotionUsage.CombatOnly && canUseInCombatNow));
    }

    extension(RunManager manager)
    {
        public bool IsPotionUseLocked => false;
    }

    extension(LocManager manager)
    {
        public bool IsRtl => false;
    }

    extension(NTreasureRoomRelicCollection collection)
    {
        public IReadOnlyList<NTreasureRoomRelicHolder> HoldersInUse => RelicHolders(collection);
    }

    extension(NHotkeyManager manager)
    {
        public void PushHotkeyPressedBinding(string hotkey, Node owner, Action action, long sequence) =>
            manager.PushHotkeyPressedBinding(hotkey, action);

        public void RemoveHotkeyPressedBinding(string hotkey, Node owner, Action action) =>
            manager.RemoveHotkeyPressedBinding(hotkey, action);
    }

    extension(NMerchantInventory shop)
    {
        public async Task ShowOpenInventory()
        {
            await Cmd.Wait(0.75f);
            if (GodotObject.IsInstanceValid(shop))
            {
                SfxCmd.Play("event:/sfx/npcs/merchant/merchant_welcome");
                Dialogue(shop).ShowOnInventoryOpen();
            }
        }
    }

    extension(NHoverTipSet tips)
    {
        public static float hoverTipWidth => 360f;

        /// <summary>Vanilla only aligns tips with controls, so one stands in for the rectangle.</summary>
        public void SetAlignment(Rect2 globalRect, HoverTipAlignment alignment)
        {
            Control place = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
            tips.GetParent().AddChild(place);
            place.GlobalPosition = globalRect.Position;
            place.Size = globalRect.Size;
            if (globalRect.HasArea() && TipStack.Of(tips) is { } stack)
            {
                stack.Target = globalRect;
            }
            tips.SetAlignment(place, alignment);
            place.Free();
        }
    }
}

/// <summary>Keeps texts where the storage of 0.115 keeps them, so that they stay when the game is updated.</summary>
internal sealed class ModStorage
{
    // The hash of the id is a part of the name.
    private const string Folder = "mod_data/csui-46079b4272b328d5/data";

    private static readonly ModStorage Instance = new();

    public static ModStorage For(string _) => Instance;

    private static string PathOf(string name) =>
        ProjectSettings.GlobalizePath(UserDataPathProvider.GetAccountScopedBasePath(Folder)).PathJoin(name);

    public string? ReadText(string name)
    {
        try
        {
            string path = PathOf(name);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"CsUi cannot read {name}: {exception.Message}");
            return null;
        }
    }

    public void WriteText(string name, string text)
    {
        try
        {
            string path = PathOf(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"CsUi cannot write {name}: {exception.Message}");
        }
    }
}
#endif
