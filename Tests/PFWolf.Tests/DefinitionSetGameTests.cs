using PFWolf.Assets;
using PFWolf.Editor.Data;
using PFWolf.Editor.Definitions;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// The definitions editor's merge of pfwolf.pk3's files against what the game loads. Needs a built
/// game folder (pfwolf.pk3 and the data files).
/// </summary>
[Category("GameData")]
public class DefinitionSetGameTests
{
    private static string? GameFolder()
    {
        var gameBin = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64");
        return new[] { Environment.GetEnvironmentVariable("PFWOLF_GAMEDATA"), Path.Combine(gameBin, "Debug", "net10.0"), Path.Combine(gameBin, "Release", "net10.0") }
            .FirstOrDefault(folder => !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, "pfwolf.pk3")));
    }

    private static GameContent Load(string game, params string[] mods)
    {
        var folder = GameFolder();
        if (folder == null)
            Assert.Ignore("No built game folder with pfwolf.pk3; build PFWolf for x64 or set PFWOLF_GAMEDATA");

        var workingFolder = Directory.GetCurrentDirectory();
        try
        {
            return GameContent.Load(folder!, game, mods);
        }
        catch (PFWolf.Exceptions.DataFilesException)
        {
            Assert.Ignore($"{game}'s data files aren't in {folder}");
            throw;
        }
        finally
        {
            Directory.SetCurrentDirectory(workingFolder);
        }
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    [TestCase("wolf3d-shareware")]
    public void Merged_Mapdefs_Read_As_The_Games(string game)
    {
        // Arrange
        var content = Load(game);

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.MapDefs);
        var merged = YamlDataEntryLoader.DeserializeQuietly<MapObjectTranslationAsset>(YamlTree.ToText(set.Merged));

        // Assert
        Assert.That(set.Files.Where(file => file.Error != null), Is.Empty);
        Assert.That(merged.Things.Keys, Is.EquivalentTo(content.MapDefs.Things.Keys));
        Assert.That(merged.Walls.Keys, Is.EquivalentTo(content.MapDefs.Walls.Keys));
        Assert.That(merged.Doors.Keys, Is.EquivalentTo(content.MapDefs.Doors.Keys));
        foreach (var (id, thing) in content.MapDefs.Things)
            Assert.That(merged.Things[id], Is.EqualTo(thing), $"thing {id}");
        foreach (var (id, wall) in content.MapDefs.Walls)
            Assert.That((merged.Walls[id].North, merged.Walls[id].East), Is.EqualTo((wall.North, wall.East)), $"wall {id}");
        Assert.That(merged.Floors, Is.EqualTo(content.MapDefs.Floors).Using<MapFloorsTranslation>((a, b) =>
            a.AreaStart == b.AreaStart && a.AreaCount == b.AreaCount && a.Ambush == b.Ambush && a.SecretExit == b.SecretExit));
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    public void Merged_Actors_Read_As_The_Games(string game)
    {
        // Arrange
        var content = Load(game);

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.Actors);
        var merged = YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, ActorData>>(YamlTree.ToText(set.Merged));

        // Assert
        Assert.That(set.Files.Where(file => file.Error != null), Is.Empty);
        Assert.That(merged.Keys, Is.EquivalentTo(content.Actors.Keys));
        foreach (var (name, actor) in content.Actors)
        {
            Assert.That(merged[name].Parent, Is.EqualTo(actor.Parent), name);
            Assert.That(merged[name].Flags, Is.EquivalentTo(actor.Flags), name);
            Assert.That(merged[name].Properties.Keys, Is.EquivalentTo(actor.Properties.Keys), name);
            Assert.That(merged[name].States.Keys, Is.EquivalentTo(actor.States.Keys), name);
        }
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    [TestCase("spear-demo")]
    public void Merged_Game_Info_Reads_As_The_Games(string game)
    {
        // Arrange
        var content = Load(game);

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.GameInfo);
        var merged = YamlDataEntryLoader.DeserializeQuietly<GameInfoAsset>(YamlTree.ToText(set.Merged));

        // Assert
        var gameInfo = content.GameInfo!;
        Assert.That(merged.Maps.Keys, Is.EqualTo(gameInfo.Maps.Keys));
        Assert.That(merged.Episodes.Keys, Is.EqualTo(gameInfo.Episodes.Keys));
        Assert.That(merged.Skills.Keys, Is.EqualTo(gameInfo.Skills.Keys));
        var zones = new Dictionary<int, ZoneInfo>();
        Assert.That(merged.DefaultMap with { Zones = zones }, Is.EqualTo(gameInfo.DefaultMap with { Zones = zones }));
        foreach (var (name, map) in gameInfo.Maps)
            Assert.That((merged.Maps[name].Next, merged.Maps[name].Music, merged.Maps[name].ParTime), Is.EqualTo((map.Next, map.Music, map.ParTime)), name);
    }

    [TestCase("blake")]
    [TestCase("planetstrike")]
    public void Merged_Elevator_And_Presenter_Read_As_The_Games(string game)
    {
        // Arrange: Planet Strike's are blake's with its own over them
        var content = Load(game);

        // Act
        var elevatorSet = DefinitionSet.Load(content, DefinitionKind.Elevator);
        var presenterSet = DefinitionSet.Load(content, DefinitionKind.Presenter);
        var elevator = YamlDataEntryLoader.DeserializeQuietly<ElevatorAsset>(YamlTree.ToText(elevatorSet.Merged));
        var presenter = YamlDataEntryLoader.DeserializeQuietly<PresenterAsset>(YamlTree.ToText(presenterSet.Merged));

        // Assert
        var loadedElevator = content.Assets.FindInGamePack<ElevatorAsset>("elevator")!;
        var loadedPresenter = content.Assets.FindInGamePack<PresenterAsset>("presenter")!;
        Assert.That(elevatorSet.Files, Is.Not.Empty);
        Assert.That(elevatorSet.Files.Concat(presenterSet.Files).Where(file => file.Error != null), Is.Empty);
        Assert.That((elevator.Style, elevator.Buttons, elevator.UnlockItem, elevator.Prompt),
            Is.EqualTo((loadedElevator.Style, loadedElevator.Buttons, loadedElevator.UnlockItem, loadedElevator.Prompt)));
        Assert.That(elevator.ButtonLayout, Is.EqualTo(loadedElevator.ButtonLayout));
        Assert.That(elevator.Teleporter?.Floors.Count, Is.EqualTo(loadedElevator.Teleporter?.Floors.Count));
        Assert.That(presenter.Fonts, Is.EqualTo(loadedPresenter.Fonts));
        Assert.That(presenter.Shapes.Keys, Is.EquivalentTo(loadedPresenter.Shapes.Keys));
        Assert.That(presenter.MessageBox, Is.EqualTo(loadedPresenter.MessageBox));
        var noPics = new List<IntermissionPic>();
        Assert.That(presenter.Briefing with { Pics = noPics }, Is.EqualTo(loadedPresenter.Briefing! with { Pics = noPics }));
        Assert.That(presenter.Briefing!.Pics.Count, Is.EqualTo(loadedPresenter.Briefing.Pics.Count));
    }

    [TestCase("blake", "RHUMBAAS")]
    [TestCase("planetstrike", "TOHELL")]
    public void Menu_Text_Pages_Play_The_Games_Text_Song(string game, string song)
    {
        // Arrange: bstone's TEXTSONG (3d_main.cpp), what HelpPresenter starts for the story,
        // instructions and ordering info
        var content = Load(game);

        // Act
        var briefing = content.Assets.FindInGamePack<PresenterAsset>("presenter")!.Briefing!;
        var music = content.Assets.FindInGamePackIfAny<RawDataMapAsset>("raw-data-map")!.Music;

        // Assert: Planet Strike's song is laid over blake's window, which it keeps
        Assert.That(briefing.PagesMusic, Is.EqualTo(song));
        Assert.That(music, Does.Contain(song));
        Assert.That(briefing.Pics, Has.Count.EqualTo(4));
        Assert.That(briefing.PagesInfoLine, Is.EqualTo("$BS_PAGESHELP"));
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    public void Merged_Factions_Read_As_The_Games(string game)
    {
        // Arrange
        var content = Load(game);

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.Factions);
        var merged = new FactionTable(YamlDataEntryLoader.DeserializeQuietly<FactionsAsset>(YamlTree.ToText(set.Merged)));

        // Assert: spear has no factions.yaml of its own, so it's Wolf3D's
        var loaded = new FactionTable(content.Assets.FindInGamePackIfAny<FactionsAsset>("factions"));
        Assert.That(set.Files, Is.Not.Empty);
        Assert.That(set.Files.Where(file => file.Error != null), Is.Empty);
        Assert.That(merged.Names, Is.EquivalentTo(loaded.Names));
        Assert.That((merged.PlayerFaction, merged.MonsterFaction), Is.EqualTo((loaded.PlayerFaction, loaded.MonsterFaction)));
        Assert.That(merged.Translation("allies", ["SS"]), Is.EqualTo(loaded.Translation("allies", ["SS"])));
        Assert.That(content.FactionNames, Is.SupersetOf(new[] { "allies", "axis" }));
        Assert.That(content.TranslationNames, Does.Contain("allies"));
    }

    [Test]
    public void Merged_Animations_Are_The_Games_With_The_Switch_Demo()
    {
        // Arrange
        var content = Load("wolf3d", Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "switch-demo"));

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.Animations);
        var merged = YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, AnimationDefinition>>(YamlTree.ToText(set.Merged));

        // Assert
        Assert.That(set.Files.Where(file => file.Error != null), Is.Empty);
        Assert.That(merged.Keys, Is.EquivalentTo(content.Assets.Animations.Keys.Concat(content.Assets.AnimationProblems.Keys)));
        Assert.That(merged.Keys, Is.SupersetOf(new[] { "STICKYLEVER", "ALARMLEVER" }));
        Assert.That(content.Assets.AnimationProblems, Is.Empty);
        foreach (var (name, definition) in merged)
            Assert.That(content.Assets.Animations[name][0].TotalTics, Is.EqualTo(definition.Read(_ => { }).Frames.Sum(frame => frame.Tics)), name);
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    [TestCase("blake")]
    [TestCase("planetstrike")]
    [TestCase("wolf3d", "fonts-demo")]
    public void Merged_Fonts_Read_As_The_Games(string game, string? mod = null)
    {
        // Arrange
        var content = mod == null ? Load(game) : Load(game, Path.Combine(TestPaths.RepoRoot(), "examples", "mods", mod));

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.Fonts);
        var merged = YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, FontDefinition>>(YamlTree.ToText(set.Merged));

        // Assert: each font as the game has it, its effects and all
        var loaded = content.Assets.FindInGamePack<FontDefinitionsAsset>("fonts")!.Fonts;
        Assert.That(set.Files.Where(file => file.Error != null), Is.Empty);
        Assert.That(merged.Keys, Is.EquivalentTo(loaded.Keys));
        foreach (var (name, font) in loaded)
        {
            var mine = merged[name];
            Assert.That((mine.Type, mine.Source, mine.Pattern, mine.Image, mine.Chars, mine.CellWidth, mine.UpperCase, mine.Colorize),
                Is.EqualTo((font.Type, font.Source, font.Pattern, font.Image, font.Chars, font.CellWidth, font.UpperCase, font.Colorize)), name);
            Assert.That((mine.Shadow?.X, mine.Shadow?.Y, mine.Shadow?.Color, mine.Outline?.Color, mine.Glow?.Radius, mine.Gradient?.Top),
                Is.EqualTo((font.Shadow?.X, font.Shadow?.Y, font.Shadow?.Color, font.Outline?.Color, font.Glow?.Radius, font.Gradient?.Top)), name);
            Assert.That(mine.Glyphs, Is.EquivalentTo(font.Glyphs), name);
            Assert.That(mine.Advances, Is.EquivalentTo(font.Advances), name);
        }
    }

    [Test]
    public void A_Fonts_Change_Saved_Into_A_Mod_Is_Just_What_Changed()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("wolf3d");
            var set = DefinitionSet.Load(content, DefinitionKind.Fonts);
            var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(["HudMessage"], baseOnly: false)!);
            YamlNodes.Set(edited, ["shadow"], new YamlMappingNode { { "x", "2" }, { "y", "2" }, { "color", "Red" } });

            // Act
            DefinitionSaver.Save(set.PlanWrite(["HudMessage"], edited, mod));
            var reloaded = Load("wolf3d", mod);

            // Assert: the mod's fonts.yaml has the font's shadow only, and the game reads it with the rest of the font kept
            var text = File.ReadAllText(Path.Combine(mod, "fonts.yaml"));
            Assert.That(text, Does.Contain("HudMessage").And.Contain("Red").And.Not.Contain("source"));
            var hud = reloaded.Assets.FindInGamePack<FontDefinitionsAsset>("fonts")!.Fonts["HudMessage"];
            Assert.That((hud.Source, hud.Shadow?.X, hud.Shadow?.Color), Is.EqualTo(("SmallFont", 2, "Red")));
            Assert.That(DefinitionSet.Load(reloaded, DefinitionKind.Fonts).FilesDefining(["HudMessage"]).Last().ModPath, Is.EqualTo(mod));
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    [TestCase("blake")]
    public void A_Mods_Files_For_One_Game_Lay_Over_Its_Root_One_As_The_Game_Reads_Them(string game)
    {
        // Arrange: colors.yaml for every game, then Wolf3D's own (Spear is built on it) and Blake Stone's
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(mod, "gamepacks", "wolf3d"));
        Directory.CreateDirectory(Path.Combine(mod, "gamepacks", "blake"));
        File.WriteAllText(Path.Combine(mod, "colors.yaml"), "TEXTCOLOR: \"#111111\"\nHIGHLIGHT: \"#222222\"\n");
        File.WriteAllText(Path.Combine(mod, "gamepacks", "wolf3d", "colors.yaml"), "TEXTCOLOR: \"#333333\"\n");
        File.WriteAllText(Path.Combine(mod, "gamepacks", "blake", "colors.yaml"), "TEXTCOLOR: \"#444444\"\n");
        try
        {
            var content = Load(game, mod);
            var (own, packFile) = game == "blake" ? ("#444444", "gamepacks/blake/colors.yaml") : ("#333333", "gamepacks/wolf3d/colors.yaml");

            // Act
            var set = DefinitionSet.Load(content, DefinitionKind.Colors);
            string Saved(string name, string? value = "#555555")
                => set.PlanWrite([name], value == null ? null : new YamlScalarNode(value), mod).File.EntryPath.Replace('\\', '/');

            // Assert: the editor's colors are the game's, from the root file and the game's own (Wolf3D's for Spear)
            var colors = content.Assets.FindInGamePack<ColorThemeAsset>("colors")!.Colors;
            Assert.That(((YamlScalarNode)set.ValueOf(["TEXTCOLOR"], baseOnly: false)!).Value, Is.EqualTo(own));
            Assert.That(colors["TEXTCOLOR"], Is.EqualTo(PFWolf.Entities.Color.FromHexRGBA(own)));
            Assert.That(colors["HIGHLIGHT"], Is.EqualTo(PFWolf.Entities.Color.FromHexRGBA("#222222")));
            Assert.That(set.Files.Where(file => file.ModPath == mod).Select(file => file.EntryPath.Replace('\\', '/')),
                Is.EqualTo(new[] { "colors.yaml", packFile }));
            // A change goes in the file with the last say on it; a new color in the root one
            Assert.That(Saved("TEXTCOLOR"), Is.EqualTo(packFile));
            Assert.That(Saved("HIGHLIGHT"), Is.EqualTo("colors.yaml"));
            Assert.That(Saved("MYCOLOR"), Is.EqualTo("colors.yaml"));
            var takeOut = set.PlanTakeOut(["TEXTCOLOR"], mod);
            Assert.That(takeOut.File.EntryPath.Replace('\\', '/'), Is.EqualTo(packFile));
            Assert.That(takeOut.Notes, Has.One.Contains("colors.yaml in the mod changes it too"));
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [TestCase("wolf3d")]
    [TestCase("spear")]
    [TestCase("blake")]
    [TestCase("planetstrike")]
    public void Merged_Sounds_Are_The_Games(string game)
    {
        // Arrange
        var content = Load(game);
        var played = SoundCatalog.Sequences(content);

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.Sounds);
        var sounds = (YamlMappingNode)set.ValueOf([PFWolf.Definitions.SoundSchema.SoundInfoKey], baseOnly: false)!;

        // Assert: every sound the game plays, as it plays it (a pack's own over the shared one)
        var names = sounds.Children.Keys.OfType<YamlScalarNode>().Select(key => key.Value!).ToList();
        Assert.That(names, Is.EquivalentTo(played.Keys));
        foreach (var name in names)
            Assert.That(PFWolf.Definitions.SoundSchema.Summary(PFWolf.Editor.ViewModels.EntryEditorViewModel.ProfileOf(sounds.Children[new YamlScalarNode(name)])),
                Is.EqualTo(PFWolf.Definitions.SoundSchema.Summary(played[name].Profile)), name);
        Assert.That(set.Entries(baseOnly: false), Has.Count.EqualTo(played.Count));
    }

    [Test]
    public void Planet_Strikes_Movies_Are_Blake_Stones_With_Its_Own_Ending()
    {
        // Arrange
        var content = Load("planetstrike");
        var set = DefinitionSet.Load(content, DefinitionKind.Movies);

        // Act
        var entries = set.Entries(baseOnly: false);

        // Assert: its EndMovie replaces Blake Stone's whole; the rest are Blake Stone's
        Assert.That(entries.Select(entry => entry.Name), Is.EquivalentTo(new[] { "IntroMovie", "EndMovie", "ShuttleMovie", "GoldfireMovie" }));
        Assert.That(entries.Single(entry => entry.Name == "EndMovie").Group, Is.EqualTo("planetstrike"));
        Assert.That(entries.Single(entry => entry.Name == "ShuttleMovie").Group, Is.EqualTo("blake"));
        var end = (YamlMappingNode)set.ValueOf(["EndMovie"], baseOnly: false)!;
        Assert.That(((YamlScalarNode)end["palette"]).Value, Is.EqualTo("EndPAL"));
        var game = content.Assets.FindInGamePackIfAny<MoviesAsset>("movies")!.Movies;
        Assert.That(game.Keys, Is.EquivalentTo(entries.Select(entry => entry.Name)));
    }

    [Test]
    public void A_Movie_Change_Saved_Into_A_Mod_Is_Just_What_Changed()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("blake");
            var set = DefinitionSet.Load(content, DefinitionKind.Movies);
            string[] path = ["ShuttleMovie"];
            var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(path, baseOnly: false)!);
            YamlNodes.Set(edited, ["frame-tics"], new YamlScalarNode("5"));

            // Act
            DefinitionSaver.Save(set.PlanWrite(path, edited, mod));
            var reloaded = Load("blake", mod);

            // Assert: the mod's movies.yaml has the frame-tics only, and the game reads it with the sounds kept
            var text = File.ReadAllText(Path.Combine(mod, "movies.yaml"));
            Assert.That(text, Does.Contain("ShuttleMovie").And.Contain("frame-tics").And.Not.Contain("bs/elev_button"));
            var shuttle = reloaded.Assets.FindInGamePackIfAny<MoviesAsset>("movies")!.Movies["ShuttleMovie"];
            Assert.That((shuttle.FrameTics, shuttle.Sounds.GetValueOrDefault(42)), Is.EqualTo((5, "bs/elev_button")));
            var again = DefinitionSet.Load(reloaded, DefinitionKind.Movies);
            Assert.That(again.Entries(baseOnly: false).Single(entry => entry.Name == "ShuttleMovie").Group, Is.EqualTo(Path.GetFileName(mod)));
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }
    [Test]
    public void A_Sound_Change_Saved_Into_A_Mod_Is_Just_What_Changed()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("wolf3d");
            var set = DefinitionSet.Load(content, DefinitionKind.Sounds);
            string[] path = [PFWolf.Definitions.SoundSchema.SoundInfoKey, "doors/open"];
            var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(path, baseOnly: false)!);
            YamlNodes.Set(edited, ["pitch"], new YamlScalarNode("0.5"));

            // Act
            DefinitionSaver.Save(set.PlanWrite(path, edited, mod));
            var reloaded = Load("wolf3d", mod);

            // Assert: the mod's sounds/sound-seq.yaml has the pitch only, and the game reads it with the rest of the sound kept
            var text = File.ReadAllText(Path.Combine(mod, "sounds", "sound-seq.yaml"));
            Assert.That(text, Does.Contain("doors/open").And.Contain("pitch").And.Not.Contain("DSDROPN"));
            var doors = SoundCatalog.Sequences(reloaded)["doors/open"].Profile;
            Assert.That((doors.Digitized, doors.AdLib, doors.Pitch), Is.EqualTo(("DSDROPN", "ALDROPN", (float?)0.5f)));
            var again = DefinitionSet.Load(reloaded, DefinitionKind.Sounds);
            Assert.That(again.Entries(baseOnly: false).Single(entry => entry.Name == "doors/open").Group, Is.EqualTo(Path.GetFileName(mod)));
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [Test]
    public void Blake_Stones_Own_Sounds_Are_Listed_Under_It_And_A_Mod_Changes_Them_In_Its_Folder_For_Blake()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("blake");
            var set = DefinitionSet.Load(content, DefinitionKind.Sounds);
            string[] doors = [PFWolf.Definitions.SoundSchema.SoundInfoKey, "doors/open"];
            var entries = set.Entries(baseOnly: false);
            var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(doors, baseOnly: false)!);
            YamlNodes.Set(edited, ["volume"], new YamlScalarNode("0.5"));

            // Act
            DefinitionSaver.Save(set.PlanWrite(doors, edited, mod));
            var reloaded = Load("blake", mod);

            // Assert: listed under Blake Stone; saved in the mod's gamepacks/blake/sound-seq.yaml, which the game lays over Blake Stone's own
            Assert.That(entries.Single(entry => entry.Name == "doors/open").Group, Is.EqualTo("blake"));
            Assert.That(entries.Where(entry => entry.Group == "every game"), Is.Not.Empty, "the shared sounds Blake Stone doesn't have its own of");
            var text = File.ReadAllText(Path.Combine(mod, "gamepacks", "blake", "sound-seq.yaml"));
            Assert.That(text, Does.Contain("volume").And.Not.Contain("alias"));
            var played = SoundCatalog.Sequences(reloaded)["doors/open"].Profile;
            Assert.That((played.Alias, played.Volume), Is.EqualTo(("bs/opendoor", (float?)0.5f)));
            Assert.That(reloaded.Assets.ModWarnings, Has.None.Contains("sound-seq"));
            var again = DefinitionSet.Load(reloaded, DefinitionKind.Sounds);
            Assert.That(again.Entries(baseOnly: false).Single(entry => entry.Name == "doors/open").Group, Is.EqualTo(Path.GetFileName(mod)));
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [Test]
    public void A_Status_Bar_Change_Saved_Into_A_Mod_Is_Just_What_Changed()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("wolf3d");
            var set = DefinitionSet.Load(content, DefinitionKind.StatusBar);
            var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(["health"], baseOnly: false)!);
            YamlNodes.Set(edited, ["color"], new YamlScalarNode("Red"));

            // Act: a changed part, and a new one
            DefinitionSaver.Save(set.PlanWrite(["health"], edited, mod));
            var withHealth = DefinitionSet.Load(Load("wolf3d", mod), DefinitionKind.StatusBar);
            DefinitionSaver.Save(withHealth.PlanWrite(["icon-heart"], new YamlMappingNode { { "x", "160" }, { "y", "18" }, { "pic", "HEART" } }, mod));
            var reloaded = Load("wolf3d", mod);

            // Assert: the mod's statusbar.yaml has the health's color only, and the game reads it with the rest of the part kept
            var text = File.ReadAllText(Path.Combine(mod, "statusbar.yaml"));
            Assert.That(text, Does.Contain("health").And.Contain("Red").And.Contain("icon-heart").And.Not.Contain("digits"));
            var bar = reloaded.Assets.FindInGamePack<StatusBarAsset>("statusbar")!;
            var original = content.Assets.FindInGamePack<StatusBarAsset>("statusbar")!.Get("health")!;
            Assert.That((bar.Get("health")!.X, bar.Get("health")!.Digits, bar.Get("health")!.Color), Is.EqualTo((original.X, original.Digits, "Red")));
            Assert.That((bar.Get("icon-heart")?.X, bar.Get("icon-heart")?.Pic), Is.EqualTo((160, "HEART")));
            Assert.That(bar.Get("face"), Is.Not.Null, "the parts the mod doesn't touch stay");
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [Test]
    public void Game_Packs_List_Every_Release()
    {
        // Arrange
        var content = Load("wolf3d");

        // Act
        var set = DefinitionSet.Load(content, DefinitionKind.GamePackInfo);

        // Assert
        Assert.That(set.Files, Has.Count.EqualTo(1));
        Assert.That(set.Entries(baseOnly: true).Select(entry => entry.Name), Is.SupersetOf(new[] { "standalone", "wolf3d", "spear", "wolf3d-shareware" }));
    }

    [Test]
    public void A_Mods_Elevator_And_Presenter_Are_Laid_Over_The_Games()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("blake");
            var elevatorSet = DefinitionSet.Load(content, DefinitionKind.Elevator);
            var presenterSet = DefinitionSet.Load(content, DefinitionKind.Presenter);
            var box = (YamlMappingNode)YamlNodes.Clone(presenterSet.ValueOf(["message-box"], baseOnly: false)!);
            YamlNodes.Set(box, ["text-color"], new YamlScalarNode("31"));

            // Act
            DefinitionSaver.Save(elevatorSet.PlanWrite(["message-tics"], new YamlScalarNode("99"), mod));
            DefinitionSaver.Save(presenterSet.PlanWrite(["message-box"], box, mod));
            var reloaded = Load("blake", mod);

            // Assert: the mod's root files give only what changed, and the rest stays the game's
            Assert.That(File.ReadAllText(Path.Combine(mod, "elevator.yaml")), Is.EqualTo("message-tics: 99\n"));
            Assert.That(File.ReadAllText(Path.Combine(mod, "presenter.yaml")), Does.Not.Contain("width"));
            var elevator = reloaded.Assets.FindInGamePack<ElevatorAsset>("elevator")!;
            var presenter = reloaded.Assets.FindInGamePack<PresenterAsset>("presenter")!;
            var before = content.Assets.FindInGamePack<PresenterAsset>("presenter")!;
            Assert.That(elevator.MessageTics, Is.EqualTo(99));
            Assert.That(elevator.ButtonLayout, Is.EqualTo(content.Assets.FindInGamePack<ElevatorAsset>("elevator")!.ButtonLayout));
            Assert.That(presenter.MessageBox, Is.EqualTo(before.MessageBox! with { TextColor = 31 }));
            Assert.That(presenter.Fonts, Is.EqualTo(before.Fonts));
            Assert.That(reloaded.Assets.ModWarnings, Is.Empty);
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [Test]
    public void Saving_A_Change_Into_A_Mod_Folder_Is_What_The_Game_Then_Loads()
    {
        // Arrange
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mod);
        try
        {
            var content = Load("wolf3d");
            var set = DefinitionSet.Load(content, DefinitionKind.Actors);
            var edited = (YamlMappingNode)YamlNodes.Clone(set.ValueOf(["Guard"], baseOnly: false)!);
            YamlNodes.Set(edited, ["properties", "health"], new YamlScalarNode("99"));

            // Act
            var write = set.PlanWrite(["Guard"], edited, mod);
            DefinitionSaver.Save(write);
            var reloaded = Load("wolf3d", mod);

            // Assert
            Assert.That(File.ReadAllText(Path.Combine(mod, "actordefs", "actors.yaml")), Is.EqualTo("Guard:\n  properties:\n    \"health\": 99\n"));
            Assert.That(Convert.ToString(reloaded.Actors["Guard"].Properties["health"]), Is.EqualTo("99"));
            Assert.That(reloaded.Actors["Guard"].Parent, Is.EqualTo(content.Actors["Guard"].Parent));
            Assert.That(DefinitionSet.Load(reloaded, DefinitionKind.Actors).FilesDefining(["Guard"]).Last().ModPath, Is.EqualTo(mod));
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }
}
