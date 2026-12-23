using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// A Blake Stone enemy up against the player in the real game, headless, on AOG mission 1 floor
/// 1 (MAP02): a rent-a-cop chases a player standing still at 50,21. It used to end up on its
/// tile's middle a tile north of them, where every step it tried, even off to the side, counted
/// as walking into them: STEPBACK turned it round each time, so it stood there facing a new way
/// every tic until the player moved off. Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeBumpGameTests
{
    [Test]
    public void An_Enemy_Up_Against_The_Player_Never_Spins_On_The_Spot()
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-bump-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            // Act: the cop sees the player and closes in, never stopping to shoot (it decides at
            // random); its place and facing each tic
            HeadlessGame.PrepareFolder(workFolder, "blake");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake",
                "wait 5; killall; god; tp 50 21 90; summon RentACop 270 50 19; "
                + "lua game.ontick(function(t) for _, a in ipairs(game.actors('RentACop')) do "
                + "if a.state == 'Attack' then a:jump('Chase') end "
                + "if a.health > 0 and a.state == 'Chase' then "
                + "print('COP', string.format('%.4f %.4f', a.x, a.y), a.angle) end end end); wait 600; quit",
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--cheats"]);
            Assert.That(exitCode, Is.Zero, string.Join(Environment.NewLine, output.TakeLast(30)));

            var tics = output.Where(line => line.StartsWith("COP"))
                .Select(line => Regex.Split(line.Trim(), @"\s+"))
                .Select(parts => (Place: parts[1] + " " + parts[2], Angle: parts[3]))
                .ToList();
            Assert.That(tics, Has.Count.GreaterThan(100), "it chased");

            // Assert: it never turns more than a few times without getting anywhere
            int turnsOnTheSpot = 0, most = 0;
            for (int i = 1; i < tics.Count; i++)
            {
                if (tics[i].Place != tics[i - 1].Place)
                    turnsOnTheSpot = 0;
                else if (tics[i].Angle != tics[i - 1].Angle)
                    most = Math.Max(most, ++turnsOnTheSpot);
            }
            Assert.That(most, Is.LessThanOrEqualTo(4), "turns on one spot");
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }
}
