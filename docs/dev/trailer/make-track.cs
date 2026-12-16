#:property TargetFramework=net10.0
#:property PublishAot=false
#:project ../../../PFWolf.Editor/PFWolf.Editor.csproj

// The trailer's music: an original AdLib song timed to docs/dev/trailer-outline.md's cuts.
//
//   dotnet run docs/dev/trailer/make-track.cs          writes the song, then mixes it
//   dotnet run docs/dev/trailer/make-track.cs -- mix   mixes the .imf files as they are (after
//                                                      changing them in the editor's song editor)
//
// 120 BPM, 4/4: a beat is half a second and a bar two, so bar n starts at 2n seconds. The song is
// two AdLib chips' worth: PFTRAIL1.imf is the whole tune on nine channels, PFTRAIL2.imf what
// thickens it. The mix (artifacts/trailer/pfwolf-trailer.wav) plays each channel on the game's own
// OPL emulator, then places, echoes and levels them, and adds booms and risers at the big cuts.

using System.Runtime.CompilerServices;
using PFWolf.Assets.Sounds;
using PFWolf.Editor.Audio.Opl;

const int Bars = 73;
const int TicksPerBeat = 350;          // 700 a second at 120 BPM
const int Rate = ImfMusicSource.MusicSampleRate;
const double TailSeconds = 3;

var here = Path.GetDirectoryName(ThisFile())!;
var outDir = Path.GetFullPath(Path.Combine(here, "../../../artifacts/trailer"));
var files = new[] { Path.Combine(here, "PFTRAIL1.imf"), Path.Combine(here, "PFTRAIL2.imf") };

if (!args.Contains("mix"))
{
    var (one, two) = Compose();
    foreach (var (part, file) in new[] { (one, files[0]), (two, files[1]) })
    {
        var commands = ImfSongWriter.Write(part.ToSong(Bars * 4 * TicksPerBeat));
        File.WriteAllBytes(file, Wolf3dImfAudio.ToFile(commands, Path.GetFileNameWithoutExtension(file)));
        Console.WriteLine($"{Path.GetFileName(file)}: {part.Count} notes, {commands.Count} commands");
    }
}
Directory.CreateDirectory(outDir);
Mix([.. files.Select(file => ImfSongReader.Read(Wolf3dImfAudio.FromFile(File.ReadAllBytes(file))))],
    Path.Combine(outDir, "pfwolf-trailer.wav"));
return;

static string ThisFile([CallerFilePath] string path = "") => path;

// ---------------------------------------------------------------------------------------------
// The song
// ---------------------------------------------------------------------------------------------

