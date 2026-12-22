namespace PFWolf.Tests;

/// <summary>
/// A game-info weapon-limit of two played in the Two Weapons Demo, headless: `tp` puts the player on
/// the armory's weapons and `press use` swaps. A script prints each change of the weapon in hand and
/// each pickup, and the weapons lying there when asked. Needs Wolf3D's data files.
/// </summary>
[Category("GameData")]
public class TwoWeaponsDemoGameTests
{
    // The armory's weapons, and a bare spot between them
    private const string Shotgun = "tp 25 43 90; wait 10; ", MachineGun = "tp 27 43 90; wait 10; ", Rifle = "tp 31 43 90; wait 10; ",
        Bare = "tp 29 45 90; wait 10; ", Use = "press use; wait 10; ", List = "lua list(); ";

    [Test]
    public void A_Third_Weapon_Stays_Until_Use_Swaps_For_It()
    {
        // Act: the shotgun taken (with the pistol, that's two), the rifle walked over, then swapped for
        var output = Play(Shotgun + Rifle + List + Use + List);

        // Assert
        Assert.That(Lines(output, "SWITCH "), Is.EqualTo(new[] { "Pistol PumpShotgun", "PumpShotgun MarksmanRifle" }));
        Assert.That(Lines(output, "LYING "), Is.EqualTo(new[]
        {
            "MachineGun 27 43 0", "MarksmanRifle 31 43 0", "end",       // still there
            "MachineGun 27 43 0", "PumpShotgun 31 43 7", "end",         // the shotgun in its place, 6 shells in it
        }));
    }

    [Test]
    public void A_Weapon_Put_Down_And_Taken_Back_Makes_No_Ammo()
    {
        // Act: the shotgun put down for the rifle and swapped back, twice; then as many shells and
        // rounds as fit, which says how many were held
        var output = Play(Shotgun + Rifle + Use + Use + Use + Use + "give PumpShells 1000; give MarksmanRounds 1000; " + List);

        // Assert: the shotgun's 8 shells (6 loaded), and the rifle's 10 rounds, once each
        Assert.That(output, Has.Some.Contains("Gave 48 PumpShells"));
        Assert.That(output, Has.Some.Contains("Gave 20 MarksmanRounds"));
        Assert.That(Lines(output, "LYING "), Does.Contain("MarksmanRifle 31 43 1"));
    }

    [Test]
    public void The_Pistol_Lies_Where_It_Was_Put_Down_And_The_Swap_Lasts_Through_A_Save()
    {
        // Act: the pistol in hand (its key) for the machine gun; saved, walked off with, loaded
        var output = Play(Shotgun + "press slot2; wait 10; " + MachineGun + Use + "save swapped; wait 5; " + Bare + "load swapped; wait 20; " + List);

        // Assert
        Assert.That(Lines(output, "SWITCH "), Does.Contain("Pistol MachineGun"));
        Assert.That(Lines(output, "LYING "), Is.EqualTo(new[] { "MarksmanRifle 31 43 0", "Pistol 27 43 1", "end" }));
    }

    [Test]
    public void An_SS_Always_Leaves_Its_Machine_Gun()
    {
        // Act: with a machine gun held, which would leave a clip without the limit
        var output = Play(MachineGun + Bare + "killall SS; wait 60; " + List);

        // Assert: each of the level's eight SS leaves one (the armory's own is taken)
        Assert.That(Lines(output, "LYING ").Count(line => line.StartsWith("MachineGun ")), Is.EqualTo(8));
    }

    [Test]
    public void The_Weapons_Picked_Start_The_Game_And_Come_Back_After_Dying_And_Loading()
    {
        // Act: picked before the level starts; died; saved; one put down for the rifle; loaded; died
        var output = Play("lua held(); god 0; hurt 1000; wait 300; lua held(); save picked; wait 5; " + Rifle + Use + "lua held(); "
            + "load picked; wait 20; god 0; hurt 1000; wait 300; lua held(); ", first: "loadout TubeBazooka PumpShotgun; ");

        // Assert: Wolf3D's pistol isn't among them, its clip is
        const string picked = "PumpShotgun Knife,PumpShotgun,TubeBazooka shells 6 rockets 1 clip 8";
        Assert.That(Lines(output, "HELD "), Is.EqualTo(new[]
        {
            picked, picked, "MarksmanRifle Knife,TubeBazooka,MarksmanRifle shells 0 rockets 1 clip 8", picked,
        }));
    }

