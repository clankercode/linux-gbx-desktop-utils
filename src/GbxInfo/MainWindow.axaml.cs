// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using DolphinGbx.Core.Dump;

namespace DolphinGbx.Info;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is not DocumentViewModel viewModel || viewModel.ThumbnailPng is not { Length: > 0 } png)
        {
            return;
        }

        SummaryThumbnail.Source = new Bitmap(new MemoryStream(png));
        Title = "GBX Info — " + Path.GetFileName(viewModel.FilePath);
    }

    private async void OnCopyAsText(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DocumentViewModel viewModel)
        {
            return;
        }

        var text = viewModel.CopyText;
        if (TopLevel.GetTopLevel(this)?.Clipboard is IClipboard clipboard)
        {
            await clipboard.SetTextAsync(text);
        }
    }
}