static (Part One, Part Two) Compose()
{
    Part one = new(), two = new();

    // Chip one: the whole tune. Chip two: cymbals, toms, doubles, arpeggios, pads.
    const int Kick = 0, Snare = 1, Hat = 2, Bass = 3, Lead = 4, Harmony = 5, Chord = 6;
    const int Cymbal = 0, Tom = 1, Guitar = 2, LeadDouble = 3, LeadHigh = 4, ArpLeft = 5, ArpRight = 6, Pad = 7;

    // --- Cold open, bars 0-4 (0:00-0:10): small and plain, as 1992. The drop is at 0:10 -------
    for (var bar = 0; bar < 4; bar++)
        for (var i = 0; i < 8; i++)
            one.Note(Bass, bar * 4 + i * 0.5, 0.36, N(bar == 3 && i >= 4 ? "C#2" : "D2"), i % 4 == 0 ? 112 : 88, Voices.PlainBass);
    for (var bar = 1; bar < 4; bar++)
        Drums(one, bar, hat: "..x...x...x...xx");
    Melody(one, Lead, 1, "R:8 D4:3 A3:1 D4:1 E4:1 F4:2 E4:3 D4:1 C#4:2 A3:2", Voices.Reed, 96);
    // The bass climbs under a snare roll to half a beat of nothing
    string[] climb = ["D2", "E2", "F2", "G2", "A2", "Bb2", "C3"];
    for (var i = 0; i < climb.Length; i++)
        one.Note(Bass, 16 + i * 0.5, 0.4, N(climb[i]), 90 + i * 5, Voices.PlainBass);
    for (var i = 0; i < 14; i++)
        one.Drum(Snare, 16 + i * 0.25, "snare", 40 + i * 6);

    // --- "Now look up", bar 5 (0:10) ----------------------------------------------------------
    Hit(5);
    Chords(5, "Dm", held: true);
    one.Note(Bass, 20, 1.9, N("D2"), 127, Voices.Bass);
    two.Note(Guitar, 20, 1.9, N("D2"), 127, Voices.Guitar);
    one.Note(Lead, 20, 1.9, N("A4"), 120, Voices.Lead);
    two.Note(LeadDouble, 20, 1.9, N("A4"), 110, Voices.LeadSoft);
    string[] run = ["A4", "B4", "C#5", "D5", "E5", "F5", "G5", "A5"];
    for (var i = 0; i < run.Length; i++)
    {
        one.Note(Lead, 22 + i * 0.25, 0.24, N(run[i]), 96 + i * 4, Voices.Lead);
        two.Note(LeadDouble, 22 + i * 0.25, 0.24, N(run[i]), 88 + i * 4, Voices.LeadSoft);
        one.Drum(Snare, 22 + i * 0.25, "snare", 70 + i * 7);
    }

    // --- Title, bars 6-9 (0:12-0:20): the theme. A hit a second from 0:16, one for each game ---
    Hit(6);
    Theme(6, "D5:3 A4:1 D5:1 E5:1 F5:2  F5:3 E5:1 D5:2 Bb4:2  C5:3 A4:1 C5:1 D5:1 F5:2  E5:3 F5:1 G5:2 E5:2");
    string[] title = ["Dm", "Bb", "F", "C"];
    for (var i = 0; i < 4; i++)
    {
        Chords(6 + i, title[i], rhythm: i < 2 ? "x..x..x.x..x..x." : "x.......x.......");
        Gallop(6 + i, title[i]);
        Drums(one, 6 + i, "x.....x.x.x...x.", "....X.......X...", "x.x.x.x.x.x.x.x.");
        if (i >= 2)
            foreach (var beat in new[] { 0, 2 })
                two.Drum(Cymbal, (6 + i) * 4 + beat, "crash", 112);
    }

    // --- The world, bars 10-21 (0:20-0:44): wide and half time, then it lifts at 0:28 ---------
    string[] world = ["Bb", "C", "Dm", "F", "Bb", "C", "Gm", "A", "Dm", "Bb", "Gm", "A"];
    two.Drum(Cymbal, 40, "crash", 100);
    two.Drum(Cymbal, 56, "crash", 112);
    two.Drum(Cymbal, 72, "crash", 112);
    for (var i = 0; i < world.Length; i++)
    {
        var bar = 10 + i;
        Chords(bar, world[i], held: true, voice: Voices.Pad, velocity: 100);
        Arpeggio(bar, world[i], i < 4 ? 78 : 92);
        if (i < 4)
        {
            one.Note(Bass, bar * 4, 2.8, Root(world[i], 2), 112, Voices.Bass);
            one.Note(Bass, bar * 4 + 3, 0.9, Root(world[i], 2), 96, Voices.Bass);
            Drums(one, bar, "x.........x.....", "........X.......", "x.x.x.x.x.x.x.x.");
        }
        else
        {
            Pump(bar, world[i]);
            Drums(one, bar, "x.....x.x.x.....", "....X.......X...", "x.xxx.x.x.xxx.x.");
        }
    }
    Melody(one, Lead, 10, "D5:6 C5:2  E5:6 D5:2  F5:5 E5:1 D5:2  C5:8", Voices.Strings, 116);
    Melody(two, LeadDouble, 10, "D4:6 C4:2  E4:6 D4:2  F4:5 E4:1 D4:2  C4:8", Voices.Strings, 100);
    Theme(14, "D5:6 F5:2  G5:4 E5:4  Bb5:6 G5:2  E5:4 C#5:4  F5:3 E5:1 D5:4  F5:3 G5:1 F5:2 D5:2  G5:3 A5:1 Bb5:2 G5:2  A5:6 R:2", high: false);
    Fill(21);

    // --- The action, bars 22-31 (0:44-1:04): the riff, climbing to the boss --------------------
    string[] action = ["Dm", "Dm", "F", "G", "Dm", "Dm", "Bb", "C", "Gm", "A"];
    Hit(22);
    Hit(26, boom: false);
    Hit(28, boom: false);
    for (var i = 0; i < action.Length; i++)
    {
        var bar = 22 + i;
        Riff(bar, action[i], i % 2 == 1);
        Chords(bar, action[i], rhythm: i % 2 == 0 ? "x..x......x....." : "x..x..x...x.x...", voice: Voices.Brass, velocity: 112);
        Drums(one, bar, "x.x...x.x.x...x.", "....X.......X..x", "xxxxxxxxxxxxxxxx");
    }
    Theme(22, "D5:1 R:1 D5:1 F5:1 R:2 E5:1 D5:1  R:2 A5:2 G5:1 F5:1 E5:2  F5:1 R:1 F5:1 A5:1 R:2 G5:1 F5:1  R:2 B5:2 A5:1 G5:1 D5:2 "
        + "D5:1 R:1 D5:1 F5:1 R:2 E5:1 D5:1  R:2 C6:2 A5:1 G5:1 F5:2  Bb5:3 A5:1 F5:2 D5:2  C6:3 Bb5:1 G5:2 E5:2 "
        + "D6:3 C6:1 Bb5:2 G5:2  C#6:4 A5:2 E5:2", high: false);
    Fill(31);

    // --- The boss, bars 32-33 (1:04-1:08) ------------------------------------------------------
    Hit(32);
    string[] stomp = ["D2", "D2", "D2", "Ab2", "D2", "D2", "Eb2", "D2", "D2", "D2", "D2", "Ab2", "Bb2", "A2", "Ab2", "Eb2"];
    for (var i = 0; i < 16; i++)
    {
        one.Note(Bass, 128 + i * 0.5, 0.42, N(stomp[i]), 124, Voices.Bass);
        two.Note(Guitar, 128 + i * 0.5, 0.42, N(stomp[i]), 124, Voices.Guitar);
        one.Drum(Kick, 128 + i * 0.5, "kick", 120);
        two.Drum(Tom, 128 + i * 0.5, i % 4 == 3 ? "tom-mid" : "tom-low", 112);
    }
    Melody(one, Lead, 32, "D4:4 Ab4:4  A4:4 Bb4:2 B4:2", Voices.Brass, 124);
    Melody(two, LeadDouble, 32, "D3:4 Ab3:4  A3:4 Bb3:2 B3:2", Voices.Brass, 120);
    for (var i = 0; i < 3; i++)
        one.Melody(Chord + i, 128, new[] { "D4:4 D4:4 D4:4 D4:2 D4:2", "F4:4 F4:4 F4:4 G4:2 Ab4:2", "Ab4:4 B4:4 C5:4 C#5:2 D5:2" }[i], Voices.Brass, 108);
    for (var i = 0; i < 12; i++)
        one.Drum(Snare, 133 + i * 0.25, "snare", 60 + i * 5);

    // --- The turn, bars 34-37 (1:08-1:16): the freeze. One hit, then a music box ---------------
    Hit(34, boom: true);
    one.Note(Bass, 136, 1.0, N("D2"), 127, Voices.Bass);
    Melody(one, Lead, 34, "R:2 D5:3 A4:1 D5:1 E5:1  F5:6 E5:2  D5:3 E5:1 F5:2 G5:2  A5:6 R:2", Voices.MusicBox, 112);
    two.Note(Pad, 137, 6.8, N("D3"), 76, Voices.Pad);
    two.Note(Pad + 1, 137, 6.8, N("A3"), 76, Voices.Pad);
    two.Note(Pad, 144, 3.9, N("Bb2"), 80, Voices.Pad);
    two.Note(Pad + 1, 144, 3.9, N("F3"), 80, Voices.Pad);
    two.Note(Pad, 148, 3.9, N("C3"), 84, Voices.Pad);
    two.Note(Pad + 1, 148, 3.9, N("G3"), 84, Voices.Pad);

    // --- Building a level, bars 38-45 (1:16-1:32): a part added with each thing placed ---------
    string[] build = ["F", "C", "Dm", "Bb", "F", "C", "Gm", "C"];
    for (var i = 0; i < build.Length; i++)
    {
        var bar = 38 + i;
        var last = i == build.Length - 1;
        var tones = Triad(build[i], 4);
        int[] pick = [0, 1, 2, 1, 3, 2, 1, 2];
        for (var s = 0; s < (last ? 14 : 16); s++)
        {
            var key = pick[s % 8] == 3 ? tones[0] + 12 : tones[pick[s % 8]];
            one.Note(Chord, bar * 4 + s * 0.25, 0.22, key, (s % 4 == 0 ? 108 : 88) + i * 2, Voices.Pluck);
            if (i >= 4)
                two.Note(s % 2 == 0 ? ArpLeft : ArpRight, bar * 4 + s * 0.25, 0.4, key + 12, 72 + i * 3, Voices.Pluck);
        }
        if (i >= 1)
            for (var b = 0; b < (last ? 7 : 8); b++)
                one.Note(Bass, bar * 4 + b * 0.5, 0.34, Root(build[i], 2) + (b % 4 == 3 ? 12 : 0), b % 2 == 0 ? 108 : 88, Voices.PlainBass);
        if (!last)
            Drums(one, bar, i >= 3 ? "x...x...x...x..." : "", i >= 6 ? "....x.......x..." : "", i >= 2 ? (i >= 4 ? "x.xxx.xxx.xxx.xx" : "..x...x...x...x.") : "");
        if (i >= 4)
        {
            two.Note(Pad, bar * 4, last ? 3.4 : 3.9, tones[0] - 12, 92, Voices.Pad);
            two.Note(Pad + 1, bar * 4, last ? 3.4 : 3.9, tones[2] - 12, 92, Voices.Pad);
        }
    }
    two.Drum(Cymbal, 168, "crash", 92);
    Melody(one, Lead, 42, "A4:3 C5:1 F5:2 C5:2  G4:3 C5:1 E5:2 C5:2  Bb4:3 D5:1 G5:2 Bb5:2  C6:7 R:1", Voices.MusicBox, 112);
    for (var i = 0; i < 14; i++)
    {
        one.Drum(Snare, 180 + i * 0.25, "snare", 44 + i * 6);
        if (i % 2 == 0)
            one.Drum(Kick, 180 + i * 0.25, "kick", 90 + i * 2);
    }

    // --- "Press F5. Play it.", bars 46-47 (1:32-1:36): the theme in the major -------------------
    Hit(46);
    string[] play = ["F", "C"];
    for (var i = 0; i < 2; i++)
    {
        Chords(46 + i, play[i], rhythm: "x..x..x.x..x..x.");
        Gallop(46 + i, play[i]);
        Arpeggio(46 + i, play[i], 88);
        Drums(one, 46 + i, "x.....x.x.x...x.", "....X.......X...", "x.x.x.x.x.x.x.x.");
    }
    Theme(46, "F5:3 C5:1 F5:1 G5:1 A5:2  G5:3 F5:1 E5:2 C5:2");

    // --- Eight windows, bars 48-53 (1:36-1:48): a cut every three beats, with the accent on it --
    string[] windows = ["Dm", "Bb", "F", "C", "Dm", "Bb", "Gm", "C"];
    for (var i = 0; i < windows.Length; i++)
    {
        var beat = 192 + i * 3;
        var tones = Triad(windows[i], 4);
        two.Drum(Cymbal, beat, i % 4 == 0 ? "crash" : "ride", i % 4 == 0 ? 116 : 108);
        for (var v = 0; v < 3; v++)
            foreach (var (at, length) in new[] { (0.0, 0.7), (1.5, 0.4), (2.0, 0.8) })
                one.Note(Chord + v, beat + at, length, tones[v], at == 0 ? 124 : 104, Voices.Brass);
        for (var s = 0; s < 6; s++)
        {
            one.Note(Bass, beat + s * 0.5, 0.4, Root(windows[i], 2) + (s == 5 ? 12 : 0), s is 0 or 3 ? 124 : 100, Voices.Bass);
            two.Note(Guitar, beat + s * 0.5, 0.4, Root(windows[i], 2), s is 0 or 3 ? 120 : 92, Voices.Guitar);
            one.Drum(Hat, beat + s * 0.5, s % 2 == 0 ? "hat" : "hat-open", s % 2 == 0 ? 96 : 76);
        }
        one.Drum(Kick, beat, "kick", 127);
        one.Drum(Kick, beat + 1.5, "kick", 112);
        one.Drum(Snare, beat + 1, "snare", 100);
        one.Drum(Snare, beat + 2, "snare", 118);
        for (var s = 0; s < 12; s++)
            two.Note(s % 2 == 0 ? ArpLeft : ArpRight, beat + s * 0.25, 0.4, tones[s % 3] + 12 + (s % 6 >= 3 ? 12 : 0), 88, Voices.Pluck);
    }
    Theme(48, "A5:3 G5:1 F5:2  Bb5:3 A5:1 F5:2  C6:3 A5:1 F5:2  G5:3 A5:1 G5:2 "
        + "D6:3 C6:1 A5:2  Bb5:3 A5:1 F5:2  G5:3 A5:1 Bb5:2  C6:5 R:1", high: false);

    // --- "Or a whole new game", bars 54-55 (1:48-1:52), up into E minor ------------------------
    string[] newGame = ["Bb", "B"];
    Hit(54, boom: false);
    for (var i = 0; i < 2; i++)
    {
        Chords(54 + i, newGame[i], held: true, voice: Voices.Brass, velocity: 112);
        Pump(54 + i, newGame[i]);
        Arpeggio(54 + i, newGame[i], 92);
    }
    Drums(one, 54, "x.....x.x.x...x.", "....X.......X...", "x.x.x.x.x.x.x.x.");
    Theme(54, "D6:3 C6:1 Bb5:2 F5:2  B5:3 A5:1 F#5:2 D#5:2", high: false);
    Fill(55);

    // --- Multiplayer, bars 56-61 (1:52-2:04): the theme a step higher --------------------------
    string[] net = ["Em", "C", "G", "D", "Em", "B"];
    Hit(56);
    Hit(60, boom: false);
    for (var i = 0; i < net.Length; i++)
    {
        Chords(56 + i, net[i], rhythm: i % 2 == 0 ? "x..x..x.x..x..x." : "x..x..x...x.x.x.", voice: Voices.Brass, velocity: 112);
        Riff(56 + i, net[i], i % 2 == 1);
        Arpeggio(56 + i, net[i], 84);
        Drums(one, 56 + i, "x.x...x.x.x...x.", "....X.......X..x", "xxxxxxxxxxxxxxxx");
    }
    Theme(56, "E5:3 B4:1 E5:1 F#5:1 G5:2  G5:3 F#5:1 E5:2 C5:2  D5:3 B4:1 D5:1 E5:1 G5:2  F#5:3 G5:1 A5:2 F#5:2 "
        + "B5:3 A5:1 G5:2 E5:2  F#5:3 A5:1 B5:2 R:2");
    Fill(61);

    // --- Prop hunt, bars 62-63 (2:04-2:08): on tiptoe. The barrel moves at 2:06 -----------------
    two.Drum(Cymbal, 248, "ride", 70);
    string[] tiptoe = ["E3", "G3", "A3", "Bb3"];
    for (var i = 0; i < 4; i++)
    {
        one.Note(Bass, 248 + i, 0.2, N(tiptoe[i]), 112, Voices.PlainBass);
        one.Note(Lead, 248 + i, 0.2, N(tiptoe[i]) + 12, 100, Voices.Pluck);
        one.Drum(Hat, 248.5 + i, "block", 84);
    }
    one.Note(Bass, 252, 0.2, N("B3"), 118, Voices.PlainBass);
    one.Note(Lead, 252, 0.2, N("B4"), 108, Voices.Pluck);
    foreach (var (beat, velocity) in new[] { (252.5, 100), (252.75, 112), (253.0, 124) })
        one.Drum(Hat, beat, "block", velocity);
    one.Note(Bass, 254, 0.2, N("A2"), 110, Voices.PlainBass);
    one.Note(Lead, 254, 0.2, N("C#4"), 100, Voices.Pluck);

    // --- The army, bar 64 (2:08): holding its breath. The shot is at 2:10 ----------------------
    two.Note(Pad, 256, 3.5, N("D2"), 112, Voices.Pad);
    two.Note(Pad + 1, 256, 3.5, N("Eb3"), 92, Voices.Pad);
    for (var i = 0; i < 4; i++)
        one.Drum(Hat, 256 + i, "hat", 70);
    for (var i = 0; i < 8; i++)
        two.Drum(Tom, 258 + i * 0.1875, "tom-low", 50 + i * 9);

    // --- Bars 65-66 (2:10-2:14): all of it. Bars 67-69 (2:14-2:20): the montage, a hit a second -
    string[] finale = ["Dm", "Bb", "F", "C", "Gm", "Bb", "Eb", "A"];
    Hit(65);
    for (var i = 0; i < 2; i++)
    {
        Chords(65 + i, finale[i], rhythm: "x..x..x.x..x..x.", voice: Voices.Brass, velocity: 120);
        Riff(65 + i, finale[i], i == 1);
        Arpeggio(65 + i, finale[i], 96);
        Drums(one, 65 + i, "x.x.x.x.x.x.x.x.", "....X.......X..x", "xxxxxxxxxxxxxxxx");
    }
    Theme(65, "D5:3 A4:1 D5:1 E5:1 F5:2  F5:3 G5:1 Bb5:2 D6:2 "
        + "A5:3 F5:1 G5:3 E5:1  Bb5:3 G5:1 D6:3 Bb5:1  G5:2 Bb5:2 C#6:2 E6:2");
    for (var i = 0; i < 6; i++)
    {
        var beat = 268 + i * 2;
        var tones = Triad(finale[i + 2], 4);
        two.Drum(Cymbal, beat, "crash", 108 + i * 3);
        for (var v = 0; v < 3; v++)
        {
            one.Note(Chord + v, beat, 0.7, tones[v], 124, Voices.Brass);
            one.Note(Chord + v, beat + 0.75, 1.1, tones[v], 112, Voices.Brass);
        }
        for (var s = 0; s < 8; s++)
        {
            one.Note(Bass, beat + s * 0.25, 0.22, Root(finale[i + 2], 2), s % 4 == 0 ? 124 : 104, Voices.Bass);
            two.Note(Guitar, beat + s * 0.25, 0.22, Root(finale[i + 2], 2), s % 4 == 0 ? 120 : 96, Voices.Guitar);
            two.Note(s % 2 == 0 ? ArpLeft : ArpRight, beat + s * 0.25, 0.4, tones[s % 3] + 12, 92, Voices.Pluck);
            one.Drum(Hat, beat + s * 0.25, "hat", s % 2 == 0 ? 92 : 70);
        }
        one.Drum(Kick, beat, "kick", 127);
        one.Drum(Kick, beat + 0.75, "kick", 112);
        one.Drum(Snare, beat + 1, "snare", 124);
    }
    Fill(69);

    // --- The end card, bars 70-72 (2:20-2:26): D major, and the music box has the last word -----
    Hit(70);
    Chords(70, "D", held: true, beats: 9, voice: Voices.Strings, velocity: 120);
    one.Note(Bass, 280, 9, N("D2"), 124, Voices.Pad);
    two.Note(Guitar, 280, 7, N("D2"), 112, Voices.Guitar);
    one.Note(Harmony, 280, 8, N("A5"), 104, Voices.Strings);
    one.Note(Lead, 280, 3.9, N("D6"), 120, Voices.Lead);
    two.Note(LeadDouble, 280, 3.9, N("D5"), 116, Voices.LeadSoft);
    two.Note(Pad, 280, 9, N("F#3"), 104, Voices.Pad);
    two.Note(Pad + 1, 280, 9, N("A3"), 104, Voices.Pad);
    Melody(one, Lead, 71, "D5:3 A4:1 D5:1 E5:1 F#5:2 A5:4", Voices.MusicBox, 118);
    return (one, two);

    // A tune on the lead with its doubles: a softer voice under it, an octave up when it's big
    void Theme(int bar, string notes, bool high = true)
    {
        Melody(one, Lead, bar, notes, Voices.Lead, 122);
        Melody(two, LeadDouble, bar, notes, Voices.LeadSoft, 112, transpose: high ? 0 : -12);
        Melody(one, Harmony, bar, notes, Voices.Brass, 96, transpose: -12);
        if (high)
            Melody(two, LeadHigh, bar, notes, Voices.LeadSoft, 92, transpose: 12);
    }

    // A chord over a bar: held, or struck on a rhythm's sixteenths
    void Chords(int bar, string name, bool held = false, string? rhythm = null, OplInstrument? voice = null, int velocity = 104, double beats = 4)
    {
        var tones = Triad(name, 4);
        var strikes = new List<(double At, double Length)>();
        if (held)
            strikes.Add((0, beats - 0.08));
        else
            for (var s = 0; s < 16; s++)
                if (rhythm![s] == 'x')
                {
                    var next = rhythm.IndexOf('x', s + 1);
                    strikes.Add((s * 0.25, Math.Min(0.6, ((next < 0 ? 16 : next) - s) * 0.25 - 0.06)));
                }
        foreach (var (at, length) in strikes)
            for (var v = 0; v < 3; v++)
                one.Note(Chord + v, bar * 4 + at, length, tones[v], velocity, voice ?? Voices.Brass);
    }

    // Sixteenths over the chord, on two channels so each note rings into the next (left and right in the mix)
    void Arpeggio(int bar, string name, int velocity)
    {
        var tones = Triad(name, 5);
        int[] pattern = [0, 1, 2, 3, 2, 1, 2, 1];
        for (var s = 0; s < 16; s++)
        {
            var step = pattern[s % 8];
            two.Note(s % 2 == 0 ? ArpLeft : ArpRight, bar * 4 + s * 0.25, 0.45, step == 3 ? tones[0] + 12 : tones[step], velocity, Voices.Pluck);
        }
    }

    // Bass lines: eighths, a gallop, and the action's riff, the guitar with them
    void Pump(int bar, string chord)
    {
        for (var i = 0; i < 8; i++)
            Low(bar * 4 + i * 0.5, 0.42, Root(chord, 2) + (i == 7 ? 7 : 0), i % 4 == 0 ? 122 : 102);
    }

    void Gallop(int bar, string chord)
    {
        foreach (var s in new[] { 0, 2, 3, 4, 6, 7, 8, 10, 11, 12, 14, 15 })
            Low(bar * 4 + s * 0.25, s % 4 == 0 ? 0.42 : 0.2, Root(chord, 2) + (s == 14 ? 12 : 0), s % 4 == 0 ? 122 : 100);
    }

    void Riff(int bar, string chord, bool turn)
    {
        var root = Root(chord, 2);
        // The turnaround: flat thirds and fifths over a minor chord; over a major one they'd be sour
        var (first, second) = !chord.EndsWith('m') ? (7, 12) : turn ? (6, 3) : (3, 5);
        foreach (var (s, up) in new[] { (0, 0), (2, 0), (3, 0), (4, 0), (6, 0), (7, 0), (8, 0), (10, 0), (11, 0), (12, first), (14, second) })
            Low(bar * 4 + s * 0.25, s is 3 or 7 or 11 ? 0.2 : 0.4, root + up, s % 4 == 0 || up > 0 ? 124 : 104);
    }

    void Low(double beat, double length, int key, int velocity)
    {
        one.Note(Bass, beat, length, key, velocity, Voices.Bass);
        two.Note(Guitar, beat, length, key, velocity, Voices.Guitar);
    }

    // A crash and a kick on a bar's first beat (the mix adds a boom of its own at the biggest)
    void Hit(int bar, bool boom = true)
    {
        two.Drum(Cymbal, bar * 4, "crash", boom ? 127 : 112);
        one.Drum(Kick, bar * 4, "kick", 127);
        if (boom)
            two.Drum(Tom, bar * 4, "tom-low", 124);
    }

    // A bar that leads into the next: the groove, then snare and toms
    void Fill(int bar)
    {
        one.Clear(Snare, bar * 4 + 2, bar * 4 + 4);
        one.Clear(Kick, bar * 4 + 2, bar * 4 + 4);
        string[] toms = ["tom-high", "tom-high", "tom-mid", "tom-mid", "tom-mid", "tom-low", "tom-low", "tom-low"];
        for (var s = 0; s < 8; s++)
        {
            one.Drum(Snare, bar * 4 + 2 + s * 0.25, "snare", s % 2 == 0 ? 112 : 84);
            two.Drum(Tom, bar * 4 + 2 + s * 0.25, toms[s], 96 + s * 4);
            if (s % 2 == 0)
                one.Drum(Kick, bar * 4 + 2 + s * 0.25, "kick", 116);
        }
    }

    static void Melody(Part part, int channel, int bar, string notes, OplInstrument voice, int velocity, int transpose = 0)
        => part.Melody(channel, bar * 4, notes, voice, velocity, transpose);

    static void Drums(Part part, int bar, string kick = "", string snare = "", string hat = "")
    {
        foreach (var (channel, name, pattern) in new[] { (Kick, "kick", kick), (Snare, "snare", snare), (Hat, "hat", hat) })
            for (var s = 0; s < pattern.Length; s++)
                if (pattern[s] != '.')
                    part.Drum(channel, bar * 4 + s * 0.25, name, pattern[s] == 'X' ? 124 : channel == Hat ? (s % 4 == 0 ? 96 : s % 2 == 0 ? 80 : 60) : 108);
    }
}

