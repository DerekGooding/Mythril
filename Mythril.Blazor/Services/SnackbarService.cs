using System.Collections.Concurrent;

namespace Mythril.Blazor.Services;

public class SnackbarService
{
    private readonly ConcurrentQueue<(string Message, string Severity)> _queue = new();
    private readonly ConcurrentQueue<(string Message, string Severity)> _warnings = new();

    public event Func<Task>? OnChange;
    public event Action? OnClear;

    /// <summary>Raised for a warning, which mustn't wait until the message on screen has had its time.</summary>
    public event Action? OnWarning;

    /// <summary>Shows messages one after another. Warnings go first, because they often answer what the player just did.</summary>
    public void Show(string message, string severity = "info")
    {
        var isWarning = severity == "warning";
        (isWarning ? _warnings : _queue).Enqueue((message, severity));
        if (isWarning) OnWarning?.Invoke();
        OnChange?.Invoke();
    }

    public void Clear()
    {
        _queue.Clear();
        _warnings.Clear();
        OnClear?.Invoke();
    }

    public bool TryDequeue(out (string Message, string Severity) item) =>
        _warnings.TryDequeue(out item) || _queue.TryDequeue(out item);
}