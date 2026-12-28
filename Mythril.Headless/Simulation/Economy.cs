using Mythril.Data;

namespace Mythril.Headless.Simulation;

/// <summary>Checks of the content's supply chains that don't depend on how the game is played.</summary>
public static class Economy
{
    private sealed record Conversion(string Name, ItemQuantity[] Inputs, ItemQuantity[] Outputs, bool IsRecipe = false);

    private static List<Conversion> GetRepeatable(GameContent content)
    {
        // Count on the best bonuses in the game, since a loop only has to pay off for one player.
        var dropBonus = content.Cadences.All.SelectMany(c => c.Abilities).SelectMany(a => a.Ability.Effects ?? [])
            .Where(e => e.Type == EffectType.LocationAura && e.Target == LocationAuraService.DropBonusTarget)
            .Select(e => e.Value).DefaultIfEmpty(0).Max();

        int BestMaterialBonus(string? kind) => kind == null ? 0 : content.Cadences.All.SelectMany(c => c.Abilities).SelectMany(a => a.Ability.Effects ?? [])
            .Where(e => e.Type == EffectType.MaterialBonus && e.Target == kind)
            .Select(e => e.Value).DefaultIfEmpty(0).Max()
            + content.QuestDetails.ByKey.Values.SelectMany(q => q.Effects ?? []).Where(e => e.Type == EffectType.MaterialBonus && e.Target == kind).Sum(e => e.Value);

        var quests = content.QuestDetails.ByKey.Where(q => q.Value.Type == QuestType.Recurring)
            .Select(q => new Conversion(q.Key.Name, q.Value.Requirements,
                TaskBonusService.RaiseRewards(q.Value.Type, q.Value.Rewards, dropBonus, BestMaterialBonus(q.Value.Kind))));
        var recipes = content.Refinements.ByKey.SelectMany(r => r.Value.Recipes.Select(recipe => new Conversion(
            $"{r.Key.Name} ({recipe.Key.Name})",
            [new ItemQuantity(recipe.Key, recipe.Value.InputQuantity), .. recipe.Value.AdditionalInputs ?? []],
            [new ItemQuantity(recipe.Value.OutputItem, recipe.Value.OutputQuantity)], IsRecipe: true)));
        return [.. quests, .. recipes];
    }

    /// <summary>
    /// Repeatable activities that stop for good once one-time rewards run out. A treasure isn't one of them: what it makes
    /// can always be made another way.
    /// </summary>
    public static List<string> FindActivitiesThatRunDry(GameContent content) =>
        [.. FindUnfed(content, out var supplied).Where(c => !IsTreasure(c, supplied)).Select(c => c.Name)];

    /// <summary>Recipes that only use up rare finds, for more of something that can also be made another way.</summary>
    public static List<string> FindTreasures(GameContent content) =>
        [.. FindUnfed(content, out var supplied).Where(c => IsTreasure(c, supplied)).Select(c => c.Name)];

    private static bool IsTreasure(Conversion conversion, HashSet<string> supplied) =>
        conversion.IsRecipe && conversion.Outputs.All(o => supplied.Contains(o.Item.Name));

    /// <summary>The activities that need something no repeatable activity supplies, and all the items that are supplied.</summary>
    private static List<Conversion> FindUnfed(GameContent content, out HashSet<string> supplied)
    {
        var waiting = GetRepeatable(content);
        supplied = [];
        while (true)
        {
            var known = supplied;
            var running = waiting.Where(c => c.Inputs.All(i => known.Contains(i.Item.Name))).ToList();
            if (running.Count == 0) return waiting;
            supplied.UnionWith(running.SelectMany(c => c.Outputs).Select(o => o.Item.Name));
            waiting = [.. waiting.Except(running)];
        }
    }

    /// <summary>
    /// The activities in a loop that makes more of its own ingredients than it uses, or an empty list when there is none.
    /// Looks for a mix of activities, each of which costs something, that together lose no item and gain at least one.
    /// </summary>
    public static List<string> FindUnlimitedLoop(GameContent content)
    {
        var conversions = GetRepeatable(content).Where(c => c.Inputs.Length > 0).ToList();
        var items = content.Items.All.Select(i => i.Name).ToList();
        var net = items.Select(item => conversions.Select(c =>
            (double)c.Outputs.Where(o => o.Item.Name == item).Sum(o => o.Quantity) - c.Inputs.Where(i => i.Item.Name == item).Sum(i => i.Quantity)).ToArray()).ToList();

        // Maximize the total gain, with no item allowed to shrink and one run shared among all activities.
        double[] goal = [.. conversions.Select((_, c) => net.Sum(row => row[c]))];
        double[][] limits = [.. net.Select(row => row.Select(v => -v).ToArray()), [.. conversions.Select(_ => 1.0)]];
        double[] bounds = [.. items.Select(_ => 0.0), 1.0];
        var mix = Maximize(goal, limits, bounds);
        return mix.Zip(goal).Sum(m => m.First * m.Second) > 1e-6
            ? [.. conversions.Where((_, c) => mix[c] > 1e-9).Select(c => c.Name)]
            : [];
    }

    /// <summary>Simplex method: maximizes goal·x where limits·x is at most bounds and x is at least 0. Bounds may not be negative.</summary>
    private static double[] Maximize(double[] goal, double[][] limits, double[] bounds)
    {
        const double Epsilon = 1e-9;
        int rows = limits.Length, columns = goal.Length, width = columns + rows + 1;
        var table = new double[rows + 1][];
        var basis = new int[rows];
        for (var r = 0; r < rows; r++)
        {
            table[r] = new double[width];
            limits[r].CopyTo(table[r], 0);
            table[r][columns + r] = 1;
            table[r][^1] = bounds[r];
            basis[r] = columns + r;
        }
        table[rows] = new double[width];
        for (var c = 0; c < columns; c++) table[rows][c] = -goal[c];

        while (true)
        {
            // Always taking the first candidate (Bland's rule) keeps the method from going in circles.
            var enter = Array.FindIndex(table[rows], 0, width - 1, v => v < -Epsilon);
            if (enter < 0) break;
            var leave = -1;
            for (var r = 0; r < rows; r++)
            {
                if (table[r][enter] <= Epsilon) continue;
                var ratio = table[r][^1] / table[r][enter];
                var best = leave < 0 ? double.PositiveInfinity : table[leave][^1] / table[leave][enter];
                if (ratio < best - Epsilon || (ratio <= best + Epsilon && basis[r] < basis[leave])) leave = r;
            }
            if (leave < 0) break;

            var pivot = table[leave][enter];
            for (var c = 0; c < width; c++) table[leave][c] /= pivot;
            for (var r = 0; r <= rows; r++)
            {
                var factor = r == leave ? 0 : table[r][enter];
                if (factor == 0) continue;
                for (var c = 0; c < width; c++) table[r][c] -= factor * table[leave][c];
            }
            basis[leave] = enter;
        }

        var result = new double[columns];
        for (var r = 0; r < rows; r++) if (basis[r] < columns) result[basis[r]] = table[r][^1];
        return result;
    }
}
