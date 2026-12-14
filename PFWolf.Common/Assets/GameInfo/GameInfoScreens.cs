namespace PFWolf.Assets;

/// <summary>What the pause key shows and stops (game-info pause)</summary>
public record PauseInfo
{
    /// <summary>A presenter script shown in presenter.yaml's message box in place of the "paused" picture</summary>
    public string? Message { get; init; }

    /// <summary>The presenter font (presenter.yaml fonts) the message is in; the message box's own when unset</summary>
    public int? Font { get; init; }

    /// <summary>The sound effects playing stop while paused, and go on after (not only the music)</summary>
    public bool Sounds { get; init; }
}

/// <summary>
/// A new game's quick instructions (bstone's ShowQuickInstructions): text shown over the first
/// level's view; with no key pressed in tics, then shown in its place until one is
/// </summary>
public record QuickInstructionsInfo
{
    /// <summary>The text (a texts/ or VGAGRAPH text, a presenter script) shown first</summary>
    public string? Text { get; init; }

    /// <summary>The text shown, and waiting for a key, when none's pressed while the first is up (its "Press a key." one); none when unset</summary>
    public string? Then { get; init; }

    /// <summary>How long the first waits for a key, in tics (default 120)</summary>
    public int? Tics { get; init; }
}

/// <summary>
/// game-info's title-sequence: the screens from the signon to the menu (Ui/TitleScreens.cs): the
/// intro once, then the loop round and round until a key goes to the menu (Tab held as it does
/// records a demo instead), and the quit screens after quitting from the menu. A child pack or
/// mod that gives one of the lists replaces that whole list, as lists always are; the others are kept.
/// </summary>
public record TitleSequenceInfo
{
    /// <summary>
    /// Screens shown once the quit question is answered yes, before the game closes (Blake Stone
    /// v3.0 shareware's order screens); a key goes to the next one. None by default.
    /// </summary>
    public List<TitleScreenInfo> Quit { get; init; } = [];

    /// <summary>Screens shown once as the game starts; a key goes to the next one unless a screen's on-key says otherwise</summary>
    public List<TitleScreenInfo> Intro { get; init; } = [];

    /// <summary>
    /// Screens shown over and over until a key goes to the menu (unless a screen's on-key says
    /// otherwise). Played to intro-music when nothing else is playing.
    /// </summary>
    public List<TitleScreenInfo> Loop { get; init; } = [];
}

/// <summary>
/// One of game-info's menu-easter-eggs: keys that, all held as a main menu choice is made (an
/// item picked or Esc, as id's Spear checks after HandleMenu), show screens before the choice is
/// carried out
/// </summary>
public record MenuEasterEggInfo
{
    /// <summary>The keys to hold, by name as bindaction takes them ("I", "D", "Left Shift")</summary>
    public List<string> Keys { get; init; } = [];

    /// <summary>
    /// The screens shown, as title-sequence screens are; a key goes to the next one. The keys
    /// have to be let go before a key counts, as id's waits for I and D to come up.
    /// </summary>
    public List<TitleScreenInfo> Screens { get; init; } = [];
}

/// <summary>What a key does on a title-sequence screen (its on-key)</summary>
public enum TitleKeyAction
{
    /// <summary>Goes on to the next screen (the intro's default)</summary>
    Next,

    /// <summary>Leaves for the menu (the loop's default)</summary>
    Menu,

    /// <summary>Skips the rest of the intro into the loop</summary>
    EndIntro,

    /// <summary>Completes the screen's effect (its fizzle) and holds on; a key after that does the list's default</summary>
    Finish,

    /// <summary>Keys do nothing: the screen runs its full time</summary>
    Ignore,
}

public static class TitleKeyActions
{
    /// <summary>The on-key names, as written in game-info</summary>
    public static readonly IReadOnlyDictionary<string, TitleKeyAction> Names = new Dictionary<string, TitleKeyAction>(StringComparer.OrdinalIgnoreCase)
    {
        ["next"] = TitleKeyAction.Next,
        ["menu"] = TitleKeyAction.Menu,
        ["end-intro"] = TitleKeyAction.EndIntro,
        ["finish"] = TitleKeyAction.Finish,
        ["ignore"] = TitleKeyAction.Ignore,
    };

    /// <summary>The action an on-key names; false for an unset or unknown one</summary>
    public static bool TryParse(string? name, out TitleKeyAction action)
    {
        action = default;
        return !string.IsNullOrWhiteSpace(name) && Names.TryGetValue(name.Trim(), out action);
    }
}

