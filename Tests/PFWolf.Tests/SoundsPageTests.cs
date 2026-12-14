using PFWolf.Assets.Sounds;
using PFWolf.Definitions;
using PFWolf.Editor.Definitions;
using PFWolf.Editor.ViewModels;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>The definitions window's Sounds page: sound-seq.yaml's sounds, their fields and the files they're in</summary>
public class SoundsPageTests
{
    [Test]
    public void A_Sounds_Devices_Offer_That_Devices_Sounds_And_Alias_And_Random_Offer_Sounds()
    {
        // Arrange
        var schema = DefinitionSchemas.Sound;

        // Assert
        Assert.That(schema.Field("digitized")!.Hint, Is.EqualTo(FieldHint.DigitizedSound));
        Assert.That(schema.Field("adlib")!.Hint, Is.EqualTo(FieldHint.AdLibSound));
        Assert.That(schema.Field("pc")!.Hint, Is.EqualTo(FieldHint.PcSound));
        Assert.That((schema.Field("adlib")!.Label, schema.Field("pc")!.Label, schema.Field("digitized")!.Type), Is.EqualTo(("AdLib", "PC speaker", FieldType.Text)));
        Assert.That(schema.Field("alias")!.Hint, Is.EqualTo(FieldHint.Sound));
        Assert.That(schema.Field("random")!.Item!.Hint, Is.EqualTo(FieldHint.Sound));
        Assert.That(schema.Fields.Select(field => field.Key),
            Is.SupersetOf(new[] { "channel", "volume", "volume-variance", "pitch", "pitch-variance", "reverb" }));
    }

