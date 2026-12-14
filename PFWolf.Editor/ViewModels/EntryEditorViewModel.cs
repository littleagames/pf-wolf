using PFWolf.Editor.Data;
using PFWolf.Assets.Sounds;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PFWolf.Assets;
using PFWolf.Editor.Definitions;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Editor.ViewModels;

/// <summary>A definition as a tab lists it</summary>
public sealed partial class EntryItem : ObservableObject
{
    public EntryItem(DefinitionEntry entry, bool isSet, string? description, string detail = "", Avalonia.Media.Imaging.Bitmap? icon = null)
    {
        Entry = entry;
        IsSet = isSet;
        _description = description;
        Detail = detail;
        Icon = icon;
    }

    public DefinitionEntry Entry { get; }
    public string Name => Entry.Name;
    public string Group => Entry.Group;

    /// <summary>What it is, beside its name: a thing's class, a wall's texture</summary>
    public string Detail { get; }

    /// <summary>Its picture (a wall's texture, a thing's sprite), or null</summary>
    public Avalonia.Media.Imaging.Bitmap? Icon { get; }

    public bool HasIcon => Icon != null;

    /// <summary>The game has it (a game-info section can be listed without being set)</summary>
    public bool IsSet { get; }

    /// <summary>One whose description is worked out when it's first shown (a language string's: which files name it)</summary>
    public static EntryItem Lazy(DefinitionEntry entry, bool isSet, Func<string?> describe, string detail = "", Avalonia.Media.Imaging.Bitmap? icon = null)
        => new(entry, isSet, null, detail, icon) { _describe = describe };

    private string? _description;
    private Func<string?>? _describe;

    public string? Description
    {
        get
        {
            if (_describe != null)
            {
                _description = _describe();
                _describe = null;
            }
            return _description;
        }
    }

    /// <summary>It's been changed here and not saved</summary>
    [ObservableProperty] private bool _hasEdits;

    public double Opacity => IsSet ? 1 : 0.55;

    public string ToolTip => (Description ?? YamlNodes.Describe(Entry.Path)) + (IsSet ? "" : "\nNot set: the game uses its default");

    public string Key => EntryEditorViewModel.KeyOf(Entry.Path);
}

/// <summary>A kind of definition New… can make: a mapdefs table (walls, doors, things...)</summary>
public sealed record NewEntryChoice(string Key, string? Description);

/// <summary>A file with a part in a definition, as the tab lists it</summary>
public sealed record OriginItem(DefinitionFile File, string Label, string Part)
{
    public string ToolTip => $"{File.Label}\n{Part}. Edit YAML opens the file at the definition.";
}

/// <summary>
/// A tab of the definitions window: the definitions of one kind (game-info's sections, the
/// releases, the mapdefs entries), and the one picked as fields. Edits are kept for each
/// definition until they're saved or reverted; saving writes just what changed, into the mod
/// picked (pfwolf.pk3 is read-only).
/// </summary>
public sealed partial class EntryEditorViewModel : ObservableObject
{
    private readonly DefinitionsViewModel _owner;
    private List<EntryItem> _all = [];
    // Definitions opened, by key: their fields, and the value they were opened with
    private readonly Dictionary<string, (FieldNode? Root, YamlNode? Original)> _open = [];
    private DefinitionSuggestions _suggestions = new(null);
    private FieldContext _context;

    public EntryEditorViewModel(DefinitionsViewModel owner, DefinitionKind kind)
    {
        _owner = owner;
        Kind = kind;
        NewChoices = kind switch
        {
            DefinitionKind.MapDefs => MapDefsTables(),
            DefinitionKind.StatusBar => [.. StatusBarSchema.Parts.Select(part => new NewEntryChoice(part.Name, part.Description))],
            DefinitionKind.FullScreenBar => [.. StatusBarSchema.FullScreenParts.Select(part => new NewEntryChoice(part.Name, part.Description))],
            _ => [],
        };
        _context = MakeContext();
        owner.DefinitionsChanged += (_, _) => Invalidate(keepEdits: true);
        owner.Reloaded += (_, _) =>
        {
            // The old game's pictures are gone
            _all = [];
            Items.Clear();
            _suggestions = new DefinitionSuggestions(owner.Content);
            _context = MakeContext();
            // (what wasn't saved goes with the game loaded before: the sidebar stops counting it now, not when the page is next shown)
            _open.Clear();
            UnsavedCount = 0;
            Invalidate(keepEdits: false);
        };
    }

    // Listed again when it's next shown (each tab reads its files only once it's looked at)
    private bool _stale = true, _staleKeepsEdits = true, _active;

    private void Invalidate(bool keepEdits)
    {
        _stale = true;
        _staleKeepsEdits &= keepEdits;
        if (_active)
            Activate();
    }

    /// <summary>The tab is shown: it lists its definitions, if they've changed since</summary>
    public void Activate()
    {
        _active = true;
        if (!_stale)
            return;
        var keepEdits = _staleKeepsEdits;
        _stale = false;
        _staleKeepsEdits = true;
        Refresh(keepEdits);
    }

    /// <summary>The tab is hidden</summary>
    public void Deactivate() => _active = false;

    private FieldContext MakeContext() => new()
    {
        Suggestions = hint => _suggestions.For(hint),
        Changed = OnFieldChanged,
        AskKey = (title, prompt, check) => _owner.AskText?.Invoke(title, prompt, "", check) ?? Task.FromResult<string?>(null),
    };

    public DefinitionKind Kind { get; }
    public string Title => DefinitionKinds.Title(Kind);

    public ObservableCollection<EntryItem> Items { get; } = [];

    [ObservableProperty] private string _filter = "";
    [ObservableProperty] private string _countText = "";

