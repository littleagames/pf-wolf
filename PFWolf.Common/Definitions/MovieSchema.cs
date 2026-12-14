using System.Globalization;
using PFWolf.Assets;

namespace PFWolf.Definitions;

/// <summary>
/// movies.yaml's movies: how a game pack plays each of Blake Stone's JAM movies (gamepack-info's
/// gamepack-info's movies list names them), by that name: how long each frame stays up, the palette it's
/// shown in, and the sound each of its sound numbers plays. A game pack's entry replaces its base
/// pack's whole; a mod's movies.yaml (or gamepacks/{pack}/movies.yaml) is laid over the game's.
/// </summary>
public static class MovieSchema
{
    /// <summary>The fields of a movie, with the names each is offered</summary>
    public static FieldSchema Build()
    {
        var fields = FieldSchema.For(typeof(MovieInfo)).Fields.Select(field => field.Key switch
        {
            "palette" => FieldSchema.For(typeof(string), field.Key, field.Label, field.Description, field.Default, FieldHint.Palette),
            "sounds" => FieldSchema.For(typeof(Dictionary<int, string>), field.Key, field.Label,
                "The sound each of the movie's sound numbers plays (its SD chunks' numbers: Blake Stone's sounds by their place in its sound list)",
                null, FieldHint.Sound),
            _ => field,
        }).ToList();
        return FieldSchema.Record("movie",
            "How the game plays a JAM movie: each frame stays up frame-tics (70 a second), in its palette, its sound numbers playing these sounds", fields);
    }

    /// <summary>
    /// What a movie is, in a few words: "52 frames, 2.6 s, 4 sounds, in EndPAL"; its frames and
    /// time as the game plays it (with its pauses), when the game has the movie
    /// </summary>
    public static string Summary(MovieInfo info, JamMovieAsset? movie)
    {
        var parts = new List<string>();
        if (movie == null)
            parts.Add("⚠ the game has no movie by this name");
        else
        {
            var tics = movie.FrameTics(info.FrameTics);
            parts.Add($"{tics.Count} frames");
            parts.Add((tics.Sum() / 70.0).ToString("0.#", CultureInfo.InvariantCulture) + " s");
        }
        if (info.Sounds.Count > 0)
            parts.Add(info.Sounds.Count == 1 ? "1 sound" : $"{info.Sounds.Count} sounds");
        if (!string.IsNullOrWhiteSpace(info.Palette))
            parts.Add($"in {info.Palette}");
        return string.Join(", ", parts);
    }
}
