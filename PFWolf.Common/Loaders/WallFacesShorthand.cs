using PFWolf.Assets;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;

namespace PFWolf.Loaders;

/// <summary>
/// A mapdefs wall's (or door's) faces written short: one texture for all four (`'3': GSTONEA1`),
/// two for north and south, then east and west (`'1': [GSTONEA1, GSTONEA2]`), or four going
/// round from north (`[north, east, south, west]`). Mapdefs are read with these written out as
/// the four faces (Expand) before files are merged, so a mod that changes one face of a wall
/// written short changes only that one; the reader takes them anywhere else too
/// (MapTextureTranslation, through <see cref="NodeDeserializer"/>).
/// </summary>
public static class WallFacesShorthand
{
    /// <summary>The faces a short form gives, by face, or null when it isn't one (or has a count of textures that means nothing)</summary>
    public static (string North, string South, string East, string West)? Faces(IReadOnlyList<string> textures) => textures.Count switch
    {
        1 => (textures[0], textures[0], textures[0], textures[0]),
        2 => (textures[0], textures[0], textures[1], textures[1]),
        4 => (textures[0], textures[2], textures[1], textures[3]),
        _ => null,
    };

    /// <summary>
    /// Writes out the walls' and doors' short forms in a mapdefs document as the four faces (and
    /// a door's locked faces). A value tagged (!remove, !replace) is left as it is.
    /// </summary>
    /// <returns>Whether anything was written out</returns>
    public static bool Expand(YamlMappingNode mapdefs)
    {
        bool changed = false;
        foreach (var (key, table) in mapdefs.Children)
        {
            if (key is not YamlScalarNode { Value: { } name } || table is not YamlMappingNode entries
                || !(name.Equals("walls", StringComparison.OrdinalIgnoreCase) || name.Equals("doors", StringComparison.OrdinalIgnoreCase)))
                continue;
            foreach (var id in entries.Children.Keys.ToList())
            {
                if (Mapping(entries.Children[id]) is { } faces)
                {
                    entries.Children[id] = faces;
                    changed = true;
                }
                else if (entries.Children[id] is YamlMappingNode door
                         && door.Children.Keys.OfType<YamlScalarNode>().FirstOrDefault(k => k.Value?.Equals("locked", StringComparison.OrdinalIgnoreCase) == true) is { } lockedKey
                         && Mapping(door.Children[lockedKey]) is { } locked)
                {
                    door.Children[lockedKey] = locked;
                    changed = true;
                }
            }
        }
        return changed;
    }

    // A short form as the four faces' mapping, or null for anything else
    private static YamlMappingNode? Mapping(YamlNode node)
    {
        if (!node.Tag.IsEmpty)
            return null;
        List<string>? textures = node switch
        {
            YamlScalarNode scalar when !IsNull(scalar) => [scalar.Value!],
            YamlSequenceNode list when list.Children.All(item => item is YamlScalarNode { Tag.IsEmpty: true } scalar && !IsNull(scalar))
                => [.. list.Children.Cast<YamlScalarNode>().Select(item => item.Value!)],
            _ => null,
        };
        if (textures == null || Faces(textures) is not { } faces)
            return null;
        return new YamlMappingNode
        {
            { "North", faces.North },
            { "South", faces.South },
            { "East", faces.East },
            { "West", faces.West },
        };
    }

    private static bool IsNull(YamlScalarNode scalar)
        => scalar.Value is null or "" || (scalar.Style == ScalarStyle.Plain && scalar.Value is "~" or "null" or "Null" or "NULL");

    /// <summary>Reads a short form where a MapTextureTranslation is read (a level's own mapdefs, the editor's checks)</summary>
    public sealed class NodeDeserializer : INodeDeserializer
    {
        public bool Deserialize(IParser reader, Type expectedType, Func<IParser, Type, object?> nestedObjectDeserializer, out object? value, ObjectDeserializer rootDeserializer)
        {
            value = null;
            if (expectedType != typeof(MapTextureTranslation))
                return false;

            List<string> textures;
            if (reader.Accept<Scalar>(out var scalar))
            {
                if (scalar.Value.Length == 0 || (scalar.Style == ScalarStyle.Plain && scalar.Value is "~" or "null" or "Null" or "NULL"))
                    return false;
                reader.Consume<Scalar>();
                textures = [scalar.Value];
            }
            else if (reader.TryConsume<SequenceStart>(out _))
            {
                textures = [];
                while (!reader.TryConsume<SequenceEnd>(out _))
                    textures.Add(reader.Consume<Scalar>().Value);
            }
            else
                return false;

            if (Faces(textures) is not { } faces)
                throw new YamlException($"A wall's faces written short are 1, 2 or 4 textures, not {textures.Count}");
            value = new MapTextureTranslation { North = faces.North, South = faces.South, East = faces.East, West = faces.West };
            return true;
        }
    }
}
