using System.Text.Json;
using Microsoft.JSInterop;

namespace Mythril.Blazor.Services;

/// <summary>
/// How the player filters and sorts the panels. A panel goes away when the player opens another one, so this can't be kept
/// there. It is stored apart from the game, and a reset doesn't change it.
/// </summary>
public sealed class PanelFilters(IJSRuntime js)
{
    private const string STORAGE_KEY = "mythril_filters";

    public sealed record Choices
    {
        public bool HidesDoneAbilities { get; init; }
        public bool HidesDoneCadences { get; init; }
        public bool ShowsAffordableOnly { get; init; }
        public string Recipes { get; init; } = "All";
        public string Items { get; init; } = "Materials";
        public bool SortsItemsByName { get; init; }
        /// <summary>Whether the list of pins shows only their names.</summary>
        public bool FoldsPins { get; init; }
    }

    private Choices? _current;

    public Choices Current
    {
        get => _current ??= Load();
        set
        {
            _current = value;
            try
            {
                (js as IJSInProcessRuntime)?.InvokeVoid("localStorage.setItem", STORAGE_KEY, JsonSerializer.Serialize(value));
            }
            catch (JSException)
            {
                // The browser stores nothing. The choices then last until the page is closed.
            }
        }
    }

    private Choices Load()
    {
        try
        {
            var json = (js as IJSInProcessRuntime)?.Invoke<string?>("localStorage.getItem", STORAGE_KEY);
            return string.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize<Choices>(json) ?? new();
        }
        catch (Exception e) when (e is JsonException or JSException)
        {
            return new();
        }
    }
}
