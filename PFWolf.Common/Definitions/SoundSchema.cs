using System.Globalization;
using PFWolf.Assets.Sounds;

namespace PFWolf.Definitions;

/// <summary>
/// sound-seq.yaml's sounds: each name actordefs, mapdefs, game-info and scripts play, as the
/// digitized, AdLib and PC speaker sounds it is (or one of a list at random, or another sound),
/// with its channel, volume, pitch and reverb. The shared sounds/sound-seq.yaml has every game's;
/// a game pack's own gamepacks/{pack}/sound-seq.yaml replaces one of the same name whole
/// (AudioManager.Resolve). A mod's sounds/sound-seq.yaml is laid over the shared one, and its
/// gamepacks/{pack}/sound-seq.yaml over that pack's own.
/// </summary>
public static class SoundSchema
{
    /// <summary>The key a sound-seq file keeps its sounds under</summary>
    public const string SoundInfoKey = "sound-info";

    /// <summary>The fields of a sound, with the names each is offered</summary>
    public static FieldSchema Build()
    {
        var fields = FieldSchema.For(typeof(SoundProfile)).Fields.Select(field => field.Key switch
        {
            "digitized" => Hinted(field, FieldHint.DigitizedSound, "Digitized"),
            "adlib" => Hinted(field, FieldHint.AdLibSound, "AdLib"),
            "pc" => Hinted(field, FieldHint.PcSound, "PC speaker"),
            "alias" => Hinted(field, FieldHint.Sound),
            "random" => FieldSchema.List(field.Key, field.Description, FieldSchema.Value("sound", FieldType.Text, "A sound's name", hint: FieldHint.Sound)),
            _ => field,
        }).ToList();
        return FieldSchema.Record("sound",
            "A sound by the name the definitions and scripts play it by: the best of its digitized, AdLib and PC speaker sounds "
            + "whose device is switched on plays; else one of random, or alias's sound", fields);
    }

    // A text field that offers names, labeled as it's shown (AdLib, PC speaker) if given
    private static FieldSchema Hinted(FieldSchema field, FieldHint hint, string? label = null)
        => FieldSchema.For(typeof(string), field.Key, label ?? field.Label, field.Description, field.Default, hint);

    /// <summary>What a sound is, in a few words: its devices' sounds, the sounds it picks from, or the one it plays in its place</summary>
    public static string Summary(SoundProfile profile)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(profile.Alias))
            parts.Add($"→ {profile.Alias}");
        if (profile.Random.Count > 0)
            parts.Add($"one of {profile.Random.Count}: {string.Join(", ", profile.Random.Take(3))}{(profile.Random.Count > 3 ? "…" : "")}");
        var devices = new[] { profile.Digitized, profile.AdLib, profile.PC }.Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
        if (devices.Count > 0)
            parts.Add(string.Join(" · ", devices));
        if (profile.Volume is { } volume && volume != 1)
            parts.Add("volume " + volume.ToString("0.##", CultureInfo.InvariantCulture));
        if (profile.Pitch is { } pitch && pitch != 1)
            parts.Add("pitch " + pitch.ToString("0.##", CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(profile.Channel))
            parts.Add($"channel {profile.Channel}");
        return parts.Count == 0 ? "silent (no sound for any device)" : string.Join(", ", parts);
    }
}
