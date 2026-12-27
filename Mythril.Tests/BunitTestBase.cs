using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Services;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Tests;

public abstract class BunitTestBase : TestContextWrapper
{
    protected GameContent Content { get; private set; } = null!;
    protected ResourceManager ResourceManager { get; private set; } = null!;
    protected JunctionManager JunctionManager { get; private set; } = null!;
    protected InventoryManager InventoryManager { get; private set; } = null!;
    protected GameStore GameStore { get; private set; } = null!;
    protected DragDropService DragDropService { get; private set; } = null!;
    protected Stats Stats { get; private set; } = null!;
    protected Cadences Cadences { get; private set; } = null!;
    protected Mock<IJSRuntime> JSRuntimeMock { get; private set; } = null!;
    protected SnackbarService SnackbarService { get; private set; } = null!;
    protected AuthService AuthService { get; private set; } = null!;
    protected ContentLoader ContentLoader { get; private set; } = null!;
    protected DashboardViewModel DashboardViewModel { get; private set; } = null!;
    protected AppInitializerService AppInitializer { get; private set; } = null!;

    [TestInitialize]
    public void Setup()
    {
        TestContext = new Bunit.TestContext();

        var engine = TestEngineFactory.Create();
        Content = engine.Content;
        GameStore = engine.Store;
        InventoryManager = engine.Inventory;
        JunctionManager = engine.Junction;
        JunctionManager.Initialize();
        ResourceManager = engine.Resources;
        Stats = Content.Stats;
        Cadences = Content.Cadences;

        DragDropService = new DragDropService();
        JSRuntimeMock = new Mock<IJSRuntime>();
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(Mock.Of<IJSObjectReference>());
        SnackbarService = new SnackbarService();
        AuthService = new AuthService(JSRuntimeMock.Object);
        var httpClient = new HttpClient();
        ContentLoader = new ContentLoader(Content, httpClient);
        var inventoryService = new InventoryService();
        var themeService = new ThemeService(JSRuntimeMock.Object, new Mock<ILogger<ThemeService>>().Object);
        var persistenceService = new PersistenceService(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        var feedbackService = new FeedbackService(JSRuntimeMock.Object, AuthService, httpClient);
        var versionService = new VersionService(httpClient);

        AppInitializer = new AppInitializerService(ContentLoader, ResourceManager, versionService, feedbackService, AuthService, SnackbarService);
        DashboardViewModel = new DashboardViewModel(ResourceManager, JunctionManager, themeService, SnackbarService, AuthService, persistenceService, versionService, inventoryService, GameStore);

        TestEngineFactory.RegisterContent(TestContext.Services, Content);
        TestContext.Services.AddSingleton(GameStore);
        TestContext.Services.AddSingleton(ResourceManager);
        TestContext.Services.AddSingleton(JunctionManager);
        TestContext.Services.AddSingleton(InventoryManager);
        TestContext.Services.AddSingleton(DragDropService);
        TestContext.Services.AddSingleton(JSRuntimeMock.Object);
        TestContext.Services.AddSingleton(SnackbarService);
        TestContext.Services.AddSingleton<Mythril.Blazor.Services.PanelFilters>();
        TestContext.Services.AddSingleton(AuthService);
        TestContext.Services.AddSingleton(ContentLoader);
        TestContext.Services.AddSingleton(inventoryService);
        TestContext.Services.AddSingleton(themeService);
        TestContext.Services.AddSingleton(persistenceService);
        TestContext.Services.AddSingleton(feedbackService);
        TestContext.Services.AddSingleton(versionService);
        TestContext.Services.AddSingleton(AppInitializer);
        TestContext.Services.AddSingleton(DashboardViewModel);
    }

    /// <summary>Renders the page as ?world=0 shows it.</summary>
    protected IRenderedComponent<Mythril.Blazor.Pages.Home> RenderOldScreen()
    {
        TestContext!.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("?world=0");
        return RenderComponent<Mythril.Blazor.Pages.Home>();
    }

    [TestCleanup]
    public void TearDown() => TestContext?.Dispose();
}
