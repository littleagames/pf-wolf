using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace PFWolf.Updates;

/// <summary>A published release</summary>
/// <param name="Tag">Its git tag ("v0.9.5-beta")</param>
/// <param name="PageUrl">Its page, with its notes and downloads</param>
/// <param name="Downloads">Its files' addresses</param>
public sealed record Release(string Tag, string PageUrl, List<string> Downloads)
{
    /// <summary>Null when the tag isn't a version</summary>
    public ReleaseVersion? Version => ReleaseVersion.Parse(Tag);

    /// <summary>
    /// The address of this system's download, or its page when there isn't one (or there are two
    /// to choose from: Linux's tarball and AppImage)
    /// </summary>
    public string DownloadUrl(string platform)
        => Downloads.FirstOrDefault(url => url.EndsWith($"-{platform}.zip", StringComparison.OrdinalIgnoreCase)) ?? PageUrl;
}

/// <summary>
/// Looks for a newer PFWolf on GitHub, for the game's main menu and the editor to mention: it only
/// says so, and never downloads or changes anything. GitHub is asked at most once a day, by
/// whichever program starts first, for the public list of releases; nothing about the player or
/// their mods is sent. Offline, or with no answer, nothing is said.
/// </summary>
/// <param name="fetch">Gets the list of releases (JSON), for the tests; GitHub's by default</param>
public sealed class UpdateCheck(string statePath, Func<CancellationToken, Task<string>>? fetch = null, Func<DateTimeOffset>? now = null)
{
    // Not releases/latest, which leaves pre-releases out (every one before 1.0 is one)
    private const string ReleasesUrl = "https://api.github.com/repos/littleagames/pf-wolf/releases?per_page=20";

    /// <summary>What every address opened from the answer has to start with</summary>
    private const string TrustedUrl = "https://github.com/littleagames/pf-wolf/";

    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly Func<CancellationToken, Task<string>> _fetch = fetch ?? FetchFromGitHub;
    private readonly Func<DateTimeOffset> _now = now ?? (() => DateTimeOffset.UtcNow);

    /// <summary>The one both programs share: updates.json in the PFWolf settings folder</summary>
    public static UpdateCheck Default { get; } = new(Path.Combine(Loaders.UserSettingsFolder.Path, "updates.json"));

    /// <summary>What updates.json holds</summary>
    private sealed record State
    {
        /// <summary>Whether the game looks (Options, About PFWolf); the editor's own is in editor.json</summary>
        public bool GameChecks { get; init; } = true;

        /// <summary>When GitHub last answered</summary>
        public DateTimeOffset LastCheck { get; init; }

        public List<Release> Releases { get; init; } = [];
    }

    /// <summary>Whether the game looks for a newer version</summary>
    public bool GameChecks
    {
        get => Read().GameChecks;
        set => Write(Read() with { GameChecks = value });
    }

    /// <summary>
    /// The newest release after <paramref name="current"/>, or null when there's none or it can't
    /// be told. Never throws.
    /// </summary>
    /// <param name="force">Asks GitHub however lately it was asked (the editor's Check for updates now)</param>
    public async Task<Release?> FindNewer(ReleaseVersion? current, bool force = false)
        => (await Check(current, force).ConfigureAwait(false)).Newer;

    /// <summary>As FindNewer, with whether GitHub's list (today's, or just now with force) was there to go by</summary>
    public async Task<(Release? Newer, bool Answered)> Check(ReleaseVersion? current, bool force = false)
    {
        if (current == null)
            return (null, false);
        var state = Read();
        var age = _now() - state.LastCheck;
        bool fresh = age >= TimeSpan.Zero && age < Interval;     // (a clock set back asks again)
        if (force || !fresh)
        {
            fresh = false;
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var releases = ParseReleases(await _fetch(timeout.Token).ConfigureAwait(false));
                // Read again: the setting could have been switched while GitHub answered
                state = Read() with { LastCheck = _now(), Releases = releases };
                Write(state);
                fresh = true;
            }
            catch (Exception)
            {
                // Offline, or GitHub isn't answering: go by the last list, and ask again next time
            }
        }
        return (Newest(state.Releases, current), fresh);
    }

    /// <summary>
    /// The newest of the releases after <paramref name="current"/>, or null. One before the final
    /// release only counts for someone already running one.
    /// </summary>
    public static Release? Newest(IEnumerable<Release> releases, ReleaseVersion current)
        => releases
            .Where(release => release.Version is { } version && version.CompareTo(current) > 0
                              && (current.IsPreRelease || !version.IsPreRelease)
                              && IsTrusted(release.PageUrl))
            .MaxBy(release => release.Version);

    /// <summary>GitHub's list of releases; drafts, tags that aren't versions and addresses elsewhere are left out</summary>
    public static List<Release> ParseReleases(string json)
    {
        using var document = JsonDocument.Parse(json);
        var releases = new List<Release>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True)
                continue;
            var tag = item.GetProperty("tag_name").GetString() ?? "";
            var page = item.GetProperty("html_url").GetString() ?? "";
            if (ReleaseVersion.Parse(tag) == null || !IsTrusted(page))
                continue;
            var downloads = item.TryGetProperty("assets", out var assets)
                ? assets.EnumerateArray().Select(asset => asset.GetProperty("browser_download_url").GetString() ?? "").Where(IsTrusted).ToList()
                : [];
            releases.Add(new Release(tag, page, downloads));
        }
        return releases;
    }

    /// <summary>Whether an address is one of PFWolf's own pages: they're handed to the system to open</summary>
    private static bool IsTrusted(string? url) => url?.StartsWith(TrustedUrl, StringComparison.Ordinal) == true;

    /// <summary>This system as the downloads name it ("win-x64")</summary>
    public static string Platform
    {
        get
        {
            var system = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
            return $"{system}-{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}";
        }
    }

    /// <summary>
    /// The version a program was built as: the tag it was released from, which says when it's a
    /// beta (its project's ReleaseTag, set by the Package workflow), else its version number
    /// </summary>
    public static ReleaseVersion? VersionOf(Assembly program)
        => ReleaseVersion.Parse(program.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(data => data.Key == "ReleaseTag")?.Value)
           ?? (program.GetName().Version is { } version ? new ReleaseVersion(new Version(version.Major, version.Minor, Math.Max(version.Build, 0))) : null);

    private static async Task<string> FetchFromGitHub(CancellationToken cancel)
    {
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleasesUrl);
        request.Headers.UserAgent.ParseAdd("PFWolf");       // GitHub turns away a request without one
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, cancel).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
    }

    private State Read()
    {
        try
        {
            if (File.Exists(statePath))
                return JsonSerializer.Deserialize<State>(File.ReadAllText(statePath)) is { Releases: not null } state ? state : new();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // One that can't be read starts afresh
        }
        return new();
    }

    private void Write(State state)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(statePath)!);
            File.WriteAllText(statePath, JsonSerializer.Serialize(state, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not remembering only means asking again
        }
    }
}
