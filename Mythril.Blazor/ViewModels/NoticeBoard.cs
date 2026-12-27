using Mythril.Data;

namespace Mythril.Blazor.ViewModels;

/// <summary>Something short that rises from a hero, such as an item they earned.</summary>
public sealed record NoticeFloat(int Id, NoticeKind Kind, string Hero, string Text, Item? Item, double Until);

/// <summary>What the world screen shows as a banner or in the speech bubble of a hero.</summary>
public sealed record NoticeCard(int Id, Notice Notice, double Until);

/// <summary>What a hero earned somewhere else than in the scene on screen.</summary>
public sealed record NoticeChip(int Id, string Hero, IReadOnlyList<ItemQuantity> Items, double Until);

/// <summary>
/// Decides what the world screen tells the player, where and for how long. Rewards rise from the heroes at once, and
/// banners come one after another. News that has to wait is joined, so that nobody has to sit through a long line of it.
/// </summary>
public sealed class NoticeBoard(ResourceManager resources)
{
    public const double FloatSeconds = 2, ChipSeconds = 2.5, FullSeconds = 60, RewardReportSeconds = 30;
    private const int MostFloats = 4; // For each hero, so that they don't reach the top of the screen.
    private const int MostSpoken = 4;

    private readonly List<NoticeFloat> _floats = [];
    private readonly Dictionary<string, NoticeCard> _bubbles = [];
    private readonly Dictionary<string, NoticeChip> _chips = [];
    private readonly List<Notice> _waiting = [];
    private readonly List<(int Id, string Message)> _spoken = [];
    private readonly Dictionary<string, double> _saidFull = [];
    private readonly SortedDictionary<string, int> _earned = [];
    private double _now;
    private double _reportAt;
    private int _lastId;

    public event Action? OnChange;

    /// <summary>The scene on screen, or null for the map, which shows every hero.</summary>
    public string? Scene { get; private set; }

    public IReadOnlyList<NoticeFloat> Floats => _floats;
    public IReadOnlyDictionary<string, NoticeCard> Bubbles => _bubbles;
    public IReadOnlyCollection<NoticeChip> Chips => _chips.Values;
    public NoticeCard? Banner { get; private set; }

    /// <summary>The latest messages for screen readers. Repeated rewards are summed up in one of them now and then.</summary>
    public IReadOnlyList<(int Id, string Message)> Spoken => _spoken;

    /// <summary>Time to notice it and to read it calmly.</summary>
    public static double GetSeconds(Notice notice) =>
        2.5 + ((notice.Text.Length + notice.Opened.Sum(o => o.Length)) / 15.0) + (notice.Kind == NoticeKind.Stopped ? 2 : 0);

    public void Add(Notice notice)
    {
        switch (notice.Kind)
        {
            case NoticeKind.Arrived:
                return;

            case NoticeKind.Reward:
                foreach (var item in notice.Items) _earned[item.Item.Name] = _earned.GetValueOrDefault(item.Item.Name) + item.Quantity;
                if (IsVisible(notice.Hero)) Float(notice);
                else if (notice is { Hero: { } hero, Items.Count: > 0 }) AddChip(hero, notice.Items);
                break;

            case NoticeKind.Done or NoticeKind.Opened or NoticeKind.Research:
                Say(notice.Message);
                if (IsVisible(notice.Hero)) Float(notice);
                // The story card has the name of the quest, so the banner only has to say what that doesn't.
                if (!notice.HasStory) AddNews(notice);
                else if (notice.Opened.Count > 0) AddNews(notice with { Text = "" });
                else if (notice is { Hero: { } earner, Items.Count: > 0 } && !IsVisible(earner)) AddChip(earner, notice.Items);
                break;

            case NoticeKind.Equip when IsVisible(notice.Hero):
                Say(notice.Message);
                _floats.Add(new(++_lastId, notice.Kind, notice.Hero!, notice.Text, notice.Items.Count > 0 ? notice.Items[0].Item : null, _now + FloatSeconds));
                TrimFloats(notice.Hero!);
                break;

            case NoticeKind.Full when IsVisible(notice.Hero):
                // The same magic can be lost every few seconds.
                if (_now >= _saidFull.GetValueOrDefault(notice.Message))
                {
                    _saidFull[notice.Message] = _now + FullSeconds;
                    Say(notice.Message);
                }
                foreach (var lost in notice.Items) _floats.Add(new(++_lastId, notice.Kind, notice.Hero!, "Full", lost.Item, _now + FloatSeconds));
                TrimFloats(notice.Hero!);
                break;

            case NoticeKind.Full when _now < _saidFull.GetValueOrDefault(notice.Message):
                return;

            case NoticeKind.Refused or NoticeKind.Stopped when IsVisible(notice.Hero):
                Say(notice.Message);
                _bubbles[notice.Hero!] = Card(notice);
                break;

            default:
                if (notice.Kind == NoticeKind.Full) _saidFull[notice.Message] = _now + FullSeconds;
                Say(notice.Message);
                if (notice.IsWarning) Interrupt(notice);
                else
                {
                    _waiting.Add(notice);
                    if (Banner is null) ShowNext();
                }
                break;
        }
        OnChange?.Invoke();
    }

