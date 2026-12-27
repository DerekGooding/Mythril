namespace Mythril.Tests;

/// <summary>Locates files in the repository, for tests that check the real content and source.</summary>
internal static class RepoPaths
{
    public static string Root { get; } = FindRoot();
    public static string Blazor => Path.Combine(Root, "Mythril.Blazor");
    public static string WwwRoot => Path.Combine(Blazor, "wwwroot");
    public static string ContentGraph => Path.Combine(WwwRoot, "data", "content_graph.json");

    private static string FindRoot()
    {
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "Mythril.sln")))
        {
            dir = Path.GetDirectoryName(dir);
        }
        return dir ?? throw new InvalidOperationException("Could not find solution root.");
    }
}
