using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>
/// Repeats a simulated player's actions in the real game loop. Every action has to be possible at the very moment the
/// simulator took it, and the two games have to end up the same.
/// </summary>
internal static class GameReplay
{
    // Quarter seconds add up exactly. Tenths don't: tasks then end a tick late, each slot falls behind by a different
    // amount, and actions that share items meet in the wrong order.
    public const double TickSeconds = 0.25;

    public static GameState Play(GameContent content, PartyRun run, Action<TestEngine>? setup = null, double tickSeconds = TickSeconds)
    {
        var game = TestEngineFactory.Create(content);
        setup?.Invoke(game);
        foreach (var hero in game.Resources.Characters) game.Resources.SetAutoQuestEnabled(hero, true);
        var next = 0;
        while (true)
        {
            for (; next < run.Actions.Count && run.Actions[next].Seconds <= game.Store.State.CurrentTime; next++)
            {
                if (TryPerform(game, run.Actions[next])) continue;
                // An action can make a finished task pay at once, by giving its slot auto-quest. The game does that on its next tick.
                Advance(game, 0);
                if (!TryPerform(game, run.Actions[next])) Assert.Fail($"The game refused action {next}: {run.Actions[next]}\n{Describe(game.Store.State)}");
            }
            if (game.Store.State.CurrentTime >= run.TotalSeconds) break;

            Advance(game, tickSeconds);
        }

        Assert.AreEqual(run.Actions.Count, next, "The simulator acted after its own end.");
        CollectionAssert.AreEquivalent(run.FinalInventory, game.Store.State.Inventory.ToDictionary(), "The inventories differ.");
        return game.Store.State;
    }

    private static void Advance(TestEngine game, double seconds)
    {
        var before = game.Resources.ActiveQuests;
        game.Resources.Tick(seconds);
        var done = game.Resources.CompleteFinishedTasksAsync().GetAwaiter().GetResult();
        PartySimulator.CancelRepeats(game.Resources, before.Where(q => !done.Any(q.IsSameTask)).Select(q => (q.Character.Name, q.SlotIndex)).ToHashSet());
    }

    private static bool TryPerform(TestEngine game, PlayerAction action)
    {
        if (action.Cadence is { } cadence)
        {
            if (!game.Store.State.UnlockedCadenceNames.Contains(cadence.Name)) return false;
            game.Junction.AssignCadence(cadence, action.Hero, game.Resources.UnlockedAbilities);
            return true;
        }
        if (action.Spell is { } spell)
        {
            game.Junction.JunctionMagic(action.Hero, action.Stat!.Value, spell, game.Resources.UnlockedAbilities);
            return game.Junction.Junctions.Any(j => j.Character.Name == action.Hero.Name && j.Magic.Name == spell.Name);
        }

        if (game.Resources.ActiveQuests.Any(q => q.Character.Name == action.Hero.Name && q.SlotIndex == action.Slot)) return false;
        if (!IsOpen(game, action.Task!)) return false;
        var before = game.Resources.ActiveQuests.Count;
        game.Resources.StartQuest(action.Task!, action.Hero, 0, action.Slot, isRepeat: action.IsRepeat);
        return game.Resources.ActiveQuests.Count > before;
    }

    private static bool IsOpen(TestEngine game, IGameTask task) => task switch
    {
        QuestData quest => game.Resources.UsableLocations.Any(l => l.Quests.Any(q => q.Name == quest.Name)),
        CadenceUnlock unlock => game.Store.State.UnlockedCadenceNames.Contains(unlock.CadenceName),
        _ => true
    };

    private static string Describe(GameState state) => $"""
        Time {state.CurrentTime}, magic limit {state.MagicCapacity}
        Items: {string.Join(", ", state.Inventory.OrderBy(i => i.Key).Select(i => $"{i.Key} {i.Value}"))}
        Spells: {string.Join(", ", state.Junctions.Select(j => $"{j.Character.Name} {j.Stat.Name}={j.Magic.Name}"))}
        Running: {string.Join(", ", state.ActiveQuests.Select(q => $"{q.Character.Name}/{q.SlotIndex} {q.Name} {q.SecondsElapsed}/{q.DurationSeconds}"))}
        """;
}
