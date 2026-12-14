using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PFWolf.Editor.Data;
using PFWolf.Editor.Definitions;

namespace PFWolf.Editor.ViewModels;

/// <summary>Where the definitions window saves: a mod (a folder or a pk3), shown by its name</summary>
public sealed record SaveTarget(string Path)
{
    public string Label => $"{System.IO.Path.GetFileName(Path.TrimEnd('\\', '/'))}  ({(Editing.ModFiles.IsArchive(Path) ? "pk3" : "folder")})";
    public override string ToString() => Label;
}

/// <summary>
/// The definitions window: the game's game-info, game packs, actor classes and map definitions,
/// each in fields, and every YAML file as text. Changes are saved into a mod as just what they
/// change: pfwolf.pk3's own files are read-only.
/// </summary>
public sealed partial class DefinitionsViewModel : ObservableObject
{
    private readonly Dictionary<DefinitionKind, DefinitionSet> _sets = [];

    public DefinitionsViewModel()
    {
        Files = new YamlFilesViewModel(this);
        GameInfo = new EntryEditorViewModel(this, DefinitionKind.GameInfo);
        GamePacks = new EntryEditorViewModel(this, DefinitionKind.GamePackInfo);
        Actors = new EntryEditorViewModel(this, DefinitionKind.Actors);
        MapDefs = new EntryEditorViewModel(this, DefinitionKind.MapDefs);
        Animations = new EntryEditorViewModel(this, DefinitionKind.Animations);
        Factions = new EntryEditorViewModel(this, DefinitionKind.Factions);
        Graphics = new EntryEditorViewModel(this, DefinitionKind.Graphics);
        Elevator = new EntryEditorViewModel(this, DefinitionKind.Elevator);
        Presenter = new EntryEditorViewModel(this, DefinitionKind.Presenter);
        Particles = new EntryEditorViewModel(this, DefinitionKind.Particles);
        Fonts = new EntryEditorViewModel(this, DefinitionKind.Fonts);
        SpriteScales = new EntryEditorViewModel(this, DefinitionKind.SpriteScales);
        StatusBar = new EntryEditorViewModel(this, DefinitionKind.StatusBar);
        FullScreenBar = new EntryEditorViewModel(this, DefinitionKind.FullScreenBar);
        HudMessages = new EntryEditorViewModel(this, DefinitionKind.HudMessages);
        Intermission = new EntryEditorViewModel(this, DefinitionKind.Intermission);
        Colors = new EntryEditorViewModel(this, DefinitionKind.Colors);
        Translations = new EntryEditorViewModel(this, DefinitionKind.Translations);
        Language = new EntryEditorViewModel(this, DefinitionKind.Language);
        Sounds = new EntryEditorViewModel(this, DefinitionKind.Sounds);
        Movies = new EntryEditorViewModel(this, DefinitionKind.Movies);

        LevelOwnPage = DefinitionsPage.LevelOwn();
        FilesPage = DefinitionsPage.Files();
        Pages = WithUnpagedFiles(
        [
            DefinitionsPage.Heading("Game"),
            DefinitionsPage.Definitions(DefinitionKind.GameInfo, "game-info.yaml: episodes, skills, levels, screens and the rest of the game's own settings"),
            DefinitionsPage.Definitions(DefinitionKind.GamePackInfo, "gamepack-info.yaml: the games and releases, and the data files each needs"),
            DefinitionsPage.Definitions(DefinitionKind.Language, "language/en-us.yaml: the game's words by name ($MENU_QUIT...), shared and the game pack's own, that menus, messages and labels name"),
            DefinitionsPage.Definitions(DefinitionKind.Sounds, "sound-seq.yaml: the sounds by name (doors/open...), each its digitized, AdLib and PC speaker sounds, or one of a list, or another sound"),
            DefinitionsPage.Heading("Levels"),
            DefinitionsPage.Definitions(DefinitionKind.MapDefs, "mapdefs: what each map value is (walls, doors, things, floors, flats...)"),
            LevelOwnPage,
            DefinitionsPage.Heading("Actors"),
            DefinitionsPage.Definitions(DefinitionKind.Actors, "actordefs: the actor classes (enemies, items, the player, projectiles...)"),
            DefinitionsPage.Definitions(DefinitionKind.Factions, "factions.yaml: the sides actors are on, and how each treats the others"),
            DefinitionsPage.Heading("Pictures"),
            DefinitionsPage.Definitions(DefinitionKind.Animations, "animdefs: animated textures, flats and pictures"),
            DefinitionsPage.Definitions(DefinitionKind.Graphics, "graphicdefs: pictures cut out of sprites, walls and other pictures"),
            DefinitionsPage.Definitions(DefinitionKind.SpriteScales, "spritedefs: how many of a sprite's pixels make one of the game's, for sprites sharper than 64x64"),
            DefinitionsPage.Definitions(DefinitionKind.Particles, "particles.yaml: the particle types (how each looks and moves) and the emitters that throw them out"),
            DefinitionsPage.Definitions(DefinitionKind.Translations, "translations.yaml: sprite color swaps, by name, for a class, a faction, a thing or a player color"),
            DefinitionsPage.Heading("Text and screens"),
            DefinitionsPage.Definitions(DefinitionKind.Fonts, "fonts.yaml: the fonts text is printed in, by name (Resources → Fonts… shows each one drawn)"),
            DefinitionsPage.Definitions(DefinitionKind.StatusBar, "statusbar.yaml: the status bar's parts (its picture, the numbers, the face, the keys...) and where each is drawn"),
            DefinitionsPage.Definitions(DefinitionKind.FullScreenBar, "statusbar-fullscreen.yaml: the status bar's parts drawn over the view while it's full screen (none: no bar there)"),
            DefinitionsPage.Definitions(DefinitionKind.HudMessages, "hud-messages.yaml: the styles pickup, lock, obituary and script messages are shown in (where, font, color, how long)"),
            DefinitionsPage.Definitions(DefinitionKind.Intermission, "intermission.yaml: the level-end screen (its text, figures, sounds and bonuses), and the bonus, victory and death cam screens"),
            DefinitionsPage.Definitions(DefinitionKind.Colors, "colors.yaml: named colors (the menus', the automap's, the players') that any color field can name"),
            DefinitionsPage.Definitions(DefinitionKind.Presenter, "presenter.yaml: the text presenter's fonts, shapes and sounds, the message box and the briefing window"),
            DefinitionsPage.Definitions(DefinitionKind.Elevator, "elevator.yaml: Blake Stone's floor-select panel, or Planet Strike's teleporter map"),
            DefinitionsPage.Definitions(DefinitionKind.Movies, "movies.yaml: how Blake Stone's movies play (how long each frame stays up, their palette, their sounds)"),
            DefinitionsPage.Heading("Files"),
            FilesPage,
        ]);
        _selectedPage = Pages[1];

        foreach (var editor in Editors)
        {
            editor.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(EntryEditorViewModel.UnsavedCount))
                    PageOf(editor.Kind).Unsaved = editor.UnsavedCount;
            };
        }
        Files.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(YamlFilesViewModel.IsChanged))
                FilesPage.Unsaved = Files.IsChanged ? 1 : 0;
        };
        Files.ProblemsChanged += (_, _) => CountProblems();
        Files.Listed += (_, _) => UpdateShownPages();
        UpdateShownPages();
    }

    // The kinds with no page yet, each after its group's pages
    private static List<DefinitionsPage> WithUnpagedFiles(List<DefinitionsPage> pages)
    {
        foreach (var file in UnpagedFile.All)
        {
            int heading = pages.FindIndex(page => page.IsHeading && page.Title == file.Group);
            int next = pages.FindIndex(heading + 1, page => page.IsHeading);
            pages.Insert(next < 0 ? pages.Count : next, DefinitionsPage.Unpaged(file));
        }
        return pages;
    }

    /// <summary>The game's pack and the packs it's built on, nearest first, whose files it reads</summary>
    public IReadOnlyList<string> Packs { get; private set; } = [];

    /// <summary>
    /// Whether the game loaded reads a YAML file: pfwolf.pk3's shared ones and its own packs'
    /// (pfwolf.pk3 holds every game's: gamepacks/blake/..., actordefs/blake/...), and a mod's
    /// but those it keeps for other games (gamepacks/blake/ while Wolf3D runs)
    /// </summary>
    public bool Reads(YamlFileItem item)
    {
        if (!item.IsBase)
            return DefinitionKinds.ModPackOf(item.EntryPath) is not { } modPack || Packs.Contains(modPack, StringComparer.OrdinalIgnoreCase);
        var parts = item.EntryPath.Replace('\\', '/').Split('/');
        // Every pack pfwolf.pk3 has a gamepacks/ folder for (the folders, not gamepack-info's release ids)
        _allPacks ??= Files.AllFiles
            .Where(file => file.IsBase)
            .Select(file => file.EntryPath.Replace('\\', '/').Split('/'))
            .Where(path => path is ["gamepacks", _, _, ..])
            .Select(path => path[1])
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return parts.Length < 3 || !_allPacks.Contains(parts[1]) || Packs.Contains(parts[1], StringComparer.OrdinalIgnoreCase);
    }

    private HashSet<string>? _allPacks;

    /// <summary>
    /// The files the game reads that name each $NAME language string (menus, actordefs, game-info...),
    /// as "pfwolf.pk3: menudefs/main-menu.yaml"; the language files themselves left out. Read once,
    /// and again after a save.
    /// </summary>
    public IReadOnlyDictionary<string, List<string>> LanguageUses => _languageUses ??= ReadLanguageUses();

    private Dictionary<string, List<string>>? _languageUses;

    /// <summary>What plays each sound, by its name (actordefs, mapdefs, game-info, other sounds), as the game loaded</summary>
    public IReadOnlyDictionary<string, List<SoundUse>> SoundUses
        => _soundUses ??= Content == null ? [] : SoundCatalog.Uses(Content, SoundCatalog.Sequences(Content));

    private Dictionary<string, List<SoundUse>>? _soundUses;
    private ActorSoundPreview? _soundPreview;

    /// <summary>
    /// Plays a sound as the game would pick it (its best device there is), as it's being edited if
    /// given; what it played, or null for nothing (no sound there, or no sound device)
    /// </summary>
    public (SoundKind Kind, string Asset)? PlaySound(string name, PFWolf.Assets.Sounds.SoundProfile? asEdited)
    {
        if (Content == null)
            return null;
        if (_soundPreview == null)
        {
            _soundPreview = new ActorSoundPreview();
            _soundPreview.Load(Content);
        }
        return _soundPreview.Play(name, asEdited);
    }

    private Dictionary<string, List<string>> ReadLanguageUses()
    {
        var uses = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var item in Files.AllFiles.Where(Reads))
        {
            if (YamlFileTypes.KindOf(item.EntryPath, !item.IsBase) == DefinitionKind.Language
                || item.EntryPath.Replace('\\', '/').Contains("language/", StringComparison.OrdinalIgnoreCase))
                continue;
            foreach (var key in LanguageSchema.KeysIn(Files.TextOf(item)))
            {
                if (!uses.TryGetValue(key, out var files))
                    uses[key] = files = [];
                files.Add($"{item.SourceName}: {item.EntryPath.Replace('\\', '/')}");
            }
        }
        return uses;
    }

    // Whether a file is one of a kind's with no page yet, as the game loaded reads it
    private bool IsOf(UnpagedFile kind, YamlFileItem item)
        => kind.Matches(YamlFileTypes.LoadedPath(item.EntryPath, !item.IsBase, Content?.PackId ?? "pack"), Packs);

    /// <summary>
    /// The file a kind with no page yet opens at: the mod being saved into's, else the last mod's
    /// to have one, else the game's own (its pack's before the packs it's built on)
    /// </summary>
    public YamlFileItem? FileOf(UnpagedFile kind)
    {
        var files = Files.AllFiles.Where(item => IsOf(kind, item)).ToList();
        return files.FirstOrDefault(item => !item.IsBase && SaveTarget != null && DefinitionFile.SameMod(item.ModPath, SaveTarget.Path))
               ?? files.LastOrDefault(item => !item.IsBase)
               ?? files.Where(item => item.IsBase)
                   .OrderBy(item => Packs.Select((pack, i) => (pack, i))
                       .Where(p => item.EntryPath.Contains($"/{p.pack}/", StringComparison.OrdinalIgnoreCase))
                       .Select(p => p.i).DefaultIfEmpty(Packs.Count).Min())
                   .FirstOrDefault();
    }

    // A kind with no page yet: YAML files, listing its files and showing the one it opens at
    private void ShowUnpaged(UnpagedFile kind) => Files.ShowFiltered(kind.Filter, FileOf(kind));

    /// <summary>The sidebar: each group's heading, then its pages</summary>
    public IReadOnlyList<DefinitionsPage> Pages { get; }

    public DefinitionsPage LevelOwnPage { get; }
    public DefinitionsPage FilesPage { get; }

    private DefinitionsPage _selectedPage;

    /// <summary>The page shown (a heading, or none, keeps the one shown: they aren't pages)</summary>
    public DefinitionsPage SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (value is { IsPage: true } && SetProperty(ref _selectedPage, value))
            {
                OnPropertyChanged(nameof(ShownEditor));
                if (value.File is { } file)
                {
                    ShowUnpaged(file);
                    if (file.Window is { } window)
                        OpenWindow?.Invoke(window);
                }
            }
            else if (value != _selectedPage)
                OnPropertyChanged();        // (the list goes back to the one shown)
        }
    }

    /// <summary>A definitions kind's page</summary>
    public DefinitionsPage PageOf(DefinitionKind kind) => Pages.First(page => page.Kind == kind);

    /// <summary>A definitions kind's editor</summary>
    public EntryEditorViewModel EditorOf(DefinitionKind kind) => kind switch
    {
        DefinitionKind.GameInfo => GameInfo,
        DefinitionKind.GamePackInfo => GamePacks,
        DefinitionKind.Actors => Actors,
        DefinitionKind.Animations => Animations,
        DefinitionKind.Graphics => Graphics,
        DefinitionKind.Factions => Factions,
        DefinitionKind.Elevator => Elevator,
        DefinitionKind.Presenter => Presenter,
        DefinitionKind.Particles => Particles,
        DefinitionKind.Fonts => Fonts,
        DefinitionKind.SpriteScales => SpriteScales,
        DefinitionKind.StatusBar => StatusBar,
        DefinitionKind.FullScreenBar => FullScreenBar,
        DefinitionKind.Sounds => Sounds,
        DefinitionKind.Movies => Movies,
        DefinitionKind.HudMessages => HudMessages,
        DefinitionKind.Intermission => Intermission,
        DefinitionKind.Colors => Colors,
        DefinitionKind.Translations => Translations,
        DefinitionKind.Language => Language,
        _ => MapDefs,
    };

    /// <summary>The page shown's editor, when it's a definitions kind's</summary>
    public EntryEditorViewModel? ShownEditor => SelectedPage.Kind is { } kind ? EditorOf(kind) : null;

    // Blake Stone's elevator and presenter only for a game with them (a page that goes while shown gives way to the first)
    // (and the kinds with no page yet, for the files the game has: Blake Stone's movies only for Blake)
    private void UpdateShownPages()
    {
        PageOf(DefinitionKind.Elevator).IsShown = HasElevator;
        PageOf(DefinitionKind.Presenter).IsShown = HasPresenter;
        PageOf(DefinitionKind.Intermission).IsShown = HasPackFile(DefinitionKind.Intermission);
        PageOf(DefinitionKind.Movies).IsShown = HasPackFile(DefinitionKind.Movies);
        foreach (var page in Pages.Where(page => page.File != null))
            page.IsShown = Files.AllFiles.Any(item => IsOf(page.File!, item));
        if (!SelectedPage.IsShown)
            SelectedPage = Pages[1];
    }

    // The mods' files that don't read, by the page they're of
    private void CountProblems()
    {
        var byKind = Files.ModProblemsByKind();
        foreach (var page in Pages.Where(page => page.Kind != null))
            page.Problems = byKind.GetValueOrDefault(page.Kind!.Value);
        foreach (var page in Pages.Where(page => page.File != null))
            page.Problems = Files.AllFiles.Count(item => item is { HasError: true, IsBase: false } && IsOf(page.File!, item));
        FilesPage.Problems = Files.ProblemCount;
    }

    /// <summary>Asks for a mod (a folder or a pk3) to save in; null when none is picked</summary>
    public Func<string, Task<string?>>? PickMod { get; set; }

    /// <summary>Asks for a line of text (title, prompt, initial, check); null when cancelled</summary>
    public Func<string, string, string, Func<string, string?>, Task<string?>>? AskText { get; set; }

    /// <summary>Asks a yes-or-no question (title, message, the yes button's label)</summary>
    public Func<string, string, string, Task<bool>>? Confirm { get; set; }

    /// <summary>A picture for a name: a texture's, a picture's (FieldHint.Picture), or a class's sprite (FieldHint.Class); null when there's none</summary>
    public Func<FieldHint, string, Avalonia.Media.Imaging.Bitmap?>? Art { get; set; }

    /// <summary>
    /// A class's sprite drawn through a color translation, or with no class (null) the colors it
    /// changes, before over after; null when there's nothing to draw
    /// </summary>
    public Func<string?, PFWolf.Assets.SpriteTranslation, Avalonia.Media.Imaging.Bitmap?>? Recolored { get; set; }

    /// <summary>Shows a picture, an animation or a movie in the art browser (which plays an animation or movie)</summary>
    public Action<ArtKind, string>? ShowInArtBrowser { get; set; }

    /// <summary>Opens another of the editor's windows: "menus", the menu window</summary>
    public Action<string>? OpenWindow { get; set; }

    public EntryEditorViewModel GameInfo { get; }
    public EntryEditorViewModel GamePacks { get; }
    public EntryEditorViewModel Actors { get; }
    public EntryEditorViewModel MapDefs { get; }
    public EntryEditorViewModel Animations { get; }
    public EntryEditorViewModel Factions { get; }
    public EntryEditorViewModel Graphics { get; }
    public EntryEditorViewModel Elevator { get; }
    public EntryEditorViewModel Presenter { get; }
    public EntryEditorViewModel Particles { get; }
    public EntryEditorViewModel Fonts { get; }
    public EntryEditorViewModel SpriteScales { get; }
    public EntryEditorViewModel StatusBar { get; }
    public EntryEditorViewModel HudMessages { get; }
    public EntryEditorViewModel Intermission { get; }
    public EntryEditorViewModel Colors { get; }
    public EntryEditorViewModel Translations { get; }
    public EntryEditorViewModel FullScreenBar { get; }
    public EntryEditorViewModel Sounds { get; }
    public EntryEditorViewModel Movies { get; }
    public EntryEditorViewModel Language { get; }

    /// <summary>Whether the game has an elevator.yaml (Blake Stone's), so its tab shows</summary>
    public bool HasElevator => HasPackFile(DefinitionKind.Elevator);

    /// <summary>Whether the game has a presenter.yaml (Blake Stone's), so its tab shows</summary>
    public bool HasPresenter => HasPackFile(DefinitionKind.Presenter);

    // The running pack has the file (from pfwolf.pk3, a base pack or a mod)
    private bool HasPackFile(DefinitionKind kind)
        => Content != null && DefinitionKinds.PackAsset(kind) is { } asset && Content.Assets.AssetNames.Contains($"{Content.PackId}/{asset}", StringComparer.OrdinalIgnoreCase);

    /// <summary>Something was saved into this mod (the editor adds it to the mods)</summary>
    public event EventHandler<string>? SavedToMod;

    /// <summary>Asks the editor to load the game again, so the levels see what was saved</summary>
    public event EventHandler? ReloadRequested;

    public GameContent? Content { get; private set; }

    public YamlFilesViewModel Files { get; }

    /// <summary>The mods loaded, which changes can be saved into</summary>
    public ObservableCollection<SaveTarget> SaveTargets { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TargetText))]
    private SaveTarget? _saveTarget;

    /// <summary>
    /// The level being edited's own definitions and extra things, as YAML to read (its "This
    /// level's own" tab; LevelOwnDefinitions): they're the level's, kept in its file, not a mod's
    /// </summary>
    [ObservableProperty] private string _levelOwnText = "# No level is open.";

    /// <summary>The level being edited (or none): its own definitions show in their tab</summary>
    public void ShowLevel(PFWolf.Assets.MapAsset? map, string? levelName)
        => LevelOwnText = map == null ? "# No level is open." : Editing.LevelOwnDefinitions.Describe(map, levelName ?? map.Name);

    [ObservableProperty] private string _title = "Definitions";
    [ObservableProperty] private string _status = "";

    /// <summary>Something's been saved that the levels, palette and game loaded don't have until it's loaded again</summary>
    [ObservableProperty] private bool _needsReload;

    public string TargetText => SaveTarget != null
        ? $"Saving into {SaveTarget.Path} (pfwolf.pk3 is read-only)"
        : "Saving into a mod picked when it's saved (pfwolf.pk3 is read-only)";

    /// <summary>A game was loaded (or loaded again, with what was saved)</summary>
    public void Load(GameContent? content, IReadOnlyList<string> mods)
    {
        Content = content;
        _sets.Clear();
        GoToText = "";
        _goToEntries = null;
        _languageUses = null;
        _soundUses = null;
        _soundPreview?.Load(content);
        _allPacks = null;
        NeedsReload = false;
        Status = "";
        Title = content == null ? "Definitions" : $"Definitions - {content.Title}";
        Packs = content == null ? []
            : DefinitionSet.PacksOf(content);
        SetMods(mods);
        Files.Refresh();
        OnPropertyChanged(nameof(HasElevator));
        OnPropertyChanged(nameof(HasPresenter));
        UpdateShownPages();
        Reloaded?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The game was loaded again: the tabs list what it has now</summary>
    public event EventHandler? Reloaded;

    /// <summary>The editor's mods changed: the ones changes can be saved into</summary>
    public void SetMods(IReadOnlyList<string> mods)
    {
        var picked = SaveTarget?.Path;
        SaveTargets.Clear();
        foreach (var mod in mods.Where(mod => Editing.ModFiles.WhyReadOnly(mod) == null))
            SaveTargets.Add(new SaveTarget(mod));
        SaveTarget = SaveTargets.FirstOrDefault(target => DefinitionFile.SameMod(target.Path, picked)) ?? SaveTargets.LastOrDefault();
    }

    /// <summary>A kind's files as they are now (read again after a save)</summary>
    public DefinitionSet? Set(DefinitionKind kind)
    {
        if (Content == null || string.IsNullOrEmpty(Content.GameFolder))
            return null;
        if (!_sets.TryGetValue(kind, out var set))
            _sets[kind] = set = DefinitionSet.Load(Content, kind);
        return set;
    }

    /// <summary>Picks another mod to save into</summary>
    [RelayCommand]
    private async Task PickSaveTargetAsync()
    {
        if (PickMod == null || await PickMod("A mod to save definitions in") is not { } path)
            return;
        if (Editing.ModFiles.WhyReadOnly(path) is { } why)
        {
            Status = $"Not picked: {why}.";
            return;
        }
        if (SaveTargets.FirstOrDefault(target => DefinitionFile.SameMod(target.Path, path)) is not { } target)
            SaveTargets.Add(target = new SaveTarget(path));
        SaveTarget = target;
    }

    /// <summary>The mod changes go into, asking for one when none is picked; null when none is</summary>
    public async Task<string?> ModToSaveIn()
    {
        if (SaveTarget == null)
            await PickSaveTargetAsync();
        return SaveTarget?.Path;
    }

    [RelayCommand]
    private void Reload() => ReloadRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// A file was saved: the kinds read it again, and the editor's told (a mod it hadn't loaded is
    /// added to its mods)
    /// </summary>
    public void FileSaved(string? modPath, IReadOnlyList<string> places, IEnumerable<string> notes)
    {
        _sets.Clear();
        ForgetGoToEntries();
        NeedsReload = true;
        Status = $"Saved {string.Join(" and ", places)}." + string.Concat(notes.Select(note => " " + note + "."));
        if (modPath != null)
            SavedToMod?.Invoke(this, modPath);
        DefinitionsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A mod's file was deleted: the kinds and files are read again without it</summary>
    public void FileDeleted(string place)
    {
        _sets.Clear();
        ForgetGoToEntries();
        NeedsReload = true;
        Status = $"Deleted {place}.";
        DefinitionsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The definitions were saved: the tabs show them again</summary>
    public event EventHandler? DefinitionsChanged;

    /// <summary>Every definitions tab's editor</summary>
    public IEnumerable<EntryEditorViewModel> Editors => [GameInfo, Actors, MapDefs, Animations, Graphics, SpriteScales, Factions, Elevator, Presenter, Particles, Fonts, StatusBar, HudMessages, Intermission, Colors, Translations, Language, FullScreenBar, Sounds, Movies, GamePacks];

    /// <summary>
    /// What's changed here and not saved (definitions in the tabs, the file in the YAML tab), as
    /// it's named to a person: loading the game again, or closing the editor, would lose it
    /// </summary>
    public IReadOnlyList<string> UnsavedNames
        => [.. Editors.SelectMany(editor => editor.UnsavedNames), .. Files.UnsavedName is { } file ? [file] : Array.Empty<string>()];

    /// <summary>Saves everything changed here; false when something isn't saved (the status says why)</summary>
    public async Task<bool> SaveAllAsync()
    {
        foreach (var editor in Editors)
        {
            if (!await editor.SaveAllAsync())
                return false;
        }
        return Files.UnsavedName == null || Files.SaveChanges();
    }

    /// <summary>
    /// Shows a definition in its page, with its fields opened down <paramref name="fieldPath"/> to
    /// one picked (an actor's states, Fire, 2)
    /// </summary>
    public void ShowEntry(DefinitionKind kind, IReadOnlyList<string> path, IReadOnlyList<string>? fieldPath = null)
    {
        var editor = EditorOf(kind);
        SelectedPage = PageOf(kind);
        editor.Activate();
        if (!editor.Select(path))
            Status = $"There's no {YamlNodes.Describe(path)} in the {DefinitionKinds.Title(kind).ToLowerInvariant()}";
        else if (fieldPath != null && !editor.SelectField(fieldPath))
            Status = $"{YamlNodes.Describe(path)} has no {string.Join(" ", fieldPath)}";
    }

    /// <summary>Starts a mapdefs entry for a map value they don't know, in the mapdefs tab (or shows the one there is)</summary>
    public void NewMapDefsEntry(string table, int id)
    {
        SelectedPage = PageOf(DefinitionKind.MapDefs);
        MapDefs.Activate();
        MapDefs.NewMapDefsEntry(table, id);
    }

    /// <summary>Starts a destructible block on a mapdefs wall, in the mapdefs tab (or shows the one it has)</summary>
    public void MakeBreakable(int wall)
    {
        SelectedPage = PageOf(DefinitionKind.MapDefs);
        MapDefs.Activate();
        MapDefs.MakeBreakable(wall);
    }

    /// <summary>Shows a file in the YAML tab, from the top (a menudefs file: drawn beside it as it's typed)</summary>
    public void ShowYamlFile(string? modPath, string entryPath)
    {
        Files.ShowBase = Files.ShowBase || modPath == null;
        Files.Show(modPath, entryPath, []);
        SelectedPage = FilesPage;
    }

    /// <summary>Shows a file in the YAML tab, at a definition's line</summary>
    public void ShowYaml(DefinitionFile file, IReadOnlyList<string> path)
    {
        Files.Show(file.ModPath, file.EntryPath, path);
        SelectedPage = FilesPage;
    }
}
