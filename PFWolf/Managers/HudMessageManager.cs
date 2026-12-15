using PFWolf.Assets;
using PFWolf.Configuration;
using PFWolf.Extensions;

namespace PFWolf.Managers;

/// <summary>Where in the 3D view a stack of messages sits</summary>
internal enum HudAnchor : byte
{
    TopLeft, Top, TopRight,
    Left, Center, Right,
    BottomLeft, Bottom, BottomRight,

    /// <summary>In the status bar's info area (statusbar.yaml info-area), not over the view</summary>
    Status,
}

/// <summary>A message style from hud-messages.yaml, with everything its parents give it filled in</summary>
internal sealed record HudMessageStyle(string Name, HudAnchor Anchor, int X, int Y, int Margin,
    string Font, string Color, int Duration, int MaxLines, int Priority = 0)
{
    /// <summary>Where messages in this style stack up: styles that share it share a stack</summary>
    public HudMessagePosition Position => new(Anchor, X, Y, Margin);
}

internal readonly record struct HudMessagePosition(HudAnchor Anchor, int X, int Y, int Margin);

/// <summary>What a message is about, which picks its default style (game-info hud-messages)</summary>
internal enum HudMessageKind : byte
{
    /// <summary>The `msg` command's: shown even with messages off, in Default</summary>
    Other,
    Pickup,
    Lock,
    Obituary,
}

internal sealed class HudMessage(string text, HudMessageStyle style, string? key = null)
{
    public string Text { get; set; } = text;
    public HudMessageStyle Style { get; } = style;
    public int TicsLeft { get; set; } = style.Duration;

    /// <summary>A message kept up to date in its place (ShowKeyed: a countdown), or null</summary>
    public string? Key { get; } = key;

    /// <summary>What it's about, for EndFrom (the attack info's attacker class), or null</summary>
    public string? Source { get; init; }
}

/// <summary>
/// The messages shown over the 3D view (item pickups, locked doors, what killed the player),
/// each in a style from the game pack's hud-messages.yaml. Messages whose styles share a
/// position stack up there, oldest at the top, and each goes when its time runs out. They're
/// drawn by GameHost.DrawHudMessages and aren't kept in saved games.
///
/// Each message is for someone. With others playing, every machine runs the same game, so
/// each one comes to every message, and shows only those for its own player (session.LocalPlayer):
/// Show and ShowKeyed's are the acting player's (the one whose think, pickup or use it came from;
/// outside those, the local player, so a message from the world itself reaches everyone),
/// ShowTo's one player's, ShowToPlayers' those it picks (a team), and ShowToAll's everyone's.
/// </summary>
internal class HudMessageManager
{
    internal const string DefaultStyleName = "Default";

    /// <summary>What Default is when hud-messages.yaml doesn't say</summary>
    private static readonly HudMessageStyle BuiltInDefault =
        new(DefaultStyleName, HudAnchor.TopLeft, 0, 0, 2, "SmallFont", "White", 210, 4);

    /// <param name="session">Who's playing, for whom each message is; without one (a test) every message is shown</param>
    public HudMessageManager(Lazy<AssetManager> assetManager, Lazy<ConsoleManager> consoleManager, GameSettings? settings = null,
        Gameplay.GameSession? session = null)
    {
        this.assetManager = assetManager;
        this.consoleManager = consoleManager;
        this.session = session;
        options = settings?.Options ?? new GameOptions();
    }

    private readonly Lazy<AssetManager> assetManager;
    private readonly Lazy<ConsoleManager> consoleManager;
    private readonly Gameplay.GameSession? session;
    private readonly GameOptions options;
    private readonly List<HudMessage> messages = [];
    private readonly Dictionary<string, HudMessageStyle> styles = new(StringComparer.OrdinalIgnoreCase);
    private HudMessageStylesAsset? definitions;
    private bool definitionsRead;

    /// <summary>
    /// Whether pickups, locked doors and obituaries show messages: the player's choice (the
    /// `msg_enabled` setting, saved in the config) or, until they make one, the game pack's
    /// (game-info setting-defaults messages, or hud-messages enabled)
    /// </summary>
    internal bool Enabled => options.Messages;

