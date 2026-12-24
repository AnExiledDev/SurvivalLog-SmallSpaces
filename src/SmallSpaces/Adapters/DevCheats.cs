using System.Collections.Generic;
using System.ComponentModel;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using SmallSpaces.Core;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using ExiledToolkit.Game;

namespace SmallSpaces.Adapters;

/// <summary>
/// Test buttons for Cheat Menu's Mod tests tab. Cheat Menu finds this class by its name, so neither mod needs the other.
/// Each method is one button: its DisplayName is the label and its Description the help, as "English\nChinese". What
/// it returns is shown in Cheat Menu's log.
/// </summary>
public static class DevCheats
{
    private const string NotInGame = "load a save first";

    [DisplayName("Show pieces\n查看小空间家具")]
    [Description("Shows each piece the mod adds as the game has it now: storage, power, price, and whether you can craft it.\n显示游戏当前记录的每件家具：储物格、耗电、价格，以及现在能不能制作。")]
    public static string ShowPieces()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var furniture = config?._Config_Furniture_Dict;
        var effects = config?._Config_Effect_Dict;
        var bags = config?._Config_Bag_Dict;
        var recipes = config?._Config_ProductionList_Dict;
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var tool = world?._ToolTableManager;
        var skills = world?._ProficiencyManager;

        if (furniture == null || effects == null || bags == null || recipes == null || tool == null || skills == null) return NotInGame;

        var level = skills.GetLevel(ProficiencyType.Production);
        var lines = new List<string> { $"Production level {level}" };

        foreach (var kind in PieceRows.All)
        {
            var ids = kind.Ids;

            if (!furniture.ContainsKey(ids.Furniture) || !recipes.ContainsKey(ids.Recipe))
            {
                lines.Add($"{kind.Name}: not in the game's tables yet (furniture {ids.Furniture}, recipe {ids.Recipe})");

                continue;
            }

            var row = furniture[ids.Furniture];
            var needed = recipes[ids.Recipe].craft_level;
            var canCraft = level >= needed || tool._CraftUnlockedProductionIds_k__BackingField?.Contains(ids.Recipe) == true;
            var extras = kind.HasPower ? $", power {row.PowerCost}" : "";

            if (kind.IsFridge) extras += $", cold rate {row.ColdRate}";

            if (kind.HasBag && bags.ContainsKey(row.BagId) && bags[row.BagId].Size is { Count: 2 } size) extras += $", storage {size[0]} x {size[1]}";

            if (kind.IsSeat && effects.ContainsKey(PieceRows.NapId) && effects.ContainsKey(PieceRows.RestId))
                extras += $", nap {effects[PieceRows.NapId].FloatValue0} Stamina, rest {effects[PieceRows.RestId].ItemMoraleEnd} Morale";

            lines.Add($"{kind.Name}: furniture {ids.Furniture}{extras}, price {row.FurniturePrice}, recipe {ids.Recipe} {(canCraft ? "can be crafted" : $"needs Production level {needed}")}");
        }

        return string.Join("\n", lines);
    }

    [DisplayName("Unlock all recipes now\n立即解锁所有配方")]
    [Description("Unlocks the recipe of every piece the mod adds, at the workbench, now, whatever your Production level.\n不管生产等级多少，立即在工作台解锁本模组所有家具的配方。")]
    public static string UnlockAllRecipes()
    {
        var tool = GameSingleton.Existing<BattleLogicWorld>()?._ToolTableManager;
        var recipes = GameSingleton.Existing<ConfigManager>()?._Config_ProductionList_Dict;

        if (tool == null || recipes == null) return NotInGame;

        var added = new List<string>();

        foreach (var kind in PieceRows.All)
        {
            if (!recipes.ContainsKey(kind.Ids.Recipe)) return $"{kind.Name}: recipe {kind.Ids.Recipe} is not in the game's tables yet";
            if (tool._CraftUnlockedProductionIds_k__BackingField?.Contains(kind.Ids.Recipe) == true) continue;

            var ids = new Il2CppInts();

            ids.Add(kind.Ids.Recipe);
            tool.AddProductionCraftUnlocks(ids);
            added.Add(kind.Name);
        }

        return added.Count == 0 ? "all recipes were already unlocked" : $"unlocked now: {string.Join(", ", added)}";
    }
}