// "D5", "Bb4", "C#5": the MIDI note (60 = C4)
static int N(string name)
{
    var step = "C D EF G A B".IndexOf(name[0]);
    var at = 1;
    if (name[at] == '#') { step++; at++; }
    else if (name[at] == 'b') { step--; at++; }
    return (int.Parse(name[at..]) + 1) * 12 + step;
}

// A chord's root: in the bass, from C up, but brought down an octave above A so the line stays low
static int Root(string chord, int octave)
{
    var key = N(chord.TrimEnd('m') + octave);
    return key > N("A" + octave) ? key - 12 : key;
}

// A chord's three notes in the inversion whose lowest is nearest A, so chords move little
static int[] Triad(string chord, int octave)
{
    var root = N(chord.TrimEnd('m') + octave);
    int[] tones = [root, root + (chord.EndsWith('m') ? 3 : 4), root + 7];
    var floor = N("A" + (octave - 1));
    for (var i = 0; i < 3; i++)
    {
        while (tones[i] >= floor + 12) tones[i] -= 12;
        while (tones[i] < floor) tones[i] += 12;
    }
    Array.Sort(tones);
    return tones;
}

// ---------------------------------------------------------------------------------------------
// The mix
// ---------------------------------------------------------------------------------------------

static void Mix(ImfSong[] songs, string file)
{
    var total = (int)((Bars * 2 + TailSeconds) * Rate);

    // Each channel: how loud (dB RMS while it plays), where (-1 left to 1 right), how much goes to
    // the reverb and to the echo
    (double Level, double Pan, double Reverb, double Echo)[][] desks =
    [
        [
            (-17, 0, 0.02, 0), (-19, 0.05, 0.14, 0), (-31, 0.25, 0.04, 0),      // kick, snare, hat
            (-19, 0, 0, 0),                                                      // bass
            (-19, 0, 0.16, 0.16), (-26, -0.35, 0.16, 0),                         // lead, harmony
            (-25, -0.6, 0.18, 0), (-25, 0, 0.18, 0), (-25, 0.6, 0.18, 0),        // chords
        ],
        [
            (-25, -0.2, 0.2, 0), (-20, 0, 0.14, 0),                              // cymbal, toms
            (-23, -0.1, 0.02, 0),                                                // guitar
            (-24, 0.35, 0.18, 0.1), (-29, 0.15, 0.25, 0.15),                     // lead's doubles
            (-28, -0.75, 0.22, 0.12), (-28, 0.75, 0.22, 0.12),                   // arpeggio
            (-27, -0.5, 0.35, 0), (-27, 0.5, 0.35, 0),                           // pad
        ],
    ];

    var left = new double[total];
    var right = new double[total];
    var reverbIn = new double[total];
    var echoIn = new double[total];
    var jobs = (from chip in Enumerable.Range(0, songs.Length) from channel in songs[chip].ChannelsUsed select (chip, channel)).ToList();
    var mixing = new Lock();
    Parallel.ForEach(jobs, job =>
    {
        var samples = RenderChannel(songs[job.chip], job.channel, total);
        var desk = desks[job.chip][job.channel];
        var gain = Db(desk.Level) / Math.Max(1e-6, ActiveRms(samples));
        var (l, r) = (Math.Cos((desk.Pan + 1) * Math.PI / 4) * gain * 1.2, Math.Sin((desk.Pan + 1) * Math.PI / 4) * gain * 1.2);
        lock (mixing)
            for (var i = 0; i < total; i++)
            {
                left[i] += samples[i] * l;
                right[i] += samples[i] * r;
                reverbIn[i] += samples[i] * gain * desk.Reverb;
                echoIn[i] += samples[i] * gain * desk.Echo;
            }
    });

    // Echo: a dotted eighth, crossing from side to side
    var delay = (int)(0.375 * Rate);
    double[] echoL = new double[total], echoR = new double[total];
    for (var i = delay; i < total; i++)
    {
        echoL[i] = echoIn[i - delay] + echoR[i - delay] * 0.4;
        echoR[i] = echoL[i - delay] * 0.6;
    }
    var (wetL, wetR) = Reverb(reverbIn);
    for (var i = 0; i < total; i++)
    {
        left[i] += echoL[i] + wetL[i];
        right[i] += echoR[i] + wetR[i];
    }

    // The cold open comes through a small speaker: one channel, no top or bottom. At 0:10 it opens up
    var open = (int)(10.0 * Rate);
    double low = 0, low2 = 0, bottom = 0;
    for (var i = 0; i < open; i++)
    {
        var mono = (left[i] + right[i]) / 2;
        low += (mono - low) * OnePole(3800);
        low2 += (low - low2) * OnePole(3800);
        bottom += (low2 - bottom) * OnePole(140);
        // Quieter than what's coming, and gone for the last quarter second before it
        var gate = Math.Clamp((open - Rate / 5 - i) / (0.02 * Rate), 0, 1);
        left[i] = right[i] = (low2 - bottom) * 1.1 * gate;
    }

    // The breath before F5's level (1:32) and the army's charge (2:10)
    foreach (var at in new[] { 92.0, 130.0 })
        for (int end = (int)(at * Rate), i = end - (int)(0.22 * Rate); i < end; i++)
        {
            var gate = Math.Max(0, 1 - (i - (end - 0.22 * Rate)) / (0.05 * Rate));
            left[i] *= gate;
            right[i] *= gate;
        }

    var noise = new Random(1992);
    foreach (var (at, gain) in new[] { (10.0, 0.5), (12.0, 0.3), (44.0, 0.3), (64.0, 0.35), (68.0, 0.5), (92.0, 0.5), (112.0, 0.3), (130.0, 0.55), (140.0, 0.45) })
        Boom(at, gain);
    Riser(8.0, 9.75, 0.10);
    Riser(90.0, 91.75, 0.13);
    Riser(128.0, 129.75, 0.15);

    // The faders: the quiet parts quiet, so the big ones are big (seconds, dB; straight lines between)
    (double At, double Level)[] rides =
    [
        (0, 1), (9.99, 1), (10, 0), (20, 0), (20.5, -2), (27.5, -2), (28, -1), (43.9, 0), (68, 0), (69, -5), (75, -5), (80, -4), (90, -1.5), (91.9, -1.5),
        (92, 0), (123.9, 0), (124, 0), (128, -1), (129.9, -1), (130, 0.5), (140, 0.5), (143, 0), (149, 0),
    ];
    for (int i = 0, at = 0; i < total; i++)
    {
        var seconds = i / (double)Rate;
        while (at + 2 < rides.Length && seconds >= rides[at + 1].At)
            at++;
        var t = Math.Clamp((seconds - rides[at].At) / (rides[at + 1].At - rides[at].At), 0, 1);
        var gain = Db(rides[at].Level + (rides[at + 1].Level - rides[at].Level) * t);
        left[i] *= gain;
        right[i] *= gain;
    }

    Console.WriteLine($"Before the limiter: peak {20 * Math.Log10(Math.Max(left.Max(Math.Abs), right.Max(Math.Abs))):0.0} dB");
    Master(left, right);
    Report(left, right);
    WriteWav(file, left, right);
    Console.WriteLine($"{file}: {total / (double)Rate:0.0} s");

    // A sine falling from 95 to 34 Hz, with a puff of noise
    void Boom(double at, double gain)
    {
        double phase = 0, filtered = 0;
        for (int start = (int)(at * Rate), i = 0; i < Rate * 2 && start + i < total; i++)
        {
            var t = i / (double)Rate;
            phase += 2 * Math.PI * (34 + 61 * Math.Exp(-t * 9)) / Rate;
            filtered += (noise.NextDouble() * 2 - 1 - filtered) * OnePole(2500 * Math.Exp(-t * 3) + 200);
            var value = gain * (Math.Sin(phase) * Math.Exp(-t * 2.6) + filtered * 0.5 * Math.Exp(-t * 4)) * Math.Min(1, t * 400);
            left[start + i] += value;
            right[start + i] += value;
        }
    }

    // Noise opening up until it's cut off
    void Riser(double from, double to, double gain)
    {
        double lowL = 0, lowR = 0, highL = 0, highR = 0;
        int start = (int)(from * Rate), length = (int)((to - from) * Rate);
        for (var i = 0; i < length; i++)
        {
            var t = i / (double)length;
            var cutoff = OnePole(400 * Math.Pow(20, t));
            lowL += (noise.NextDouble() * 2 - 1 - lowL) * cutoff;
            lowR += (noise.NextDouble() * 2 - 1 - lowR) * cutoff;
            highL += (lowL - highL) * OnePole(300);
            highR += (lowR - highR) * OnePole(300);
            var level = gain * t * t * Math.Min(1, (length - i) / 400.0);
            left[start + i] += (lowL - highL) * level;
            right[start + i] += (lowR - highR) * level;
        }
    }
}

