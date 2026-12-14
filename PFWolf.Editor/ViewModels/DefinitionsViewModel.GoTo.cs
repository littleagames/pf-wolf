using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PFWolf.Editor.Definitions;

namespace PFWolf.Editor.ViewModels;

/// <summary>Something Go to found: a page, or an entry of a kind (with its path)</summary>
public sealed record GoToResult(string Title, string Detail, DefinitionsPage Page, IReadOnlyList<string>? Path)
{
    public bool IsEntry => Path != null;
    public override string ToString() => Title;
}

/// <summary>Go to (Ctrl+P): finds pages by name and every entry of every kind, and shows the one picked</summary>
public sealed partial class DefinitionsViewModel
{
    /// <summary>The most results listed (the rest are found by typing more)</summary>
    public const int MostResults = 200;

    // Every kind's entries, read on the first search and again once the definitions change
    private List<(DefinitionsPage Page, DefinitionEntry Entry, string Text)>? _goToEntries;

    /// <summary>What's typed in Go to</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGoingTo))]
    private string _goToText = "";

    /// <summary>Something's typed in Go to: its results show in place of the pages</summary>
    public bool IsGoingTo => GoToText.Trim().Length > 0;

    public ObservableCollection<GoToResult> GoToResults { get; } = [];

    [ObservableProperty] private GoToResult? _selectedResult;

    /// <summary>How many were found ("12 found", "200 of 1,045: type more")</summary>
    [ObservableProperty] private string _goToCountText = "";

    partial void OnGoToTextChanged(string value) => FindGoTo();

    private void ForgetGoToEntries()
    {
        _goToEntries = null;
        _languageUses = null;
        if (IsGoingTo)
            FindGoTo();
    }

    // The pages and entries with every word typed in their name (or, for an entry, its page's
    // and group's), best first: a whole name, then a name starting so, then the rest
    private void FindGoTo()
    {
        GoToResults.Clear();
        var words = GoToText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            GoToCountText = "";
            SelectedResult = null;
            return;
        }

        var phrase = string.Join(' ', words);
        int Rank(string name) => name.Equals(phrase, StringComparison.OrdinalIgnoreCase) ? 0
            : name.StartsWith(phrase, StringComparison.OrdinalIgnoreCase) ? 1
            : name.Contains(phrase, StringComparison.OrdinalIgnoreCase) ? 2
            : 3;
        bool HasAll(string text) => words.All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));

        var pages = Pages
            .Where(page => page is { IsPage: true, IsShown: true } && HasAll(page.Title))
            .Select(page => (Rank: Rank(page.Title), Result: new GoToResult(page.Title, GroupOf(page) + (page.File != null ? " · YAML file" : ""), page, null)));
        var entries = GoToEntries()
            .Where(entry => HasAll(entry.Text))
            .Select(entry => (Rank: Rank(entry.Entry.Name), Result: new GoToResult(entry.Entry.Name, DetailOf(entry.Page, entry.Entry), entry.Page, entry.Entry.Path)));

        // (pages before entries of the same rank: a page is what's most often wanted)
        var found = pages.Concat(entries).OrderBy(result => result.Rank).Select(result => result.Result).ToList();
        foreach (var result in found.Take(MostResults))
            GoToResults.Add(result);
        GoToCountText = found.Count == 0 ? "Nothing found"
            : found.Count > MostResults ? $"{MostResults} of {found.Count:N0} found: type more to narrow them"
            : found.Count == 1 ? "1 found" : $"{found.Count:N0} found";
        SelectedResult = GoToResults.FirstOrDefault();
    }

    // The heading a page is under
    private string GroupOf(DefinitionsPage page)
    {
        int at = Pages.ToList().IndexOf(page);
        return Pages.Take(at).LastOrDefault(heading => heading.IsHeading)?.Title ?? "";
    }

    // Where an entry is: its page, and its group in it (a mapdefs table, the file an actor's in)
    private static string DetailOf(DefinitionsPage page, DefinitionEntry entry)
        => entry.Group.Length > 0 && !entry.Group.Equals(entry.Name, StringComparison.OrdinalIgnoreCase) ? $"{page.Title} › {entry.Group}" : page.Title;

    // Every entry of the kinds the game has, with the text a search looks in
    private List<(DefinitionsPage Page, DefinitionEntry Entry, string Text)> GoToEntries()
    {
        if (_goToEntries != null)
            return _goToEntries;
        _goToEntries = [];
        foreach (var page in Pages.Where(page => page is { Kind: not null, IsShown: true }))
        {
            var kind = page.Kind!.Value;
            if (Set(kind) is not { } set)
                continue;
            IEnumerable<DefinitionEntry> entries = DefinitionSchemas.Sections(kind) is { } sections
                ? sections.Fields.Select(field => new DefinitionEntry([field.Key], field.Key, ""))
                : set.Entries(baseOnly: false);
            foreach (var entry in entries)
                _goToEntries.Add((page, entry, $"{entry.Name} {entry.Group} {page.Title}"));
        }
        return _goToEntries;
    }

    /// <summary>Shows what Go to found (the result picked, or the first), and empties Go to</summary>
    [RelayCommand]
    private void GoTo(GoToResult? result)
    {
        result ??= SelectedResult ?? GoToResults.FirstOrDefault();
        if (result == null)
            return;
        GoToText = "";
        if (result.Path != null && result.Page.Kind is { } kind)
            ShowEntry(kind, result.Path);
        else
        {
            // (picking a kind with no page again shows its file again)
            if (SelectedPage == result.Page && result.Page.File is { } file)
                ShowUnpaged(file);
            SelectedPage = result.Page;
        }
    }

    /// <summary>Moves the result picked up or down (arrow keys in Go to's box)</summary>
    public void MoveGoToSelection(int by)
    {
        if (GoToResults.Count == 0)
            return;
        int at = SelectedResult == null ? -1 : GoToResults.IndexOf(SelectedResult);
        SelectedResult = GoToResults[Math.Clamp(at + by, 0, GoToResults.Count - 1)];
    }
}
