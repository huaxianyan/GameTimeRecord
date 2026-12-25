using System.IO;
using GameTimeRecord.App.ViewModels;
using GameTimeRecord.Core;
using GameTimeRecord.Core.Data;

namespace GameTimeRecord.App.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public async Task FullPlaySessionFlowUpdatesStatisticsTimelineAndSelection()
    {
        await WithScratchViewModelAsync(async viewModel =>
        {
            var gameId = await viewModel.AddGameAsync("Elden Ring", "Elden Ring 别名", "Steam", "测试记录");
            await viewModel.ReloadGamesAsync(gameId);

            Assert.Equal("1 款", viewModel.GameCountText);
            Assert.Equal("Elden Ring", viewModel.SelectedGameName);
            Assert.Equal("Elden Ring 别名 · Steam", viewModel.SelectedGameMeta);
            Assert.True(viewModel.HasSelectedGame);
            Assert.True(viewModel.HasSelectedGameMeta);
            Assert.True(viewModel.HasNoSessions);
            Assert.True(viewModel.CanStart);
            Assert.False(viewModel.CanEnd);
            Assert.Equal("尚未开始", viewModel.SessionStatus);
            Assert.False(viewModel.CanCopyFirstPlayedAt);

            await viewModel.StartAsync();
            Assert.True(viewModel.IsPlaying);
            Assert.False(viewModel.IsPaused);
            Assert.Equal("正在游玩", viewModel.SessionStatus);
            Assert.False(viewModel.CanStart);
            Assert.True(viewModel.CanEnd);
            Assert.False(viewModel.HasNoSessions);
            var group = Assert.Single(viewModel.PlaySessionGroups);
            Assert.Equal("第 1 次游玩", group.Title);
            Assert.Equal("正在游玩", group.Status);
            Assert.True(group.IsPlayingStatus);
            Assert.True(group.IsExpanded);
            Assert.Equal("开始", Assert.Single(group.Events).Action);
            Assert.True(Assert.Single(group.Events).IsStart);
            Assert.Equal("共 1 次", viewModel.SessionCountText);
            Assert.True(Assert.Single(viewModel.Games).IsCurrent);
            Assert.True(Assert.Single(viewModel.Games).ShowPlayingDot);

            Assert.Contains("Elden Ring", await viewModel.GetPlayingGameNamesAsync());

            await viewModel.PauseAsync();
            Assert.False(viewModel.IsPlaying);
            Assert.True(viewModel.IsPaused);
            Assert.Equal("已暂停", viewModel.SessionStatus);
            group = Assert.Single(viewModel.PlaySessionGroups);
            Assert.Equal("已暂停", group.Status);
            Assert.True(group.IsPausedStatus);
            Assert.Equal(new[] { "开始", "暂停" }, group.Events.Select(row => row.Action));
            Assert.Empty(await viewModel.GetPlayingGameNamesAsync());

            await viewModel.ResumeAsync();
            Assert.True(viewModel.IsPlaying);
            Assert.Equal(new[] { "开始", "暂停", "恢复" }, Assert.Single(viewModel.PlaySessionGroups).Events.Select(row => row.Action));

            viewModel.RefreshLiveStatistics();

            await viewModel.EndAsync();
            Assert.False(viewModel.IsPlaying);
            Assert.False(viewModel.IsPaused);
            Assert.Equal("上次游玩已结束", viewModel.SessionStatus);
            Assert.True(viewModel.CanStart);
            Assert.False(viewModel.CanEnd);
            Assert.Equal("1", viewModel.PlayCount);
            Assert.NotEqual("暂无记录", viewModel.FirstPlayedAt);
            Assert.NotEqual("暂无记录", viewModel.LastPlayedAt);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", viewModel.FirstPlayedDate);
            Assert.Matches(@"^\d{2}:\d{2}:\d{2}$", viewModel.FirstPlayedTime);
            Assert.Equal("共 1 段游玩记录", viewModel.PlayCountSummary);
            Assert.True(viewModel.CanCopyFirstPlayedAt);
            Assert.True(viewModel.CanCopyLastPlayedAt);
            group = Assert.Single(viewModel.PlaySessionGroups);
            Assert.Equal("已结束", group.Status);
            Assert.Equal(new[] { "开始", "暂停", "恢复", "结束" }, group.Events.Select(row => row.Action));

            var startRow = group.Events[0];
            Assert.True(startRow.HasFollowing);
            Assert.False(group.Events[^1].HasFollowing);
            await viewModel.UpdateEventTimeAsync(startRow, "2025-01-02 03:04:05");
            startRow = Assert.Single(viewModel.PlaySessionGroups).Events[0];
            Assert.Equal("2025-01-02 03:04:05", startRow.LocalTime);
            Assert.Equal("2025-01-02 03:04:05", viewModel.FirstPlayedAt);

            await viewModel.UpdateSelectedGameAsync("Elden Ring 重制版", "", "Steam", "");
            Assert.Equal("Elden Ring 重制版", viewModel.SelectedGameName);
            Assert.Equal("Steam", viewModel.SelectedGameMeta);
            Assert.Equal("Elden Ring 重制版", Assert.Single(viewModel.Games).Name);

            await viewModel.DeleteSelectedGameAsync();
            Assert.Empty(viewModel.Games);
            Assert.Null(viewModel.SelectedGame);
            Assert.Equal("请选择或新建游戏", viewModel.SelectedGameName);
            Assert.Equal("0 款", viewModel.GameCountText);
            Assert.Equal("0", viewModel.PlayCount);
            Assert.Equal("0", viewModel.TotalSeconds);
            Assert.Equal("约 0 秒", viewModel.TotalDurationText);
            Assert.Equal("共 0 次", viewModel.SessionCountText);
            Assert.Equal("共 0 段游玩记录", viewModel.PlayCountSummary);
            Assert.Equal("暂无记录", viewModel.FirstPlayedAt);
            Assert.Equal("暂无记录", viewModel.FirstPlayedDate);
            Assert.Equal(string.Empty, viewModel.FirstPlayedTime);
            Assert.False(viewModel.CanCopyFirstPlayedAt);
            Assert.True(viewModel.HasNoSessions);
        });
    }

    [Fact]
    public async Task CloseGuardReportsOnlyGamesThatAreActivelyPlaying()
    {
        await WithScratchViewModelAsync(async viewModel =>
        {
            var firstId = await viewModel.AddGameAsync("游戏甲", "", "", "");
            await viewModel.ReloadGamesAsync(firstId);
            await viewModel.StartAsync();

            var secondId = await viewModel.AddGameAsync("游戏乙", "", "", "");
            await viewModel.ReloadGamesAsync(secondId);
            await viewModel.StartAsync();

            var playingNames = await viewModel.GetPlayingGameNamesAsync();
            Assert.Equal(2, playingNames.Count);
            Assert.Contains("游戏甲", playingNames);
            Assert.Contains("游戏乙", playingNames);

            await viewModel.PauseAsync();
            Assert.Equal(new[] { "游戏甲" }, await viewModel.GetPlayingGameNamesAsync());

            await viewModel.EndAsync();
            Assert.Equal(new[] { "游戏甲" }, await viewModel.GetPlayingGameNamesAsync());

            await viewModel.ReloadGamesAsync(firstId);
            await viewModel.EndAsync();
            Assert.Empty(await viewModel.GetPlayingGameNamesAsync());
        });
    }

    [Fact]
    public async Task SessionGroupCollapsesAndFormatsDurations()
    {
        await WithScratchViewModelAsync(async viewModel =>
        {
            var gameId = await viewModel.AddGameAsync("测试游戏", "", "", "");
            await viewModel.ReloadGamesAsync(gameId);
            await viewModel.StartAsync();

            var group = Assert.Single(viewModel.PlaySessionGroups);
            Assert.True(group.IsExpanded);
            Assert.False(group.IsCollapsed);
            Assert.Equal(36, group.HeaderHeight);
            Assert.Equal("0 秒", group.DurationText);

            group.IsExpanded = false;
            Assert.True(group.IsCollapsed);
            Assert.Equal(45, group.HeaderHeight);
        });
    }

    [Fact]
    public void SessionSummaryFormatsExactDuration()
    {
        const long start = 1000;
        const long duration = 5027;
        var session = new PlaySession(
            1,
            1,
            [
                new PlayEvent(1, 1, PlayEventType.Start, start),
                new PlayEvent(2, 1, PlayEventType.End, start + duration),
            ]);
        var group = new PlaySessionGroupViewModel(
            session,
            42,
            PlaySessionStatus.Ended,
            "2026-12-21 22:24:25",
            [new PlayEventRow(1, "2026-12-21 22:24:25", "开始", false)],
            true,
            start + duration);

        Assert.Equal("1 小时 23 分 47 秒", group.DurationText);
        Assert.Equal("有效时长 1 小时 23 分 47 秒", group.DurationLabel);
        Assert.Equal("2026-12-21 22:24:25 · 有效时长 1 小时 23 分 47 秒", group.Summary);
    }

    [Fact]
    public async Task StartingGameMovesItToTopOfGameList()
    {
        await WithScratchViewModelAsync(async viewModel =>
        {
            var alphaId = await viewModel.AddGameAsync("Alpha", "", "", "");
            await viewModel.ReloadGamesAsync(alphaId);
            var zetaId = await viewModel.AddGameAsync("Zeta", "", "", "");
            await viewModel.ReloadGamesAsync(zetaId);

            Assert.Equal(new[] { "Alpha", "Zeta" }, viewModel.Games.Select(item => item.Name));

            await viewModel.StartAsync();

            Assert.Equal(new[] { "Zeta", "Alpha" }, viewModel.Games.Select(item => item.Name));
            Assert.Equal("01", viewModel.Games[0].IndexText);
            Assert.Equal(zetaId, viewModel.SelectedGame?.Id);
        });
    }

    private static async Task WithScratchViewModelAsync(Func<MainViewModel, Task> test)
    {
        var databasePath = Path.Combine(
            Path.GetTempPath(),
            $"game-time-record-vm-{Guid.NewGuid():N}.db");
        try
        {
            var viewModel = new MainViewModel(new SqliteGameRepository(databasePath));
            await viewModel.InitializeAsync();
            await test(viewModel);
        }
        finally
        {
            File.Delete(databasePath);
        }
    }
}
