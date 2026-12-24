using System;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;
using SmallSpaces.Core;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace SmallSpaces.Adapters;

/// <summary>
/// Saves each piece as a piece the game has without the mod and turns it back on load (see <see cref="SaveTwin"/>). The furniture and
/// packed-furniture saves are hooked after they write their ids; the load is hooked where the game gathers a chapter's
/// saves before creating them; moving furniture between chapters clones a save without its name, so the clone gets the
/// marker back. AgentManager.SaveGame keeps the chapter's list from the last load when no agent is alive at all, and
/// that list holds the pieces as loaded, so they are turned back into stock pieces there. Every target was checked in
/// GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// </summary>
internal static class SavePatches
{
    private const string IfMissed = "pieces may not save as stock pieces";

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SavePatches), typeof(Furniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(BagFurniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadAsOurs), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(PowerManager), "SaveGame", postfix: nameof(SaveSwitchedOff), consequence: "a Slim Washing Machine saved while it runs may stay on after loading");
    }

    private static void SaveAsStock(AgentSave __0)
    {
        try
        {
            if (__0 == null) return;

            var fields = Read(__0);

            if (SaveTwin.ToStock(ref fields, PieceRows.All)) Write(__0, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a piece as its stock piece", ex);
        }
    }

    /// <summary>
    /// After a normal save every entry is a fresh one that is already its stock piece, so nothing changes. When SaveGame
    /// kept the list from the last load instead, its pieces become stock pieces here.
    /// </summary>
    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save) SaveAsStock(save);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a piece as its stock piece", ex);
        }
    }

    private static void LoadAsOurs(Il2CppAgentSaves __0)
    {
        try
        {
            if (__0 == null) return;

            var kinds = SaveTwin.Loadable(PieceRows.All, PieceTables.Skipped);

            for (var i = 0; i < __0.Count; i++)
            {
                var save = __0[i];

                if (save == null) continue;

                var fields = Read(save);

                if (SaveTwin.FromStock(ref fields, kinds)) Write(save, fields);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading a saved piece back as ours", ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__0?.Name != null && __result != null && __0.Name.StartsWith(SaveTwin.MarkerStart, StringComparison.Ordinal)) __result.Name = __0.Name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping a piece through a chapter move", ex);
        }
    }

    /// <summary>
    /// The game saves which furniture is switched on, but not the wash that switched the washing machine on. Loaded as
    /// it is, one saved in the middle of a wash would stay on with nobody using it, so the save says it is off. The save
    /// holds its own copy of the list, so the one running now stays on.
    /// </summary>
    private static void SaveSwitchedOff(SaveChildData __0)
    {
        try
        {
            var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;
            var states = __0?.Power?.ConsumerStates;

            if (agents == null || states == null) return;

            foreach (var kind in PieceRows.All)
            {
                if (!kind.RunsInUse || agents.GetFurnituresByConfigId(kind.Ids.Furniture) is not { } pieces) continue;

                for (var i = 0; i < pieces.Count; i++)
                    if (states.ContainsKey(pieces[i].InstanceId)) states[pieces[i].InstanceId] = false;
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving the washing machine switched off", ex);
        }
    }

    private static SaveTwin.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        Name = save.Name,
    };

    private static void Write(AgentSave save, SaveTwin.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.Name = fields.Name;
    }
}
