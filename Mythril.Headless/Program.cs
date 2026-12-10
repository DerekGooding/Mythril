using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Mythril.Data;

namespace Mythril.Headless;

[ExcludeFromCodeCoverage]
public class CommandFile
{
    public List<Command> Commands { get; set; } = [];
    public List<Assertion> Assertions { get; set; } = [];
}

[ExcludeFromCodeCoverage]
public class Command
{
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public string Character { get; set; } = string.Empty;
}

[ExcludeFromCodeCoverage]
public class Assertion
{
    public string Type { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public int ExpectedValue { get; set; }
}

[ExcludeFromCodeCoverage]
public class HeadlessGameState
{
    public List<KeyValuePair<string, int>> Inventory { get; set; } = [];
    public List<string> UnlockedCadences { get; set; } = [];
}

[ExcludeFromCodeCoverage]
internal static class Program
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Usage: Mythril.Headless <command_file.json> [output_state.json]");
            Console.WriteLine("       Mythril.Headless --run-sim");
            Environment.Exit(1);
        }

        var isSimMode = args[0].Equals("--run-sim", StringComparison.OrdinalIgnoreCase);
        var commandFilePath = isSimMode ? "" : args[0];
        var outputFilePath = args.Length > 1 ? args[1] : Path.Combine("output", "state.json");

        var rootDir = AppDomain.CurrentDomain.BaseDirectory;
        while (rootDir != null && !File.Exists(Path.Combine(rootDir, "Mythril.sln")))
        {
            rootDir = Path.GetDirectoryName(rootDir);
        }

        if (rootDir == null)
        {
            Console.WriteLine("Error: Could not find solution root.");
            Environment.Exit(1);
        }

        var graphPath = Path.Combine(rootDir, "Mythril.Blazor", "wwwroot", "data", "content_graph.json");
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(graphPath));

        var gameStore = new GameStore(content);
        var inventory = new InventoryManager(gameStore, content);
        var pathfinding = new PathfindingService(content);
        var junctionManager = new JunctionManager(gameStore, inventory, content);
        var resourceManager = new ResourceManager(gameStore, content, junctionManager, inventory, pathfinding);
        resourceManager.Initialize();

        if (isSimMode)
        {
            var simulator = new Simulation.ReachabilitySimulator(
                content.Items, content.Quests, content.QuestDetails, content.QuestUnlocks,
                content.QuestToCadenceUnlocks, content.Cadences, content.Locations,
                content.Refinements, content.StatAugments, content.Stats);
            var passed = simulator.Run();
            if (!passed) Environment.Exit(1);
            return;
        }

        var commandFile = JsonSerializer.Deserialize<CommandFile>(File.ReadAllText(commandFilePath), _jsonOptions);
        if (commandFile == null)
        {
            Console.WriteLine("Error: Failed to parse command file.");
            Environment.Exit(1);
        }

        foreach (var cmd in commandFile.Commands)
        {
            Console.WriteLine($"Executing: {cmd.Action} {cmd.Target}");
            switch (cmd.Action.ToLowerInvariant())
            {
                case "add_item":
                    var item = content.Items.All.FirstOrDefault(i => i.Name.Equals(cmd.Target, StringComparison.OrdinalIgnoreCase));
                    if (item.Name != null) resourceManager.Inventory.Add(item, cmd.Quantity);
                    break;
                case "complete_quest":
                    var quest = content.Quests.All.FirstOrDefault(q => q.Name.Equals(cmd.Target, StringComparison.OrdinalIgnoreCase));
                    if (quest.Name != null)
                    {
                        var detail = content.QuestDetails[quest];
                        var questData = new QuestData(quest, detail);
                        var progress = new QuestProgress(questData, questData.Description, questData.DurationSeconds, resourceManager.Characters[0], 0);
                        resourceManager.ReceiveRewards(progress).Wait();
                    }
                    break;
                case "unlock_cadence":
                    var cadence = content.Cadences.All.FirstOrDefault(c => c.Name.Equals(cmd.Target, StringComparison.OrdinalIgnoreCase));
                    if (cadence.Name != null) resourceManager.UnlockCadence(cadence);
                    break;
            }
        }

        var outDir = Path.GetDirectoryName(outputFilePath);
        if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);

        var finalState = new HeadlessGameState
        {
            Inventory = [.. resourceManager.Inventory.GetItems().Select(i => new KeyValuePair<string, int>(i.Item.Name, i.Quantity))],
            UnlockedCadences = [.. resourceManager.UnlockedCadences.Select(c => c.Name)],
        };
        File.WriteAllText(outputFilePath, JsonSerializer.Serialize(finalState, _jsonOptions));
        Console.WriteLine($"Final state saved to {outputFilePath}");

        var allPassed = true;
        foreach (var assertion in commandFile.Assertions)
        {
            var passed = assertion.Type.ToLowerInvariant() switch
            {
                "inventorycount" => resourceManager.Inventory.GetQuantity(content.Items.All.FirstOrDefault(i => i.Name.Equals(assertion.Target, StringComparison.OrdinalIgnoreCase))) == assertion.ExpectedValue,
                "cadenceunlocked" => resourceManager.UnlockedCadences.Any(c => c.Name.Equals(assertion.Target, StringComparison.OrdinalIgnoreCase)) == (assertion.ExpectedValue == 1),
                _ => false
            };
            Console.WriteLine($"Assertion: {assertion.Type} {assertion.Target} - {(passed ? "PASS" : "FAIL")}");
            if (!passed) allPassed = false;
        }

        if (!allPassed) Environment.Exit(1);
    }
}