    /// <summary>With nothing to list, what the page is for (a full-screen bar no game has yet); else empty</summary>
    [ObservableProperty] private string _emptyText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(DeleteEntryCommand), nameof(TakeOutCommand))]
    private EntryItem? _selectedItem;

    /// <summary>The definition's fields, shown as a tree</summary>
    public ObservableCollection<FieldNode> Rows { get; } = [];

    public ObservableCollection<OriginItem> Origins { get; } = [];

    /// <summary>For a class: what it has from its parents (and what places it on a map)</summary>
    public ObservableCollection<string> Inherited { get; } = [];

    public bool HasInherited => Inherited.Count > 0;

    [ObservableProperty] private string _heading = "";
    [ObservableProperty] private string _subheading = "";
    [ObservableProperty] private string _description = "";

    /// <summary>What's wrong with the fields as they are (a word where a number goes)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _error = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(RevertCommand))]
    private bool _isChanged;

    /// <summary>The definition is to be taken out when it's saved</summary>
    [ObservableProperty] private bool _isDeleted;

    public bool HasSelection => SelectedItem != null;

    // The full-screen bar's page: the status bar's parts, as drawn over a full-screen view
    private bool IsFullScreenBar => Kind == DefinitionKind.FullScreenBar;
    public bool HasError => Error.Length > 0;
    public bool CanAddEntries => Kind is DefinitionKind.GamePackInfo or DefinitionKind.MapDefs or DefinitionKind.Actors or DefinitionKind.Animations
        or DefinitionKind.Graphics or DefinitionKind.Fonts or DefinitionKind.SpriteScales or DefinitionKind.StatusBar or DefinitionKind.FullScreenBar or DefinitionKind.HudMessages
        or DefinitionKind.Colors or DefinitionKind.Translations or DefinitionKind.Language or DefinitionKind.Sounds or DefinitionKind.Movies;

    /// <summary>What New… can make, when it's asked (mapdefs: its tables of entries, walls, doors, things...); empty when there's one kind</summary>
    public IReadOnlyList<NewEntryChoice> NewChoices { get; }

    public bool HasNewChoices => NewChoices.Count > 0;

    public string NewChoicesToolTip => Kind == DefinitionKind.StatusBar
        ? "A new part: pick which (the face, the keys, a picture of your own...)"
        : Kind == DefinitionKind.FullScreenBar
        ? "A new part: pick which (the health, the ammo, a picture of your own...). It starts as the status bar's, where it has one"
        : "A new entry: pick its table (walls, doors, things...)";

    /// <summary>New… makes its one kind straight away</summary>
    public bool CanAddWithoutChoice => CanAddEntries && !HasNewChoices;

    public static string KeyOf(IReadOnlyList<string> path) => string.Join("\u001f", path);

    //
    // Listing
    //

    /// <summary>Lists the definitions again: the game loaded again, or something saved</summary>
    public void Refresh(bool keepEdits)
    {
        var picked = SelectedItem?.Key;
        if (!keepEdits)
            _open.Clear();
        else
        {
            // Saved or unchanged: opened again from the files
            foreach (var key in _open.Where(open => !Changed(open.Value)).Select(open => open.Key).ToList())
                _open.Remove(key);
        }

        _all = ListEntries();
        foreach (var item in _all)
            item.HasEdits = _open.ContainsKey(item.Key);
        Refilter();
        SelectedItem = _all.FirstOrDefault(item => item.Key == picked) is { } again && Items.Contains(again) ? again : Items.FirstOrDefault();
        if (SelectedItem != null && SelectedItem.Key == picked)
            Open(SelectedItem);
        CountUnsaved();
    }

    private List<EntryItem> ListEntries()
    {
        var set = _owner.Set(Kind);
        if (set == null)
            return [];
        if (DefinitionSchemas.Sections(Kind) is { } sections)
        {
            // Every section the game reads, set or not, then any other key the files have
            var merged = set.Merged;
            var items = sections.Fields
                .Select(field => new EntryItem(new DefinitionEntry([field.Key], field.Key, ""), YamlNodes.Get(merged, [field.Key]) != null, field.Description))
                .ToList();
            foreach (var (key, _) in merged.Children)
            {
                if (key is YamlScalarNode { Value: { } name } && sections.Field(name) == null)
                    items.Add(new EntryItem(new DefinitionEntry([name], name, ""), true, "Not a key the game reads"));
            }
            return items;
        }

        var entries = set.Entries(baseOnly: false).Select(entry =>
        {
            var value = set.ValueOf(entry.Path, baseOnly: false);
            var (detail, icon) = Describe(entry, value);
            return EntryItem.Lazy(entry, true, () => DescriptionOf(entry), detail, icon);
        }).ToList();

        // pfwolf.pk3's that a mod takes out (!remove): listed still, so that can be taken back out of the mod
        var listed = entries.Select(item => item.Key).ToHashSet();
        foreach (var entry in set.Entries(baseOnly: true).Where(entry => !listed.Contains(KeyOf(entry.Path))))
        {
            var (_, icon) = Describe(entry, set.ValueOf(entry.Path, baseOnly: true));
            entries.Add(new EntryItem(entry, false,
                "Taken out by a mod (written !remove). \"Take out the mod's change\" brings pfwolf.pk3's back.", "taken out by a mod", icon));
        }
        return entries;
    }

    // What an entry is, in a word, and its picture: a thing's class and sprite, a wall's texture
    private (string Detail, Avalonia.Media.Imaging.Bitmap? Icon) Describe(DefinitionEntry entry, YamlNode? value)
    {
        string? Field(params string[] names) => names.Select(name => (YamlNodes.Get(value, [name]) as YamlScalarNode)?.Value)
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));

        switch (Kind)
        {
            case DefinitionKind.Actors:
                return (Field("parent") is { } parent ? $"← {parent}" : "", _owner.Art?.Invoke(FieldHint.Class, entry.Name));
            case DefinitionKind.GamePackInfo:
                return (Field("title") ?? "", null);
            case DefinitionKind.MapDefs when entry.Path.Count > 1:
                if (Field("class") is { } thing)
                    return (thing, _owner.Art?.Invoke(FieldHint.Class, thing));
                if (Field("north", "east", "south", "west", "texture") is { } texture)
                    return (texture, _owner.Art?.Invoke(FieldHint.Texture, texture));
                return (Field("action", "shape") ?? (value is YamlScalarNode scalar ? scalar.Value ?? "" : ""), null);
            case DefinitionKind.Animations:
            {
                // "3 frames, loops", its first frame as the picture; one the game left out says so
                var frames = (YamlNodes.Get(value, ["frames"]) as YamlSequenceNode)?.Children ?? [];
                var names = frames.Select(frame => frame is YamlScalarNode s ? s.Value : (YamlNodes.Get(frame, ["name"]) as YamlScalarNode)?.Value)
                    .Where(name => !string.IsNullOrEmpty(name)).ToList();
                bool once = names.Count > 0 && names[^1]!.Equals(AnimationDefinition.Stop, StringComparison.OrdinalIgnoreCase);
                int count = names.Count - (once ? 1 : 0);
                var detail = $"{count} frame{(count == 1 ? "" : "s")}, {(once ? "plays once" : "loops")}";
                if (_owner.Content?.Assets.AnimationProblems.ContainsKey(entry.Name) == true)
                    detail = "⚠ " + detail;
                return (detail, count > 0 ? _owner.Art?.Invoke(FieldHint.Texture, names[0]!) : null);
            }
            case DefinitionKind.Graphics:
            {
                // "GARDA1 20,2 24x32", the picture it makes as its picture; one the game left out says so
                var detail = $"{Field("source")} {Field("x") ?? "0"},{Field("y") ?? "0"} {Field("width") ?? "?"}x{Field("height") ?? "?"}";
                if (_owner.Content?.Assets.CropProblems.ContainsKey(entry.Name) == true)
                    detail = "⚠ " + detail;
                return (detail, _owner.Art?.Invoke(FieldHint.Picture, entry.Name));
            }
            case DefinitionKind.Fonts:
                // "vga: Font5", "graphic: FONTN{code:000}", "sheet: FDGOLD"
                return ($"{Field("type") ?? "vga"}{(Field("source", "pattern", "image") is { } from ? $": {from}" : "")}", null);
            case DefinitionKind.SpriteScales:
            {
                // "×2, 8 frames", its first frame as the picture; one the game left out says so
                var frames = SpriteFrames(entry.Name);
                var detail = $"×{(value as YamlScalarNode)?.Value}, {(frames.Count == 1 && frames[0].Equals(entry.Name, StringComparison.OrdinalIgnoreCase) ? "1 frame" : $"{frames.Count} frame{(frames.Count == 1 ? "" : "s")}")}";
                if (_owner.Content?.Assets.SpriteScaleProblems.ContainsKey(entry.Name) == true)
                    detail = "⚠ " + detail;
                return (detail, frames.Count > 0 ? _owner.Art?.Invoke(FieldHint.Sprite, frames[0]) : null);
            }
            case DefinitionKind.StatusBar:
            case DefinitionKind.FullScreenBar:
            {
                // "at 136,6", its picture where it has one (the bar's, a face's, an icon's)
                var firstFace = (YamlNodes.Get(value, ["faces"]) as YamlSequenceNode)?.Children.FirstOrDefault();
                var facePic = ((YamlNodes.Get(firstFace, ["pics"]) as YamlSequenceNode)?.Children.FirstOrDefault() as YamlScalarNode)?.Value;
                var pic = Field("pic") ?? facePic ?? Field("ready", "lit", "heart-good");
                var at = Field("x") != null || Field("y") != null ? $"at {Field("x") ?? "0"},{Field("y") ?? "0"}" : "";
                var detail = StatusBarSchema.PartOf(entry.Name, IsFullScreenBar) == null
                    ? IsFullScreenBar && entry.Name.Equals("border", StringComparison.OrdinalIgnoreCase) ? "⚠ not drawn in full screen" : "⚠ not a part the game draws" : $"{at}{(Field("top") == "true" ? " on the top bar" : "")}";
                return (detail, pic != null ? _owner.Art?.Invoke(FieldHint.Picture, pic) : null);
            }
            case DefinitionKind.HudMessages:
            {
                // "← Center, White, 5 s": what it sets itself
                var duration = int.TryParse(Field("duration"), out var tics) ? $"{tics / 70.0:0.#} s" : null;
                var builtOn = Field("parent") is { } styleParent ? $"← {styleParent}" : null;
                return (string.Join(", ", new[] { builtOn, Field("anchor"), Field("color"), duration }.Where(part => part != null)), null);
            }
            case DefinitionKind.Language:
            {
                // Its text on one line, each line break shown
                var text = (value as YamlScalarNode)?.Value ?? "";
                var line = text.Replace("\r\n", "\n").TrimEnd('\n').Replace("\n", " ⏎ ");
                return (line.Length > 90 ? line[..89] + "…" : line.Length == 0 ? "(empty)" : line, null);
            }
            case DefinitionKind.Translations:
            {
                // "2 ranges, 32 colors", drawn on what uses it (else the colors it changes)
                var ranges = (value as YamlSequenceNode)?.Children.Select(range => (range as YamlScalarNode)?.Value ?? "").ToList() ?? [];
                if (ranges.Count == 0)
                    return ("its own colors", null);
                if (ColorTranslationSchema.Problems(entry.Name, ranges) is [var problem, ..])
                    return ("⚠ " + problem[(problem.IndexOf('\"') is var quote and >= 0 ? quote : 0)..], null);
                var palette = _owner.Content?.Palette ?? [];
                var (recolored, banded) = ColorTranslationSchema.Summary(ranges, palette);
                var detail = $"{ranges.Count} range{(ranges.Count == 1 ? "" : "s")}, {recolored} color{(recolored == 1 ? "" : "s")}{(banded ? ", some from a row down" : "")}";
                if (palette.Length == 0 || _owner.Recolored is not { } draw)
                    return (detail, null);
                var translation = TranslationTable.BuildTranslation(ranges, palette, entry.Name, []);
                var drawnOn = TranslationUses(entry.Name).Select(use => use.Class).FirstOrDefault(cls => cls != null && _owner.Content!.Actors.ContainsKey(cls));
                return (detail, (drawnOn != null ? draw(drawnOn, translation) : null) ?? draw(null, translation));
            }
            case DefinitionKind.Sounds:
                // "DSDROPN · ALDROPN · PCDROPN", "→ switches/normbutn", "one of 2: guard/death1, guard/death2"
                return (SoundSchema.Summary(ProfileOf(value)), null);
            case DefinitionKind.Movies:
                // "52 frames, 2.6 s, 4 sounds, in EndPAL", with its first frame
                return (MovieSchema.Summary(MovieOf(value), _owner.Content?.Find<JamMovieAsset>(entry.Name)), _owner.Art?.Invoke(FieldHint.Movie, entry.Name));
            case DefinitionKind.Colors:
            {
                // "#890000", with a swatch of the palette color the game draws for it
                var hex = (value as YamlScalarNode)?.Value ?? "";
                if (ColorsSchema.Check(entry.Name, hex) != null)
                    return ($"⚠ {hex} isn't a #RRGGBB color", null);
                var index = PaletteIndexOf(hex);
                return (index is { } i ? $"{hex}  (palette {i})" : hex, index is { } swatchIndex ? Swatch(swatchIndex) : null);
            }
            default:
                return ("", null);
        }
    }

    // The game palette's closest color to a #RRGGBB, as the game draws it (AssetManager.PaletteIndexOf)
    private byte? PaletteIndexOf(string hex)
    {
        if (_owner.Content?.Palette is not { Length: > 0 } palette)
            return null;
        var color = PFWolf.Entities.Color.FromHexRGBA(hex);
        return new Palette { Colors = palette }.ClosestIndex(color.Red, color.Green, color.Blue);
    }

    // A square of one palette color (the window's art cache makes it)
    private Avalonia.Media.Imaging.Bitmap? Swatch(byte index)
        => _owner.Art?.Invoke(FieldHint.Color, index.ToString(CultureInfo.InvariantCulture));

    private string? DescriptionOf(DefinitionEntry entry) => Kind switch
    {
        DefinitionKind.MapDefs => DefinitionSchemas.MapDefs.Field(entry.Path[0])?.Description,
        // What the game made of it when it loaded
        DefinitionKind.Animations => _owner.Content?.Assets.AnimationProblems.GetValueOrDefault(entry.Name) is { } problem
            ? $"When the game loaded: {problem}"
            : null,
        DefinitionKind.Graphics => _owner.Content?.Assets.CropProblems.GetValueOrDefault(entry.Name) is { } problem
            ? $"When the game loaded: {problem}"
            : null,
        DefinitionKind.SpriteScales => _owner.Content?.Assets.SpriteScaleProblems.GetValueOrDefault(entry.Name) is { } problem
            ? $"When the game loaded: {problem}"
            : SpriteScaleTarget(entry.Name),
        DefinitionKind.StatusBar => StatusBarSchema.PartOf(entry.Name)?.Description
                                    ?? "Not a part the game draws: it's read, and left alone (a misspelt name?)",
        DefinitionKind.FullScreenBar => StatusBarSchema.PartOf(entry.Name, fullScreen: true)?.Description
                                        ?? (entry.Name.Equals("border", StringComparison.OrdinalIgnoreCase)
                                            ? "Not drawn in full screen: there's no view border then (the status bar's border is its own)"
                                            : "Not a part the game draws: it's read, and left alone (a misspelt name?)"),
        DefinitionKind.HudMessages => MessageStyleUse(entry.Name),
        DefinitionKind.Colors => ColorsSchema.UseOf(entry.Name)
                                 ?? "A color of the game's own (the engine doesn't draw in it by name): menus, texts, fonts, definitions and Lua can name it",
        DefinitionKind.Translations => TranslationUseText(entry.Name),
        DefinitionKind.Language => LanguageUseText(entry.Name),
        DefinitionKind.Sounds => SoundUseText(entry),
        DefinitionKind.Movies => MovieUseText(entry.Name),
        _ => null,
    };

    // Where the game plays a movie: game-info's title sequence and episodes' end-movie name it
    private string MovieUseText(string name)
    {
        if (_owner.Content is not { } content)
            return "";
        bool Is(string? movie) => name.Equals(movie, StringComparison.OrdinalIgnoreCase);
        var uses = new List<string>();
        if (content.GameInfo?.TitleSequence is { } titles)
        {
            if (titles.Intro.Any(screen => Is(screen.Movie)))
                uses.Add("in the title sequence's intro");
            if (titles.Loop.Any(screen => Is(screen.Movie)))
                uses.Add("in the title loop");
            if (titles.Quit.Any(screen => Is(screen.Movie)))
                uses.Add("on quitting");
        }
        // "Mission 1:\nSTAR Institute" as "Mission 1"
        var episodes = (content.GameInfo?.Episodes ?? []).Where(episode => Is(episode.Value.EndMovie))
            .Select(episode => (episode.Value.Name ?? episode.Key).Split('\n')[0].Trim().TrimEnd(':')).ToList();
        if (episodes.Count > 0)
            uses.Add($"after {(episodes.Count == 1 ? episodes[0] : $"{string.Join(", ", episodes.SkipLast(1))} and {episodes[^1]}")} {(episodes.Count == 1 ? "is" : "are")} won");
        var played = uses.Count == 0
            ? "game-info doesn't play it (a title screen's movie, an episode's end-movie)"
            : $"Played {string.Join("; ", uses)}";
        return content.Find<JamMovieAsset>(name) == null
            ? $"{played}. The game has no movie by this name (gamepack-info's JamMovieFileLoader names them), so it's never played"
            : $"{played}. ▶ Play plays it in the art browser (as it's saved, without its fades and sounds)";
    }

    // What a sound's description says plays it, and whose it is
    private string SoundUseText(DefinitionEntry entry)
    {
        var uses = (_owner.SoundUses.GetValueOrDefault(entry.Name) ?? []).Select(use => use.Label).ToList();
        var played = uses.Count == 0
            ? "Nothing in actordefs, mapdefs, game-info or another sound plays it: a script can (game.playsound), and the engine its own"
            : $"Played by {string.Join(", ", uses.Take(6))}{(uses.Count > 6 ? $" and {uses.Count - 6} more" : "")}";
        var set = _owner.Set(Kind);
        var whose = set?.PackSoundFile(entry.Path) is { } packFile
            ? $" {packFile.EntryPath.Replace('\\', '/')} has its own, which wins over the shared one: a mod changes it in its {set.ModSoundFile(entry.Path)}."
            : " A mod changes it in its sounds/sound-seq.yaml.";
        return played + "." + whose + " The game plays its digitized sound if digitized sound is on, else its AdLib one, else its PC speaker one.";
    }

    // A sound's fields as the game reads them (left out: unset)
    // A movie's fields as the game reads them (its frame-tics, palette and sounds)
    internal static MovieInfo MovieOf(YamlNode? value)
    {
        var info = new MovieInfo();
        if (int.TryParse((YamlNodes.Get(value, ["frame-tics"]) as YamlScalarNode)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var tics))
            info.FrameTics = tics;
        info.Palette = (YamlNodes.Get(value, ["palette"]) as YamlScalarNode)?.Value;
        if (YamlNodes.Get(value, ["sounds"]) is YamlMappingNode sounds)
        {
            foreach (var (key, sound) in sounds.Children)
            {
                if (int.TryParse((key as YamlScalarNode)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && sound is YamlScalarNode { Value: { } soundName })
                    info.Sounds[number] = soundName;
            }
        }
        return info;
    }

    internal static SoundProfile ProfileOf(YamlNode? value)
    {
        string? Text(string key) => (YamlNodes.Get(value, [key]) as YamlScalarNode)?.Value is { Length: > 0 } text ? text : null;
        float? Number(string key) => float.TryParse(Text(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
        return new SoundProfile
        {
            Digitized = Text("digitized"),
            AdLib = Text("adlib"),
            PC = Text("pc"),
            Alias = Text("alias"),
            Channel = Text("channel"),
            Volume = Number("volume"),
            VolumeVariance = Number("volume-variance"),
            Pitch = Number("pitch"),
            PitchVariance = Number("pitch-variance"),
            Reverb = Number("reverb"),
            Random = (YamlNodes.Get(value, ["random"]) as YamlSequenceNode)?.Children.OfType<YamlScalarNode>()
                .Select(name => name.Value ?? "").Where(name => name.Length > 0).ToList() ?? [],
        };
    }

    /// <summary>The sounds page: the sound picked can be played, as it's being edited; the movies page: the movie, in the art browser</summary>
    public bool CanPlay => Kind is DefinitionKind.Sounds or DefinitionKind.Movies;

    public string PlayToolTip => Kind == DefinitionKind.Movies
        ? "Plays it in the art browser, as it's saved (frame-tics and palette), without its fades and sounds"
        : "Plays it as the game would (its fields as they are here): its digitized sound, else AdLib, else PC speaker";

    /// <summary>Plays the sound picked as the game would (its fields as they're being edited), and says what played; shows the movie picked in the art browser</summary>
    [RelayCommand]
    private void Play()
    {
        if (SelectedItem is not { } item)
            return;
        if (Kind == DefinitionKind.Movies)
        {
            if (_owner.Content?.Find<JamMovieAsset>(item.Name) == null)
            {
                _owner.Status = $"The game has no movie called {item.Name} to play";
                return;
            }
            _owner.ShowInArtBrowser?.Invoke(ArtKind.Movie, item.Name);
            _owner.Status = $"{item.Name} is playing in the art browser";
            return;
        }
        if (Kind != DefinitionKind.Sounds)
            return;
        var edited = _open.TryGetValue(item.Key, out var open) ? open.Root?.Build([]) : null;
        _owner.Status = _owner.PlaySound(item.Name, edited != null ? ProfileOf(edited) : null) is { } played
            ? $"{item.Name} played {played.Asset} ({SoundCatalog.KindName(played.Kind)})"
            : $"{item.Name} has nothing to play here (no sound for a device the game has, or no sound device)";
    }

    /// <summary>
    /// What draws through a translation, as the definitions name it: game-info's player colors,
    /// a faction's (or a class of it), a class's translation property, a mapdefs thing's. Each
    /// with the class to show it on, where there's one.
    /// </summary>
    internal List<(string Text, string? Class)> TranslationUses(string translation)
    {
        var uses = new List<(string, string?)>();
        if (_owner.Content is not { } content)
            return uses;
        bool Is(string? name) => translation.Equals(name, StringComparison.OrdinalIgnoreCase);
        static string? Property(ActorData actor, string key)
            => actor.Properties.FirstOrDefault(property => property.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Value?.ToString();

        if (content.GameInfo?.PlayerColors.Any(Is) == true)
            uses.Add(("a player color (game-info player-colors)", "Player"));
        foreach (var (faction, definition) in content.Assets.FindInGamePackIfAny<FactionsAsset>("factions")?.Factions ?? [])
        {
            if (Is(definition.Translation))
            {
                // Shown on a class of the faction's, else on one that isn't on another side
                var member = content.Actors.FirstOrDefault(actor => faction.Equals(Property(actor.Value, "faction"), StringComparison.OrdinalIgnoreCase)).Key;
                uses.Add(($"the {faction} faction's members", member ?? (content.Actors.ContainsKey("Guard") ? "Guard" : null)));
            }
            foreach (var (className, named) in definition.ClassTranslations.Where(pair => Is(pair.Value)))
                uses.Add(($"{className} in the {faction} faction", className));
        }
        foreach (var (className, actor) in content.Actors.Where(actor => Is(Property(actor.Value, "translation"))).OrderBy(actor => actor.Key, StringComparer.OrdinalIgnoreCase))
            uses.Add(($"the {className} class", className));
        foreach (var (id, thing) in content.MapDefs.Things.Where(thing => Is(thing.Value.Translation)).OrderBy(thing => thing.Key))
            uses.Add(($"mapdefs thing {id} ({thing.Class})", thing.Class));
        return uses;
    }

    // What a language string's description says names it
    private string LanguageUseText(string key)
    {
        var files = _owner.LanguageUses.GetValueOrDefault(key) ?? [];
        var named = files.Count == 0
            ? "No definitions file names it: the engine's own text (its menus, messages and screens) or a script's"
            : $"Named in {string.Join(", ", files.Take(6))}{(files.Count > 6 ? $" and {files.Count - 6} more" : "")}";
        return named + ". The game reads " + LanguageSchema.Language + " only: the game pack's string wins over the shared one, and a mod's language/" + LanguageSchema.Language + ".yaml over both.";
    }

    // What a translation's description says draws through it
    private string TranslationUseText(string translation)
    {
        var uses = TranslationUses(translation);
        var said = uses.Count == 0
            ? "No definition names it: a script can (actor.translation), and the game's own may (the team games' flags and carriers)"
            : $"Drawn on {string.Join(", ", uses.Take(8).Select(use => use.Text))}{(uses.Count > 8 ? $" and {uses.Count - 8} more" : "")}";
        return said + ". The picture is its first, drawn through it; with none, the colors it changes, as they are over what they become.";
    }

    // What a message style is for: Default's place, and the messages game-info's hud-messages gives it
    private string MessageStyleUse(string style)
    {
        var uses = new List<string>();
        if (style.Equals(HudMessageSchema.DefaultStyle, StringComparison.OrdinalIgnoreCase))
            uses.Add("What every style builds on (a style without a parent), and what a message without a style uses");
        if (_owner.Content?.GameInfo?.HudMessages is { } messages)
        {
            if (messages.PickupStyle.Equals(style, StringComparison.OrdinalIgnoreCase))
                uses.Add("Items' pickup messages (game-info hud-messages pickup-style)");
            if (messages.LockStyle.Equals(style, StringComparison.OrdinalIgnoreCase))
                uses.Add("Locked doors' messages (game-info hud-messages lock-style)");
            if (messages.ObituaryStyle.Equals(style, StringComparison.OrdinalIgnoreCase))
                uses.Add("What killed the player (game-info hud-messages obituary-style)");
        }
        uses.Add($"Lua: game.message(text, \"{style}\"); the console: msg {style} <text>. Left out, a field comes from the parent style.");
        return string.Join(". ", uses);
    }

    /// <summary>
    /// The sprite frames a spritedefs entry scales, as the game matches them
    /// (SpriteDefinitionsAsset.EntryFor): the frame of its name, else every frame of a sprite's 4
    /// letters that has no entry of its own
    /// </summary>
    private List<string> SpriteFrames(string entry)
    {
        if (_owner.Content?.Assets is not { } assets)
            return [];
        if (assets.Exists<SpriteAsset>(entry))
            return [entry.ToUpperInvariant()];
        var scales = _owner.Set(Kind)?.ValueOf([DefinitionSet.SpriteScalesKey], baseOnly: false) as YamlMappingNode;
        return assets.AssetNames
            .Where(name => !name.Contains('/') && name.Length > 4 && name.StartsWith(entry, StringComparison.OrdinalIgnoreCase) && entry.Length == 4
                           && assets.Exists<SpriteAsset>(name) && YamlNodes.Get(scales, [name]) == null)
            .Select(name => name.ToUpperInvariant())
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    // What a scale applies to, in words
    private string? SpriteScaleTarget(string entry)
    {
        if (_owner.Content == null)
            return null;
        var frames = SpriteFrames(entry);
        if (frames.Count == 0)
            return "No sprite has that name (a frame like GARDA1, or a sprite's 4 letters like GARD)";
        return frames.Count == 1 && frames[0].Equals(entry, StringComparison.OrdinalIgnoreCase)
            ? $"The frame {frames[0]} only"
            : $"Every frame of {entry.ToUpperInvariant()} without a scale of its own: {string.Join(", ", frames.Take(12))}{(frames.Count > 12 ? $" and {frames.Count - 12} more" : "")}";
    }

    partial void OnFilterChanged(string value) => Refilter();

    private void Refilter()
    {
        var selected = SelectedItem;
        var words = Filter.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Items.Clear();
        foreach (var item in _all.Where(item => words.All(word => item.Name.Contains(word, StringComparison.OrdinalIgnoreCase)
                                                                 || item.Group.Contains(word, StringComparison.OrdinalIgnoreCase)
                                                                 || item.Detail.Contains(word, StringComparison.OrdinalIgnoreCase))))
            Items.Add(item);
        CountText = Items.Count == _all.Count ? $"{Items.Count} {Noun}" : $"{Items.Count} of {_all.Count} {Noun}";
        EmptyText = _all.Count > 0 || !IsFullScreenBar ? ""
            : "The game has no full-screen bar: with the view full screen (view size 21) no status bar is drawn. "
              + "Pick New… to add a part. It's drawn over the view, and starts as the status bar's part of that name, to move where it goes. "
              + "A background with a height sets how far up from the bottom the parts' y counts.";
        if (selected != null && Items.Contains(selected))
            SelectedItem = selected;
    }

    private string Noun => Kind switch
    {
        DefinitionKind.GameInfo or DefinitionKind.Factions or DefinitionKind.Elevator or DefinitionKind.Presenter or DefinitionKind.Particles
            or DefinitionKind.Intermission => "sections",
        DefinitionKind.GamePackInfo => "games",
        DefinitionKind.Actors => "classes",
        DefinitionKind.Animations => "animations",
        DefinitionKind.Graphics => "pictures",
        DefinitionKind.Fonts => "fonts",
        DefinitionKind.SpriteScales => "scales",
        DefinitionKind.StatusBar or DefinitionKind.FullScreenBar => "parts",
        DefinitionKind.HudMessages => "styles",
        DefinitionKind.Colors => "colors",
        DefinitionKind.Translations => "translations",
        DefinitionKind.Language => "strings",
        DefinitionKind.Sounds => "sounds",
        DefinitionKind.Movies => "movies",
        _ => "entries",
    };

    //
    // The definition picked
    //

    partial void OnSelectedItemChanged(EntryItem? value) => Open(value);

    private void Open(EntryItem? item)
    {
        Rows.Clear();
        Origins.Clear();
        Inherited.Clear();
        OnPropertyChanged(nameof(HasInherited));
        Error = "";
        IsChanged = false;
        IsDeleted = false;
        Heading = "";
        Subheading = "";
        Description = "";
        var set = _owner.Set(Kind);
        if (item == null || set == null)
            return;

        var path = item.Entry.Path;
        if (!_open.TryGetValue(item.Key, out var open))
        {
            var value = set.ValueOf(path, baseOnly: false);
            var baseValue = set.ValueOf(path, baseOnly: true);
            var root = new FieldNode(SchemaFor(path), path[^1], value is null ? null : YamlNodes.Clone(value), baseValue, null, _context,
                isEntry: !DefinitionKinds.IsSections(Kind));
            root.EnsureChildren();
            HideFieldsThatDoNotApply(root, path);
            // One the game doesn't have (taken out by a mod) starts as its empty fields, which isn't a change
            open = (root, value ?? root.Build([]));
            _open[item.Key] = open;
        }

        if (open.Root == null)
            IsDeleted = true;
        else if (open.Root.IsGroup && open.Root.Schema?.Type == FieldType.Record)
        {
            foreach (var row in open.Root.Children)
                Rows.Add(row);
        }
        else if (open.Root.IsGroup)
        {
            // A list or dictionary as itself, opened, so it can be added to (end-strings, maps...)
            open.Root.IsExpanded = true;
            Rows.Add(open.Root);
        }
        else
            Rows.Add(open.Root);

        Heading = Kind switch
        {
            DefinitionKind.MapDefs => $"{path[0]} {path[^1]}",
            _ => item.Name,
        };
        Description = item.Description ?? "";
        var defining = set.FilesDefining(path);
        Subheading = defining.Count == 0
            ? (DefinitionKinds.IsSections(Kind) && !item.IsSet ? "Not set: the game uses its default" : "Not saved yet")
            : defining.Count == 1 ? $"From {defining[0].Label}" : $"From {defining[^1].Label}, over {defining.Count - 1} more";
        for (int i = 0; i < defining.Count; i++)
        {
            var file = defining[i];
            Origins.Add(new OriginItem(file, file.Label, i == defining.Count - 1 ? "Its say is the last, so it's what the game uses (or merges last)" : "Laid over by the files after it"));
        }
        if (Kind == DefinitionKind.Actors)
            FillInherited(item.Name, set.Merged);
        else if (Kind == DefinitionKind.HudMessages)
            FillInheritedStyle(item.Name, set.Merged);
        UpdateChanged();
    }

    private FieldSchema SchemaFor(IReadOnlyList<string> path) => Kind switch
    {
        DefinitionKind.GameInfo or DefinitionKind.Factions or DefinitionKind.Elevator or DefinitionKind.Presenter or DefinitionKind.Particles
            or DefinitionKind.Intermission
            => DefinitionSchemas.Sections(Kind)!.Field(path[0]) ?? FieldSchema.For(typeof(object), path[0]),
        DefinitionKind.GamePackInfo => DefinitionSchemas.GamePack,
        DefinitionKind.MapDefs => DefinitionSchemas.MapDefs.Field(path[0]) is { } table
            ? path.Count > 1 && table.Type == FieldType.Dictionary ? table.Item! : table
            : FieldSchema.For(typeof(object), path[0]),
        DefinitionKind.Animations => DefinitionSchemas.Animation,
        DefinitionKind.Graphics => DefinitionSchemas.Graphic,
        DefinitionKind.Fonts => DefinitionSchemas.Font,
        DefinitionKind.SpriteScales => DefinitionSchemas.SpriteScale(path[^1]),
        DefinitionKind.StatusBar or DefinitionKind.FullScreenBar => DefinitionSchemas.StatusBarPart,
        DefinitionKind.HudMessages => DefinitionSchemas.MessageStyle,
        DefinitionKind.Colors => ColorsSchema.Color(path[^1]),
        DefinitionKind.Translations => ColorTranslationSchema.Translation(path[^1]),
        DefinitionKind.Language => LanguageSchema.String(path[^1]),
        DefinitionKind.Sounds => DefinitionSchemas.Sound,
        DefinitionKind.Movies => DefinitionSchemas.Movie,
        _ => DefinitionSchemas.Actor,
    };

    // A class's flags, properties and states from its parents that it doesn't set itself, nearest
    // parent first, and the map things that place it
    private void FillInherited(string className, YamlMappingNode merged)
    {
        static IEnumerable<string> Keys(YamlNode? node)
            => (node as YamlMappingNode)?.Children.Keys.OfType<YamlScalarNode>().Select(key => key.Value ?? "") ?? [];
        static IEnumerable<string> Flags(YamlNode? node)
            => (node as YamlSequenceNode)?.Children.OfType<YamlScalarNode>().Select(flag => flag.Value ?? "") ?? [];

        var own = YamlNodes.Get(merged, [className]);
        var flags = new HashSet<string>(Flags(YamlNodes.Get(own, ["flags"])), StringComparer.OrdinalIgnoreCase);
        var properties = new HashSet<string>(Keys(YamlNodes.Get(own, ["properties"])), StringComparer.OrdinalIgnoreCase);
        var states = new HashSet<string>(Keys(YamlNodes.Get(own, ["states"])), StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.Ordinal) { className };

        var parent = (YamlNodes.Get(own, ["parent"]) as YamlScalarNode)?.Value;
        while (!string.IsNullOrEmpty(parent) && seen.Add(parent) && YamlNodes.Get(merged, [parent]) is YamlMappingNode parentClass)
        {
            var newFlags = Flags(YamlNodes.Get(parentClass, ["flags"])).Where(flags.Add).ToList();
            if (newFlags.Count > 0)
                Inherited.Add($"{parent}: flags {string.Join(", ", newFlags)}");
            if (YamlNodes.Get(parentClass, ["properties"]) is YamlMappingNode parentProperties)
            {
                foreach (var (key, value) in parentProperties.Children)
                {
                    if (key is YamlScalarNode { Value: { } name } && properties.Add(name))
                        Inherited.Add($"{parent}: {name} = {YamlText.Inline(value)}");
                }
            }
            var newStates = Keys(YamlNodes.Get(parentClass, ["states"])).Where(states.Add).ToList();
            if (newStates.Count > 0)
                Inherited.Add($"{parent}: states {string.Join(", ", newStates)}");
            parent = (YamlNodes.Get(parentClass, ["parent"]) as YamlScalarNode)?.Value;
        }

        if (_owner.Content?.MapDefs.Things.Where(thing => thing.Value.Class.Equals(className, StringComparison.OrdinalIgnoreCase))
                .Select(thing => thing.Key).Order().ToList() is { Count: > 0 } placedBy)
            Inherited.Add($"Placed by map things {string.Join(", ", placedBy.Take(24))}{(placedBy.Count > 24 ? $" and {placedBy.Count - 24} more" : "")}");
        OnPropertyChanged(nameof(HasInherited));
    }

    // A message style's fields from its parents that it leaves out, nearest first: a style
    // without a parent builds on Default (HudMessageManager)
    private void FillInheritedStyle(string style, YamlMappingNode merged)
    {
        var own = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Own(YamlNode? node)
        {
            foreach (var key in (node as YamlMappingNode)?.Children.Keys.OfType<YamlScalarNode>() ?? [])
                own.Add(key.Value ?? "");
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { style };
        var node = YamlNodes.Get(merged, [style]);
        Own(node);
        string? Parent(YamlNode? of, string name)
            => (YamlNodes.Get(of, ["parent"]) as YamlScalarNode)?.Value is { Length: > 0 } parent ? parent
                : name.Equals(HudMessageSchema.DefaultStyle, StringComparison.OrdinalIgnoreCase) ? null : HudMessageSchema.DefaultStyle;

        var next = Parent(node, style);
        while (next != null && seen.Add(next) && YamlNodes.Get(merged, [next]) is YamlMappingNode parentStyle)
        {
            foreach (var (key, value) in parentStyle.Children)
            {
                if (key is YamlScalarNode { Value: { } name } && name != "parent" && own.Add(name))
                    Inherited.Add($"{next}: {name} = {YamlText.Inline(value)}");
            }
            next = Parent(parentStyle, next);
        }
        OnPropertyChanged(nameof(HasInherited));
    }

    // Walls and doors are read as one type, and a wall's switch as a patch's, whose fields say
    // which they're for ("Doors only: ...", "Patches only: ...")
    private void HideFieldsThatDoNotApply(FieldNode root, IReadOnlyList<string> path)
    {
        // A font shows the keys its type reads (vga, graphic, sheet)
        if (Kind == DefinitionKind.Fonts)
        {
            var type = (root.Build([]) is YamlMappingNode font ? YamlNodes.Get(font, ["type"]) as YamlScalarNode : null)?.Value;
            root.HideUnset(field => !FontSchema.AppliesTo(field.Key, type));
            return;
        }
        // A status bar part shows the keys the game reads for it (the face's faces, the keys' spacing)
        if (Kind is DefinitionKind.StatusBar or DefinitionKind.FullScreenBar)
        {
            root.HideUnset(field => !StatusBarSchema.AppliesTo(field.Key, path[^1], IsFullScreenBar));
            return;
        }
        if (Kind != DefinitionKind.MapDefs || path.Count < 2)
            return;
        string[] others = path[0].ToLowerInvariant() switch
        {
            "walls" => ["Doors only", "Patches only"],
            "doors" => ["Walls only", "Patches only"],
            _ => [],
        };
        if (others.Length > 0)
            root.HideUnset(field => others.Any(other => field.Description?.StartsWith(other, StringComparison.OrdinalIgnoreCase) == true));
    }

    private void OnFieldChanged() => UpdateChanged();

    private bool Changed((FieldNode? Root, YamlNode? Original) open)
        => open.Root == null ? open.Original != null : !YamlNodes.Equal(open.Root.Build([]), open.Original);

    private void UpdateChanged()
    {
        if (SelectedItem == null || !_open.TryGetValue(SelectedItem.Key, out var open))
            return;
        var errors = new List<string>();
        var built = open.Root?.Build(errors);
        IsChanged = open.Root == null ? open.Original != null : !YamlNodes.Equal(built, open.Original);
        Error = string.Join("\n", errors);
        SelectedItem.HasEdits = IsChanged;
        CountUnsaved();
    }

    /// <summary>How many definitions here are changed and not saved (the sidebar shows it)</summary>
    [ObservableProperty] private int _unsavedCount;

    private void CountUnsaved() => UnsavedCount = _open.Count(open => Changed(open.Value));

    //
    // Commands
    //

    [RelayCommand(CanExecute = nameof(IsChanged))]
    private void Revert()
    {
        if (SelectedItem == null)
            return;
        _open.Remove(SelectedItem.Key);
        SelectedItem.HasEdits = false;
        Open(SelectedItem);
    }

    /// <summary>Saves the definition into the mod picked (pfwolf.pk3 is read-only)</summary>
    [RelayCommand(CanExecute = nameof(IsChanged))]
    private async Task SaveAsync()
    {
        if (SelectedItem is { } item)
            await SaveEntry(item.Key);
    }

    /// <summary>The definitions changed here and not saved, as they're named to a person ("Actors: Guard")</summary>
    public IReadOnlyList<string> UnsavedNames
        => _open.Where(open => Changed(open.Value)).Select(open => $"{Title}: {YamlNodes.Describe(open.Key.Split('\u001f'))}").ToList();

    /// <summary>Saves every definition changed here; false (with what's wrong shown) when one isn't saved</summary>
    public async Task<bool> SaveAllAsync()
    {
        foreach (var key in _open.Where(open => Changed(open.Value)).Select(open => open.Key).ToList())
        {
            if (!await SaveEntry(key))
                return false;
        }
        return true;
    }

    // Saves one definition's edits; false when they aren't saved
    private async Task<bool> SaveEntry(string key)
    {
        if (_owner.Set(Kind) is not { } set || _owner.Content is not { } content || !_open.TryGetValue(key, out var open))
            return false;
        var path = key.Split('\u001f');
        var name = YamlNodes.Describe(path);

        void Fail(string message)
        {
            if (SelectedItem?.Key == key)
                Error = message;
            _owner.Status = $"{Title}: {name} isn't saved. {message}";
        }

        var errors = new List<string>();
        var edited = open.Root?.Build(errors);
        if (errors.Count > 0)
        {
            Fail("Not saved: " + string.Join("\n", errors));
            return false;
        }

        if (await _owner.ModToSaveIn() is not { } mod)
            return false;

        try
        {
            var write = set.PlanWrite(path, edited, mod);
            var places = DefinitionSaver.Save(write);
            _open.Remove(key);
            if (_all.FirstOrDefault(item => item.Key == key) is { } item)
                item.HasEdits = false;
            CountUnsaved();
            _owner.FileSaved(mod, places, write.Notes);
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Fail($"Not saved: {e.Message}");
            return false;
        }
    }

    private bool CanDelete => SelectedItem != null && !DefinitionKinds.IsSections(Kind);

    /// <summary>Marks the definition to be taken out when it's saved</summary>
    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void DeleteEntry()
    {
        if (SelectedItem is not { } item || !_open.TryGetValue(item.Key, out var open))
            return;
        _open[item.Key] = (null, open.Original);
        Open(item);
    }

    private bool CanTakeOut => SelectedItem != null && _owner.SaveTarget is { } target
                               && _owner.Set(Kind)?.ModChanges(SelectedItem.Entry.Path, target.Path) == true;

    /// <summary>Takes the mod's own say in the definition out, so it's what pfwolf.pk3 (and the mods before) make it</summary>
    [RelayCommand(CanExecute = nameof(CanTakeOut))]
    private void TakeOut()
    {
        if (SelectedItem is not { } item || _owner.Set(Kind) is not { } set || _owner.Content is not { } content || _owner.SaveTarget is not { } target)
            return;
        try
        {
            var write = set.PlanTakeOut(item.Entry.Path, target.Path);
            var places = DefinitionSaver.Save(write);
            _open.Remove(item.Key);
            item.HasEdits = false;
            CountUnsaved();
            _owner.FileSaved(target.Path, places, write.Notes);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Error = $"Not changed: {e.Message}";
        }
    }

    // The mapdefs tables New… can add an entry to: those of numbered entries with fields (walls, doors, things...)
    private static List<NewEntryChoice> MapDefsTables()
        => DefinitionSchemas.MapDefs.Fields
            .Where(table => table.Type == FieldType.Dictionary && table.Item?.Type == FieldType.Record)
            .Select(table => new NewEntryChoice(table.Key, table.Description))
            .ToList();

    /// <summary>
    /// Starts a new definition (a game, a mapdefs entry in the table picked from New…'s list, a class),
    /// saved like any other
    /// </summary>
    [RelayCommand]
    private async Task NewEntryAsync(string? choice)
    {
        if (!CanAddEntries || _owner.Set(Kind) is not { } set || _owner.AskText == null)
            return;
        var merged = set.Merged;

        IReadOnlyList<string> path;
        YamlNode value;
        string? note = null;     // said in place of "is new"
        switch (Kind)
        {
            case DefinitionKind.MapDefs:
            {
                var table = choice ?? SelectedItem?.Entry.Path[0] ?? "things";
                if (TableAsNamed(table, merged) is not { } named)
                {
                    _owner.Status = $"{table} isn't a table of entries: pick walls, doors, things... from New…";
                    return;
                }
                table = named;
                var used = (YamlNodes.Get(merged, [table]) as YamlMappingNode)?.Children.Keys.OfType<YamlScalarNode>()
                    .Select(key => int.TryParse(key.Value, out var id) ? id : -1).ToHashSet() ?? [];
                var free = FreeId(table, used);
                var id = await _owner.AskText($"New {table} entry", $"Its number (the map value that means it):", free.ToString(CultureInfo.InvariantCulture),
                    candidate => !int.TryParse(candidate.Trim(), out var number) || number < 0 ? "It's a number, 0 or more"
                        : used.Contains(number) ? $"There's a {table} {number} already" : null);
                if (id == null)
                    return;
                path = [table, id.Trim()];
                value = new YamlMappingNode();
                break;
            }
            case DefinitionKind.GamePackInfo:
            {
                var id = await _owner.AskText("New game", "Its id (what --game names it), lower case with dashes:", "my-game",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => !(char.IsLetterOrDigit(c) || c == '-'))
                        ? "Letters, digits and dashes"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (id == null)
                    return;
                path = [id.Trim()];
                value = new YamlMappingNode { { "title", id.Trim() }, { "base-pack", "standalone" } };
                break;
            }
            case DefinitionKind.Animations:
            {
                var name = await _owner.AskText("New animation", "Its name (as walls, flats and pictures use it; a texture's own name animates it everywhere):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => char.IsWhiteSpace(c) || c is '/' or '\\' or ':')
                        ? "A name without spaces, slashes or colons"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [name.Trim().ToUpperInvariant()];
                value = new YamlMappingNode
                {
                    { "tics", AnimationDefinition.DefaultTics.ToString(CultureInfo.InvariantCulture) },
                    { "frames", new YamlSequenceNode() },
                };
                break;
            }
            case DefinitionKind.Graphics:
            {
                var name = await _owner.AskText("New cropped picture", "Its name (as menus, the status bar and player.face use it; a picture's own name replaces it everywhere):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => char.IsWhiteSpace(c) || c is '/' or '\\' or ':')
                        ? "A name without spaces, slashes or colons"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [name.Trim().ToUpperInvariant()];
                value = new YamlMappingNode
                {
                    { "source", "" },
                    { "x", "0" },
                    { "y", "0" },
                    { "width", "64" },
                    { "height", "64" },
                };
                break;
            }
            case DefinitionKind.Fonts:
            {
                var name = await _owner.AskText("New font", "Its name (as menus, messages, the status bar and scripts name it):", "",
                    candidate => Data.FontCatalog.NameProblem(candidate, taken => YamlNodes.Get(merged, [taken]) != null));
                if (name == null)
                    return;
                path = [name.Trim()];
                // The picked font's copy, else a vga font with the small font's letters
                value = SelectedItem != null && set.ValueOf(SelectedItem.Entry.Path, baseOnly: false) is { } picked
                    ? YamlNodes.Clone(picked)
                    : new YamlMappingNode { { "type", "vga" }, { "source", PFWolf.Fonts.FontNames.Small } };
                // A vga font's source defaults to its own name, which the copy hasn't got: it's named
                if (SelectedItem != null && value is YamlMappingNode copy && YamlNodes.Get(copy, ["source"]) == null
                    && FontSchema.AppliesTo("source", (YamlNodes.Get(copy, ["type"]) as YamlScalarNode)?.Value))
                    copy.Add("source", SelectedItem.Name);
                break;
            }
            case DefinitionKind.StatusBar:
            case DefinitionKind.FullScreenBar:
            {
                // A part picked from New…'s list; icon- and count- are named in full (icon-heart)
                var part = choice ?? StatusBarSchema.IconPrefix;
                if (part is StatusBarSchema.IconPrefix or StatusBarSchema.CountPrefix)
                {
                    int free = 1;
                    while (YamlNodes.Get(merged, [$"{part}{free}"]) != null)
                        free++;
                    var examples = part == StatusBarSchema.IconPrefix ? "icon-heart, icon-divider" : "count-medkits, count-grenades";
                    var named = await _owner.AskText(IsFullScreenBar ? "New full-screen bar part" : "New status bar part", $"Its name, starting {part} ({examples}):", $"{part}{free}",
                        candidate => !candidate.Trim().StartsWith(part, StringComparison.OrdinalIgnoreCase) || candidate.Trim().Length == part.Length
                            ? $"A name starting {part}, then a word of your own"
                            : candidate.Trim().Any(c => char.IsWhiteSpace(c) || c == ':') ? "A name without spaces or colons"
                            : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                    if (named == null)
                        return;
                    part = named.Trim();
                }
                else if (YamlNodes.Get(merged, [part]) != null)
                {
                    // One of each: the one there is
                    SelectedItem = _all.FirstOrDefault(item => item.Name.Equals(part, StringComparison.OrdinalIgnoreCase)) ?? SelectedItem;
                    _owner.Status = $"The {(IsFullScreenBar ? "full-screen bar" : "status bar")} has a {part} already: it's picked";
                    return;
                }
                path = [part];
                // The full-screen bar's starts as the status bar's, with what it reads there (its place, font, digits...)
                if (IsFullScreenBar && _owner.Set(DefinitionKind.StatusBar)?.ValueOf([part], baseOnly: false) is YamlMappingNode barPart)
                {
                    var copy = new YamlMappingNode();
                    foreach (var (key, field) in barPart.Children)
                    {
                        if (key is YamlScalarNode { Value: { } name } && StatusBarSchema.AppliesTo(name, part, fullScreen: true))
                            copy.Add(YamlNodes.Clone(key), YamlNodes.Clone(PFWolf.Loaders.YamlTree.WithoutMergeTags(field)));
                    }
                    value = copy;
                    _owner.Status = $"The new {part} starts as the status bar's: move it where it goes over the view";
                    break;
                }
                // Where it goes, for a part that's placed (not the background, the border, numbers)
                value = StatusBarSchema.AppliesTo("x", part)
                    ? new YamlMappingNode { { "x", "0" }, { "y", "0" } }
                    : new YamlMappingNode();
                break;
            }
            case DefinitionKind.HudMessages:
            {
                var name = await _owner.AskText("New message style", "Its name (as game-info, doors, items and game.message name it):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => char.IsWhiteSpace(c) || c is ':' or '/' or '\\')
                        ? "A name without spaces, slashes or colons"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [name.Trim()];
                // Built on the picked style, so it starts looking like it; change what differs
                value = new YamlMappingNode { { "parent", SelectedItem?.Name ?? HudMessageSchema.DefaultStyle } };
                break;
            }
            case DefinitionKind.Language:
            {
                static string AsKey(string candidate) => candidate.Trim() is var key && key.StartsWith('$') ? key : "$" + key;
                var name = await _owner.AskText("New language string", "Its name, as menus, messages and labels give it in place of text ($ added if left off):", "$",
                    candidate => LanguageSchema.CheckName(AsKey(candidate))
                                 ?? (YamlNodes.Get(merged, [AsKey(candidate)]) != null ? $"There's a {AsKey(candidate)} already" : null));
                if (name == null)
                    return;
                path = [AsKey(name)];
                // The picked one's text, to change from
                value = new YamlScalarNode(SelectedItem != null && YamlNodes.Get(merged, SelectedItem.Entry.Path) is YamlScalarNode { Value: { } picked } ? picked : "")
                {
                    Style = YamlDotNet.Core.ScalarStyle.DoubleQuoted,
                };
                break;
            }
            case DefinitionKind.Translations:
            {
                var name = await _owner.AskText("New color translation", "Its name (as classes, factions, things, player-colors and scripts name it):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => char.IsWhiteSpace(c) || c is ':' or '"')
                        ? "A name without spaces, colons or quotes"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [name.Trim()];
                // The picked one's ranges, to change from
                value = SelectedItem != null && YamlNodes.Get(merged, SelectedItem.Entry.Path) is YamlSequenceNode picked
                    ? YamlNodes.Clone(picked)
                    : new YamlSequenceNode();
                break;
            }
            case DefinitionKind.Colors:
            {
                var name = await _owner.AskText("New color", "Its name (as menus, texts, definitions and Lua name it):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => c is ':' or '#' or '"')
                        ? "A name without colons, # or quotes"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [name.Trim()];
                // The picked color's, to change from
                value = new YamlScalarNode(SelectedItem != null && YamlNodes.Get(merged, SelectedItem.Entry.Path) is YamlScalarNode { Value: { } picked } ? picked : "#FFFFFF");
                break;
            }
            case DefinitionKind.Sounds:
            {
                // A name the definitions and scripts play it by: doors/open, ambience/drip
                var name = await _owner.AskText("New sound", "Its name, as the definitions and scripts play it (doors/open, ambience/drip):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => char.IsWhiteSpace(c) || c is ':' or '#' or '\"')
                        ? "A name without spaces, colons or quotes"
                        : YamlNodes.Get(merged, [SoundSchema.SoundInfoKey, candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [SoundSchema.SoundInfoKey, name.Trim()];
                value = new YamlMappingNode();
                break;
            }
            case DefinitionKind.Movies:
            {
                // One of the game's movies (gamepack-info's JamMovieFileLoader names them) not listed yet
                var movies = _owner.Content?.Assets is { } assets
                    ? assets.AssetNames.Where(asset => !asset.Contains('/') && assets.Exists<JamMovieAsset>(asset)).Order(StringComparer.OrdinalIgnoreCase).ToList()
                    : [];
                var unlisted = movies.Where(movie => YamlNodes.Get(merged, [movie]) == null).ToList();
                var name = await _owner.AskText("New movie",
                    unlisted.Count > 0 ? $"The movie's name (the game's not listed here: {string.Join(", ", unlisted)}):" : "The movie's name, as gamepack-info's JamMovieFileLoader gives it:",
                    unlisted.FirstOrDefault() ?? "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => char.IsWhiteSpace(c) || c is ':' or '/' or '#' or '\"')
                        ? "A name without spaces, slashes, colons or quotes"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                path = [name.Trim()];
                value = new YamlMappingNode { { "frame-tics", "3" } };
                if (!movies.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase))
                    note = $"The game has no movie called {name.Trim()}: gamepack-info's JamMovieFileLoader names the movies it plays";
                break;
            }
            case DefinitionKind.SpriteScales:
            {
                var name = await _owner.AskText("New sprite scale",
                    "The sprite's 4 letters, for every frame of it (GARD), or one frame's name (GARDA1), which wins:", "",
                    candidate => SpriteScaleNameProblem(candidate.Trim(), merged));
                if (name == null)
                    return;
                path = [DefinitionSet.SpriteScalesKey, name.Trim().ToUpperInvariant()];
                value = new YamlScalarNode("2");
                break;
            }
            default:
            {
                var name = await _owner.AskText("New class", "Its name (as mapdefs and other classes name it):", "",
                    candidate => candidate.Trim().Length == 0 || candidate.Trim().Any(c => !(char.IsLetterOrDigit(c) || c == '_'))
                        ? "Letters, digits and _"
                        : YamlNodes.Get(merged, [candidate.Trim()]) != null ? $"There's a {candidate.Trim()} already" : null);
                if (name == null)
                    return;
                var parent = SelectedItem?.Name;
                path = [name.Trim()];
                value = parent != null ? new YamlMappingNode { { "parent", parent } } : new YamlMappingNode();
                break;
            }
        }

        StartNewEntry(path, value);
        if (note != null)
            _owner.Status = note;
    }

    /// <summary>What's wrong with a name for a new sprite scale, or null when a sprite has it and it has no scale yet</summary>
    internal string? SpriteScaleNameProblem(string name, YamlMappingNode merged)
    {
        if (name.Length == 0 || name.Any(c => char.IsWhiteSpace(c) || c is '/' or '\\' or ':'))
            return "A sprite's name without spaces, slashes or colons";
        if (YamlNodes.Get(merged, [DefinitionSet.SpriteScalesKey, name]) != null)
            return $"{name.ToUpperInvariant()} has a scale already";
        if (_owner.Content != null && SpriteFrames(name).Count == 0)
            return name.Length == 4
                ? $"No sprite's frames start {name.ToUpperInvariant()}"
                : $"No sprite frame is named {name.ToUpperInvariant()} (or give a sprite's 4 letters)";
        return null;
    }

    /// <summary>
    /// A mapdefs table's name as the files name it (so a new entry is listed with the table's
    /// others), or null when it isn't one New… can add to
    /// </summary>
    private string? TableAsNamed(string table, YamlMappingNode merged)
    {
        if (NewChoices.FirstOrDefault(known => known.Key.Equals(table, StringComparison.OrdinalIgnoreCase)) is not { } picked)
            return null;
        return merged.Children.Keys.OfType<YamlScalarNode>().Select(key => key.Value)
            .FirstOrDefault(name => picked.Key.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? picked.Key;
    }

    /// <summary>
    /// Starts a new mapdefs entry for a map value the mapdefs don't know (the map's right-click
    /// Create in mapdefs): New… with its table and number picked; one there already is just shown
    /// </summary>
    public void NewMapDefsEntry(string table, int id)
    {
        if (Kind != DefinitionKind.MapDefs || _owner.Set(Kind) is not { } set)
            return;
        var merged = set.Merged;
        if (TableAsNamed(table, merged) is not { } named)
        {
            _owner.Status = $"{table} isn't a table of entries";
            return;
        }

        IReadOnlyList<string> path = [named, id.ToString(CultureInfo.InvariantCulture)];
        if (Select(path))
            return;
        StartNewEntry(path, new YamlMappingNode());
    }

    /// <summary>What a wall made breakable here breaks to, to start with: the guns' bullets</summary>
    public const string StartingDamageType = "Bullet";

    /// <summary>
    /// The map's right-click Make breakable…: the wall's mapdefs entry with its destructible
    /// block started (breaking to bullets), opened at it to fill in and save; a wall that breaks
    /// already is just opened there. False when the mapdefs have no such wall.
    /// </summary>
    public bool MakeBreakable(int wall)
    {
        if (Kind != DefinitionKind.MapDefs || _owner.Set(Kind) is not { } set || TableAsNamed("walls", set.Merged) is not { } table)
            return false;
        if (!Select([table, wall.ToString(CultureInfo.InvariantCulture)]) || SelectedItem is not { } item
            || !_open.TryGetValue(item.Key, out var open) || open.Root == null || StartDestructible(open.Root) is not { } started)
        {
            _owner.Status = $"There's no wall {wall} in the mapdefs walls";
            return false;
        }

        _owner.Status = started.Started
            ? $"Wall {wall} breaks to {StartingDamageType} now: change what breaks it, its health and what it leaves, then save it into a mod"
            : $"Wall {wall} breaks already: here's its destructible block";
        SelectedRow = started.Row;
        return true;
    }

    /// <summary>
    /// A wall entry's destructible block, opened, and started (its damage types
    /// <see cref="StartingDamageType"/>) when nothing in it is set: the row to pick (the damage
    /// types), and whether it was started. Null when the fields have no such block.
    /// </summary>
    public static (FieldNode Row, bool Started)? StartDestructible(FieldNode wall)
    {
        wall.EnsureChildren();
        if (wall.Children.FirstOrDefault(row => row.Key.Equals("destructible", StringComparison.OrdinalIgnoreCase)) is not { IsGroup: true } block)
            return null;
        block.EnsureChildren();
        block.IsExpanded = true;
        var types = block.Children.FirstOrDefault(row => row.Key.Equals("damage-types", StringComparison.OrdinalIgnoreCase));
        bool start = block.Build([]) == null && types != null;
        if (start)
            types!.Text = StartingDamageType;
        return (types ?? block, start);
    }

    // Lists a new definition, open to fill in and selected
    private void StartNewEntry(IReadOnlyList<string> path, YamlNode value)
    {
        var entry = new DefinitionEntry(path, path[^1], Kind == DefinitionKind.MapDefs ? path[0] : "new");
        var item = EntryItem.Lazy(entry, true, () => DescriptionOf(entry));
        var root = new FieldNode(SchemaFor(path), path[^1], value, null, null, _context, isEntry: true);
        root.EnsureChildren();
        HideFieldsThatDoNotApply(root, path);
        _open[item.Key] = (root, null);
        // A mapdefs entry goes with its table's (after its last), not at the end of the list
        var lastOfTable = Kind == DefinitionKind.MapDefs
            ? _all.FindLastIndex(other => other.Group.Equals(entry.Group, StringComparison.OrdinalIgnoreCase))
            : -1;
        _all.Insert(lastOfTable >= 0 ? lastOfTable + 1 : _all.Count, item);
        Filter = "";
        Refilter();
        SelectedItem = item;
        _owner.Status = $"{YamlNodes.Describe(path)} is new: fill it in and save it";
    }

    // The first number a table doesn't use: walls go from 1 (to MapConstants.MAXWALLID), the rest from the table's lowest up
    private static int FreeId(string table, HashSet<int> used)
    {
        int start = table.Equals("walls", StringComparison.OrdinalIgnoreCase) ? 1 : used.Count > 0 ? used.Where(id => id >= 0).DefaultIfEmpty(1).Min() : 1;
        int id = start;
        while (used.Contains(id))
            id++;
        return id;
    }

    /// <summary>The right-click menu's Copy to mod: a game is copied as a new game of the mod's, built on it</summary>
    public string CopyToModHeader => Kind == DefinitionKind.GamePackInfo ? "Copy to mod as a new game…" : "Copy to mod";

    public string CopyToModToolTip => Kind == DefinitionKind.GamePackInfo
        ? "A mod can't change pfwolf.pk3's games, but it can add one built on it: it plays that game's data files and definitions, with the mod's over them. Asks for its id; a game the mod has already is just opened."
        : "Copies the whole definition, as the game has it now, into the mod picked to save into, and opens it there in YAML files to change (a mod with its own of it already just opens that)";

    /// <summary>
    /// Copies the definition picked whole, as the game has it, into the mod picked to save into
    /// (its file of the kind: game-info.yaml, actordefs/actors.yaml, mapdefs/TABLE.yaml), and
    /// opens it there in YAML files to change. One the mod has its own of already is just opened.
    /// </summary>
    [RelayCommand]
    private async Task CopyToModAsync()
    {
        if (SelectedItem is not { } item || _owner.Set(Kind) is not { } set || _owner.Content is not { } content)
            return;
        if (await _owner.ModToSaveIn() is not { } mod)
            return;

        var path = item.Entry.Path;
        if (set.ModFileDefining(path, mod) is { } existing)
        {
            _owner.Status = $"{existing.SourceName} has its own {YamlNodes.Describe(path)} already: here it is";
            _owner.ShowYaml(existing, path);
            return;
        }

        if (Kind == DefinitionKind.GamePackInfo)
        {
            await CopyGameToModAsync(set, path[0], mod);
            return;
        }

        try
        {
            var write = set.PlanCopyToMod(path, mod);
            var places = DefinitionSaver.Save(write);
            _owner.FileSaved(mod, places, write.Notes);
            _owner.ShowYaml(write.File.WithText(write.NewText), path);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            _owner.Status = $"Not copied: {e.Message}";
        }
    }

    /// <summary>
    /// A game added to the mod's gamepack-info.yaml, built on the one picked (base-pack), by an id
    /// asked for: it has that game's data files, definitions and look, and the mod's files over them
    /// </summary>
    private async Task CopyGameToModAsync(DefinitionSet set, string baseId, string mod)
    {
        if (_owner.AskText == null || _owner.Content is not { } content)
            return;

        var taken = set.Merged.Children.Keys.OfType<YamlScalarNode>().Select(key => key.Value ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var suggested = $"{baseId}-mod";
        for (int n = 2; taken.Contains(suggested); n++)
            suggested = $"{baseId}-mod{n}";

        var id = await _owner.AskText("Copy to mod as a new game",
            $"A mod can't change {baseId}, but it can add a game built on it. The new game's id (what --game names it):", suggested,
            candidate =>
            {
                var trimmed = candidate.Trim();
                if (trimmed.Length == 0 || trimmed.Any(c => !(char.IsLetterOrDigit(c) || c == '-')))
                    return "Letters, digits and dashes";
                return taken.Contains(trimmed) ? $"There's a game {trimmed} already" : null;
            });
        if (id == null)
            return;
        id = id.Trim().ToLowerInvariant();

        var title = (YamlNodes.Get(set.Merged, [baseId, "title"]) as YamlScalarNode)?.Value ?? baseId;
        var game = new YamlMappingNode { { "title", $"{title} ({id})" }, { "base-pack", baseId } };
        try
        {
            var write = set.PlanWrite([id], game, mod);
            var places = DefinitionSaver.Save(write);
            _owner.FileSaved(mod, places, [$"{id} plays {baseId}'s data files and definitions with this mod's over them: pick it in the editor's games once it's loaded again, or run PFWolf with --game {id}"]);
            _owner.ShowYaml(write.File.WithText(write.NewText), [id]);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            _owner.Status = $"Not copied: {e.Message}";
        }
    }

    /// <summary>Picks a definition by its key path; false when there's none</summary>
    public bool Select(IReadOnlyList<string> path)
    {
        var key = KeyOf(path);
        var item = _all.FirstOrDefault(candidate => candidate.Key == key)
                   ?? _all.FirstOrDefault(candidate => candidate.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (item == null)
            return false;
        if (!Items.Contains(item))
            Filter = "";
        SelectedItem = item;
        return true;
    }

    /// <summary>The field picked in the tree (a state's frame gone to from a script)</summary>
    [ObservableProperty] private FieldNode? _selectedRow;

    /// <summary>
    /// Opens the shown definition's fields down a path of keys (states, Fire, 2: a list item by its
    /// number from 0) and picks the last; as far as it gets when a key isn't there. False when
    /// the first isn't.
    /// </summary>
    public bool SelectField(IReadOnlyList<string> fieldPath)
    {
        if (fieldPath.Count == 0)
            return true;
        FieldNode? node = null;
        IEnumerable<FieldNode> level = Rows;
        foreach (var key in fieldPath)
        {
            var next = level.FirstOrDefault(row => row.Key == key)
                       ?? level.FirstOrDefault(row => row.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (next == null)
                break;
            node = next;
            node.EnsureChildren();
            node.IsExpanded = true;
            level = node.Children;
        }
        if (node == null)
            return false;
        // (it's opened too: a frame shows its action and think)
        SelectedRow = node;
        return true;
    }

    /// <summary>Opens a file the definition comes from in the YAML tab, at the definition</summary>
    [RelayCommand]
    private void EditYaml(OriginItem? origin)
    {
        if (origin != null && SelectedItem != null)
            _owner.ShowYaml(origin.File, SelectedItem.Entry.Path);
    }
}

/// <summary>The schemas of the definitions' types, made once</summary>
public static class DefinitionSchemas
{
    public static FieldSchema GameInfo { get; } = FieldSchema.For(typeof(GameInfoAsset));
    public static FieldSchema Factions { get; } = FieldSchema.For(typeof(FactionsAsset));
    public static FieldSchema Elevator { get; } = FieldSchema.For(typeof(ElevatorAsset));
    public static FieldSchema Presenter { get; } = FieldSchema.For(typeof(PresenterAsset));
    public static FieldSchema Particles { get; } = FieldSchema.For(typeof(ParticlesAsset));
    public static FieldSchema Intermission { get; } = IntermissionSchema.Build();

    /// <summary>The record a sections kind's file is (game-info, factions, elevator, presenter, intermission), or null for one of entries</summary>
    public static FieldSchema? Sections(DefinitionKind kind) => kind switch
    {
        DefinitionKind.GameInfo => GameInfo,
        DefinitionKind.Factions => Factions,
        DefinitionKind.Elevator => Elevator,
        DefinitionKind.Presenter => Presenter,
        DefinitionKind.Particles => Particles,
        DefinitionKind.Intermission => Intermission,
        _ => null,
    };
    public static FieldSchema GamePack { get; } = FieldSchema.For(typeof(PFWolf.Assets.GamePack));
    public static FieldSchema MapDefs { get; } = FieldSchema.For(typeof(MapObjectTranslationAsset));
    public static FieldSchema Actor { get; } = ActorSchema.Build();
    public static FieldSchema Animation { get; } = AnimationSchema.Build();
    public static FieldSchema Graphic { get; } = GraphicSchema.Build();
    public static FieldSchema Font { get; } = FontSchema.Build();
    public static FieldSchema StatusBarPart { get; } = StatusBarSchema.Build();
    public static FieldSchema Sound { get; } = SoundSchema.Build();
    public static FieldSchema Movie { get; } = MovieSchema.Build();
    public static FieldSchema MessageStyle { get; } = HudMessageSchema.Build();

    /// <summary>A sprite's scale in spritedefs (its key the sprite's name)</summary>
    public static FieldSchema SpriteScale(string sprite) => FieldSchema.Value(sprite, FieldType.Number,
        "How many of the sprite's pixels make one of the game's: 2 draws a 128x128 sprite the size of a 64x64 one, sharper. Any number above 0.");
}
