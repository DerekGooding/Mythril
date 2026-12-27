using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>Repeats a simulated player's actions in the real game, driven by 0.1 second ticks as the page does it.</summary>
internal static class GameReplay
{
    public sealed record Result(GameState State, double LastStartSeconds);

    public static Result Play(GameContent content, IReadOnlyList<PlayerAction> actions, Action<TestEngine>? setup = null)
    {
        const double Tick = 0.1;
        var game = TestEngineFactory.Create(content);
        setup?.Invoke(game);
        var waiting = actions.ToList();
        var finishedAt = new Dictionary<(string, int, DateTime), double>();
        var lastStart = 0.0;
        var deadline = actions[^1].Seconds * 1.5 + 3600;

        while (waiting.Count > 0 || game.Resources.ActiveQuests.Count > 0)
        {
            Assert.IsLessThan(deadline, game.Store.State.CurrentTime, $"The game never allowed: {(waiting.Count > 0 ? waiting[0] : "finishing")}");

            // Each slot keeps its own order. Slots may overtake each other, as tasks that end at almost the same time do.
            var blocked = new HashSet<(string, int)>();
            for (var i = 0; i < waiting.Count && waiting[i].Seconds <= game.Store.State.CurrentTime + 1e-6;)
            {
                var action = waiting[i];
                if (blocked.Contains((action.Hero.Name, action.Slot)) || !TryPerform(game, action))
                {
                    blocked.Add((action.Hero.Name, action.Slot));
                    i++;
                    continue;
                }
                if (action.Task != null) lastStart = game.Store.State.CurrentTime;
                waiting.RemoveAt(i);
            }

            game.Resources.Tick(Tick);
            foreach (var done in game.Resources.ActiveQuests.Where(q => q.IsCompleted))
            {
                var key = (done.Character.Name, done.SlotIndex, done.StartTime);
                finishedAt.TryAdd(key, game.Store.State.CurrentTime);
                if (game.Store.State.CurrentTime - finishedAt[key] >= PartySimulator.PayoutDelaySeconds - 1e-6)
                    game.Resources.ReceiveRewards(done).GetAwaiter().GetResult();
            }
        }
        return new Result(game.Store.State, lastStart);
    }

    private static bool TryPerform(TestEngine game, PlayerAction action)
    {
        // Ticks make tasks end a little later than in the simulator, so an action may have to wait for one.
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
        if (!IsOpen(game, action.Task!) || !game.Resources.CanAfford(action.Task!, action.Hero)) return false;
        var before = game.Resources.ActiveQuests.Count;
        game.Resources.StartQuest(action.Task!, action.Hero, action.IsRepeat ? -PartySimulator.RepeatDelaySeconds : 0, action.Slot);
        return game.Resources.ActiveQuests.Count > before;
    }

    private static bool IsOpen(TestEngine game, IGameTask task) => task switch
    {
        QuestData quest => game.Resources.UsableLocations.Any(l => l.Quests.Any(q => q.Name == quest.Name)),
        CadenceUnlock unlock => game.Store.State.UnlockedCadenceNames.Contains(unlock.CadenceName),
        _ => true
    };
}