// One channel of a song alone on a chip
static double[] RenderChannel(ImfSong song, int channel, int total)
{
    var solo = new ImfSong { Length = song.Length };
    solo.Instruments.AddRange(song.Instruments);
    solo.Notes.AddRange(song.Notes.Where(note => note.Channel == channel));
    solo.PatchChanges.AddRange(song.PatchChanges.Where(change => change.Channel == channel));
    solo.VolumeChanges.AddRange(song.VolumeChanges.Where(change => change.Channel == channel));
    solo.PitchChanges.AddRange(song.PitchChanges.Where(change => change.Channel == channel));
    solo.Writes.AddRange(song.Writes.Where(write => write.Register is 0x00 or 0x01 or 0x08 or 0xBD || write.Register == 0xB0 + channel));
    var commands = ImfSongWriter.Write(solo);
    // Keyed off at the end and left to ring
    commands.Add(new((byte)(0xB0 + channel), 0, (ushort)(TailSeconds * ImfSong.TicksPerSecond)));

    using var source = new ImfMusicSource(Wolf3dImfAudio.FromFile(Wolf3dImfAudio.ToFile(commands)));
    var stereo = new short[total * 2];
    var frames = source.Read(stereo, loop: false);
    var samples = new double[total];
    for (var i = 0; i < frames; i++)
        samples[i] = stereo[i * 2] / 32768.0;
    return samples;
}

