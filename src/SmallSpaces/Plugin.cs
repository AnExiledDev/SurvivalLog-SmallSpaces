using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using HarmonyLib;
using SmallSpaces.Adapters;
using SmallSpaces.Core;

namespace SmallSpaces;

[BepInPlugin(Guid, "Small Spaces", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.smallspaces";
    private const string Version = "0.1.1";

    /// <summary>Exiled's Toolkit: applies each setting as soon as it changes, and reads the game's singletons safely.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.33.0";

    public override void Load()
    {
        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Small Spaces, then load your save. Every package this mod adds becomes a package the game has without the mod: a Mini Fridge becomes a Fridge, an Armchair becomes a Sofa, a Slim Washing Machine becomes a Washing Machine, and a Corner Shelf or Wall Cabinet becomes a Medium Storage Rack. That covers your bags, storage, the floor and anywhere else in the save. The shops also stop selling the pieces. Pieces you have placed or packed up are always saved that way, so they are already safe. Then save the game, quit, and remove SmallSpaces.dll. LogOutput.log lists what was changed. Turning this off again does not change the packages back.\n" +
            "移除小空间家具模组之前请先打开此项，然后读取存档。本模组的家具包裹都会变成游戏原有的家具：迷你冰箱变成双门冰箱，单人沙发变成沙发，窄身洗衣机变成洗衣机，墙角置物架和吊柜变成中型置物架。背包、储物、地上以及存档里其他地方的包裹都会处理，商店也不再出售这些家具。已摆放和已打包的家具本来就是这样保存的，不受影响。然后存档、退出游戏，再删除 SmallSpaces.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，包裹也不会变回来。");

        _returnPercent = Config.Bind("Dismantle", "ReturnPercent", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of its materials a piece gives back when you take it down, as a percent of its recipe. 50 is about half, like other furniture in the game. 0 gives nothing back and 100 gives back everything. The total is rounded down, but it is always at least one item unless this is 0. A piece whose Returns list is filled in gives back that list instead.\n" +
            "拆除本模组的家具时返还多少材料，按配方的百分比计。50 约为一半，和普通家具一样。0 什么都不返还，100 全部返还。总数向下取整，但只要不是 0，至少返还一件。填了 Returns 清单的家具按清单返还。",
            new AcceptableValueRange<int>(0, 100)));
        foreach (var kind in PieceRows.All) BindSettings(kind);

        LiveSettings.Watch(Config.Bind(PieceRows.CornerShelf.Section, "RightCorner", false,
            "Off, corner shelves fit a corner on their left. On, they are turned to fit a corner on their right. This changes every corner shelf in your home, including the ones already placed.\n" +
            "关闭时，墙角置物架适合左边的墙角。打开后，置物架会转过来，适合右边的墙角。家里所有的墙角置物架都会改变，包括已经摆好的。"), PieceRigs.SetCorner);

        // The Mod Manager asks right after it writes a value, before the live watch has copied it over, so read the
        // config itself.
        ModManagerAnswers.Settings = () => PieceRows.All.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the mod's packages into the game's furniture");
        });

        var tables = new PieceTables(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);

        SavePatches.Apply(hooks);
        TableWakes.Apply(hooks);
        ShopStock.Apply(hooks);
        UninstallPrep.Apply(hooks);
        PieceModel.Apply(hooks, message => Log.LogInfo(message));
        PieceRigs.Apply(hooks, message => Log.LogError(message));

        PieceTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);

        var iconPlaced = false;

        PieceTicker.Check = now =>
        {
            // The icons' folder is only known once the game runs.
            if (!iconPlaced)
            {
                iconPlaced = true;
                PieceIcon.Place();
            }

            PieceIcon.Report(message => Log.LogInfo(message));
            PieceRigs.Animate();
            tables.Tick(now);
            UninstallPrep.Tick();
        };
        AddComponent<PieceTicker>();
        Log.LogInfo($"Small Spaces {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>One section of settings per piece. Every one applies live: the piece's rows are rewritten when one changes.</summary>
    private void BindSettings(PieceKind kind)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.Title.Zh;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var width = kind.HasBag
            ? Config.Bind(section, "StorageWidth", defaults.BagWidth, new ConfigDescription(
                $"How many slots wide the {name}'s storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads.\n" +
                $"{chinese}的储物格有几格宽。改小以后，放不下的东西会在下次读取存档时挪到空位，或者掉在旁边的地上。",
                new AcceptableValueRange<int>(1, kind.LargestBag.Width)))
            : null;
        var height = kind.HasBag
            ? Config.Bind(section, "StorageHeight", defaults.BagHeight, new ConfigDescription(
                $"How many slots high the {name}'s storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads.\n" +
                $"{chinese}的储物格有几格高。改小以后，放不下的东西会在下次读取存档时挪到空位，或者掉在旁边的地上。",
                new AcceptableValueRange<int>(1, kind.LargestBag.Height)))
            : null;
        var cold = kind.IsFridge
            ? Config.Bind(section, "ColdRate", defaults.ColdRate, new ConfigDescription(
                $"How fast food spoils in the {name} while it has power. Lower keeps food longer: 0.2 is a fifth of the normal speed, the same as the game's fridge.\n" +
                $"{chinese}通电时，里面的食物变质有多快。数字越小，保存得越久：0.2 是平常速度的五分之一，和游戏里的冰箱一样。",
                new AcceptableValueRange<float>(0.01f, 0.95f)))
            : null;
        var power = kind.HasPower
            ? Config.Bind(section, "PowerCost", defaults.PowerCost, new ConfigDescription(
                kind.RunsInUse
                    ? $"Power the {name} draws while it washes. The rest of the time it draws nothing. The game's washing machine draws 2.\n{chinese}洗衣时的耗电量，不洗时不耗电。游戏里的洗衣机耗电 2。"
                    : $"Power the {name} draws all the time. The game's fridge draws 2.\n{chinese}的耗电量，一直耗电。游戏里的冰箱耗电 2。",
                new AcceptableValueRange<int>(1, 50)))
            : null;
        var nap = kind.IsSeat
            ? Config.Bind(section, "NapStamina", defaults.NapStamina, new ConfigDescription(
                $"How much Stamina a nap in the {name} gives, counted each half hour. The game's sofas give 6.\n" +
                $"在{chinese}上小睡恢复多少精力，每半小时算一次。游戏里的沙发是 6。",
                new AcceptableValueRange<float>(0f, 100f)))
            : null;
        var rest = kind.IsSeat
            ? Config.Bind(section, "RestMorale", defaults.RestMorale, new ConfigDescription(
                $"How much Morale you get for resting in the {name} until the time runs out. 0 gives none.\n" +
                $"在{chinese}上休息到时间结束能增加多少心态。0 表示不增加。",
                new AcceptableValueRange<float>(0f, 100f)))
            : null;
        var materials = Config.Bind(section, PieceChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What it takes to craft the {name} Package, written as item id:count pairs split by commas. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作{chinese}包裹所需的材料，写成「物品id:数量」，用逗号隔开。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(section, PieceChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What the {name} gives back when you take it down, written like Materials. Left blank, it gives back the share of its materials set by ReturnPercent (under Dismantle). {MaterialList.NoItems} gives nothing back. A list gives back exactly what it names, and it can name any items. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list cannot be read or names an item that does not exist, the piece gives back the ReturnPercent share instead, and LogOutput.log says why.\n" +
            $"拆除{chinese}时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料。写 {MaterialList.NoItems} 什么都不返还。写清单就照清单返还，可以是任何物品。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单无法读取或里面有不存在的物品时，会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={PieceChoices.MaterialsKey}" }).ToArray<object>()));
        var level = Config.Bind(section, "CraftLevel", defaults.CraftLevel, new ConfigDescription(
            $"The Production level you need to craft the {name}. Its recipe shows at the workbench once you reach it.\n" +
            $"制作{chinese}需要的生产等级。达到后配方就会出现在工作台。",
            new AcceptableValueRange<int>(PieceRows.LowestCraftLevel, PieceRows.TopCraftLevel)));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the furniture shops ask for the {name} before the disaster.\n" +
            $"灾难前家具店卖{chinese}的价格。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many of this piece each furniture shop has for sale before the disaster. 0 takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours.\n" +
            $"灾难前每家家具店有几件{chinese}出售。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));

        // Uninstall prep holds the stock at 0, so the shops stop listing the piece.
        PieceSettings Read() => new(materials.Value, level.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, power?.Value ?? 0, cold?.Value ?? 0f, width?.Value ?? 0, height?.Value ?? 0, nap?.Value ?? 0f, rest?.Value ?? 0f, _returnPercent!.Value, returns.Value);

        _reads[kind] = Read;

        var watched = new ConfigEntryBase?[] { width, height, cold, power, nap, rest, materials, returns, level, price, stock, _uninstallPrep, _returnPercent };

        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, watched.OfType<ConfigEntryBase>().ToArray());
    }

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<int>? _returnPercent;
    private readonly System.Collections.Generic.Dictionary<PieceKind, System.Func<PieceSettings>> _reads = new();
}
