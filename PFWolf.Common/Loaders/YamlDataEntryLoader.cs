using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace PFWolf.Loaders;

public class YamlDataEntryLoader
{
    public static T Read<T>(Stream stream) where T : new()
        => Deserialize<T>(ReadText(stream));

    /// <summary>
    /// A YAML file's text, without the byte order mark some editors save (YamlDotNet rejects it)
    /// </summary>
    public static string ReadText(Stream stream)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return System.Text.Encoding.UTF8.GetString(ms.ToArray()).TrimStart('﻿');
    }

    private static IDeserializer BuildDeserializer()
        => new DeserializerBuilder()
            .WithNamingConvention(HyphenatedNamingConvention.Instance)
            //.WithDuplicateKeyChecking()
            .IgnoreUnmatchedProperties()
            .WithCaseInsensitivePropertyMatching()
            .WithNodeDeserializer(new StateDataNodeDeserializer(), s => s.OnTop())
            .WithNodeDeserializer(new MenuParamsNodeDeserializer(), s => s.OnTop())
            .WithNodeDeserializer(new WallFacesShorthand.NodeDeserializer(), s => s.OnTop())
            .Build();

    /// <summary>
    /// Reads YAML as <typeparamref name="T"/> as <see cref="Deserialize{T}"/> does, but without
    /// writing the text to the warning log when it can't (the editor checks files as they're typed)
    /// </summary>
    public static T DeserializeQuietly<T>(string encoded) where T : new()
        => BuildDeserializer().Deserialize<T>(Expanded<T>(encoded));

    // mapdefs' short forms written out (MapDefsShorthand) wherever mapdefs are read, a level's own
    // too, and gamepack-info and game-info as written before 0.9.5 read as they're written now
    private static string Expanded<T>(string encoded)
    {
        Func<YamlDotNet.RepresentationModel.YamlMappingNode, bool>? expand =
            typeof(T) == typeof(Assets.MapObjectTranslationAsset) ? MapDefsShorthand.ExpandRanges
            : typeof(T) == typeof(Dictionary<string, Assets.GamePack>) ? GamePackInfoFormerKeys.Rename
            : typeof(T) == typeof(Assets.GameInfoAsset) ? GameInfoFormerKeys.Rename
            : null;
        if (expand == null || YamlTree.Parse(encoded) is not { } tree)
            return encoded;
        return expand(tree) ? YamlTree.ToText(tree) : encoded;
    }

    public static T Deserialize<T>(string encoded) where T : new()
    {
        var deserializer = BuildDeserializer();

        try
        {
            var deserializedValue = deserializer.Deserialize<T>(Expanded<T>(encoded));
            return deserializedValue;
        }
        catch (YamlDotNet.Core.YamlException ex)
        {
            // Log full YAML content and exception details for diagnosis
            WarningLog.Write($"YamlDotNet.{ex.GetType().Name}: {ex.Message}");
            WarningLog.Write($"Exception details:");
            WarningLog.Write($"  Start: Line {ex.Start.Line}, Column {ex.Start.Column}");
            WarningLog.Write($"  End: Line {ex.End.Line}, Column {ex.End.Column}");
            WarningLog.Write("\nYAML Content:");
            WarningLog.Write("--- BEGIN YAML ---");

            var lines = encoded.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                var lineNum = i + 1;
                var marker = (lineNum >= ex.Start.Line && lineNum <= ex.End.Line) ? ">>> " : "    ";
                WarningLog.Write($"{marker}{lineNum:D3}: {lines[i]}");
            }

            WarningLog.Write("--- END YAML ---\n");
            throw;
        }
    }
}