/// <summary>
/// One of game-info's title-sequence screens. It's a movie, a demo, or else drawn from a
/// background color (or the menu's background and stripe), the high scores, pictures, lines of
/// text and presenter text (each when set, in that order), then held for its seconds, until its
/// music ends or until a key. A screen with pictures the game has none of is left out.
/// </summary>
public record TitleScreenInfo
{
    /// <summary>
    /// What a key does here (next, menu, end-intro, finish, ignore); the list's default when
    /// unset (next in the intro, menu in the loop). A movie has no effect to finish, so there
    /// finish does the default; a demo always ends on a key, so there ignore does too.
    /// </summary>
    public string? OnKey { get; init; }

    /// <summary>A movie to play (gamepack-info's JamMovieFileLoader names them)</summary>
    public string? Movie { get; init; }

    /// <summary>
    /// Plays the next demo the game has of DEMO0-DEMO9, in turn; with none, the screen is left out
    /// </summary>
    public bool Demo { get; init; }

    /// <summary>Fills the screen first: a color name, #RRGGBB or palette index</summary>
    public string? Background { get; init; }

    /// <summary>Draws the control panel's background (menu-backdrop, or its border color) in place of a background</summary>
    public bool MenuBackground { get; init; }

    /// <summary>Draws the menu's stripe (game-info menu-stripe) across the screen at this y</summary>
    public int? Stripe { get; init; }

    /// <summary>Text printed at points on the screen (Wolf3D's non-shareware notice)</summary>
    public List<TitleLineInfo> Lines { get; init; } = [];

    /// <summary>Draws the high scores table</summary>
    public bool HighScores { get; init; }

    /// <summary>
    /// Pictures drawn in order, each with its top left corner at x, y (Spear's title is two
    /// halves, Midnight Assault's credits page several pictures). One the game hasn't got is
    /// skipped; when it has none of them, the screen is left out. A picture that's an animdefs
    /// animation plays while the screen is held, from its first frame once the screen has faded
    /// in (one that ends in stop plays once and holds its last frame), but not under a fizzle-pic.
    /// </summary>
    public List<PicPlacement> Pics { get; init; } = [];

    /// <summary>Presenter text printed into a window</summary>
    public TitleTextInfo? Text { get; init; }

    /// <summary>The palette the screen fades in with; the game palette when unset</summary>
    public string? Palette { get; init; }

    /// <summary>Music started as the screen shows; what's playing carries on when unset</summary>
    public string? Music { get; init; }

    /// <summary>false plays the music once</summary>
    public bool MusicLoop { get; init; } = true;

    /// <summary>Stops the music as the screen shows</summary>
    public bool StopMusic { get; init; }

    /// <summary>How long the screen stays up, unless a key is pressed (0, the default: not held at all)</summary>
    public double Seconds { get; init; }

    /// <summary>Stays up until the music ends, unless a key is pressed; with music off, for its seconds</summary>
    public bool UntilMusicEnds { get; init; }

    /// <summary>
    /// Stays up until its pictures' play-once animations (animdefs, ending in stop) have all
    /// played, then for its seconds more on their last frames, unless a key is pressed; with no
    /// play-once animation among its pictures, for its seconds
    /// </summary>
    public bool UntilAnimationEnds { get; init; }

    /// <summary>Stays up until a key is pressed, however long (its seconds are ignored, and so is on-key ignore)</summary>
    public bool WaitForKey { get; init; }

    /// <summary>#RRGGBB the screen fades to before it's shown (Blake Stone's blue)</summary>
    public string? FadeFrom { get; init; }

    /// <summary>#RRGGBB the screen fades to when it's done, before black (Blake Stone's red flash)</summary>
    public string? FadeTo { get; init; }

    /// <summary>
    /// A picture the screen fizzles over to once it's faded in, before it's held (Planet Strike's
    /// title). A key during the fizzle does the screen's on-key: finish shows the picture at once.
    /// </summary>
    public string? FizzlePic { get; init; }

    /// <summary>Tics the fizzle takes</summary>
    public int FizzleTics { get; init; } = 70;
}

/// <summary>Text printed on a title screen from x, y; a \n in it comes back to x on the next line</summary>
public record TitleLineInfo
{
    /// <summary>The text</summary>
    public string Text { get; init; } = "";

    /// <summary>Where it starts across, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>Where it starts down, in 320x200 pixels</summary>
    public int Y { get; init; }

