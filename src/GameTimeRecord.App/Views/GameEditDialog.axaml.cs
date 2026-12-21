using Avalonia.Controls;
using Avalonia.Interactivity;
using GameTimeRecord.Core;

namespace GameTimeRecord.App.Views;

public partial class GameEditDialog : Window
{
    public GameEditDialog()
        : this(null)
    {
    }

    public GameEditDialog(Game? game)
    {
        InitializeComponent();
        Title = game is null ? "新建游戏" : "编辑游戏";
        TitleBar.Caption = Title;
        if (game is not null)
        {
            NameBox.Text = game.Name;
            AliasBox.Text = game.Alias;
            PlatformBox.Text = game.Platform;
            NotesBox.Text = game.Notes;
        }

        Opened += (_, _) => NameBox.Focus();
    }

    public string GameName => NameBox.Text ?? string.Empty;

    public string GameAlias => AliasBox.Text ?? string.Empty;

    public string GamePlatform => PlatformBox.Text ?? string.Empty;

    public string GameNotes => NotesBox.Text ?? string.Empty;

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    private async void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(GameName))
        {
            await AppDialog.ShowMessageAsync(this, "无法保存", "请填写游戏名称。");
            NameBox.Focus();
            return;
        }

        Close(true);
    }
}
