using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Mythril.Blazor;
using Mythril.Blazor.Services;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<DragDropService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<VersionService>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<FeedbackService>();
builder.Services.AddSingleton<SnackbarService>();
builder.Services.AddSingleton<InventoryService>();
builder.Services.AddSingleton<PanelFilters>();
builder.Logging.Services.AddSingleton<ILoggerProvider, FeedbackLoggerProvider>();

// Register Content Aggregate & Repositories
var gameContent = new GameContent();
builder.Services.AddSingleton(gameContent);
builder.Services.AddSingleton(gameContent.Items);
builder.Services.AddSingleton(gameContent.Quests);
builder.Services.AddSingleton(gameContent.Cadences);
builder.Services.AddSingleton(gameContent.Locations);
builder.Services.AddSingleton(gameContent.QuestDetails);
builder.Services.AddSingleton(gameContent.QuestUnlocks);
builder.Services.AddSingleton(gameContent.Abilities);
builder.Services.AddSingleton(gameContent.QuestToCadenceUnlocks);
builder.Services.AddSingleton(gameContent.Stats);
builder.Services.AddSingleton(gameContent.StatAugments);
builder.Services.AddSingleton(gameContent.AbilityAugments);
builder.Services.AddSingleton(gameContent.Refinements);

// Register Loader, Engine, Persistence & ViewModels
builder.Services.AddScoped<ContentLoader>();
builder.Services.AddSingleton<GameStore>();
builder.Services.AddSingleton<PathfindingService>();
builder.Services.AddSingleton<InventoryManager>();
builder.Services.AddSingleton<JunctionManager>();
builder.Services.AddSingleton<ResourceManager>();
builder.Services.AddScoped<PersistenceService>();
builder.Services.AddScoped<AppInitializerService>();
builder.Services.AddScoped<DashboardViewModel>();

await builder.Build().RunAsync();
