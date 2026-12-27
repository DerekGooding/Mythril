using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

[assembly: DoNotParallelize]

namespace Mythril.E2E;

/// <summary>Serves the published game and starts one browser for the whole test run.</summary>
[TestClass]
public static class GameHost
{
    private static WebApplication? _server;
    private static IPlaywright? _playwright;

    public static string Url { get; private set; } = "";
    public static IBrowser Browser { get; private set; } = null!;

    [AssemblyInitialize]
    public static async Task StartAsync(TestContext _)
    {
        // CI sets MYTHRIL_WWWROOT so that the files tested are the files deployed.
        var wwwroot = Environment.GetEnvironmentVariable("MYTHRIL_WWWROOT");
        wwwroot = string.IsNullOrEmpty(wwwroot) ? Publish() : Path.GetFullPath(wwwroot);

        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();
        var files = new PhysicalFileProvider(wwwroot);
        _server.MapGet("/version.json", () => Results.Json(new { version = "e2e", timestamp = DateTime.UtcNow }));
        _server.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        _server.UseStaticFiles(new StaticFileOptions { FileProvider = files, ServeUnknownFileTypes = true });
        await _server.StartAsync();
        Url = _server.Urls.Single() + "/";

        string[] install = OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("CI") == "true"
            ? ["install", "--with-deps", "--only-shell", "chromium"]
            : ["install", "--only-shell", "chromium"];
        Assert.AreEqual(0, Microsoft.Playwright.Program.Main(install), "Could not install Chromium.");
        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync();
    }

    [AssemblyCleanup]
    public static async Task StopAsync()
    {
        if (Browser != null) await Browser.DisposeAsync();
        _playwright?.Dispose();
        if (_server != null) await _server.DisposeAsync();
    }

    private static string Publish()
    {
        var root = AppDomain.CurrentDomain.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Mythril.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("Could not find solution root.");
        }

        var output = Path.Combine(root, "output", "e2e");
        if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
        using var publish = Process.Start(new ProcessStartInfo("dotnet", ["publish", "Mythril.Blazor", "-c", "Release", "-o", output, "--nologo", "-v", "q"])
        {
            WorkingDirectory = root,
        })!;
        publish.WaitForExit();
        Assert.AreEqual(0, publish.ExitCode, "dotnet publish failed.");
        return Path.Combine(output, "wwwroot");
    }
}
