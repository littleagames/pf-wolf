using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using PFWolf.Editor.ViewModels;

namespace PFWolf.Editor.Views;

/// <summary>
/// The definitions window: a sidebar of pages in groups (game info, game packs, actors, map
/// definitions, pictures and the rest in fields, the level's own, and every YAML file as text),
/// and the page picked beside it
/// </summary>
public partial class DefinitionsWindow : Window
{
    private DefinitionsViewModel? _viewModel;

    public DefinitionsWindow()
    {
        InitializeComponent();
        // YAML can't be indented with tabs: Tab puts in spaces
        SourceBox.Options.ConvertTabsToSpaces = true;
        SourceBox.Options.IndentationSize = 2;
        SourceBox.TextArea.Caret.PositionChanged += (_, _) => UpdateCaretText();
        KeyDown += OnWindowKeyDown;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel != null)
        {
            _viewModel.Files.GoToLineRequested -= OnGoToLine;
            _viewModel.Files.SelectTextRequested -= OnSelectText;
            _viewModel.PropertyChanged -= OnViewModelChanged;
        }
        _viewModel = DataContext as DefinitionsViewModel;
        if (_viewModel != null)
        {
            _viewModel.Files.GoToLineRequested += OnGoToLine;
            _viewModel.Files.SelectTextRequested += OnSelectText;
            _viewModel.PropertyChanged += OnViewModelChanged;
            ShowPage();
        }
    }

    private void OnViewModelChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DefinitionsViewModel.SelectedPage))
            ShowPage();
    }

    // The page shown's control
    private Control? Shown => _viewModel?.SelectedPage is not { } page ? null
        : page.PageKind is DefinitionsPageKind.Files or DefinitionsPageKind.UnpagedFile ? FilesTab
        : page.PageKind == DefinitionsPageKind.LevelOwn ? LevelOwnTab
        : page.Kind switch
        {
            Definitions.DefinitionKind.GameInfo => GameInfoTab,
            Definitions.DefinitionKind.GamePackInfo => GamePacksTab,
            Definitions.DefinitionKind.Actors => ActorsTab,
            Definitions.DefinitionKind.Animations => AnimationsTab,
            Definitions.DefinitionKind.Graphics => GraphicsTab,
            Definitions.DefinitionKind.SpriteScales => SpriteScalesTab,
            Definitions.DefinitionKind.Factions => FactionsTab,
            Definitions.DefinitionKind.Elevator => ElevatorTab,
            Definitions.DefinitionKind.Presenter => PresenterTab,
            Definitions.DefinitionKind.Particles => ParticlesTab,
            Definitions.DefinitionKind.Fonts => FontsTab,
            Definitions.DefinitionKind.StatusBar => StatusBarTab,
            Definitions.DefinitionKind.HudMessages => HudMessagesTab,
            Definitions.DefinitionKind.Intermission => IntermissionTab,
            Definitions.DefinitionKind.Colors => ColorsTab,
            Definitions.DefinitionKind.Translations => TranslationsTab,
            Definitions.DefinitionKind.Language => LanguageTab,
            Definitions.DefinitionKind.FullScreenBar => FullScreenBarTab,
            Definitions.DefinitionKind.Sounds => SoundsTab,
            Definitions.DefinitionKind.Movies => MoviesTab,
            _ => MapDefsTab,
        };

    private bool IsShown(Control page) => Shown == page;

    // The page picked shows (and reads its definitions, once it's shown), the rest hide
    private void ShowPage()
    {
        if (_viewModel == null)
            return;
        var shown = Shown;
        foreach (var page in PageHost.Children)
            page.IsVisible = page == shown;
        foreach (var editor in _viewModel.Editors)
        {
            if (editor != _viewModel.ShownEditor)
                editor.Deactivate();
        }
        if (IsVisible)
            _viewModel.ShownEditor?.Activate();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _viewModel?.ShownEditor?.Activate();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (_viewModel == null)
            return;
        if (e.Key == Key.P && e.KeyModifiers == KeyModifiers.Control)
        {
            GoToBox.Focus();
            GoToBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control)
        {
            if (_viewModel.ShownEditor is { } editor)
            {
                if (editor.SaveCommand.CanExecute(null))
                    editor.SaveCommand.Execute(null);
            }
            else if (IsShown(FilesTab) && _viewModel.Files.SaveCommand.CanExecute(null))
                _viewModel.Files.SaveCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.F && e.KeyModifiers == KeyModifiers.Control)
        {
            // (in a file's text the editor has it first, and finds in the text)
            if (IsShown(LevelOwnTab))
                OpenFind(LevelOwnBox);
            else if (IsShown(FilesTab) && FilesFilter.IsKeyboardFocusWithin && _viewModel.Files.HasSelection)
                OpenFind(SourceBox);
            else if (IsShown(FilesTab))
            {
                FilesFilter.Focus();
                FilesFilter.SelectAll();
            }
            else if (Shown is EntryEditorView entries)
                entries.FocusFilter();
            e.Handled = true;
        }
    }

    // Go to's box: the arrows move through what's found, Enter shows it, Esc goes back to the pages
    private void OnGoToKeyDown(object? sender, KeyEventArgs e)
    {
        if (_viewModel == null)
            return;
        switch (e.Key)
        {
            case Key.Down:
                _viewModel.MoveGoToSelection(1);
                break;
            case Key.Up:
                _viewModel.MoveGoToSelection(-1);
                break;
            case Key.PageDown:
                _viewModel.MoveGoToSelection(10);
                break;
            case Key.PageUp:
                _viewModel.MoveGoToSelection(-10);
                break;
            case Key.Enter when _viewModel.IsGoingTo:
                GoToPicked(null);
                break;
            case Key.Escape when _viewModel.IsGoingTo:
                _viewModel.GoToText = "";
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    // A click on something found shows it
    private void OnResultTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext is GoToResult result)
            GoToPicked(result);
    }

    // Shows what Go to found, and puts the keyboard where it is (the page's list)
    private void GoToPicked(GoToResult? result)
    {
        if (_viewModel == null)
            return;
        _viewModel.GoToCommand.Execute(result);
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (Shown is EntryEditorView entries)
                entries.FocusList();
            else
                PageList.Focus();
        }, Avalonia.Threading.DispatcherPriority.Background);
    }

    // The editor's find panel, with what's searched for in the files' list in it
    private void OpenFind(AvaloniaEdit.TextEditor editor)
    {
        // (there's no find panel till the editor's first shown)
        if (editor.SearchPanel is not { } find)
            return;
        editor.Focus();
        if (editor == SourceBox && _viewModel is { Files: { SearchInside: true } files } && files.Filter.Trim().Length > 0)
            find.SearchPattern = files.Filter.Trim();
        find.Open();
        // (its search box is there once it's laid out, as AvaloniaEdit's own Ctrl+F does it)
        Avalonia.Threading.Dispatcher.UIThread.Post(find.Reactivate, Avalonia.Threading.DispatcherPriority.Input);
    }

    // After the editor has the file just picked (its text is bound, so it changes a moment later)
    private void OnGoToLine(object? sender, int line)
    {
        if (_viewModel != null)
            _viewModel.SelectedPage = _viewModel.FilesPage;
        Avalonia.Threading.Dispatcher.UIThread.Post(() => SelectLine(line), Avalonia.Threading.DispatcherPriority.Background);
    }

    private void SelectLine(int line)
    {
        var document = SourceBox.Document;
        if (document.LineCount == 0)
            return;
        var docLine = document.GetLineByNumber(Math.Clamp(line, 1, document.LineCount));

        if (_viewModel != null)
            _viewModel.SelectedPage = _viewModel.FilesPage;
        SourceBox.Focus();
        SourceBox.Select(docLine.Offset, docLine.Length);
        SourceBox.TextArea.Caret.Line = docLine.LineNumber;
        SourceBox.ScrollToLine(docLine.LineNumber);
    }

    // The search's first in a file picked, selected without taking the keyboard from the list or the search box
    private void OnSelectText(object? sender, (int Index, int Length) found)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var document = SourceBox.Document;
            if (found.Index + found.Length > document.TextLength)
                return;
            SourceBox.Select(found.Index, found.Length);
            var at = document.GetLocation(found.Index);
            SourceBox.ScrollTo(at.Line, at.Column);
        }, Avalonia.Threading.DispatcherPriority.Background);
    }

    private void UpdateCaretText()
    {
        if (_viewModel == null)
            return;
        var caret = SourceBox.TextArea.Caret;
        _viewModel.Files.CaretText = $"Line {caret.Line}, column {caret.Column}";
    }
}
