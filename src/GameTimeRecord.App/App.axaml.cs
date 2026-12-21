using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using GameTimeRecord.App.Views;

namespace GameTimeRecord.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                if (desktop.MainWindow is MainWindow owner)
                {
                    _ = AppDialog.ShowMessageAsync(owner, "出现未处理的错误", e.Exception.Message, AppDialogKind.Error);
                }
            };

            try
            {
                desktop.MainWindow = new MainWindow();
            }
            catch (Exception exception)
            {
                var dialog = AppDialog.CreateStartupError(exception);
                dialog.Closed += (_, _) =>
                {
                    if (desktop.MainWindow == dialog)
                    {
                        desktop.Shutdown(1);
                    }
                };
                desktop.MainWindow = dialog;
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
