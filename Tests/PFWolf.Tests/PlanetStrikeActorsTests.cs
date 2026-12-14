using PFWolf.Assets;
using PFWolf.Entities.Actors;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// Planet Strike's classes where they differ from Aliens of Gold's, built as the game builds them
/// (ActorMetadata.CreateActor, `extend: true` over blake's): faster crates without a blast, 5-tic
/// bomb and transport deaths, faster oozes, the electro-sphere's four frames, its death sounds, no
/// servo whir, the anti-plasma cannon's shot and the arc barrier it knocks out. Aliens of Gold's
/// stay as they were.
/// </summary>
[Category("Content")]
public class PlanetStrikeActorsTests
{
    [Test]
    public void A_Crate_Breaks_Without_A_Blast_In_Planet_Strike_Only()
    {
        var ps = Death("planetstrike", "planetstrike", "Crate1Ham");
        var aog = Death("blake", "blake", "Crate1Ham");

        Assert.That(ps.Any(frame => frame.Action?.Contains("A_Explode") == true), Is.False);
        Assert.That(ps.Where(frame => frame.TicTime > 0).Select(frame => (frame.TicTime, frame.RandomTics)), Has.All.EqualTo(((short)3, 8)));
        Assert.That(aog.Any(frame => frame.Action?.Contains("A_Explode") == true), Is.True);
        Assert.That(aog.Where(frame => frame.TicTime > 0).Select(frame => frame.TicTime), Has.All.EqualTo(24));
    }

    [TestCase("FloatingBombFixed")]
    [TestCase("VolatileTransportFixed")]
    public void A_Machines_Death_Frames_Take_5_Tics_In_Planet_Strike(string machine)
    {
        Assert.That(Death("planetstrike", "planetstrike", machine).Where(frame => frame.TicTime > 0).Select(frame => (frame.TicTime, frame.SmartAnim)), Has.All.EqualTo(((short)5, false)));
        // Aliens of Gold's: DOS smart animations, 30 a frame counted down a tic at a time (smart-anim)
        Assert.That(Death("blake", "blake", machine).Where(frame => frame.TicTime > 0).Select(frame => (frame.TicTime, frame.SmartAnim)), Has.All.EqualTo(((short)30, true)));
    }

    [TestCase("GreenOoze")]
    [TestCase("BlackOoze")]
    public void An_Ooze_Bubbles_At_5_To_7_Tics_A_Frame_In_Planet_Strike(string ooze)
    {
        Assert.That(Frames(Build("planetstrike", "planetstrike", ooze), "Spawn").Select(frame => (frame.TicTime, frame.RandomTics)), Has.All.EqualTo(((short)5, 3)));
        Assert.That(Frames(Build("blake", "blake", ooze), "Spawn").Select(frame => frame.TicTime), Has.All.EqualTo(30));
    }

    [Test]
    public void The_Electro_Sphere_Never_Shows_A_Frame_Twice_Running()
    {
        foreach (var state in new[] { "Spawn", "Chase" })
        {
            var letters = Frames(Build("planetstrike", "planetstrike", "ElectroSphere"), state).Select(frame => frame.FrameLetter).ToList();
            Assert.That(letters.Distinct().Order(), Is.EqualTo(new[] { "A", "B", "C", "E" }), state);
            Assert.That(letters.Zip(letters.Skip(1).Append(letters[0])).Any(pair => pair.First == pair.Second), Is.False, state);
        }
    }

    [Test]
    public void Its_Death_Sounds_Are_Its_Own()
    {
        Assert.That(Build("planetstrike", "planetstrike", "SwatGuard").Properties["deathsound"], Is.EqualTo(new[] { "bs/swatdie", "bs/swatdeath2" }));
        Assert.That(Build("planetstrike", "planetstrike", "GeneticGuard").Properties["deathsound"], Is.EqualTo("bs/poddeath"));
        Assert.That(Build("blake", "blake", "SwatGuard").Properties["deathsound"], Is.EqualTo(new[] { "bs/swatdie", "bs/swatdeath3" }));
        Assert.That(Build("blake", "blake", "GeneticGuard").Properties["deathsound"], Is.EqualTo("bs/gguarddeath"));
        // ...and the health set beside them in another file still holds
        Assert.That(Build("planetstrike", "planetstrike", "SwatGuard").Properties["health.baby"]?.ToString(), Is.EqualTo("78"));
    }

    [TestCase("CyborgWarrior", false)]
    [TestCase("BioMechGuardian", false)]
    [TestCase("ArmoredStalker", false)]
    public void Its_Robots_Walk_Without_The_Servo_Whir(string robot, bool whirs)
    {
        var chase = Frames(Build("planetstrike", "planetstrike", robot), "Chase");
        Assert.That(chase.Any(frame => frame.Action?.Contains("robot_servo") == true), Is.EqualTo(whirs));
        if (robot != "ArmoredStalker")
            Assert.That(Frames(Build("blake", "blake", robot), "Chase").Any(frame => frame.Action?.Contains("robot_servo") == true), Is.True);
    }

    [Test]
    public void The_Cannon_Shot_Blasts_Doors_And_Knocks_Out_Arc_Barriers()
    {
        var shot = Build("planetstrike", "planetstrike", "AntiPlasmaShot");
        Assert.That(shot.Properties["missile.blastdoor"], Is.EqualTo("DoorExplosion"));
        Assert.That(shot.Properties["speed.random"]?.ToString(), Is.EqualTo("7168"));
        Assert.That(Death("planetstrike", "planetstrike", "AntiPlasmaShot").Count(frame => frame.Action?.Contains("\"hurtplayer\"") == true), Is.EqualTo(1));

        var barrier = Build("planetstrike", "planetstrike", "ArcBarrier");
        Assert.That(barrier.Properties["struckby"], Is.EqualTo("AntiPlasmaShot"));
        var struck = Frames(barrier, "Struck");
        Assert.That(struck.Count(frame => frame.Action?.Contains("elecarcdamage") == true), Is.EqualTo(7), "the 7 times it crackles back on");
        Assert.That(struck.Count(frame => frame.Action == "A_UnblockTile"), Is.EqualTo(9), "8 times it goes off, and once for good");
        Assert.That(struck.Last().Action, Is.EqualTo("A_Remove"));
        Assert.That(Build("blake", "blake", "ArcBarrier").ResolvedStates.ContainsKey("Struck"), Is.False);
    }

    // A state's frames from its first until one comes round again or it ends
    private static List<ActorStateFrame> Frames(PFWolf.Entities.Actors.Actor actor, string state)
    {
        var frames = new List<ActorStateFrame>();
        for (var frame = actor.ResolvedStates[state]; frame != null && !frames.Contains(frame); frame = frame.Next)
            frames.Add(frame);
        return frames;
    }

    private static List<ActorStateFrame> Death(string pack, string release, string className) => Frames(Build(pack, release, className), "Death");

    // The class as the game builds it: the shared classes, then the pack's own
    private static PFWolf.Entities.Actors.Actor Build(string pack, string release, string className)
    {
        var loader = new PfWolfPk3Loader([new DirectoryAssetSource(TestPaths.Pk3SourceFolder())], pack, release);
        var metadata = new ActorMetadata();
        metadata.AddActors(loader.Load<ActorTranslationAsset>("actordefs").Actors);
        metadata.AddActors(loader.Load<ActorTranslationAsset>($"{pack}/actordefs").Actors);
        return metadata.CreateActor(className, metadata.Actors[className]);
    }
}
