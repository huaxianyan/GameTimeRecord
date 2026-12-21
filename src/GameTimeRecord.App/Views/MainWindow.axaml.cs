using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GameTimeRecord.App.Services;
using GameTimeRecord.App.ViewModels;
using GameTimeRecord.Core.Data;

namespace GameTimeRecord.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _clockTimer;
    private readonly DispatcherTimer _copyResetTimer;
    private Button? _notifiedCopyButton;
    private bool _selectionChanging;
    private bool _closeCheckRunning;
    private bool _closeAllowed;
    private int _copyVersion;

    public MainWindow()
        : this(CreateViewModel())
    {
    }

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => _viewModel.RefreshLiveStatistics();

        _copyResetTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _copyResetTimer.Tick += (_, _) => ResetCopyNotice();
    }

    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        await RunAsync(async () =>
        {
            await _viewModel.InitializeAsync();
            SyncSelection();
            _clockTimer.Start();
        });
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (_closeAllowed)
        {
            _clockTimer.Stop();
            _copyResetTimer.Stop();
            base.OnClosing(e);
            return;
        }

        base.OnClosing(e);
        if (e.Cancel)
        {
            return;
        }

        e.Cancel = true;
        if (_closeCheckRunning)
        {
            return;
        }

        _closeCheckRunning = true;
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                var playingGames = await _viewModel.GetPlayingGameNamesAsync();
                if (playingGames.Count > 0)
                {
                    await AppDialog.ShowMessageAsync(
                        this,
                        "仍有游戏正在计时",
                        $"请先暂停或结束以下游戏：\n\n{string.Join("\n", playingGames)}");
                    return;
                }

                _closeAllowed = true;
                Close();
            }
            catch (Exception exception)
            {
                await ShowErrorAsync(exception);
            }
            finally
            {
                _closeCheckRunning = false;
            }
        });
    }

    private async void GamesList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_selectionChanging || GamesList.SelectedItem is not GameListItem item)
        {
            return;
        }

        if (item.Game.Id == _viewModel.SelectedGame?.Id)
        {
            return;
        }

        ResetCopyNotice();
        await RunAsync(() => _viewModel.SelectGameAsync(item.Game));
    }

    private async void AddGame_Click(object? sender, RoutedEventArgs e)
    {
        var dialog = new GameEditDialog();
        if (!await dialog.ShowDialog<bool>(this))
        {
            return;
        }

        await RunAsync(async () =>
        {
            var gameId = await _viewModel.AddGameAsync(dialog.GameName, dialog.GameAlias, dialog.GamePlatform, dialog.GameNotes);
            await _viewModel.ReloadGamesAsync(gameId);
            SyncSelection();
        });
    }

    private async void EditGame_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedGame is not { } game)
        {
            return;
        }

        var dialog = new GameEditDialog(game);
        if (!await dialog.ShowDialog<bool>(this))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await _viewModel.UpdateSelectedGameAsync(dialog.GameName, dialog.GameAlias, dialog.GamePlatform, dialog.GameNotes);
            SyncSelection();
        });
    }

    private async void DeleteGame_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedGame is not { } game)
        {
            return;
        }

        var confirmed = await AppDialog.ConfirmAsync(
            this,
            "删除游戏",
            $"将删除《{game.Name}》及其全部游玩记录，且无法恢复。",
            "删除");
        if (!confirmed)
        {
            return;
        }

        ResetCopyNotice();
        await RunAsync(async () =>
        {
            await _viewModel.DeleteSelectedGameAsync();
            SyncSelection();
        });
    }

    private async void Start_Click(object? sender, RoutedEventArgs e) =>
        await RunAsync(() => _viewModel.StartAsync());

    private async void Pause_Click(object? sender, RoutedEventArgs e) =>
        await RunAsync(() => _viewModel.PauseAsync());

    private async void Resume_Click(object? sender, RoutedEventArgs e) =>
        await RunAsync(() => _viewModel.ResumeAsync());

    private async void End_Click(object? sender, RoutedEventArgs e) =>
        await RunAsync(() => _viewModel.EndAsync());

    private async void EditEvent_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PlayEventRow row })
        {
            return;
        }

        var dialog = new EventTimeDialog(row.LocalTime);
        if (!await dialog.ShowDialog<bool>(this))
        {
            return;
        }

        await RunAsync(() => _viewModel.UpdateEventTimeAsync(row, dialog.LocalTimeText));
    }

    private async void CopyTotal_Click(object? sender, RoutedEventArgs e) =>
        await CopyStatisticAsync(sender as Button, _viewModel.TotalSeconds);

    private async void CopyCount_Click(object? sender, RoutedEventArgs e) =>
        await CopyStatisticAsync(sender as Button, _viewModel.PlayCount);

    private async void CopyFirstPlayedAt_Click(object? sender, RoutedEventArgs e) =>
        await CopyStatisticAsync(sender as Button, _viewModel.FirstPlayedAt);

    private async void CopyLastPlayedAt_Click(object? sender, RoutedEventArgs e) =>
        await CopyStatisticAsync(sender as Button, _viewModel.LastPlayedAt);

    private async Task CopyStatisticAsync(Button? button, string value)
    {
        if (button is null)
        {
            return;
        }

        ResetCopyNotice();
        var version = ++_copyVersion;
        var result = await ClipboardWriter.WriteTextAsync(value);
        if (version != _copyVersion)
        {
            return;
        }

        if (!result.Success)
        {
            await AppDialog.ShowMessageAsync(this, "复制失败", result.FailureDetail, AppDialogKind.Error);
            return;
        }

        button.Classes.Add("done");
        button.Content = "已复制";
        _notifiedCopyButton = button;
        _copyResetTimer.Stop();
        _copyResetTimer.Start();
    }

    private void ResetCopyNotice()
    {
        _copyResetTimer.Stop();
        if (_notifiedCopyButton is null)
        {
            return;
        }

        _notifiedCopyButton.Classes.Remove("done");
        _notifiedCopyButton.Content = "复制";
        _notifiedCopyButton = null;
    }

    private void SyncSelection()
    {
        _selectionChanging = true;
        try
        {
            var selected = _viewModel.Games.FirstOrDefault(item => item.Game.Id == _viewModel.SelectedGame?.Id);
            GamesList.SelectedItem = selected;
            if (selected is not null)
            {
                GamesList.ScrollIntoView(selected);
            }
        }
        finally
        {
            _selectionChanging = false;
        }
    }

    private static MainViewModel CreateViewModel()
    {
        // GAMETIMERECORD_DATA_DIR lets UI tests run against a scratch database.
        var dataDirectory = Environment.GetEnvironmentVariable("GAMETIMERECORD_DATA_DIR");
        if (string.IsNullOrWhiteSpace(dataDirectory))
        {
            var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localData))
            {
                throw new InvalidOperationException("找不到本机应用数据目录。");
            }

            dataDirectory = Path.Combine(localData, "GameTimeRecord");
        }

        var databasePath = Path.Combine(dataDirectory, "game-time-record.db");
        return new MainViewModel(new SqliteGameRepository(databasePath));
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            await ShowErrorAsync(exception);
        }
    }

    private Task ShowErrorAsync(Exception exception) =>
        AppDialog.ShowMessageAsync(this, "操作未完成", exception.Message, AppDialogKind.Error);
}
