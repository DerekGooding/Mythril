using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Blazor.Pages;

public partial class Home : IAsyncDisposable
{
    [Inject] public DashboardViewModel ViewModel { get; set; } = null!;
    [Inject] public NavigationManager NavigationManager { get; set; } = null!;
    [Inject] public IJSRuntime JS { get; set; } = null!;

    /// <summary>Opens the prototype of the new main screen: ?world=1.</summary>
    [SupplyParameterFromQuery(Name = "world")] public string? World { get; set; }
    private bool ShowWorld => World == "1";

    protected override async Task OnInitializedAsync()
    {
        ViewModel.OnChanged += HandleViewModelChanged;
        await ViewModel.InitializeAsync();
    }

    private void HandleViewModelChanged()
    {
        // The world screen decides for itself when to render.
        if (!ShowWorld) _ = InvokeAsync(StateHasChanged);
    }

    private void HandleGlobalKeyDown(KeyboardEventArgs e) => ViewModel.HandleKeyDown(e.Key);

    private bool CanAffordItem(IDroppable item) => ViewModel.Resources.CanAfford(item);

    private void TaskDropped((IDroppable item, Character character) args) =>
        ViewModel.HandleDrop(args.item, args.character);

    private async Task ResetGameAsync()
    {
        var confirmed = await JS.InvokeAsync<bool>("confirm", "Are you sure you want to reset all progress? This cannot be undone.");
        if (confirmed)
        {
            await ViewModel.ResetGameAsync();
        }
    }

    private void RefreshPage() => NavigationManager.NavigateTo(NavigationManager.Uri, forceLoad: true);

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        ViewModel.OnChanged -= HandleViewModelChanged;
        await ViewModel.DisposeAsync();
    }
}