    /// <summary>The font; the menu font (LargeFont) when unset</summary>
    public string? Font { get; init; }

    /// <summary>A color name (such as the menus' HIGHLIGHT), #RRGGBB or palette index</summary>
    public string Color { get; init; } = "HIGHLIGHT";
}

/// <summary>Presenter text on a title screen: a VGAGRAPH text, its window and colors (palette indices)</summary>
public record TitleTextInfo
{
    /// <summary>The VGAGRAPH text to present</summary>
    public string Script { get; init; } = "";

    /// <summary>The window's left edge, in 320x200 pixels</summary>
    public int X1 { get; init; }

    /// <summary>The window's top edge</summary>
    public int Y1 { get; init; }

    /// <summary>The window's right edge</summary>
    public int X2 { get; init; } = 319;

    /// <summary>The window's bottom edge</summary>
    public int Y2 { get; init; } = 199;

    /// <summary>The font number (presenter.yaml fonts) the text starts in</summary>
    public int Font { get; init; }

    /// <summary>The text's color until the script changes it</summary>
    public int Color { get; init; }

    /// <summary>The window's color, filled in first (a script's ^BC changes it)</summary>
    public int Background { get; init; }

    /// <summary>The light top and left edges of boxes the script draws (^LC changes it)</summary>
    public int Light { get; init; }

    /// <summary>The dark bottom and right edges of boxes the script draws (^DC changes it)</summary>
    public int Dark { get; init; }

    /// <summary>The color of shadowed text's shadow and boxes' drop shadows (^SC changes it)</summary>
    public int Shadow { get; init; }
}

/// <summary>
/// The screen shown when the game is lost: a picture, with presenter text typed out a letter at
/// a time into a window on it (a key prints the rest), scrolling as it fills. Colors are
/// palette indices.
/// </summary>
public record LoseScreenInfo
{
    /// <summary>The full-screen picture the window is on; a black screen when left out</summary>
    public string? Pic { get; init; }

    /// <summary>The VGAGRAPH text typed out</summary>
    public string Script { get; init; } = "";

    /// <summary>The window's left edge, in 320x200 pixels</summary>
    public int X1 { get; init; }

    /// <summary>The window's top edge</summary>
    public int Y1 { get; init; }

    /// <summary>The window's right edge</summary>
    public int X2 { get; init; } = 319;

    /// <summary>The window's bottom edge</summary>
    public int Y2 { get; init; } = 199;

    /// <summary>The font number (presenter.yaml fonts) the text starts in</summary>
    public int Font { get; init; }

    /// <summary>The text's color until the script changes it</summary>
    public int Color { get; init; }

    /// <summary>The window's color, filled in first (a script's ^BC changes it)</summary>
    public int Background { get; init; }

    /// <summary>The light top and left edges of boxes the script draws (^LC changes it)</summary>
    public int Light { get; init; }

    /// <summary>The dark bottom and right edges of boxes the script draws (^DC changes it)</summary>
    public int Dark { get; init; }

    /// <summary>The color of shadowed text's shadow and boxes' drop shadows (^SC changes it)</summary>
    public int Shadow { get; init; }

    /// <summary>Tics between letters</summary>
    public int PrintDelay { get; init; } = 2;

    /// <summary>Played as each letter is typed</summary>
    public string? TypeSound { get; init; }
}

/// <summary>A picture drawn with its top left corner at x, y</summary>
public record PicPlacement
{
    /// <summary>The picture</summary>
    public string Pic { get; init; } = "";

    /// <summary>Its left edge, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>Its top edge, in 320x200 pixels</summary>
    public int Y { get; init; }
}

public record SignonInfo
{
    /// <summary>The full-screen picture shown while the game starts up</summary>
    public string? Pic { get; init; }

    /// <summary>
    /// Wait for "Press a key" before continuing, instead of a short pause
    /// </summary>
    public bool PressAKey { get; init; }

    /// <summary>The "Press a key" prompt's color (Wolf3D's bright yellow)</summary>
    public string PromptColor { get; init; } = "Bright Yellow";

    /// <summary>The color of "Working..." once a key's pressed (Wolf3D's lime)</summary>
    public string WorkingColor { get; init; } = "Lime";

    /// <summary>
    /// Text at the right end of the prompt's line, in the prompt's color (Midnight Assault's
    /// version, "v1.00.0"); none when unset
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// The open area of the pic the startup info (engine, game, mods, video, input, sound,
    /// content, warnings) is printed in; none is printed when left out
    /// </summary>
    public SignonTextArea? TextArea { get; init; }
}

