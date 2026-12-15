// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DolphinGbx.Core.Dump;

namespace DolphinGbx.Info;

public sealed class DocumentViewModel : INotifyPropertyChanged
{
    private string _filter = "";

    private DocumentViewModel(GbxDocument document)
    {
        Document = document;
        FilePath = document.FilePath;
        CopyAsText = new CopyTextCommand(document);
        BodyRoots = [new BodyNodeViewModel(document.Body)];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public GbxDocument Document { get; }

    public string FilePath { get; }

    public byte[]? ThumbnailPng => Document.ThumbnailPng;

    public string CopyText => TextRenderer.Render(Document);

    public ICommand CopyAsText { get; }

    public ObservableCollection<BodyNodeViewModel> BodyRoots { get; }

    public string Filter
    {
        get => _filter;
        set
        {
            if (_filter == value)
            {
                return;
            }

            _filter = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SummaryRows));
            OnPropertyChanged(nameof(ContainerRows));
            OnPropertyChanged(nameof(ChunkRows));
            OnPropertyChanged(nameof(EmbeddedRows));
            OnPropertyChanged(nameof(HeaderXmlText));
        }
    }

    public IReadOnlyList<DumpRow> SummaryRows => DocumentFilter.MatchingRows(Document.Summary.Rows, _filter);

    public IReadOnlyList<DumpRow> ContainerRows => DocumentFilter.MatchingRows(Document.Container.Rows, _filter);

    public IReadOnlyList<DumpRow> ChunkRows => DocumentFilter.MatchingRows(Document.Chunks.Rows, _filter);

    public IReadOnlyList<DumpRow> EmbeddedRows => DocumentFilter.MatchingRows(Document.Embedded.Rows, _filter);

    public string HeaderXmlText => string.Join('\n', DocumentFilter.MatchingLines(Document.HeaderXml, _filter));

    public static DocumentViewModel Load(string path) => new(GbxInspector.Inspect(path));

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class CopyTextCommand : ICommand
    {
        private readonly GbxDocument _document;

        public CopyTextCommand(GbxDocument document) => _document = document;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            var text = TextRenderer.Render(_document);
            if (parameter is Action<string> sink)
            {
                sink(text);
            }
        }
    }
}

public sealed class BodyNodeViewModel : INotifyPropertyChanged
{
    private readonly BodyNode _node;
    private bool _expanded;
    private bool _loaded;

    public BodyNodeViewModel(BodyNode node)
    {
        _node = node;
        Children = new ObservableCollection<BodyNodeViewModel>();
        if (node.HasChildren)
        {
            Children.Add(new BodyNodeViewModel(BodyNode.Leaf("")));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Text => _node.Text;

    public ObservableCollection<BodyNodeViewModel> Children { get; }

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
            {
                return;
            }

            _expanded = value;
            if (value)
            {
                EnsureChildren();
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }

    public void EnsureChildren()
    {
        if (_loaded || !_node.HasChildren)
        {
            return;
        }

        _loaded = true;
        Children.Clear();
        foreach (var child in _node.Expand())
        {
            Children.Add(new BodyNodeViewModel(child));
        }
    }
}