    /// <summary>The player's `msg_enabled` choice; null for the game pack's default</summary>
    internal bool? EnabledSetting
    {
        get => options.Choice(GameOption.Messages);
        set => options.SetChoice(GameOption.Messages, value);
    }

    private HudMessagesInfo? GameInfo =>
        gameInfo ??= assetManager.Value.FindInGamePack<GameInfoAsset>("game-info")?.HudMessages;
    private HudMessagesInfo? gameInfo;

    /// <summary>The style a kind of message is shown in when nothing more particular gives one</summary>
    internal string KindStyle(HudMessageKind kind) => kind switch
    {
        HudMessageKind.Pickup => GameInfo?.PickupStyle ?? DefaultStyleName,
        HudMessageKind.Lock => GameInfo?.LockStyle ?? DefaultStyleName,
        HudMessageKind.Obituary => GameInfo?.ObituaryStyle ?? DefaultStyleName,
        _ => DefaultStyleName,
    };

    /// <summary>The messages up now, oldest first</summary>
    internal IReadOnlyList<HudMessage> Messages => messages;

    /// <summary>The styles hud-messages.yaml defines, and Default</summary>
    internal IEnumerable<string> StyleNames =>
        (Definitions?.Styles.Keys ?? Enumerable.Empty<string>()).Append(DefaultStyleName).Distinct(StringComparer.OrdinalIgnoreCase);

    internal bool StyleExists(string name) =>
        name.Equals(DefaultStyleName, StringComparison.OrdinalIgnoreCase) || Definitions?.Styles.ContainsKey(name) == true;

    /// <summary>Whether the acting player is this machine's, so a message for them is shown here</summary>
    private bool ActingIsLocal => session?.ActingIsLocal ?? true;

    /// <summary>Whether a message for those <paramref name="isFor"/> picks is shown here: for this machine's player</summary>
    private bool ForLocal(Predicate<Entities.PlayerState> isFor) => session == null || isFor(session.LocalPlayer);

    /// <summary>
    /// Shows <paramref name="text"/> (a $NAME language key or the text itself) to the acting
    /// player, in the named style, or the one for its <paramref name="kind"/>. Nothing is shown
    /// while messages are off, except the `msg` command's (<see cref="HudMessageKind.Other"/>).
    /// ZDoom-style placeholders in it, such as %k, are filled in from <paramref name="placeholders"/>
    /// (%% is a percent sign). The same text already up at that position is brought back to the
    /// bottom of its stack with its time restarted instead of shown twice. It's printed to the
    /// console too, which keeps a history of them. A <paramref name="source"/> says what it's
    /// about, so EndFrom can take it down early.
    /// </summary>
    internal void Show(HudMessageKind kind, string? text, string? styleName = null,
        IReadOnlyDictionary<char, string>? placeholders = null, string? source = null)
    {
        if (ActingIsLocal)
            Put(kind, text, styleName, placeholders, source);
    }

    /// <summary>
    /// Takes down, on the next tick, the messages shown about <paramref name="source"/> (Blake
    /// Stone's KillActor: an attacker's class killed ends its "ATTACKING:" message, MsgTicsRemain = 1)
    /// </summary>
    internal void EndFrom(string source)
    {
        foreach (var message in messages)
            if (message.Source != null && message.Source.Equals(source, StringComparison.OrdinalIgnoreCase))
                message.TicsLeft = Math.Min(message.TicsLeft, 1);
    }

    /// <summary>Shows a message (as Show does) to <paramref name="player"/>, whoever's acting</summary>
    internal void ShowTo(Entities.PlayerState player, HudMessageKind kind, string? text, string? styleName = null,
        IReadOnlyDictionary<char, string>? placeholders = null) =>
        ShowToPlayers(p => ReferenceEquals(p, player), kind, text, styleName, placeholders);

    /// <summary>Shows a message (as Show does) to each player <paramref name="isFor"/> picks (a team), whoever's acting</summary>
    internal void ShowToPlayers(Predicate<Entities.PlayerState> isFor, HudMessageKind kind, string? text,
        string? styleName = null, IReadOnlyDictionary<char, string>? placeholders = null)
    {
        if (ForLocal(isFor))
            Put(kind, text, styleName, placeholders);
    }