    /// <summary>Tells which scene is on screen. Notices beside a hero who isn't there would hang in the air.</summary>
    public void SetScene(string? scene)
    {
        if (scene == Scene) return;
        Scene = scene;
        _floats.RemoveAll(f => !IsVisible(f.Hero));
        foreach (var hidden in _bubbles.Where(b => !IsVisible(b.Key)).ToList())
        {
            _bubbles.Remove(hidden.Key);
            Interrupt(hidden.Value.Notice); // The player may not have read it yet.
        }
        _chips.Clear();
        OnChange?.Invoke();
    }

    public void Tick(double seconds)
    {
        _now += seconds;
        var changed = _floats.RemoveAll(f => f.Until <= _now) > 0;
        foreach (var old in _bubbles.Where(b => b.Value.Until <= _now).ToList()) changed |= _bubbles.Remove(old.Key);
        foreach (var old in _chips.Where(c => c.Value.Until <= _now).ToList()) changed |= _chips.Remove(old.Key);
        if (Banner?.Until <= _now)
        {
            ShowNext();
            changed = true;
        }
        if (_now >= _reportAt && _earned.Count > 0)
        {
            Say($"Earned: {string.Join(", ", _earned.Select(e => $"{e.Value} {e.Key}"))}");
            _earned.Clear();
            _reportAt = _now + RewardReportSeconds;
            changed = true;
        }
        if (changed) OnChange?.Invoke();
    }

    public void Clear()
    {
        _floats.Clear();
        _bubbles.Clear();
        _chips.Clear();
        _waiting.Clear();
        _spoken.Clear();
        _saidFull.Clear();
        _earned.Clear();
        Banner = null;
        OnChange?.Invoke();
    }

    private bool IsVisible(string? hero) => hero is not null
        && (Scene is null || (IsAt(hero, Scene) && !resources.ActiveQuests.Any(t => t.Character.Name == hero && t.Item is TravelTask)));

    private bool IsAt(string hero, string location) => resources.GetCharacterLocation(new Character(hero)) == location;

    private NoticeCard Card(Notice notice) => new(++_lastId, notice, _now + GetSeconds(notice));

    private void Float(Notice notice)
    {
        foreach (var item in notice.Items)
            _floats.Add(new(++_lastId, NoticeKind.Reward, notice.Hero!, $"+{item.Quantity}", item.Item, _now + FloatSeconds));
        TrimFloats(notice.Hero!);
    }

    private void TrimFloats(string hero)
    {
        while (_floats.Count(f => f.Hero == hero) > MostFloats) _floats.RemoveAt(_floats.FindIndex(f => f.Hero == hero));
    }

    private void AddChip(string hero, IReadOnlyList<ItemQuantity> items)
    {
        var all = (_chips.GetValueOrDefault(hero)?.Items ?? []).Concat(items)
            .GroupBy(i => i.Item.Name).Select(g => new ItemQuantity(g.First().Item, g.Sum(i => i.Quantity)));
        _chips[hero] = new(++_lastId, hero, [.. all], _now + ChipSeconds);
    }

    private void AddNews(Notice notice)
    {
        // The banner names a hero who isn't in sight, and shows there what they earned.
        if (IsVisible(notice.Hero)) notice = notice with { Hero = null, Items = [] };
        var at = _waiting.FindIndex(w => IsNews(w.Kind));
        if (at < 0) _waiting.Add(notice);
        else _waiting[at] = Join(_waiting[at], notice);
        if (Banner is null) ShowNext();
    }

    private static bool IsNews(NoticeKind kind) => kind is NoticeKind.Done or NoticeKind.Opened or NoticeKind.Research;

    private static Notice Join(Notice first, Notice second) => new(first.Kind == second.Kind ? first.Kind : NoticeKind.Done, $"{first.Message}. {second.Message}")
    {
        Text = string.Join(", ", new[] { first.Text, second.Text }.Where(t => t.Length > 0)),
        Opened = [.. first.Opened, .. second.Opened],
        Count = first.Count + second.Count,
    };

    /// <summary>Shows it at once, because it often answers what the player just did.</summary>
    private void Interrupt(Notice notice)
    {
        if (Banner is { Notice: var before } && !before.IsWarning)
        {
            var next = _waiting.FindIndex(w => IsNews(w.Kind));
            if (!IsNews(before.Kind) || next < 0) _waiting.Insert(0, before);
            else _waiting[next] = Join(before, _waiting[next]);
        }
        Banner = Card(notice);
    }

    private void ShowNext()
    {
        Banner = _waiting.Count > 0 ? Card(_waiting[0]) : null;
        if (Banner is not null) _waiting.RemoveAt(0);
    }

    /// <summary>Has screen readers say something that the player sees elsewhere.</summary>
    public void Announce(string message)
    {
        Say(message);
        OnChange?.Invoke();
    }

    private void Say(string message)
    {
        _spoken.Add((++_lastId, message));
        if (_spoken.Count > MostSpoken) _spoken.RemoveAt(0);
    }
}