// RMS over the twentieths of a second where it's sounding
static double ActiveRms(double[] samples)
{
    var window = Rate / 20;
    var levels = samples.Chunk(window).Select(chunk => chunk.Sum(s => s * s) / chunk.Length).ToList();
    var floor = levels.Max() * 0.003;
    return Math.Sqrt(levels.Where(level => level > floor).DefaultIfEmpty(0).Average());
}

static double Db(double decibels) => Math.Pow(10, decibels / 20);
static double OnePole(double cutoff) => 1 - Math.Exp(-2 * Math.PI * cutoff / Rate);

// Freeverb's shape: eight damped combs, then four allpasses, a little longer on the right
static (double[] Left, double[] Right) Reverb(double[] input)
{
    double[] Side(int spread)
    {
        var output = new double[input.Length];
        foreach (var size in new[] { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 })
        {
            var buffer = new double[size + spread];
            double damped = 0;
            for (int i = 0, at = 0; i < input.Length; i++, at = (at + 1) % buffer.Length)
            {
                var value = buffer[at];
                output[i] += value * 0.07;
                damped = value * 0.7 + damped * 0.3;
                buffer[at] = input[i] + damped * 0.86;
            }
        }
        foreach (var size in new[] { 556, 441, 341, 225 })
        {
            var buffer = new double[size + spread];
            for (int i = 0, at = 0; i < input.Length; i++, at = (at + 1) % buffer.Length)
            {
                var value = buffer[at];
                buffer[at] = output[i] + value * 0.5;
                output[i] = value - output[i];
            }
        }
        return output;
    }
    return (Side(0), Side(23));
}