    /// <summary>Shows a message (as Show does) to every player, whoever's acting</summary>
    internal void ShowToAll(HudMessageKind kind, string? text, string? styleName = null,
        IReadOnlyDictionary<char, string>? placeholders = null) =>
        Put(kind, text, styleName, placeholders);

    private void Put(HudMessageKind kind, string? text, string? styleName, IReadOnlyDictionary<char, string>? placeholders,
        string? source = null)
    {
        if (kind != HudMessageKind.Other && !Enabled)
            return;

        text = text == null ? null : FillPlaceholders(Localize(text), placeholders).Trim();
        if (string.IsNullOrEmpty(text))
            return;

        var style = FindStyle(string.IsNullOrWhiteSpace(styleName) ? KindStyle(kind) : styleName);

        // A message of higher priority up there keeps its place (as Blake Stone's DisplayInfoMsg)
        if (messages.Any(m => m.Style.Position == style.Position && m.Style.Priority > style.Priority))
            return;

        bool alreadyUp =messages.RemoveAll(m => m.Style.Position == style.Position && m.Text == text && m.Key == null) > 0;
        messages.Add(new HudMessage(text, style) { Source = source });

        var stack = messages.Where(m => m.Style.Position == style.Position).ToList();
        for (int i = 0; i < stack.Count - Math.Max(style.MaxLines, 1); i++)
            messages.Remove(stack[i]);

        // An info area script (Blake Stone's attack info, again with every hit) goes there as its
        // words alone, and not again while it's still up
        if (!Ui.TextPresenter.IsInfoScript(text))
            consoleManager.Value.Print(text);
        else if (!alreadyUp)
            consoleManager.Value.Print(Ui.TextPresenter.InfoScriptText(text));
    }

    /// <summary>
    /// Shows <paramref name="text"/> to the acting player as the message with this
    /// <paramref name="key"/>: a new one joins its stack as Show's do, and one already up has its
    /// text and time renewed where it is (a countdown: power-ups' timers, a script's clock). It's
    /// shown with messages off too, and not printed to the console. Null or empty text takes it down.
    /// </summary>
    internal void ShowKeyed(string key, string? text, string? styleName = null)
    {
        if (ActingIsLocal)
            PutKeyed(key, text, styleName);
    }

    private void PutKeyed(string key, string? text, string? styleName)
    {
        text =string.IsNullOrEmpty(text) ? null : Localize(text).Trim();
        var current = messages.FirstOrDefault(m => m.Key == key);
        if (string.IsNullOrEmpty(text))
        {
            if (current != null)
                messages.Remove(current);
            return;
        }

        var style = FindStyle(styleName);
        if (current != null && current.Style == style)
        {
            current.Text = text;
            current.TicsLeft = style.Duration;
            return;
        }
        if (current != null)
            messages.Remove(current);
        messages.Add(new HudMessage(text, style, key));

        var stack = messages.Where(m => m.Style.Position == style.Position).ToList();
        for (int i = 0; i < stack.Count - Math.Max(style.MaxLines, 1); i++)
            messages.Remove(stack[i]);
    }

    /// <summary>The text for a $NAME language key; anything else as it is</summary>
    internal string Localize(string text) => text.ToLanguageText(assetManager.Value.GetText("en-us"));

