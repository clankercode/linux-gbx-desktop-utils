// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace DolphinGbx.Info;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var path = desktop.Args?.FirstOrDefault(arg => !arg.StartsWith('-'));
            var window = new MainWindow();
            if (!string.IsNullOrEmpty(path))
            {
                window.DataContext = DocumentViewModel.Load(path);
            }

            desktop.MainWindow = window;
#if DEBUG
            window.AttachDevTools();
#endif
        }

        base.OnFrameworkInitializationCompleted();
    }
}
