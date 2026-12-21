using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using GameTimeRecord.Core;

namespace GameTimeRecord.App.ViewModels;

public sealed class PlaySessionGroupViewModel : ObservableObject
{
    private readonly PlaySession _session;
    private string _durationText;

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

    public string Summary => $"{StartedAt}  ·  有效时长 {DurationText}";

    public IReadOnlyList<PlayEventRow> Events { get; }

    public bool IsExpanded { get; }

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
    }

    private string FormatDuration(long nowUtcSeconds) =>
        PlaySessionRules.CalculateDurationSeconds(_session.Events, nowUtcSeconds)
            .ToString(CultureInfo.InvariantCulture) + " 秒";
}

public sealed record PlayEventRow(
    long EventId,
    string Action,
    string LocalTime,
    bool IsLast)
{
    public bool HasFollowing => !IsLast;
}
