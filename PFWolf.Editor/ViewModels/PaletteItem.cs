using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PFWolf.Editor.Data;
using PFWolf.Editor.Editing;
using PFWolf.Editor.Rendering;

namespace PFWolf.Editor.ViewModels;

/// <summary>A palette entry as listed, with its picture, or a floor code's color and number as the map shows them</summary>
public sealed record PaletteItem(PaletteEntry Entry, Bitmap? Icon, FloorMark? Floor = null)
{
    public bool HasSwatch => Floor != null;
    public IBrush? Swatch => Floor is { } mark ? FloorCodeBrushes.Swatch(mark) : null;
    public string? SwatchLabel => Floor?.Label;

    public string Label => Entry.Label;
    public string Group => Entry.Group;

    // What a screen reader calls it in the list
    public override string ToString() => Label;
}

/// <summary>
/// A tool button: its icon, and the tooltip saying what it does and its key. GroupStart: the
/// first of a group, set a little apart from the tool before it.
/// </summary>
public sealed record ToolOption(EditTool Tool, string Label, string Key, string Description, Geometry Icon, bool GroupStart = false)
{
    public string ToolTip => $"{Label} ({Key})\n{Description}";

    public Thickness Spacing => GroupStart ? new Thickness(0, 10, 0, 0) : new Thickness(0);

    /// <summary>Its key, as the Tools menu shows it</summary>
    public KeyGesture Gesture => new(Enum.Parse<Key>(Key));
}

/// <summary>A choice in one of the palette's drop-downs: a facing, a skill, a flat</summary>
public sealed record ChoiceOption(int Value, string Label)
{
    public override string ToString() => Label;
}

/// <summary>
/// A plane the tools can edit. Patches: the wall patches, plane 0's high byte, which the tools
/// change without touching the tiles' own codes below it.
/// </summary>
public sealed record PlaneOption(int Plane, string Label, bool Patches = false)
{
    public override string ToString() => Label;
}
