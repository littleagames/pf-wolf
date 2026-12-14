using YamlDotNet.RepresentationModel;

namespace PFWolf.Loaders;

/// <summary>
/// gamepack-info.yaml as written before 0.9.5, read as it's written now. A file-pack listed its
/// files under file-loaders:, by the loader that reads them:
/// <code>
/// file-pack:
///   file-loaders:
///     Wolf3DAudioFileLoader: { header: ..., data: ... }
///     JamMovieFileLoader: { movies: { IntroMovie: { file: ianim.bs6 } } }
/// </code>
/// which is now audio: { header: ..., data: ... } and movies: { IntroMovie: ianim.bs6 } in the
/// file-pack itself. A file given by its name alone ({ file: NAME } written NAME) is taken in
/// either form.
/// </summary>
public static class GamePackInfoFormerKeys
{
    private static readonly Dictionary<string, string> FormerLoaderNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Wolf3DAudioFileLoader"] = "audio",
        ["Wolf3DMapFileLoader"] = "maps",
        ["Wolf3DVgaFileLoader"] = "graphics",
        ["Wolf3DVswapFileLoader"] = "vswap",
        ["JamMovieFileLoader"] = "movies",
    };

    private static readonly string[] FileParts = ["header", "data", "dict"];

    /// <summary>A kind of data files' key (audio) for itself or the loader's name it had (Wolf3DAudioFileLoader)</summary>
    public static string FileKind(string kind)
        => FormerLoaderNames.TryGetValue(kind.Trim(), out var current) ? current : kind.Trim().ToLowerInvariant();

    /// <summary>
    /// Writes a gamepack-info tree (games by id) as it's written now; true when anything changed.
    /// A kind given both ways in one file-pack is the new way's.
    /// </summary>
    public static bool Rename(YamlMappingNode root)
    {
        bool changed = false;
        foreach (var game in root.Children.Values.OfType<YamlMappingNode>())
        {
            if (Get(game, "file-pack") is not YamlMappingNode filePack)
                continue;

            if (Get(filePack, "file-loaders") is YamlMappingNode loaders)
            {
                foreach (var (key, value) in loaders.Children.ToList())
                {
                    if (key is not YamlScalarNode { Value: { } name } || !FormerLoaderNames.TryGetValue(name, out var kind))
                        continue;
                    var files = kind == "movies" && value is YamlMappingNode movieLoader ? Get(movieLoader, "movies") : value;
                    if (files != null && Get(filePack, kind) == null)
                        filePack.Children.Add(new YamlScalarNode(kind), files);
                    loaders.Children.Remove(key);
                }
                if (loaders.Children.Count == 0)
                    filePack.Children.Remove(new YamlScalarNode("file-loaders"));
                changed = true;
            }

            // A file by its name alone
            foreach (var kind in new[] { "audio", "maps", "graphics", "vswap" })
            {
                if (Get(filePack, kind) is YamlMappingNode files)
                {
                    foreach (var part in FileParts)
                        changed |= Expand(files, part);
                }
            }
            if (Get(filePack, "movies") is YamlMappingNode movies)
            {
                foreach (var key in movies.Children.Keys.OfType<YamlScalarNode>().ToList())
                    changed |= Expand(movies, key.Value!);
            }
        }
        return changed;
    }

    private static YamlNode? Get(YamlMappingNode mapping, string key)
        => mapping.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

    // NAME as { file: NAME }
    private static bool Expand(YamlMappingNode mapping, string key)
    {
        if (Get(mapping, key) is not YamlScalarNode { Value: { Length: > 0 } name } scalar || !scalar.Tag.IsEmpty)
            return false;
        mapping.Children[new YamlScalarNode(key)] = new YamlMappingNode { { "file", name } };
        return true;
    }
}
