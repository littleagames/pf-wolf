using System.Globalization;
using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// The gimmicks demo (examples/mods/gimmicks-demo) in play (Wolf3D): its informant runs all the
/// way to the alarm, in plain view, with no jump at the end. Needs Wolf3D's data files, as
/// DemoRegressionTests does.
/// </summary>
[Category("GameData")]
public class GimmicksDemoGameTests
{
    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-gimmicks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workFolder);
        HeadlessGame.PrepareFolder(_workFolder, "wolf3d");
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            Directory.Delete(_workFolder, recursive: true);
        }
        catch (IOException)
        {
            // The game may still be letting go of a file; it's only a temp folder
        }
    }

    [Test]
    public void The_Informant_Runs_Onto_The_Alarm_Without_A_Jump()
    {
        // He's at 39,17 and the alarm at 23,15: 16 tiles at 2048 a tic is 512 tics
        var demo = Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "gimmicks-demo");
        var (exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d",
            "wait 5; god; tp 39 18 90; "
            + "lua far = 0 lx = nil game.ontick(function(t) local a = game.actors('AlarmInformant')[1] "
            + "if lx then far = math.max(far, math.abs(a.x - lx) / t, math.abs(a.y - ly) / t) end lx = a.x ly = a.y end); "
            + "lua game.actors('AlarmInformant')[1]:jump('Chase'); wait 700; "
            + "lua local a = game.actors('AlarmInformant')[1] print('INFORMANT', a.state, a.tilex, a.tiley, far); quit",
            TimeSpan.FromMinutes(1), ["--warp", "MAP01", "--cheats"], demo);

        var log = string.Join(Environment.NewLine, output.TakeLast(40));
        Assert.That(exitCode, Is.Zero, log);
        var said = output.Select(line => Regex.Match(line, @"INFORMANT\s+(\w+)\s+(\d+)\s+(\d+)\s+(\S+)")).FirstOrDefault(m => m.Success);
        Assert.That(said, Is.Not.Null, log);
        Assert.That(said!.Groups[1].Value, Is.EqualTo("Retreated"));
        Assert.That((said.Groups[2].Value, said.Groups[3].Value), Is.EqualTo(("23", "15")));
        // The furthest he went in a tic, in tiles: his speed, 1/32
        Assert.That(double.Parse(said.Groups[4].Value, CultureInfo.InvariantCulture), Is.GreaterThan(0).And.LessThan(0.05));
    }
}