/// <summary>Where the signon's startup info goes, in 320x200 coordinates, and its colors</summary>
public record SignonTextArea
{
    /// <summary>The area's left edge</summary>
    public int X { get; init; }

    /// <summary>The area's top edge</summary>
    public int Y { get; init; }

    /// <summary>The area's width</summary>
    public int Width { get; init; }

    /// <summary>The area's height</summary>
    public int Height { get; init; }

    /// <summary>The startup info's font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>The color of each line's name ("Video:")</summary>
    public string LabelColor { get; init; } = "TEXTCOLOR";

    /// <summary>The color of each line's value</summary>
    public string Color { get; init; } = "HIGHLIGHT";

    /// <summary>The color of the warnings</summary>
    public string WarningColor { get; init; } = "READHCOLOR";

    /// <summary>The area's own color on the pic, which the text is drawn over</summary>
    public string Background { get; init; } = "BKGDCOLOR";
}

/// <summary>A line of game-info level-start-text: its text (a $language key or the text; %m the level's name), font and color</summary>
public record LevelStartLine
{
    /// <summary>The text, or a $language key; %m in it is the level's name</summary>
    public string Text { get; init; } = "";

    /// <summary>Its font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>A color name from colors.yaml, #RRGGBB or a palette index</summary>
    public string Color { get; init; } = "White";

    /// <summary>How far down it is, in 320x200 pixels; left out, under the line before (the first 2 down)</summary>
    public int? Y { get; init; }
}

/// <summary>
/// game-info `article`: the page every article is laid out on (320x200). The screen is filled
/// with background, then the frame's pictures are drawn in order, then the text goes between the
/// margins, in lines of 10 pixels, and the page number last. Each value left out is Wolf3D's.
/// </summary>
public record ArticleInfo
{
    public const int ScreenWidth = 320, ScreenHeight = 200, FontHeight = 10;

    /// <summary>The color the screen is filled with first (a colors.yaml name)</summary>
    public string Background { get; init; } = "BACKCOLOR";

    /// <summary>Pictures drawn on every page, before the text: Wolf3D's help window by default, or one full-screen picture</summary>
    public List<PicPlacement> Frame { get; init; } =
    [
        new() { Pic = "h_topwindow", X = 0, Y = 0 },
        new() { Pic = "h_leftwindow", X = 0, Y = 8 },
        new() { Pic = "h_rightwindow", X = 312, Y = 8 },
        new() { Pic = "h_bottominfo", X = 8, Y = 176 },
    ];

    /// <summary>Pixels kept clear of text at each edge</summary>
    public ArticleMargins Margins { get; init; } = new();

    /// <summary>The text's color until a ^C changes it (a colors.yaml name)</summary>
    public string TextColor { get; init; } = "Black";

    /// <summary>"pg 1 of 2": where, in what color, and how it's written ({0} the page, {1} how many)</summary>
    public ArticlePageNumber PageNumber { get; init; } = new();

    /// <summary>The lines of text a page has between its margins</summary>
    public int TextRows => Math.Max((ScreenHeight - Margins.Top - Margins.Bottom) / FontHeight, 1);
}

public record ArticleMargins
{
    /// <summary>Pixels clear above the text</summary>
    public int Top { get; init; } = 16;

    /// <summary>Pixels clear below the text</summary>
    public int Bottom { get; init; } = 32;

    /// <summary>Pixels clear left of the text</summary>
    public int Left { get; init; } = 16;

    /// <summary>Pixels clear right of the text</summary>
    public int Right { get; init; } = 16;
}

public record ArticlePageNumber
{
    /// <summary>false leaves it out</summary>
    public bool Show { get; init; } = true;

    /// <summary>Where it starts across, in 320x200 pixels</summary>
    public int X { get; init; } = 213;

    /// <summary>Where it starts down, in 320x200 pixels</summary>
    public int Y { get; init; } = 183;

    /// <summary>Its color (a colors.yaml name)</summary>
    public string Color { get; init; } = "Dark Yellow";

    /// <summary>How it's written: {0} is the page, {1} how many there are</summary>
    public string Format { get; init; } = "pg {0} of {1}";

    public string Text(int page, int pages) => Format.Replace("{0}", page.ToString()).Replace("{1}", pages.ToString());
}
