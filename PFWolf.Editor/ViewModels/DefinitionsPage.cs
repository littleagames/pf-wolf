using CommunityToolkit.Mvvm.ComponentModel;
using PFWolf.Editor.Definitions;

namespace PFWolf.Editor.ViewModels;

/// <summary>What a page of the definitions window shows</summary>
public enum DefinitionsPageKind
{
    /// <summary>A heading over the pages of a group, not a page</summary>
    Heading,

    /// <summary>A definitions kind's entries, in fields</summary>
    Definitions,

    /// <summary>The open level's own definitions, read-only</summary>
    LevelOwn,

    /// <summary>Every YAML file, as text</summary>
    Files,
}

/// <summary>
/// A row of the definitions window's sidebar: a group's heading, or a page under it (a kind's
/// definitions, the level's own, the YAML files), with how many of the mods' files of it don't
/// read and how many of its definitions are changed and not saved
/// </summary>
public sealed partial class DefinitionsPage : ObservableObject
{
    private DefinitionsPage(DefinitionsPageKind pageKind, string title, DefinitionKind? kind, string? toolTip)
    {
        PageKind = pageKind;
        Title = title;
        Kind = kind;
        ToolTip = toolTip;
    }

    public static DefinitionsPage Heading(string title) => new(DefinitionsPageKind.Heading, title, null, null);

    public static DefinitionsPage Definitions(DefinitionKind kind, string? toolTip = null)
        => new(DefinitionsPageKind.Definitions, DefinitionKinds.Title(kind), kind, toolTip);

    public static DefinitionsPage LevelOwn()
        => new(DefinitionsPageKind.LevelOwn, "This level's own", null,
            "The open level's own walls, doors, flats, triggers and extra things (a UWMF level's), read-only");

    public static DefinitionsPage Files()
        => new(DefinitionsPageKind.Files, "YAML files", null, "Every YAML file in pfwolf.pk3 and the mods, as text, each checked as the game reads it");

    public DefinitionsPageKind PageKind { get; }
    public string Title { get; }

    /// <summary>The definitions kind it shows, for a definitions page</summary>
    public DefinitionKind? Kind { get; }

    public string? ToolTip { get; }

    public bool IsHeading => PageKind == DefinitionsPageKind.Heading;
    public bool IsPage => !IsHeading;

    /// <summary>Whether it's listed (Blake Stone's elevator and presenter only for a game with them)</summary>
    [ObservableProperty] private bool _isShown = true;

    /// <summary>How many of the mods' files of it don't read as the game reads them</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblems), nameof(ProblemsText), nameof(ProblemsToolTip))]
    private int _problems;

    /// <summary>How many of its definitions (or, for the YAML files, files) are changed and not saved</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnsaved), nameof(UnsavedText), nameof(UnsavedToolTip))]
    private int _unsaved;

    public bool HasProblems => Problems > 0;
    public bool HasUnsaved => Unsaved > 0;
    public string ProblemsText => $"⚠ {Problems}";
    public string UnsavedText => $"● {Unsaved}";

    public string ProblemsToolTip => Problems == 1
        ? "One of the mods' files of these doesn't read as the game reads it (YAML files lists it)"
        : $"{Problems} of the mods' files of these don't read as the game reads them (YAML files lists them)";

    public string UnsavedToolTip => PageKind == DefinitionsPageKind.Files
        ? "The file shown is changed and not saved"
        : Unsaved == 1 ? "One definition here is changed and not saved" : $"{Unsaved} definitions here are changed and not saved";

    public override string ToString() => Title;
}
