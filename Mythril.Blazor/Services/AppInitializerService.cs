using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Blazor.Services;

public sealed class AppInitializerService(
    ContentLoader contentLoader,
    ResourceManager resourceManager,
    VersionService versionService,
    FeedbackService feedbackService,
    AuthService authService,
    SnackbarService snackbarService)
{
    public bool IsLoaded { get; private set; }

    public async Task<bool> InitializeAsync()
    {
        await authService.InitializeAsync();
        versionService.Initialize();
        versionService.OnUpdateAvailable += () =>
            snackbarService.Show(new Notice(NoticeKind.Update, "New Update Available! Refresh to see changes.") { Text = "A new version is ready" });

        await Task.Delay(1);
        try
        {
            await contentLoader.LoadAllAsync();
            resourceManager.Initialize();
            IsLoaded = true;
            return true;
        }
        catch (Exception ex)
        {
            if (authService.IsAuthenticated)
            {
                await feedbackService.CaptureError(ex.Message, ex.StackTrace);
            }
            Console.WriteLine($"Critical Load Error: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            return false;
        }
    }
}
