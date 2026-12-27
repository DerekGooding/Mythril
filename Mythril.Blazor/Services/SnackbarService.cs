using System.Collections.Concurrent;
using Mythril.Blazor.ViewModels;

namespace Mythril.Blazor.Services;

public class SnackbarService
{
    private readonly ConcurrentQueue<(string Message, string Severity)> _queue = new();
    private readonly ConcurrentQueue<(string Message, string Severity)> _warnings = new();

    public event Func<Task>? OnChange;
    public event Action? OnClear;

    /// <summary>Raised for a warning, which mustn't wait until the message on screen has had its time.</summary>
    public event Action? OnWarning;

    /// <summary>Takes over every message while a screen shows them in its own way.</summary>
    public Action<Notice>? Taker { get; private set; }

    /// <summary>Hands every message to the taker from now on, starting with those that wait.</summary>
    public void GiveTo(Action<Notice>? taker)
    {
        Taker = taker;
        while (taker is not null && TryDequeue(out var item)) taker(FromText(item.Message, item.Severity));
    }

    private static Notice FromText(string message, string severity) =>
        new(severity == "warning" ? NoticeKind.Refused : NoticeKind.Info, message);

    public void Show(Notice notice)
    {
        if (Taker is null) Enqueue(notice.Message, notice.Severity);
        else Taker(notice);
    }

    /// <summary>Shows messages one after another. Warnings go first, because they often answer what the player just did.</summary>
    public void Show(string message, string severity = "info")
    {
        if (Taker is null) Enqueue(message, severity);
        else Taker(FromText(message, severity));
    }

    private void Enqueue(string message, string severity)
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