// Everything below 28 Hz out, then a limiter that looks 5 ms ahead, up to -1 dB
static void Master(double[] left, double[] right)
{
    foreach (var side in new[] { left, right })
    {
        double bottom = 0;
        for (var i = 0; i < side.Length; i++)
        {
            bottom += (side[i] - bottom) * OnePole(28);
            side[i] -= bottom;
        }
    }

    const double Drive = 1.0, Ceiling = 0.89;
    var ahead = Rate / 200;
    var need = new double[left.Length];
    for (var i = 0; i < left.Length; i++)
    {
        left[i] *= Drive;
        right[i] *= Drive;
        var peak = Math.Max(Math.Abs(left[i]), Math.Abs(right[i]));
        need[i] = peak > Ceiling ? Ceiling / peak : 1;
    }
    // The least gain needed within the look-ahead, then averaged over it: it's always down in time
    var least = new double[need.Length];
    var queue = new LinkedList<int>();
    for (var i = need.Length - 1; i >= 0; i--)
    {
        while (queue.Last is { } last && need[last.Value] >= need[i]) queue.RemoveLast();
        queue.AddLast(i);
        while (queue.First!.Value > i + ahead) queue.RemoveFirst();
        least[i] = need[queue.First!.Value];
    }
    double held = 1;
    var release = 1 - Math.Exp(-1 / (0.12 * Rate));
    for (var i = 0; i < least.Length; i++)
        least[i] = held = least[i] < held ? least[i] : held + (least[i] - held) * release;
    double sum = ahead;
    for (var i = 0; i < least.Length; i++)
    {
        sum += least[i] - (i >= ahead ? least[i - ahead] : 1);
        left[i] = Math.Clamp(left[i] * sum / ahead, -Ceiling, Ceiling);
        right[i] = Math.Clamp(right[i] * sum / ahead, -Ceiling, Ceiling);
    }
}

