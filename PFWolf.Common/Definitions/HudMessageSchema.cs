using PFWolf.Assets;

namespace PFWolf.Definitions;

/// <summary>
/// A hud-messages.yaml style's fields: HudMessageStyleDefinition's, each with its doc comment,
/// the anchor as a choice and the parent offered from the styles there are. A field left out
/// comes from the parent style (Default for a style without one), so none has a default of its own.
/// </summary>
public static class HudMessageSchema
{
    /// <summary>The anchors the game reads (Middle is read as Center too)</summary>
    public static IReadOnlyList<string> Anchors { get; } =
        ["TopLeft", "Top", "TopRight", "Left", "Center", "Right", "BottomLeft", "Bottom", "BottomRight", "Status"];

    /// <summary>The style every other builds on, and a message without a style uses</summary>
    public const string DefaultStyle = "Default";

    public static FieldSchema Build()
    {
        var fields = FieldSchema.For(typeof(HudMessageStyleDefinition)).Fields.Select(field => field.Key switch
        {
            "parent" => FieldSchema.Value("parent", FieldType.Text, field.Description, hint: FieldHint.MessageStyle),
            "anchor" => FieldSchema.Value("anchor", FieldType.Choice, field.Description, choices: Anchors),
            _ => field,
        }).ToList();
        return FieldSchema.Record("style", "A message style by its name: where messages sit over the view, in what font and color, and for how long", fields);
    }
}
