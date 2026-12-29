using PFWolf.Assets;

namespace PFWolf.Editor.Data;

/// <summary>What a floor code is for, which decides how the map's floor codes layer shows it</summary>
public enum FloorMarkKind
{
    Area,
    /// <summary>An area kept off the automap (mapdefs floors hidden-area-start)</summary>
    HiddenArea,
    Ambush,
    SecretExit,
    Trigger,
    /// <summary>A code that does something to the enemy on it (mapdefs floors actor-codes)</summary>
    EnemyCode,
}

/// <summary>
/// A plane 0 floor code as the map's floor codes layer and the palette's swatches show it. Area:
/// the area it is, counted from 0, or null; one with another use can be an area too (Wolf3D's
/// secret exit is area 0).
/// </summary>
public readonly record struct FloorMark(FloorMarkKind Kind, int? Area)
{
    /// <summary>What's written on its tiles: an area's number, or a letter for the others</summary>
    public string Label => Kind switch
    {
        FloorMarkKind.Ambush => "A",
        FloorMarkKind.SecretExit => "X",
        FloorMarkKind.Trigger => "T",
        FloorMarkKind.EnemyCode => "E",
        _ => $"{Area}",
    };

    /// <summary>Whether it's only an area, with no other use</summary>
    public bool IsArea => Kind is FloorMarkKind.Area or FloorMarkKind.HiddenArea;

    /// <summary>A code's mark, or null when it isn't a floor code. A special use goes before being an area.</summary>
    public static FloorMark? Of(MapFloorsTranslation floors, int code)
    {
        int? area = null;
        bool hidden = false;
        if (floors.AreaCount is { } count)
        {
            if (floors.AreaStart is { } start && code >= start && code < start + count)
                area = code - start;
            else if (floors.HiddenAreaStart is { } hiddenStart and > 0 && code >= hiddenStart && code < hiddenStart + count)
                (area, hidden) = (code - hiddenStart, true);
        }

        if (code == floors.Ambush)
            return new(FloorMarkKind.Ambush, area);
        if (code == floors.SecretExit)
            return new(FloorMarkKind.SecretExit, area);
        if (floors.Triggers?.ContainsKey(code) == true)
            return new(FloorMarkKind.Trigger, area);
        if (floors.ActorCodes?.ContainsKey(code) == true)
            return new(FloorMarkKind.EnemyCode, area);
        return area == null ? null : new(hidden ? FloorMarkKind.HiddenArea : FloorMarkKind.Area, area);
    }
}
