using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace GameTimeRecord.App.Views;

public partial class EventTimeDialog : Window
{
    public EventTimeDialog()
        : this(string.Empty)
    {
    }

    public EventTimeDialog(string localTime)
    {
        InitializeComponent();
        TimeBox.Text = localTime;
        Opened += (_, _) =>
        {
            TimeBox.Focus();
            TimeBox.SelectAll();
        };
    }

    public string LocalTimeText => TimeBox.Text ?? string.Empty;

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    private async void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (!DateTime.TryParseExact(
                LocalTimeText,
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out _))
        {
            await AppDialog.ShowMessageAsync(this, "无法保存", "请按“年-月-日 时:分:秒”的格式填写时间。");
            TimeBox.Focus();
            return;
        }

        Close(true);
    }
}
