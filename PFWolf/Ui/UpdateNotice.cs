using PFWolf.Extensions;
using PFWolf.Menus;
using PFWolf.Updates;

namespace PFWolf.Ui;

/// <summary>
/// The main menu's line saying a newer PFWolf is out (menudefs/main-menu's update label), and
/// Tab or X opening its page. Looked for in the background as the game starts (UpdateCheck), and
/// only shown from the title, never over a game being played. Options, About PFWolf switches it
/// off. A stand-alone game never looks: it's its maker's to say when there's a new one. Nor does
/// a scripted run (--nowait, or no window).
/// </summary>
internal sealed class UpdateNotice(UpdateCheck check, GameEngineManager engine, AssetManager assets, GraphicManager graphics,
    GameSession session, Action<string> openPage)
{
    /// <summary>The menudef's Label the notice is drawn as: left out while there's nothing to say</summary>
    internal const string LabelId = "update";

    /// <summary>Where the label's text has the new version</summary>
    internal const string VersionPlaceholder = "{version}";

    private bool? enabled;
    private Task<Release?>? looking;

    /// <summary>Whether the running game is PFWolf's to give notices in</summary>
    internal bool Applies => !assets.BasePackIds.Contains("standalone", StringComparer.OrdinalIgnoreCase);

    /// <summary>The player's setting, kept for every game; switching it on looks now</summary>
    internal bool Enabled
    {
        get => enabled ??= check.GameChecks;
        set
        {
            enabled = value;
            check.GameChecks = value;
            Start();
        }
    }

    /// <summary>Looks for a newer version in the background, unless it's off or was already</summary>
    internal void Start()
    {
        if (looking == null && !engine.GameParams.NoWait && !VideoManager.Headless && Applies && Enabled)
            looking = Task.Run(() => check.FindNewer(UpdateCheck.VersionOf(typeof(UpdateNotice).Assembly)));
    }

    /// <summary>The newer release to mention now, or null</summary>
    internal Release? Showing => !session.InGame && Enabled && looking is { IsCompletedSuccessfully: true } ? looking.Result : null;

    /// <summary>Draws the notice, when there's one and the main menu has a place for it</summary>
    internal void Draw()
    {
        if (Showing?.Version is not { } version
            || assets.GetMenu("main-menu")?.Components.OfType<Label>().FirstOrDefault(label => label.Id == LabelId) is not { } label)
            return;
        var text = Text(label.Text.ToLanguageText(assets.GetText("en-us")), version);
        graphics.Menus.DrawLabel(label with { Text = text }, same => same);
    }

    /// <summary>The label's text with the version in it, in capitals when the rest is (Blake Stone's)</summary>
    internal static string Text(string text, ReleaseVersion version)
    {
        var words = text.Replace(VersionPlaceholder, "");
        var name = version.ToString();
        return text.Replace(VersionPlaceholder, words == words.ToUpperInvariant() ? name.ToUpperInvariant() : name);
    }

    /// <summary>Opens the new version's page in the player's browser</summary>
    internal void Open()
    {
        if (Showing is { } release)
            openPage(release.PageUrl);
    }
}
