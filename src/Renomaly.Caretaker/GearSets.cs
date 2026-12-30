using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Excel.Sheets;

namespace Renomaly.Caretaker;

/// <summary>
/// The gear sets of the character being played, and putting one on, as a click in the game's own Gear Set List does (Renomaly,
/// 2026-12-29: "Add a feature to caretaker to switch character jobs when asked by just typing "smn" or "whm""). It's only
/// ever done when the player has just asked for it.
/// </summary>
/// <param name="data">The game's data.</param>
/// <param name="player">The character being played.</param>
/// <param name="condition">What the character is doing.</param>
/// <param name="occupied">Whether a menu or window of the game is in the way.</param>
public sealed unsafe class GearSets(IDataManager data, IPlayerState player, ICondition condition, Func<bool> occupied)
{
    private IReadOnlyList<AskJob>? jobs;

    // The job that a class becomes: whoever asks for a Conjurer means their White Mage.
    private Dictionary<int, int[]>? becomes;

    /// <summary>One of the player's gear sets.</summary>
    /// <param name="Id">The game's number for it, from 0.</param>
    /// <param name="Job">The job it's for.</param>
    /// <param name="Name">What the player calls it.</param>
    /// <param name="ItemLevel">Its average item level.</param>
    /// <param name="Whole">Whether its weapon or tool is still there.</param>
    public readonly record struct GearSet(int Id, int Job, string Name, int ItemLevel, bool Whole);

    /// <summary>Gets all jobs and classes, by the names the game gives them.</summary>
    public IReadOnlyList<AskJob> Jobs => jobs ??=
    [
        // In the game's own language first, and in English for whoever types "whm" in another one.
        .. new[] { data.GetExcelSheet<ClassJob>(), data.GetExcelSheet<ClassJob>(ClientLanguage.English) }
            .SelectMany(s => s.Where(j => j.RowId > 0).Select(j => new AskJob((int)j.RowId, NameOf(j), j.Abbreviation.ToString()))).Where(j => j is { Name.Length: > 0, Short.Length: > 0 }).Distinct(),
    ];

    /// <summary>Gets the job being played, or 0.</summary>
    public int Playing => player.IsLoaded ? (int)player.ClassJob.RowId : 0;

    /// <summary>Gets what keeps the player from changing now, or null.</summary>
    public string? InTheWay =>
        !player.IsLoaded ? "Log in with a character first."
        : condition[ConditionFlag.InCombat] ? "Not in the middle of a fight! Ask me again once it's over."
        : condition[ConditionFlag.Crafting] || condition[ConditionFlag.PreparingToCraft] || condition[ConditionFlag.Gathering] || condition[ConditionFlag.Fishing] ? "Finish what you're working on first, and then ask me again."
        : condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51] || condition[ConditionFlag.Casting] ? "One thing at a time! Ask me again once you're there."
        : occupied() ? "You're at a menu or window in the game. Close it first, and then ask me again."
        : null;

    /// <summary>Gets the player's gear sets, in the game's order.</summary>
    public IReadOnlyList<GearSet> All()
    {
        var module = player.IsLoaded ? RaptureGearsetModule.Instance() : null;
        if (module is null)
        {
            return [];
        }

        List<GearSet> all = [];
        for (var i = 0; i < module->Entries.Length; i++)
        {
            ref var set = ref module->Entries[i];
            if (module->IsValidGearset(i) && set.ClassJob != 0)
            {
                all.Add(new(i, set.ClassJob, set.NameString, set.ItemLevel, !set.Flags.HasFlag(RaptureGearsetModule.GearsetFlag.MainHandMissing)));
            }
        }

        return all;
    }

    /// <summary>Gets the gear sets for a job, the best one first. For a class without any it's those of the job it becomes.</summary>
    /// <param name="job">The job.</param>
    public IReadOnlyList<GearSet> For(int job)
    {
        becomes ??= data.GetExcelSheet<ClassJob>().Where(j => j.ClassJobParent.RowId is > 0 and var from && from != j.RowId).GroupBy(j => (int)j.ClassJobParent.RowId).ToDictionary(g => g.Key, g => g.Select(j => (int)j.RowId).ToArray());
        var all = All();
        var own = all.Where(s => s.Job == job).ToList();
        return [.. (own.Count > 0 ? own : all.Where(s => becomes.GetValueOrDefault(job, []).Contains(s.Job))).OrderByDescending(s => s.Whole).ThenByDescending(s => s.ItemLevel).ThenBy(s => s.Id)];
    }

    /// <summary>Puts a gear set on, with the glamour plate the player linked to it. The game says what's missing.</summary>
    /// <param name="set">The gear set.</param>
    /// <returns>Whether the game took it.</returns>
    public bool PutOn(GearSet set)
    {
        var module = InTheWay is null ? RaptureGearsetModule.Instance() : null;
        return module is not null && module->IsValidGearset(set.Id) && module->Entries[set.Id].ClassJob == set.Job && module->EquipGearset(set.Id) == 0;
    }

    // The game writes them in small letters, but the Summoner isn't just any summoner.
    private static string NameOf(ClassJob job) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(job.Name.ToString());
}
