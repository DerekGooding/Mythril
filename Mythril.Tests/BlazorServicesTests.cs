using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Components;
using Mythril.Blazor.Layout;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class BlazorServicesTests : BunitTestBase
{
    [TestMethod]
    public async Task ThemeService_SetGetToggle_Works()
    {
        var logger = new Mock<ILogger<ThemeService>>();
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>()))
            .ReturnsAsync("light-theme");

        var service = new ThemeService(JSRuntimeMock.Object, logger.Object);
        var changed = false;
        service.OnThemeChanged += () => changed = true;

        var current = await service.GetTheme();
        Assert.AreEqual("light-theme", current);

        await service.ToggleTheme();
        Assert.IsTrue(changed);
    }

    [TestMethod]
    public void InventoryService_NotifiesOverflow()
    {
        var svc = new InventoryService();
        string? overflowed = null;
        svc.OnItemOverflow += name => overflowed = name;

        svc.NotifyOverflow("Fire I");
        Assert.AreEqual("Fire I", overflowed);
    }

    [TestMethod]
    public async Task FeedbackService_AndLoggerProvider_Work()
    {
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>()))
            .ReturnsAsync("[]");
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("window.getRecentLogs", It.IsAny<object?[]>()))
            .ReturnsAsync("sample log");

        await AuthService.SetDevMode(true);
        var svc = new FeedbackService(JSRuntimeMock.Object, AuthService, new HttpClient());
        var entry = new FeedbackEntry { Title = "Bug", Description = "Details", Type = FeedbackType.Bug };
        await svc.AddFeedback(entry);
        await svc.CaptureError("Boom", "stack");
        await svc.ClearFeedback();

        var url = svc.GetGitHubIssueUrl(entry);
        Assert.Contains("github.com/DerekGooding/Mythril/issues/new", url);

        using var provider = new FeedbackLoggerProvider(svc, AuthService);
        var logger = provider.CreateLogger("TestCat");
        Assert.IsTrue(logger.IsEnabled(LogLevel.Error));
        Assert.IsFalse(logger.IsEnabled(LogLevel.Information));
        logger.Log(LogLevel.Error, new EventId(1), "Test error", null, (s, _) => s);
        Assert.IsNull(logger.BeginScope("scope"));
    }

    [TestMethod]
    public void Snackbar_MainLayout_AndThemeDiagnostics_RenderAndInteract()
    {
        var snackCut = RenderComponent<Snackbar>();
        SnackbarService.Show("Hello Mythril", "success");
        snackCut.Render();
        Assert.Contains("Hello Mythril", snackCut.Markup);

        var layout = RenderComponent<MainLayout>();
        foreach (var btn in layout.FindAll("button"))
        {
            btn.Click();
        }

        JSRuntimeMock.Setup(j => j.InvokeAsync<ThemeDiagnostics.VisualSnapshot>("getVisualSnapshot", It.IsAny<object?[]>()))
            .ReturnsAsync(new ThemeDiagnostics.VisualSnapshot { BodyBg = "#111", ThemeHref = "css/dark-theme.css" });

        var diag = RenderComponent<ThemeDiagnostics>();
        diag.Find("[data-testid='run-audit-button']").Click();
        Assert.IsNotNull(diag.Markup);
    }

    [TestMethod]
    public void Snackbar_ShowsAWarningBeforeTheMessagesThatWait()
    {
        var snackbar = RenderComponent<Snackbar>();
        SnackbarService.Show("Completed: Hunt Bats", "success");
        SnackbarService.Show("Completed: Hunt Spiders", "success");
        SnackbarService.Show("J-Str needs 10 Iron Ore.", "warning");

        snackbar.WaitForAssertion(() => Assert.Contains("J-Str needs", snackbar.Markup), TimeSpan.FromSeconds(2));
    }

    [TestMethod]
    public void DropZoneCadence_DropZoneItem_AndCadenceTree_Work()
    {
        var hero = ResourceManager.Characters[0];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var dragArgs = new DragEventArgs { DataTransfer = new DataTransfer() };
        Character? droppedChar = null;
        DragDropService.Data = hero;

        var cadenceCut = RenderComponent<DropZone_cadence>(p => p
            .Add(x => x.OnCharacterDrop, c => droppedChar = c));
        cadenceCut.Find(".drop-zone").DragEnter(dragArgs);
        cadenceCut.Find(".drop-zone").DragOver(dragArgs);
        cadenceCut.Find(".drop-zone").Drop(dragArgs);
        Assert.AreEqual(hero, droppedChar);

        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        ItemQuantity? droppedItem = null;
        DragDropService.Data = new ItemQuantity(fire, 5);

        var itemCut = RenderComponent<DropZone_item>(p => p
            .Add(x => x.OnItemDrop, iq => droppedItem = iq));
        itemCut.Find(".drop-zone").DragEnter(dragArgs);
        itemCut.Find(".drop-zone").DragOver(dragArgs);
        itemCut.Find(".drop-zone").Drop(dragArgs);
        Assert.AreEqual(fire, droppedItem?.Item);

        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        var tree = RenderComponent<CadenceTree>(p => p
            .Add(x => x.CadenceData, recruit)
            .Add(x => x.HideLearned, false));
        Assert.IsNotNull(tree.Find(".cadence-tree"));
    }

    [TestMethod]
    public void CharacterDisplay_StatDragAndDrop_JunctionsMagic()
    {
        var hero = ResourceManager.Characters[0];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);

        ResourceManager.UnlockCadence(recruit);
        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.JStr);
        JunctionManager.AssignCadence(recruit, hero, ResourceManager.UnlockedAbilities);
        InventoryManager.Add(fire, 20);

        DragDropService.Data = new ItemQuantity(fire, 20);
        var cut = RenderComponent<CharacterDisplay>(p => p.Add(x => x.Character, hero));
        var statBadge = cut.Find(".stat-badge");
        statBadge.DragEnter();
        statBadge.Drop();
        statBadge.DragLeave();

        Assert.HasCount(1, JunctionManager.Junctions);
    }
}