static void Report(double[] left, double[] right)
{
    (string Name, double From, double To)[] parts =
    [
        ("Cold open", 0, 10), ("Look up + title", 10, 20), ("World", 20, 44), ("Action", 44, 64), ("Boss", 64, 68), ("The turn", 69, 76),
        ("Build", 76, 92), ("F5 + windows", 92, 112), ("Multiplayer", 112, 124), ("Prop hunt", 124, 128), ("Breath", 128, 130), ("Finale", 130, 140), ("End card", 140, 148),
    ];
    foreach (var (name, from, to) in parts)
    {
        double power = 0, peak = 0, middle = 0, sides = 0;
        for (var i = (int)(from * Rate); i < (int)(to * Rate); i++)
        {
            power += (left[i] * left[i] + right[i] * right[i]) / 2;
            peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
            middle += Math.Pow(left[i] + right[i], 2);
            sides += Math.Pow(left[i] - right[i], 2);
        }
        Console.WriteLine($"{name,-16} RMS {10 * Math.Log10(power / ((to - from) * Rate)),6:0.0} dB  peak {20 * Math.Log10(peak),5:0.0} dB  width {Math.Sqrt(sides / middle):0.00}");
    }
}

static void WriteWav(string file, double[] left, double[] right)
{
    using var writer = new BinaryWriter(File.Create(file));
    var bytes = left.Length * 4;
    writer.Write("RIFF"u8); writer.Write(36 + bytes); writer.Write("WAVEfmt "u8);
    writer.Write(16); writer.Write((short)1); writer.Write((short)2); writer.Write(Rate); writer.Write(Rate * 4); writer.Write((short)4); writer.Write((short)16);
    writer.Write("data"u8); writer.Write(bytes);
    // Faded over the last two seconds
    for (var i = 0; i < left.Length; i++)
    {
        var fade = Math.Min(1, (left.Length - i) / (2.0 * Rate));
        writer.Write((short)(left[i] * fade * 32767));
        writer.Write((short)(right[i] * fade * 32767));
    }
}

// ---------------------------------------------------------------------------------------------

/// <summary>Notes for one chip, by beat and MIDI key, made into an IMF song</summary>
sealed class Part
{
    private readonly List<(int Channel, double Beat, double Length, double Key, int Velocity, OplInstrument Voice, double DropFrom)> _notes = [];

    public int Count => _notes.Count;

    public void Note(int channel, double beat, double length, double key, int velocity, OplInstrument voice, double dropFrom = 0)
        => _notes.Add((channel, beat, length, key, Math.Clamp(velocity, 1, 127), voice, dropFrom));

    public void Drum(int channel, double beat, string name, int velocity)
    {
        var (voice, key, length, dropFrom) = Voices.Drums[name];
        Note(channel, beat, length, key, velocity, voice, dropFrom);
    }

    /// <summary>"D5:3 R:1 A4:2": notes and rests, each with its length in eighths</summary>
    public void Melody(int channel, double beat, string notes, OplInstrument voice, int velocity, int transpose = 0)
    {
        foreach (var note in notes.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = note.IndexOf(':');
            var length = int.Parse(note[(colon + 1)..]) * 0.5;
            if (note[0] != 'R')
                Note(channel, beat, length - 0.05, Key(note[..colon]) + transpose, velocity, voice);
            beat += length;
        }

        static int Key(string name)
        {
            var step = "C D EF G A B".IndexOf(name[0]);
            var at = 1;
            if (name[at] == '#') { step++; at++; }
            else if (name[at] == 'b') { step--; at++; }
            return (int.Parse(name[at..]) + 1) * 12 + step;
        }
    }

    public void Clear(int channel, double from, double to) => _notes.RemoveAll(note => note.Channel == channel && note.Beat >= from && note.Beat < to);

