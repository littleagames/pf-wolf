using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's Movies page: movies.yaml's movies, their fields and the files they're in</summary>
public class MoviesPageTests
{
    // A JAM movie of chunks: each its two-letter code, a block number, its size and data
    private static JamMovieAsset Movie(params (string Code, byte[] Data)[] chunks)
    {
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        foreach (var (code, data) in chunks)
        {
            writer.Write((ushort)(code[0] | code[1] << 8));
            writer.Write(0);
            writer.Write(data.Length);
            writer.Write(data);
        }
        return new JamMovieAsset(stream.ToArray());
    }

    [Test]
    public void A_Movies_Palette_Offers_Palettes_And_Its_Sounds_Offer_Sounds_By_Number()
    {
        // Arrange
        var schema = DefinitionSchemas.Movie;

        // Assert
        Assert.That(schema.Fields.Select(field => field.Key), Is.EqualTo(new[] { "frame-tics", "palette", "sounds" }));
        Assert.That((schema.Field("frame-tics")!.Type, schema.Field("frame-tics")!.Default), Is.EqualTo((FieldType.Integer, "3")));
        Assert.That(schema.Field("palette")!.Hint, Is.EqualTo(FieldHint.Palette));
        var sounds = schema.Field("sounds")!;
        Assert.That((sounds.Type, sounds.KeyType, sounds.Item!.Hint), Is.EqualTo((FieldType.Dictionary, typeof(int), FieldHint.Sound)));
    }

    [Test]
    public void Game_Infos_Movie_Fields_Offer_The_Games_Movies()
    {
        // Assert: a title screen's movie and an episode's end-movie
        var titleScreen = DefinitionSchemas.GameInfo.Field("title-sequence")!.Field("intro")!.Item!;
        Assert.That(titleScreen.Field("movie")!.Hint, Is.EqualTo(FieldHint.Movie));
        Assert.That(titleScreen.Field("palette")!.Hint, Is.EqualTo(FieldHint.Palette));
        Assert.That(DefinitionSchemas.GameInfo.Field("episodes")!.Item!.Field("end-movie")!.Hint, Is.EqualTo(FieldHint.Movie));
    }

    [Test]
    public void A_Movie_Says_Its_Frames_Time_Sounds_And_Palette()
    {
        // Arrange: two frames, a 10-tic pause after the second
        var movie = Movie(("GR", [0, 0, 0]), ("GR", [0, 0, 0]), ("PA", [10, 0]), ("XX", []));
        var info = new MovieInfo { FrameTics = 3, Palette = "EndPAL", Sounds = { [50] = "bs/explode1", [54] = "bs/explode2" } };

        // Act / Assert: 3 + 13 tics
        Assert.That(MovieSchema.Summary(info, movie), Is.EqualTo("2 frames, 0.2 s, 2 sounds, in EndPAL"));
        Assert.That(MovieSchema.Summary(new MovieInfo(), null), Does.StartWith("⚠ the game has no movie"));
    }

    [Test]
    public void A_Movies_Fields_Read_As_The_Game_Reads_Them()
    {
        // Arrange
        var value = new YamlMappingNode
        {
            { "frame-tics", "5" },
            { "palette", "EndPAL" },
            { "sounds", new YamlMappingNode { { "42", "bs/elev_button" }, { "x", "ignored" } } },
        };

        // Act
        var info = EntryEditorViewModel.MovieOf(value);

        // Assert
        Assert.That((info.FrameTics, info.Palette), Is.EqualTo((5, "EndPAL")));
        Assert.That(info.Sounds, Is.EqualTo(new Dictionary<int, string> { [42] = "bs/elev_button" }));
        Assert.That(EntryEditorViewModel.MovieOf(null).FrameTics, Is.EqualTo(3), "the game's default");
    }

    [Test]
    public void Movies_Yaml_Is_A_Kind_Of_Definitions_A_Mod_Keeps_At_Its_Root_Or_In_A_Games_Folder()
    {
        // Assert
        Assert.That(DefinitionKinds.ModRootFile(DefinitionKind.Movies), Is.EqualTo("movies.yaml"));
        Assert.That(DefinitionKinds.PackAsset(DefinitionKind.Movies), Is.EqualTo("movies"));
        Assert.That(DefinitionKinds.IsModPackFile(DefinitionKind.Movies, "gamepacks/blake/movies.yaml", "blake"), Is.True);
        Assert.That(YamlFileTypes.KindOf("gamepacks/planetstrike/movies.yaml", isMod: false), Is.EqualTo(DefinitionKind.Movies));
        Assert.That(YamlFileTypes.KindOf("movies.yaml", isMod: true), Is.EqualTo(DefinitionKind.Movies));
        Assert.That(DefinitionKinds.Check(DefinitionKind.Movies, "IntroMovie:\n  frame-tics: 3\n  sounds:\n    42: bs/elev_button\n"), Is.Null);
        Assert.That(DefinitionKinds.Check(DefinitionKind.Movies, "IntroMovie:\n  frame-tics: lots\n"), Is.Not.Null);
    }

    [Test]
    public void Only_The_Movies_And_Sounds_Pages_Play()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();

        // Assert
        Assert.That((definitions.Movies.CanPlay, definitions.Sounds.CanPlay, definitions.Colors.CanPlay), Is.EqualTo((true, true, false)));
        Assert.That(definitions.Movies.PlayToolTip, Does.Contain("art browser"));
        Assert.That(definitions.PageOf(DefinitionKind.Movies).IsShown, Is.False, "only for a game with movies");
    }

    [Test]
    public void Picking_The_Menus_Row_Opens_The_Menu_Window()
    {
        // Arrange
        var definitions = new DefinitionsViewModel();
        var opened = new List<string>();
        definitions.OpenWindow = opened.Add;
        var menus = definitions.Pages.Single(page => page.File?.Title == "Menus");

        // Act
        definitions.SelectedPage = menus;

        // Assert
        Assert.That(opened, Is.EqualTo(new[] { "menus" }));
        Assert.That(definitions.Pages.Any(page => page.File?.Title == "Movies"), Is.False, "Movies has a page now");
    }
}
