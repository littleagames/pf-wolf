using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using PFWolf.Loaders;

namespace PFWolf.Tests;

/// <summary>
/// Runs the game built beside the tests on its own, headless (SDL's dummy drivers), in a work
/// folder holding a release's data files and a fresh pfwolf.pk3 zipped from pfwolf-pk3/. For the
/// tests that play the real games (Category GameData).
/// </summary>
internal static class HeadlessGame
{
    /// <summary>
    /// Copies the release's data files (as gamepack-info names them) and a fresh pfwolf.pk3 into
    /// the work folder, from the first folder that has them all (PFWOLF_GAMEDATA, else the game's
    /// own x64 build folder); ignores the test when none does. Failing that, another release's
    /// files under the same names (blake's v3.0 files, else blake-v1's or blake-v2's), which
    /// the game, started by pack, then plays. Returns that folder.
    /// </summary>
    public static string PrepareFolder(string workFolder, string release)
    {
        var info = PfWolfPk3Loader.ReadGamePackInfo(new DirectoryAssetSource(TestPaths.Pk3SourceFolder()))
            ?? throw new InvalidOperationException("pfwolf-pk3 has no gamepack-info");
        List<PFWolf.Assets.FileReference> FilesOf(string id) => (info.GetGamePack(id).FilePack?.AllFiles ?? [])
            .SelectMany(loader => new[] { loader.Files.Header, loader.Files.Data, loader.Files.Dict })
            .Where(file => !string.IsNullOrWhiteSpace(file?.File))
            .Select(file => file!)
            .ToList();
        var releases = new[] { release }
            .Concat(info.GamePacks.Keys.Where(other => !other.Equals(release, StringComparison.OrdinalIgnoreCase)
                                                       && info.GetGamePack(other).FilePack?.StrictMd5 == true
                                                       && info.HasSameDataFileNames(release, other)));

        foreach (var files in releases.Select(FilesOf))
            foreach (var folder in DataFolderCandidates())
            {
                // (VSWAP.WL6 for vswap.wl6 where the file system cares, copied in under its own name)
                string InFolder(PFWolf.Assets.FileReference file) => CaseInsensitiveFile.Find(Path.Combine(folder, file.File!));
                if (!files.All(file => File.Exists(InFolder(file)) && Md5Matches(InFolder(file), file.Md5)))
                    continue;

                foreach (var file in files)
                    File.Copy(InFolder(file), Path.Combine(workFolder, Path.GetFileName(InFolder(file))));
                ZipFile.CreateFromDirectory(TestPaths.Pk3SourceFolder(), Path.Combine(workFolder, "pfwolf.pk3"));
                return folder;
            }

        Assert.Ignore($"{release}'s data files ({string.Join(", ", FilesOf(release).Select(f => f.File))}) aren't in "
            + $"{string.Join(" or ", DataFolderCandidates())}; set PFWOLF_GAMEDATA to a folder that has them");
        return "";
    }

    private static IEnumerable<string> DataFolderCandidates()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("PFWOLF_GAMEDATA");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
            yield return fromEnvironment;

        var gameBin = Path.Combine(TestPaths.RepoRoot(), "PFWolf", "bin", "x64");
        foreach (var configuration in new[] { "Debug", "Release" })
            yield return Path.Combine(gameBin, configuration, "net10.0");
    }

    private static bool Md5Matches(string path, string? md5)
    {
        if (string.IsNullOrWhiteSpace(md5))
            return true;
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(MD5.HashData(stream)).Equals(md5.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Every run's --seed: the same random numbers and a tic a frame, so a test comes out the same
    /// each time and however busy the machine is. PFWOLF_TEST_SEED (0-255) sets another, to find the
    /// tests that only pass by the luck of this one.
    /// </summary>
    public static string Seed { get; } = Environment.GetEnvironmentVariable("PFWOLF_TEST_SEED") is { Length: > 0 } seed ? seed : "0";

    /// <summary>
    /// The game run on <paramref name="commands"/> in the work folder, its settings, saves and
    /// demos kept there (so the player's own aren't touched or used), with the mods given
    /// </summary>
    public static (int ExitCode, List<string> Output) Run(string workFolder, string gamePack, string commands,
        TimeSpan timeout, params string[] mods)
        => Run(workFolder, gamePack, commands, timeout, [], mods);

    /// <summary>The same, with more of the game's command line (--warp MAP09, say) before the mods</summary>
    public static (int ExitCode, List<string> Output) Run(string workFolder, string gamePack, string commands,
        TimeSpan timeout, IReadOnlyList<string> extraArgs, params string[] mods)
    {
        var exe = TestPaths.GameExe();
        Assert.That(File.Exists(exe), Is.True, $"{exe} wasn't built beside the tests");

        var start = new ProcessStartInfo(exe)
        {
            WorkingDirectory = workFolder,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        var args = new List<string>
        {
            "--nowait", "--game", gamePack,
            "--configdir", Path.Combine(workFolder, "config"),
            "--savedir", Path.Combine(workFolder, "saves"),
            "--demodir", Path.Combine(workFolder, "demos"),
            "--exec", commands,
            "--seed", Seed,
        };
        args.AddRange(extraArgs);
        foreach (var mod in mods)
            args.AddRange(["--file", mod]);
        foreach (var arg in args)
            start.ArgumentList.Add(arg);
        start.Environment["SDL_VIDEODRIVER"] = "dummy";
        start.Environment["SDL_AUDIODRIVER"] = "dummy";
        start.Environment["ALSOFT_DRIVERS"] = "null";      // OpenAL plays to nothing, sound card or not

        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            var last = (stdout.Result + stderr.Result).Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries).TakeLast(20);
            Assert.Fail($"The game didn't finish within {timeout.TotalMinutes} minutes. Its last output:{Environment.NewLine}{string.Join(Environment.NewLine, last)}");
        }

        var output = (stdout.Result + stderr.Result)
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .ToList();
        return (process.ExitCode, output);
    }

    /// <summary>One step of a scripted demo: these buttons, turn and forward move, for so many tics</summary>
    public readonly record struct DemoStep(byte Buttons, sbyte Turn, sbyte Forward, int Tics);

    public const byte Attack = 1, Use = 8;

    /// <summary>id's demo format: the map, the length, then each tic's buttons, turn and forward move</summary>
    public static byte[] ScriptedDemo(byte map, params DemoStep[] steps)
    {
        var data = new List<byte> { map, 0, 0, 0 };
        foreach (var step in steps)
            for (var i = 0; i < step.Tics; i++)
                data.AddRange([step.Buttons, unchecked((byte)step.Turn), unchecked((byte)step.Forward)]);

        var bytes = data.ToArray();
        BitConverter.GetBytes((short)bytes.Length).CopyTo(bytes, 1);
        return bytes;
    }
}