    [Test]
    public void Every_Key_The_Shipped_Sound_Files_Set_Is_A_Field()
    {
        // Arrange: pfwolf.pk3's sound-seq files and the example mods'
        var root = TestPaths.RepoRoot();
        var files = Directory.GetFiles(Path.Combine(root, "pfwolf-pk3"), "sound-seq.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "examples", "mods"), "sound-seq.yaml", SearchOption.AllDirectories))
            .ToList();
        var fields = DefinitionSchemas.Sound.Fields.Select(field => field.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.That(files, Has.Count.GreaterThan(4));

        // Act
        var unknown = new List<string>();
        foreach (var file in files)
        {
            var tree = YamlText.ParseRoot(File.ReadAllText(file));
            foreach (var (name, sound) in (YamlNodes.Get(tree, [SoundSchema.SoundInfoKey]) as YamlMappingNode ?? new YamlMappingNode()).Children)
            {
                foreach (var key in (sound as YamlMappingNode)?.Children.Keys.OfType<YamlScalarNode>() ?? [])
                {
                    if (!fields.Contains(key.Value!))
                        unknown.Add($"{Path.GetRelativePath(root, file)}: {name} {key.Value}");
                }
            }
        }

        // Assert
        Assert.That(unknown, Is.Empty);
    }

    [Test]
    public void A_Sound_Reads_As_The_Game_Reads_It_And_Says_What_It_Plays()
    {
        // Arrange
        var doors = YamlText.ParseRoot("digitized: DSDROPN\nadlib: ALDROPN\npc: PCDROPN\nvolume: 0.5\n");
        var death = YamlText.ParseRoot("random: [guard/death1, guard/death2]\nchannel: voice\n");
        var alias = YamlText.ParseRoot("alias: switches/normbutn\n");

        // Act
        var doorsProfile = EntryEditorViewModel.ProfileOf(doors);

        // Assert
        Assert.That((doorsProfile.Digitized, doorsProfile.AdLib, doorsProfile.PC, doorsProfile.Volume), Is.EqualTo(("DSDROPN", "ALDROPN", "PCDROPN", (float?)0.5f)));
        Assert.That(SoundSchema.Summary(doorsProfile), Is.EqualTo("DSDROPN · ALDROPN · PCDROPN, volume 0.5"));
        Assert.That(SoundSchema.Summary(EntryEditorViewModel.ProfileOf(death)), Is.EqualTo("one of 2: guard/death1, guard/death2, channel voice"));
        Assert.That(SoundSchema.Summary(EntryEditorViewModel.ProfileOf(alias)), Is.EqualTo("→ switches/normbutn"));
        Assert.That(SoundSchema.Summary(new SoundProfile()), Does.StartWith("silent"));
    }

    [Test]
    public void Sound_Seq_Is_A_Kind_Of_Definitions_A_Mod_Keeps_In_Sounds_And_In_A_Games_Folder()
    {
        // Assert: a mod's sounds/sound-seq.yaml goes over the shared sounds, its gamepacks/{pack}/sound-seq.yaml over the pack's own
        Assert.That(YamlFileTypes.KindOf("sounds/sound-seq.yaml", isMod: false), Is.EqualTo(DefinitionKind.Sounds));
        Assert.That(YamlFileTypes.KindOf("gamepacks/blake/sound-seq.yaml", isMod: false), Is.EqualTo(DefinitionKind.Sounds));
        Assert.That(YamlFileTypes.KindOf("sounds/sound-seq.yaml", isMod: true), Is.EqualTo(DefinitionKind.Sounds));
        Assert.That(DefinitionKinds.IsModFile(DefinitionKind.Sounds, "sounds/sound-seq.yaml"), Is.True);
        Assert.That(DefinitionKinds.IsModPackFile(DefinitionKind.Sounds, "gamepacks/wolf3d/sound-seq.yaml", "wolf3d"), Is.True);
        Assert.That(DefinitionKinds.IsModPackFile(DefinitionKind.Sounds, "gamepacks/wolf3d/sounds/sound-seq.yaml", "wolf3d"), Is.False);
        Assert.That(YamlFileTypes.KindOf("gamepacks/blake/sound-seq.yaml", isMod: true), Is.EqualTo(DefinitionKind.Sounds));
        Assert.That(DefinitionKinds.ModLayer(DefinitionKind.Sounds, "sounds/sound-seq.yaml"), Is.EqualTo(DefinitionFile.SharedLayer));
        Assert.That(DefinitionKinds.ModLayer(DefinitionKind.Sounds, "gamepacks/blake/sound-seq.yaml"), Is.Empty);
        Assert.That(DefinitionKinds.ModLayer(DefinitionKind.Colors, "colors.yaml"), Is.Empty);
        Assert.That(DefinitionKinds.Check(DefinitionKind.Sounds, "sound-info:\n  doors/open:\n    volume: loud\n"), Is.Not.Null);
        Assert.That(DefinitionKinds.Title(DefinitionKind.Sounds), Is.EqualTo("Sounds"));
    }

    [Test]
    public void A_Packs_Own_Sound_Wins_Over_A_Mods_Shared_One_And_Is_Changed_In_The_Mods_File_For_The_Pack()
    {
        // Arrange: the shared doors/open, Blake Stone's own, and a mod's change to the shared one
        var mod = Path.Combine(Path.GetTempPath(), "pfwolf-sounds-" + Guid.NewGuid().ToString("N"));
        var set = new DefinitionSet(DefinitionKind.Sounds, "blake",
        [
            new DefinitionFile(null, "sounds/sound-seq.yaml", DefinitionFile.SharedLayer,
                "sound-info:\n  doors/open:\n    digitized: DSDROPN\n  misc/1up:\n    digitized: DSBNS1UP\n"),
            new DefinitionFile(null, "gamepacks/blake/sound-seq.yaml", "", "sound-info:\n  doors/open:\n    alias: bs/opendoor\n"),
            new DefinitionFile(mod, "sounds/sound-seq.yaml", DefinitionFile.SharedLayer, "sound-info:\n  doors/open:\n    volume: 0.5\n  misc/1up:\n    volume: 0.5\n"),
        ]);
        string[] doors = [SoundSchema.SoundInfoKey, "doors/open"], oneUp = [SoundSchema.SoundInfoKey, "misc/1up"];

        // Act
        var entries = set.Entries(baseOnly: false);

        // Assert: Blake Stone's doors/open whole; the shared 1up with the mod's volume
        Assert.That(EntryEditorViewModel.ProfileOf(set.ValueOf(doors, baseOnly: false)).Alias, Is.EqualTo("bs/opendoor"));
        Assert.That(EntryEditorViewModel.ProfileOf(set.ValueOf(doors, baseOnly: false)).Volume, Is.Null);
        Assert.That(EntryEditorViewModel.ProfileOf(set.ValueOf(oneUp, baseOnly: false)).Volume, Is.EqualTo(0.5f));
        Assert.That(entries.Select(entry => (entry.Name, entry.Group)),
            Is.EquivalentTo(new[] { ("doors/open", "blake"), ("misc/1up", Path.GetFileName(mod)) }));
        Assert.That(set.PackSoundFile(doors)?.EntryPath, Is.EqualTo("gamepacks/blake/sound-seq.yaml"));
        Assert.That(set.PackSoundFile(oneUp), Is.Null);
        Assert.That(set.ModSoundFile(doors), Is.EqualTo("gamepacks/blake/sound-seq.yaml"));
        Assert.That(set.ModSoundFile(oneUp), Is.EqualTo("sounds/sound-seq.yaml"));
        var packWrite = set.PlanWrite(doors, new YamlMappingNode { { "alias", "bs/opendoor" }, { "volume", "0.2" } }, mod);
        Assert.That((packWrite.File.EntryPath, packWrite.File.Layer, packWrite.File.IsNew), Is.EqualTo(("gamepacks/blake/sound-seq.yaml", "", true)));
        Assert.That(packWrite.NewText, Does.Contain("0.2").And.Not.Contain("bs/opendoor"));
        Assert.That(set.PlanCopyToMod(doors, mod + "-other").File.EntryPath, Is.EqualTo("gamepacks/blake/sound-seq.yaml"), "a mod without its own copies it whole");
        var write = set.PlanWrite(oneUp, new YamlMappingNode { { "digitized", "DSBNS1UP" }, { "volume", "0.25" } }, mod);
        Assert.That((write.File.EntryPath, write.File.Layer), Is.EqualTo(("sounds/sound-seq.yaml", DefinitionFile.SharedLayer)));
        Assert.That(write.NewText, Does.Contain("0.25").And.Not.Contain("DSBNS1UP"));
    }

    [Test]
    public void New_Makes_A_Sound_And_The_Page_Can_Play()
    {
        // Act
        var editor = new DefinitionsViewModel().Sounds;

        // Assert
        Assert.That(editor.CanAddEntries, Is.True);
        Assert.That(editor.CanAddWithoutChoice, Is.True);
        Assert.That(editor.CanPlay, Is.True);
        Assert.That(new DefinitionsViewModel().Colors.CanPlay, Is.False);
    }
}
