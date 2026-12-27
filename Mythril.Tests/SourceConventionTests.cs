using System.Text.RegularExpressions;

namespace Mythril.Tests;

/// <summary>Source rules that the compiler can't check and that have caused real bugs.</summary>
[TestClass]
public partial class SourceConventionTests
{
    private static IEnumerable<string> BlazorFiles(params string[] extensions) =>
        Directory.EnumerateFiles(RepoPaths.Blazor, "*", SearchOption.AllDirectories)
            .Where(f => extensions.Contains(Path.GetExtension(f)))
            .Where(f => !Path.GetRelativePath(RepoPaths.Blazor, f).Split(Path.DirectorySeparatorChar)[0].Equals("bin", StringComparison.OrdinalIgnoreCase)
                && !Path.GetRelativePath(RepoPaths.Blazor, f).Split(Path.DirectorySeparatorChar)[0].Equals("obj", StringComparison.OrdinalIgnoreCase));

    [TestMethod]
    public void RazorLoops_SetAKey()
    {
        var problems = new List<string>();
        foreach (var file in BlazorFiles(".razor"))
        {
            var text = File.ReadAllText(file);
            foreach (Match loop in Loop().Matches(text))
            {
                if (!Body(text, loop.Index).Contains("@key"))
                {
                    problems.Add($"{Path.GetFileName(file)}:{text[..loop.Index].Count(c => c == '\n') + 1} has no @key");
                }
            }
        }
        Assert.IsEmpty(problems, string.Join(Environment.NewLine, problems));
    }

    private static string Body(string text, int loopStart)
    {
        var open = text.IndexOf('{', loopStart);
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}' && --depth == 0) return text[open..i];
        }
        return text[open..];
    }

    [TestMethod]
    public void JavaScriptEval_IsNotUsed()
    {
        var offenders = BlazorFiles(".razor", ".cs").Where(f => Eval().IsMatch(File.ReadAllText(f))).ToList();
        Assert.IsEmpty(offenders, string.Join(Environment.NewLine, offenders));
    }

    // An unclosed rule swallows everything after it, and neither the build nor the browser reports it.
    [TestMethod]
    public void Stylesheets_HaveBalancedBraces()
    {
        var unbalanced = BlazorFiles(".css")
            .Where(f => !f.Contains(Path.Combine("wwwroot", "lib")))
            .Where(f =>
            {
                var css = CssComment().Replace(File.ReadAllText(f), "");
                return css.Count(c => c == '{') != css.Count(c => c == '}');
            })
            .ToList();
        Assert.IsEmpty(unbalanced, string.Join(Environment.NewLine, unbalanced));
    }

    // cache.addAll is all-or-nothing: one missing file leaves the whole offline cache empty.
    [TestMethod]
    public void ServiceWorker_OnlyCachesFilesThatExist()
    {
        var script = File.ReadAllText(Path.Combine(RepoPaths.WwwRoot, "service-worker.js"));
        var assets = Quoted().Matches(AssetList().Match(script).Groups[1].Value)
            .Select(m => m.Groups[1].Value)
            .Where(a => a != "./")
            .ToList();

        Assert.IsNotEmpty(assets);
        var missing = assets.Where(a => !File.Exists(Path.Combine(RepoPaths.WwwRoot, a))).ToList();
        Assert.IsEmpty(missing, string.Join(", ", missing));
    }

    [GeneratedRegex(@"@foreach\s*\(")]
    private static partial Regex Loop();

    [GeneratedRegex(@"Invoke(Void)?Async\s*(<[^>]+>)?\s*\(\s*""eval""")]
    private static partial Regex Eval();

    [GeneratedRegex(@"ASSETS_TO_CACHE\s*=\s*\[(.*?)\]", RegexOptions.Singleline)]
    private static partial Regex AssetList();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CssComment();

    [GeneratedRegex("'([^']+)'")]
    private static partial Regex Quoted();
}
