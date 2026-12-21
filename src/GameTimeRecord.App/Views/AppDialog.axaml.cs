using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace GameTimeRecord.App.Views;

public enum AppDialogKind
{
    Information,
    Warning,
    Error,
}

public partial class AppDialog : Window
{
    private bool _closesWithResult;

    public AppDialog()
        : this("提示", string.Empty, AppDialogKind.Information, false, "确定")
    {
    }

    private AppDialog(
        string title,
        string message,
        AppDialogKind kind,
        bool showSecondaryButton,
        string primaryButtonText)
    {
        InitializeComponent();
        Title = title;
        TitleBar.Caption = title;
        TitleText.Text = title;
        MessageText.Text = message;
        PrimaryButton.Content = primaryButtonText;
        SecondaryButton.IsVisible = showSecondaryButton;
        ApplyKind(kind);
        Opened += (_, _) => PrimaryButton.Focus();
    }

    public static async Task ShowMessageAsync(
        Window? owner,
        string title,
        string message,
        AppDialogKind kind = AppDialogKind.Information)
    {
        var dialog = new AppDialog(title, message, kind, false, "确定");
        if (owner is { IsVisible: true })
        {
            dialog._closesWithResult = true;
            await dialog.ShowDialog<bool>(owner);
        }
        else
        {
            dialog.Show();
        }
    }

    public static async Task<bool> ConfirmAsync(
        Window owner,
        string title,
        string message,
        string primaryButtonText,
        AppDialogKind kind = AppDialogKind.Warning)
    {
        var dialog = new AppDialog(title, message, kind, true, primaryButtonText);
        dialog._closesWithResult = true;
        return await dialog.ShowDialog<bool>(owner);
    }

    public static AppDialog CreateStartupError(Exception exception) =>
        new("无法启动", exception.Message, AppDialogKind.Error, false, "确定");

    private void ApplyKind(AppDialogKind kind)
    {
        var (background, foreground, glyph) = kind switch
        {
            AppDialogKind.Error => ("#F0D8CF", "#9C3A26", "!"),
            AppDialogKind.Warning => ("#F1E5CE", "#8A6118", "!"),
            _ => ("#E4EBF1", "#3A567C", "i"),
        };
        IconBorder.Background = new SolidColorBrush(Color.Parse(background));
        IconText.Foreground = new SolidColorBrush(Color.Parse(foreground));
        IconText.Text = glyph;
    }

    private void PrimaryButton_Click(object? sender, RoutedEventArgs e) => CloseDialog(true);

    private void SecondaryButton_Click(object? sender, RoutedEventArgs e) => CloseDialog(false);

    private void CloseDialog(bool accepted)
    {
        if (_closesWithResult)
        {
            Close(accepted);
        }
        else
        {
            Close();
        }
    }
}
