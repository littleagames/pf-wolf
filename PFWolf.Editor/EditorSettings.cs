using System.Text.Json;

namespace PFWolf.Editor;

/// <summary>
/// What the editor remembers between runs (Editor/editor.json in the PFWolf settings folder,
/// %APPDATA%\PFWolf on Windows: Loaders.UserSettingsFolder): the game folder, game and mods last opened
/// </summary>
public sealed class EditorSettings
{
    /// <summary>The PFWolf folder: pfwolf.pk3 and the game's data files</summary>
    public string GameFolder { get; set; } = "";

    /// <summary>A game pack id ("wolf3d", "spear"), or empty to pick by the data files, as the game does</summary>
    public string Game { get; set; } = "";

    /// <summary>Mods loaded over pfwolf.pk3, in load order</summary>
    public List<string> Mods { get; set; } = [];

    /// <summary>The skill Play starts on, 1 for the easiest; 0 for the game's default</summary>
    public int PlaySkill { get; set; }

    /// <summary>Whether the 3D view shows beside the map</summary>
    public bool Show3D { get; set; }

    /// <summary>The paint program the art browser opens pictures in; empty for the system's own program for PNGs</summary>
    public string ImageEditor { get; set; } = "";

    /// <summary>Whether the splash screen shows at startup; --nosplash skips it for one run</summary>
    public bool ShowSplash { get; set; } = true;

    /// <summary>Whether the editor looks for a newer PFWolf as it starts (at most once a day)</summary>
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>The release tag Skip this version was picked for: not mentioned again</summary>
    public string SkippedVersion { get; set; } = "";

    private static string FilePath => Path.Combine(PFWolf.Loaders.UserSettingsFolder.Path, "Editor", "editor.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static EditorSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<EditorSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // A settings file that can't be read starts the editor fresh
        }

        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not remembering is no reason to stop
        }
    }
}
