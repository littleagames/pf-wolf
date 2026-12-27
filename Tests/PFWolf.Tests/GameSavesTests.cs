namespace PFWolf.Tests;

public class GameSavesTests
{
    private GameSession _session = null!;
    private readonly List<bool> _screens = [];
    private GameSaves _saves = null!;

    [SetUp]
    public void Make()
    {
        _session = new GameSession();
        _screens.Clear();
        _saves = new GameSaves(null!, new AssetManager(), null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!,
            null!, null!, null!, null!, new Configuration.GameSettings { ViewSize = 15 }, _session,
            new GameSavesHooks(saving => { _screens.Add(saving); return 1; }, () => { }, () => _restored.Add(_session.LoadedGame)));
        _restored.Clear();
    }

    // Whether the game was still a loaded one, each time a quickload's level was started
    private readonly List<bool> _restored = [];

    [Test]
    public void A_Quickload_Starts_Its_Level_As_A_Loaded_One()
    {
        // Act
        bool loaded = _saves.LoadInPlace(() => _session.LoadedGame);

        // Assert
        Assert.That(loaded, Is.True);
        Assert.That(_restored, Is.EqualTo(new[] { true }));
        Assert.That(_session.LoadedGame, Is.False);
    }

    [Test]
    public void A_Quickload_That_Fails_Starts_No_Level()
    {
        // Act
        bool loaded = _saves.LoadInPlace(() => false);

        // Assert
        Assert.That(loaded, Is.False);
        Assert.That(_restored, Is.Empty);
        Assert.That(_session.LoadedGame, Is.False);
    }

    [Test]
    public void With_No_Mods_Loaded_A_Save_Made_With_Some_Has_Other_Mods()
    {
        // Act / Assert
        Assert.That(_saves.CurrentSavedMods(), Is.Empty);
        Assert.That(_saves.HasOtherMods(new SaveInfo { Mods = [new SavedMod("Moody Lights", "1.0", "moody-lights.pk3")] }), Is.True);
        Assert.That(_saves.HasOtherMods(new SaveInfo { Mods = [] }), Is.False);
    }

    [Test]
    public void A_Game_With_Several_Players_Isnt_Saved()
    {
        // Arrange
        _session.Players.Add(new Entities.PlayerState { Number = 2 });

        // Act / Assert: refused before anything is drawn or written
        Assert.That(_saves.SaveTheGame("unused.dat", "x", 0, 0), Is.False);
        Assert.That(File.Exists("unused.dat"), Is.False);
    }

    // A game whose scripts answer game.onsave this way; what they were asked goes in asked
    private GameSaves WithScripts(string? answer, List<string> asked) =>
        new(null!, new AssetManager(), null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!,
            null!, null!, null!, null!, new Configuration.GameSettings { ViewSize = 15 }, _session,
            new GameSavesHooks(_ => 1, () => { }, () => { }))
        {
            AskScripts = kind => { asked.Add(kind); return answer; },
        };

    [TestCase("quicksave", "quicksave")]
    [TestCase("autosave", "autosave")]
    [TestCase("2026-12-25", "save")]
    public void A_Save_The_Scripts_Refuse_Isnt_Written(string file, string kind)
    {
        // Arrange
        var asked = new List<string>();
        var saves = WithScripts("No more saves", asked);
        var path = file + Path.GetExtension(SaveFile.QuickSaveFile);

        // Act: no engine, so going on to write it would throw
        bool saved = saves.SaveTheGame(path, "x", 0, 0);

        // Assert
        Assert.That(saved, Is.False);
        Assert.That(saves.Refusal, Is.EqualTo("No more saves"));
        Assert.That(asked, Is.EqualTo(new[] { kind }));
        Assert.That(File.Exists(path), Is.False);
    }

    [Test]
    public void With_Autosave_Off_A_New_Level_Isnt_Saved()
    {
        // Arrange
        _saves.AutosaveEnabled = false;
        _saves.AutosavePending = true;

        // Act: no engine, so a save would throw
        _saves.AutoSaveGame();

        // Assert
        Assert.That(_saves.AutosavePending, Is.False);
    }

    [Test]
    public void The_Menus_Load_And_Save_Open_Their_Screens()
    {
        // Act
        _saves.RunLoadGame(0);
        _saves.RunSaveGame(0);

        // Assert
        Assert.That(_screens, Is.EqualTo(new[] { false, true }));
    }

    [Test]
    public void The_Disk_Only_Flops_Where_Asked_To()
    {
        // At 0,0 nothing's drawn (no graphics here: drawing would throw)
        Assert.DoesNotThrow(() => _saves.DiskFlopAnim(0, 0));
    }
}