    [Test]
    public void The_Drop_Key_Puts_The_Weapon_Down_Until_They_Step_Away()
    {
        // Act: the shotgun taken and dropped where they stand; turned on the spot; away and back
        var output = Play(Shotgun + "press dropweapon; wait 20; " + List + "tp 25 43 270; wait 10; " + List + "lua held(); "
            + Bare + "tp 25 43 90; wait 10; " + List + "lua held(); ");

        // Assert
        string[] others = ["MachineGun 27 43 0", "MarksmanRifle 31 43 0"];
        Assert.That(Lines(output, "LYING "), Is.EqualTo(new[]
        {
            others[0], others[1], "PumpShotgun 25 43 7", "end",
            others[0], others[1], "PumpShotgun 25 43 7", "end",
            others[0], others[1], "end",
        }));
        Assert.That(Lines(output, "HELD "), Is.EqualTo(new[]
        {
            "Pistol Knife,Pistol shells 0 rockets 0 clip 8", "PumpShotgun Knife,Pistol,PumpShotgun shells 6 rockets 0 clip 8",
        }));
    }

    [Test]
    public void The_Knife_And_The_Last_Weapon_Stay_In_Hand()
    {
        // Act: the pistol dropped; then the key again, with only the knife left
        var output = Play(Bare + "press dropweapon; wait 20; press dropweapon; wait 20; lua held(); " + List);

        // Assert
        Assert.That(Lines(output, "HELD "), Is.EqualTo(new[] { "Knife Knife shells 0 rockets 0 clip 8" }));
        Assert.That(Lines(output, "LYING "), Does.Contain("Pistol 29 45 1"));
        Assert.That(Lines(output, "LYING ").Count(line => line.StartsWith("Knife")), Is.Zero);
    }

    [Test]
    public void A_Script_Reads_Takes_And_Drops_Weapons()
    {
        // Act
        var output = Play(Shotgun + "lua p().weapon = 'Pistol'; wait 5; lua held(); lua print('TOOK ' .. p():take('Clip', 3) .. ' ' .. p():take('PumpShotgun')); "
            + "lua held(); lua print('DROP ' .. tostring(p():dropweapon()) .. ' ' .. tostring(p():dropweapon())); wait 5; lua held(); ");

        // Assert
        Assert.That(Lines(output, "TOOK "), Is.EqualTo(new[] { "3 1" }));
        Assert.That(Lines(output, "DROP "), Is.EqualTo(new[] { "true false" }));
        Assert.That(Lines(output, "HELD "), Is.EqualTo(new[]
        {
            "Pistol Knife,Pistol,PumpShotgun shells 6 rockets 0 clip 8", "Pistol Knife,Pistol shells 0 rockets 0 clip 5",
            "Knife Knife shells 0 rockets 0 clip 5",
        }));
    }

    private const string Script = """
        function p() return game.players()[1] end
        function held()
          print("HELD " .. p().weapon .. " " .. table.concat(p():weapons(), ",") .. " shells " .. p():count("PumpTube")
            .. " rockets " .. p():count("TubeLoaded") .. " clip " .. p():count("Clip"))
        end
        game.onweaponswitch(function(player, from, to) print("SWITCH " .. from .. " " .. to) end)
        function list()
          for _, class in ipairs({ "MachineGun", "MarksmanRifle", "Pistol", "PumpShotgun" }) do
            for _, w in ipairs(game.actors(class)) do
              print(string.format("LYING %s %d %d %d", class, math.floor(w.x), math.floor(w.y), w.temp3))
            end
          end
          print("LYING end")
        end
        """;

    private static List<string> Lines(List<string> output, string prefix) =>
        [.. output.Where(line => line.StartsWith(prefix)).Select(line => line[prefix.Length..].Trim())];

    /// <param name="first">Run before the level starts</param>
    private static List<string> Play(string commands, string first = "")
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-twoweapons-" + Guid.NewGuid().ToString("N"));
        var probe = Path.Combine(workFolder, "probe");
        Directory.CreateDirectory(Path.Combine(probe, "scripts"));
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "wolf3d");
            File.WriteAllText(Path.Combine(probe, "modinfo.yaml"), "name: Probe\nversion: \"1\"\ngame-packs: [wolf3d]\n");
            File.WriteAllText(Path.Combine(probe, "scripts", "probe.lua"), Script);
            var (exitCode, output) = HeadlessGame.Run(workFolder, "wolf3d", first + "wait 10; god 1; notarget 1; " + commands + "quit", TimeSpan.FromMinutes(2),
                ["--warp", "MAP01", "--cheats"], Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "two-weapons-demo"), probe);
            foreach (var line in output)
                TestContext.Out.WriteLine(line);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
