using CommunityToolkit.Mvvm.ComponentModel;
using GameTimeRecord.Core;

namespace GameTimeRecord.App.ViewModels;

public sealed class PlaySessionGroupViewModel : ObservableObject
{
    private readonly PlaySession _session;
    private string _durationText;
    private bool _isExpanded;

    public PlaySessionGroupViewModel(
        PlaySession session,
        int sessionNumber,
        PlaySessionStatus status,
        string startedAt,
        IReadOnlyList<PlayEventRow> events,
        bool isExpanded,
        long nowUtcSeconds)
    {
        _session = session;
        SessionNumber = sessionNumber;
        Status = status switch
        {
            PlaySessionStatus.Playing => "正在游玩",
            PlaySessionStatus.Paused => "已暂停",
            PlaySessionStatus.Ended => "已结束",
            _ => throw new InvalidOperationException("未知的游玩状态。"),
        };
        IsPlayingStatus = status == PlaySessionStatus.Playing;
        IsPausedStatus = status == PlaySessionStatus.Paused;
        StartedAt = startedAt;
        Events = events;
        IsExpanded = isExpanded;
        _durationText = FormatDuration(nowUtcSeconds);
    }

    public int SessionNumber { get; }

    public string Title => $"第 {SessionNumber} 次游玩";

    public string Status { get; }

    public bool IsPlayingStatus { get; }

    public bool IsPausedStatus { get; }

    public string StartedAt { get; }

    public string Summary => $"{StartedAt} · 有效时长 {DurationText}";

    public string DurationLabel => $"有效时长 {DurationText}";

    public IReadOnlyList<PlayEventRow> Events { get; }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (!SetProperty(ref _isExpanded, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsCollapsed));
            OnPropertyChanged(nameof(HeaderHeight));
        }
    }

    public bool IsCollapsed => !IsExpanded;

    public double HeaderHeight => IsExpanded ? 36 : 45;

    public string DurationText => _durationText;

    public void RefreshDuration(long nowUtcSeconds)
    {
        var next = FormatDuration(nowUtcSeconds);
        if (_durationText == next)
        {
            return;
        }

        _durationText = next;
        OnPropertyChanged(nameof(DurationText));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(DurationLabel));
    }

    private string FormatDuration(long nowUtcSeconds) =>
        DurationFormat.Exact(PlaySessionRules.CalculateDurationSeconds(_session.Events, nowUtcSeconds));
}

public sealed record PlayEventRow(
    long EventId,
    string Action,
    string LocalTime,
    bool IsLast)
{
    public bool HasFollowing => !IsLast;

    public bool IsStart => Action == "开始";

    public bool IsPause => Action == "暂停";

    public bool IsResume => Action == "恢复";

    public bool IsEnd => Action == "结束";
}
