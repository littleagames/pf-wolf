using System.Globalization;
using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Loaders;

/// <summary>
/// mapdefs' short forms, written out as the game reads them: walls' faces (WallFacesShorthand)
/// and id ranges in things and player-starts (<see cref="ExpandRanges"/>). Done to each file before
/// it's merged (PfWolfPk3Loader, and the editor's DefinitionSet as it merges them), and before
/// mapdefs are read from YAML (YamlDataEntryLoader), so a mod's file is laid over the entries one
/// by one whichever way either file wrote them.
/// </summary>
public static partial class MapDefsShorthand
{
    /// <summary>The tables whose entries can be given for a range of ids</summary>
    public static readonly string[] RangeTables = ["things", "player-starts"];

    /// <summary>The most ids one range can give</summary>
    public const int MaxRangeIds = 4096;

    /// <summary>Writes out every short form in a mapdefs document; whether there was one</summary>
    public static bool Expand(YamlMappingNode mapdefs)
        => WallFacesShorthand.Expand(mapdefs) | ExpandRanges(mapdefs);

    /// <summary>A range key's first and last id ("108-115"), or null when the key isn't one</summary>
    public static (int First, int Last)? Range(string? key)
    {
        if (key == null || RangeKey().Match(key) is not { Success: true } match)
            return null;
        return (int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Writes out the ranges in things and player-starts: `108-111: { class: Guard, angles: [0,
    /// 90, 180, 270] }` is things 108 to 111, each a Guard; a list gives each id its own value in
    /// turn (so it has one for each), anything else is every one's. An id the file also gives on
    /// its own is the range's with that laid over it (or, tagged !remove or !replace, just that).
    /// </summary>
    /// <exception cref="FormatException">A range written wrong: its last id before its first, too many ids, or a list of the wrong length</exception>
    public static bool ExpandRanges(YamlMappingNode mapdefs)
    {
        bool changed = false;
        foreach (var (tableKey, tableNode) in mapdefs.Children)
        {
            if (tableKey is not YamlScalarNode { Value: { } table } || tableNode is not YamlMappingNode entries
                || !RangeTables.Contains(table, StringComparer.OrdinalIgnoreCase)
                || !entries.Children.Keys.Any(key => Range((key as YamlScalarNode)?.Value) != null))
                continue;

            // The ranges' entries first, then the ids given on their own laid over them
            var expanded = new YamlMappingNode();
            foreach (var (key, value) in entries.Children)
            {
                if (Range((key as YamlScalarNode)?.Value) is not { } range)
                    continue;
                foreach (var (id, entry) in RangeEntries(table, ((YamlScalarNode)key).Value!, range, value))
                    YamlTree.Set(expanded, new YamlScalarNode(id.ToString(CultureInfo.InvariantCulture)), entry);
            }
            foreach (var (key, value) in entries.Children)
            {
                if (Range((key as YamlScalarNode)?.Value) != null)
                    continue;
                var same = key is YamlScalarNode { Value: { } text } && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                    ? YamlTree.FindKey(expanded, new YamlScalarNode(id.ToString(CultureInfo.InvariantCulture)))
                    : null;
                if (same != null && expanded.Children[same] is YamlMappingNode fromRange && value is YamlMappingNode own
                    && value.Tag.IsEmpty)
                    YamlTree.DeepMerge(fromRange, own);
                else if (same != null)
                    expanded.Children[same] = value;
                else
                    expanded.Children.Add(key, value);
            }
            entries.Children.Clear();
            foreach (var (key, value) in expanded.Children)
                entries.Children.Add(key, value);
            changed = true;
        }
        return changed;
    }

    // Each id of a range and its entry
    private static IEnumerable<(int Id, YamlNode Entry)> RangeEntries(string table, string key, (int First, int Last) range, YamlNode value)
    {
        int count = range.Last - range.First + 1;
        if (count < 1)
            throw new FormatException($"{table}: {key} ends before it starts");
        if (count > MaxRangeIds)
            throw new FormatException($"{table}: {key} is {count} ids, more than the {MaxRangeIds} a range can give");

        if (value is not YamlMappingNode fields || !value.Tag.IsEmpty)
        {
            // !remove (or anything that isn't an entry): the same for each id
            for (int i = 0; i < count; i++)
                yield return (range.First + i, CopyOf(value));
            yield break;
        }

        foreach (var (fieldKey, fieldValue) in fields.Children)
        {
            if (fieldValue is YamlSequenceNode { Tag.IsEmpty: true } list && list.Children.Count != count)
                throw new FormatException($"{table}: {key} is {count} ids, but its {(fieldKey as YamlScalarNode)?.Value} lists {list.Children.Count} values: a list gives each id one");
        }
        for (int i = 0; i < count; i++)
        {
            var entry = new YamlMappingNode { Style = fields.Style };
            foreach (var (fieldKey, fieldValue) in fields.Children)
                entry.Children.Add(fieldKey, fieldValue is YamlSequenceNode { Tag.IsEmpty: true } list ? CopyOf(list.Children[i]) : CopyOf(fieldValue));
            yield return (range.First + i, entry);
        }
    }

    // A copy of a node (each id's entry its own, so merging into one leaves the others be)
    private static YamlNode CopyOf(YamlNode node) => node switch
    {
        YamlScalarNode scalar => new YamlScalarNode(scalar.Value) { Tag = scalar.Tag, Style = scalar.Style },
        YamlSequenceNode sequence => new YamlSequenceNode(sequence.Children.Select(CopyOf)) { Tag = sequence.Tag, Style = sequence.Style },
        YamlMappingNode mapping => new YamlMappingNode(mapping.Children.Select(child => new KeyValuePair<YamlNode, YamlNode>(CopyOf(child.Key), CopyOf(child.Value))))
            { Tag = mapping.Tag, Style = mapping.Style },
        _ => node,
    };

    [GeneratedRegex(@"^\s*(\d+)\s*-\s*(\d+)\s*$")]
    private static partial Regex RangeKey();
}
