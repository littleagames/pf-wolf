using PFWolf.Assets;

namespace PFWolf.Definitions;

/// <summary>
/// intermission.yaml's sections: IntermissionAsset's fields, each with its doc comment, with the
/// names that are sounds and pictures marked so they're offered (the tally's sounds, the stars'
/// and unlock pictures', which their names don't give away)
/// </summary>
public static class IntermissionSchema
{
    public static FieldSchema Build()
    {
        var fields = FieldSchema.For(typeof(IntermissionAsset)).Fields.Select(field => field.Key switch
        {
            "sounds" => WithHints(field, key => key is "pause-ms" ? FieldHint.None : FieldHint.Sound),
            "stars" => WithHints(field, key => key is "gold" or "silver" ? FieldHint.Picture : FieldHint.None),
            "unlock-pics" => WithHints(field, key => key is "unlocked" or "locked" ? FieldHint.Picture : FieldHint.None),
            _ => field,
        }).ToList();
        return FieldSchema.Record("intermission", "The level-end screen: its layout, sounds and bonuses, and the bonus, victory and death cam screens", fields);
    }

    // A record's text fields given a hint by key; the rest as they are
    private static FieldSchema WithHints(FieldSchema record, Func<string, FieldHint> hint)
        => FieldSchema.Record(record.Key, record.Description, [.. record.Fields.Select(field =>
            field.Type == FieldType.Text && hint(field.Key) is var given and not FieldHint.None
                ? FieldSchema.Value(field.Key, FieldType.Text, field.Description, field.Default, given)
                : field)]);
}