    /// <summary>
    /// <paramref name="text"/> with each %x that has a value in <paramref name="placeholders"/>
    /// replaced by it and %% by a percent sign; any other % is left as it is
    /// </summary>
    internal static string FillPlaceholders(string text, IReadOnlyDictionary<char, string>? placeholders)
    {
        if (!text.Contains('%'))
            return text;

        var result = new System.Text.StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '%' && i + 1 < text.Length)
            {
                char code = text[i + 1];
                if (code == '%')
                {
                    result.Append('%');
                    i++;
                    continue;
                }
                if (placeholders != null && placeholders.TryGetValue(code, out var value))
                {
                    result.Append(value);
                    i++;
                    continue;
                }
            }
            result.Append(text[i]);
        }
        return result.ToString();
    }

    /// <summary>Counts down each message's time, and takes away the ones that have run out</summary>
    internal void Tick(int tics)
    {
        foreach (var message in messages)
            message.TicsLeft -= tics;
        messages.RemoveAll(m => m.TicsLeft <= 0);
    }

    /// <summary>Takes all the messages down, but any about <paramref name="keepSource"/></summary>
    internal void Clear(string? keepSource = null) =>
        messages.RemoveAll(m => keepSource == null || !keepSource.Equals(m.Source, StringComparison.OrdinalIgnoreCase));

    /// <summary>Takes the messages about <paramref name="source"/> down at once (EndFrom waits for the next tick)</summary>
    internal void TakeDown(string source) =>
        messages.RemoveAll(m => source.Equals(m.Source, StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether a message is up where the Default style's go</summary>
    internal bool IsUpAtDefault => messages.Any(m => m.Style.Position == FindStyle(null).Position);

    /// <summary>The named style, or Default for no name or one hud-messages.yaml doesn't have</summary>
    internal HudMessageStyle FindStyle(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            name = DefaultStyleName;

        if (styles.TryGetValue(name, out var style))
            return style;

        if (!StyleExists(name))
        {
            Console.WriteLine($"No message style '{name}' in hud-messages.yaml; using {DefaultStyleName}");
            style = FindStyle(DefaultStyleName);
        }
        else
            style = Build(name, []);

        styles[name] = style;
        return style;
    }

    /// <summary>
    /// A style with its parents' settings under its own; <paramref name="seen"/> stops a style
    /// that's its own ancestor going round forever
    /// </summary>
    private HudMessageStyle Build(string name, HashSet<string> seen)
    {
        HudMessageStyleDefinition? definition = null;
        Definitions?.Styles.TryGetValue(name, out definition);

        bool isDefault = name.Equals(DefaultStyleName, StringComparison.OrdinalIgnoreCase);
        var parentName = definition?.Parent;
        if (string.IsNullOrWhiteSpace(parentName) && !isDefault)
            parentName = DefaultStyleName;

        HudMessageStyle parent = BuiltInDefault;
        if (!string.IsNullOrWhiteSpace(parentName))
        {
            seen.Add(name);
            if (seen.Contains(parentName))
                Console.WriteLine($"Message style '{name}' has itself as a parent (through '{parentName}')");
            else if (!StyleExists(parentName))
                Console.WriteLine($"Message style '{name}': no parent style '{parentName}'");
            else
                parent = Build(parentName, seen);
        }

        if (definition == null)
            return parent with { Name = name };

        return new HudMessageStyle(
            name,
            ParseAnchor(name, definition.Anchor) ?? parent.Anchor,
            definition.X ?? parent.X,
            definition.Y ?? parent.Y,
            Math.Max(definition.Margin ?? parent.Margin, 0),
            string.IsNullOrWhiteSpace(definition.Font) ? parent.Font : definition.Font,
            string.IsNullOrWhiteSpace(definition.Color) ? parent.Color : definition.Color,
            Math.Max(definition.Duration ?? parent.Duration, 1),
            Math.Max(definition.MaxLines ?? parent.MaxLines, 1),
            definition.Priority ?? parent.Priority);
    }

    private static HudAnchor? ParseAnchor(string styleName, string? anchor)
    {
        if (string.IsNullOrWhiteSpace(anchor))
            return null;
        if (anchor.Equals("Middle", StringComparison.OrdinalIgnoreCase))
            return HudAnchor.Center;
        if (Enum.TryParse<HudAnchor>(anchor, ignoreCase: true, out var value) && Enum.IsDefined(value))
            return value;

        Console.WriteLine($"Message style '{styleName}' has an unknown anchor '{anchor}' ({string.Join(", ", Enum.GetNames<HudAnchor>())})");
        return null;
    }

    private HudMessageStylesAsset? Definitions
    {
        get
        {
            if (!definitionsRead)
            {
                definitionsRead = true;
                if (assetManager.Value.Exists<HudMessageStylesAsset>($"{assetManager.Value.GamePackId}/hud-messages"))
                    definitions = assetManager.Value.FindInGamePack<HudMessageStylesAsset>("hud-messages");
            }
            return definitions;
        }
    }
}