    public ImfSong ToSong(int length)
    {
        const int beatTicks = 350;
        var song = new ImfSong { Length = length };
        song.Writes.AddRange([new ImfWrite(0, 0x00, 0), new ImfWrite(0, 0xBD, 0), new ImfWrite(0, 0x08, 0)]);
        foreach (var channel in _notes.GroupBy(note => note.Channel).OrderBy(group => group.Key))
        {
            song.Writes.Add(new ImfWrite(0, (byte)(0xB0 + channel.Key), 0));
            // Two notes on one tick: the later one written wins
            var notes = channel.GroupBy(note => (int)Math.Round(note.Beat * beatTicks)).OrderBy(group => group.Key)
                .Select(group => (Start: group.Key, Note: group.Last())).ToList();
            int? on = null;
            for (var i = 0; i < notes.Count; i++)
            {
                var (start, note) = notes[i];
                var end = start + Math.Max(8, (int)Math.Round(note.Length * beatTicks));
                // Off a few ticks before the next, so it's struck again
                if (i + 1 < notes.Count)
                    end = Math.Min(end, notes[i + 1].Start - 4);
                end = Math.Min(end, length);
                var voice = song.InstrumentIndex(note.Voice);
                if (on != voice)
                    song.PatchChanges.Add(new ImfPatchChange(on == null ? 0 : start, channel.Key, voice));
                on = voice;

                var pitch = OplPitch.FromMidiNote(note.DropFrom > 0 ? note.DropFrom : note.Key)!.Value;
                song.Notes.Add(new ImfNote(channel.Key, start, end - start, pitch.FNumber, pitch.Block, MidiImport.Volume(note.Voice, note.Velocity, 127, 127)));
                if (note.DropFrom > 0)
                    for (var t = 3; t < Math.Min(end - start, 60); t += 3)
                        Bend(start + t, note.Key + (note.DropFrom - note.Key) * Math.Exp(-t / 9.0));
                // A long note on a lead gets a vibrato once it's settled
                else if (Voices.Sings(note.Voice) && end - start > beatTicks)
                    for (var t = beatTicks * 3 / 5; t < end - start; t += 20)
                        Bend(start + t, note.Key + 0.16 * Math.Sin(2 * Math.PI * 5.5 * (t - beatTicks * 3 / 5) / ImfSong.TicksPerSecond));

                void Bend(int tick, double key)
                {
                    var to = OplPitch.FromMidiNote(key)!.Value;
                    song.PitchChanges.Add(new ImfPitchChange(tick, channel.Key, to.FNumber, to.Block));
                }
            }
        }
        song.PatchChanges.Sort((a, b) => a.Tick != b.Tick ? a.Tick.CompareTo(b.Tick) : a.Channel.CompareTo(b.Channel));
        return song;
    }
}

/// <summary>The instruments, made for this song</summary>
static class Voices
{
    private static OplInstrument Voice(byte m20, byte m40, byte m60, byte m80, byte mE0, byte c20, byte c40, byte c60, byte c80, byte cE0, byte c0)
        => new(new OplOperator(m20, m40, m60, m80, mE0), new OplOperator(c20, c40, c60, c80, cE0), c0);

    public static readonly OplInstrument PlainBass = Voice(0x01, 0x1C, 0xF5, 0x48, 0, 0x01, 0x00, 0xF5, 0x58, 0, 0x08);
    public static readonly OplInstrument Bass = Voice(0x21, 0x13, 0xF3, 0x37, 0, 0x21, 0x00, 0xF3, 0x28, 0, 0x0C);
    public static readonly OplInstrument Guitar = Voice(0x22, 0x0F, 0xF1, 0x17, 1, 0x21, 0x00, 0xF2, 0x18, 1, 0x0E);
    public static readonly OplInstrument Reed = Voice(0x22, 0x22, 0xA1, 0x16, 0, 0x21, 0x00, 0xA1, 0x17, 1, 0x0A);
    public static readonly OplInstrument Lead = Voice(0x21, 0x15, 0xF2, 0x15, 0, 0x21, 0x00, 0xE1, 0x16, 0, 0x0E);
    public static readonly OplInstrument LeadSoft = Voice(0x22, 0x1E, 0xE2, 0x15, 0, 0x61, 0x00, 0xC1, 0x16, 0, 0x08);
    public static readonly OplInstrument Strings = Voice(0x61, 0x1C, 0x71, 0x13, 0, 0x61, 0x00, 0x72, 0x14, 0, 0x0E);
    public static readonly OplInstrument Brass = Voice(0x21, 0x17, 0xA2, 0x26, 0, 0x21, 0x00, 0xB1, 0x17, 0, 0x0E);
    public static readonly OplInstrument Pad = Voice(0x61, 0x24, 0x52, 0x12, 0, 0x61, 0x00, 0x51, 0x13, 0, 0x06);
    public static readonly OplInstrument Pluck = Voice(0x02, 0x1C, 0xF5, 0x56, 0, 0x01, 0x00, 0xF5, 0x46, 0, 0x06);
    public static readonly OplInstrument MusicBox = Voice(0x07, 0x22, 0xF4, 0x45, 0, 0x01, 0x00, 0xF3, 0x34, 0, 0x02);

    public static bool Sings(OplInstrument voice) => voice == Lead || voice == Strings || voice == Reed;

    private static readonly OplInstrument Drum = Voice(0x00, 0x0B, 0xF8, 0xA8, 0, 0x00, 0x00, 0xF6, 0x87, 0, 0x08);
    private static readonly OplInstrument Skin = Voice(0x01, 0x0E, 0xF7, 0x86, 0, 0x00, 0x00, 0xF5, 0x85, 0, 0x04);
    private static readonly OplInstrument Metal = Voice(0x0E, 0x00, 0xF4, 0xF3, 0, 0x0F, 0x00, 0xF3, 0xF3, 0, 0x0E);

    /// <summary>The drums: voice, key, length in beats, and the key they fall from (0: none)</summary>
    public static readonly Dictionary<string, (OplInstrument Voice, int Key, double Length, double DropFrom)> Drums = new()
    {
        ["kick"] = (Drum, 38, 0.22, 64),
        ["snare"] = (Voice(0x0C, 0x00, 0xF8, 0xB6, 0, 0x00, 0x00, 0xF7, 0x96, 0, 0x0E), 60, 0.22, 0),
        ["hat"] = (Voice(0x0F, 0x00, 0xFA, 0xFA, 0, 0x0E, 0x00, 0xFA, 0xFA, 0, 0x0E), 84, 0.12, 0),
        ["hat-open"] = (Voice(0x0F, 0x00, 0xF7, 0xF5, 0, 0x0E, 0x00, 0xF7, 0xF5, 0, 0x0E), 84, 0.3, 0),
        ["crash"] = (Metal, 80, 3.5, 0),
        ["ride"] = (Voice(0x0E, 0x08, 0xF6, 0xF5, 0, 0x0F, 0x00, 0xF5, 0xF5, 0, 0x0C), 86, 1.2, 0),
        ["tom-low"] = (Skin, 41, 0.4, 53),
        ["tom-mid"] = (Skin, 46, 0.35, 58),
        ["tom-high"] = (Skin, 51, 0.3, 63),
        ["block"] = (Voice(0x05, 0x10, 0xFA, 0xF8, 0, 0x01, 0x00, 0xFA, 0xF8, 0, 0x04), 76, 0.12, 0),
    };
}
