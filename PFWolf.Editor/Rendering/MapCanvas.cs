using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PFWolf.Constants;
using PFWolf.Editor.Data;
using PFWolf.Editor.Editing;
using PFWolf.Enums;
using Colors = Avalonia.Media.Colors;

namespace PFWolf.Editor.Rendering;

// Inside the namespace, so it beats the game's PFWolf.Point
using Point = Avalonia.Point;

/// <summary>A map tile the pointer is over, or none (-1, -1)</summary>
public sealed class TileEventArgs(int x, int y) : EventArgs
{
    public int X { get; } = x;
    public int Y { get; } = y;
    public bool IsNone => X < 0;
}

/// <summary>Drawn over a <see cref="MapCanvas"/>'s level (the demo browser's replay)</summary>
public interface IMapOverlay
{
    /// <summary>Draws over the level: <paramref name="toScreen"/> turns a spot in tiles into the canvas's pixels</summary>
    void Render(DrawingContext context, Func<double, double, Point> toScreen, double zoom);

    /// <summary>Something drawn changed: the canvas draws again</summary>
    event EventHandler? Changed;
}

/// <summary>
/// A level from above: walls and doors in their textures, things as their sprites, and the
/// other planes (flats, heights, tags, light zones) as numbered overlays. The left button works
/// the tools (through the <see cref="Controller"/>); the wheel zooms around the pointer (with Shift
/// it scrolls across, with Alt up and down), and dragging with the middle or right button pans;
/// a right click without a drag asks for the tile's menu (<see cref="TileContextRequested"/>).
/// </summary>
public sealed class MapCanvas : Control
{
    public static readonly StyledProperty<MapTiles?> TilesProperty = AvaloniaProperty.Register<MapCanvas, MapTiles?>(nameof(Tiles));
    public static readonly StyledProperty<ToolController?> ControllerProperty = AvaloniaProperty.Register<MapCanvas, ToolController?>(nameof(Controller));
    public static readonly StyledProperty<ArtCache?> ArtProperty = AvaloniaProperty.Register<MapCanvas, ArtCache?>(nameof(Art));
    public static readonly StyledProperty<bool> ShowWallsProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowWalls), true);
    public static readonly StyledProperty<bool> ShowThingsProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowThings), true);
    public static readonly StyledProperty<bool> ShowFlatsProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowFlats));
    public static readonly StyledProperty<bool> ShowHeightsProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowHeights));
    public static readonly StyledProperty<bool> ShowTagsProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowTags));
    public static readonly StyledProperty<bool> ShowZonesProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowZones));
    public static readonly StyledProperty<bool> ShowStoriesProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowStories));
    public static readonly StyledProperty<bool> ShowFloorCodesProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowFloorCodes));
    public static readonly StyledProperty<bool> ShowGridProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowGrid), true);
    public static readonly StyledProperty<Camera3D?> CameraProperty = AvaloniaProperty.Register<MapCanvas, Camera3D?>(nameof(Camera));
    public static readonly StyledProperty<bool> ShowCameraProperty = AvaloniaProperty.Register<MapCanvas, bool>(nameof(ShowCamera));
    public static readonly StyledProperty<IMapOverlay?> OverlayProperty = AvaloniaProperty.Register<MapCanvas, IMapOverlay?>(nameof(Overlay));

    static MapCanvas()
    {
        AffectsRender<MapCanvas>(TilesProperty, ArtProperty, ShowWallsProperty, ShowThingsProperty, ShowFlatsProperty,
            ShowHeightsProperty, ShowTagsProperty, ShowZonesProperty, ShowStoriesProperty, ShowFloorCodesProperty, ShowGridProperty, ShowCameraProperty, OverlayProperty);
        FocusableProperty.OverrideDefaultValue<MapCanvas>(true);
        ClipToBoundsProperty.OverrideDefaultValue<MapCanvas>(true);
    }

    public MapTiles? Tiles { get => GetValue(TilesProperty); set => SetValue(TilesProperty, value); }
    public ToolController? Controller { get => GetValue(ControllerProperty); set => SetValue(ControllerProperty, value); }
    public ArtCache? Art { get => GetValue(ArtProperty); set => SetValue(ArtProperty, value); }
    public bool ShowWalls { get => GetValue(ShowWallsProperty); set => SetValue(ShowWallsProperty, value); }
    public bool ShowThings { get => GetValue(ShowThingsProperty); set => SetValue(ShowThingsProperty, value); }
    public bool ShowFlats { get => GetValue(ShowFlatsProperty); set => SetValue(ShowFlatsProperty, value); }
    public bool ShowHeights { get => GetValue(ShowHeightsProperty); set => SetValue(ShowHeightsProperty, value); }
    public bool ShowTags { get => GetValue(ShowTagsProperty); set => SetValue(ShowTagsProperty, value); }
    public bool ShowZones { get => GetValue(ShowZonesProperty); set => SetValue(ShowZonesProperty, value); }

    /// <summary>The thing-story plane (plane 6): each tile's set story, with its number</summary>
    public bool ShowStories { get => GetValue(ShowStoriesProperty); set => SetValue(ShowStoriesProperty, value); }

    /// <summary>The floor codes (plane 0): each its own color and number, with a line where two areas meet without a door</summary>
    public bool ShowFloorCodes { get => GetValue(ShowFloorCodesProperty); set => SetValue(ShowFloorCodesProperty, value); }
    public bool ShowGrid { get => GetValue(ShowGridProperty); set => SetValue(ShowGridProperty, value); }

    /// <summary>The 3D view's camera, drawn on the map while <see cref="ShowCamera"/> is set; V puts it on the tile under the pointer</summary>
    public Camera3D? Camera { get => GetValue(CameraProperty); set => SetValue(CameraProperty, value); }
    public bool ShowCamera { get => GetValue(ShowCameraProperty); set => SetValue(ShowCameraProperty, value); }

    /// <summary>Drawn over the level, under the hover box</summary>
    public IMapOverlay? Overlay { get => GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }

    /// <summary>The pointer moved onto another tile, or off the map</summary>
    public event EventHandler<TileEventArgs>? TileHovered;

    /// <summary>The right button was clicked on a tile (pressed and let go without panning)</summary>
    public event EventHandler<TileEventArgs>? TileContextRequested;

    /// <summary>A tool's key letter was pressed over the map</summary>
    public event EventHandler<string>? ToolKeyPressed;

    private const double MinZoom = 2, MaxZoom = 128;

    // How far a wheel notch scrolls the map with Shift or Alt held, in pixels
    private const double WheelScroll = 64;

    // Screen pixels per tile, and where the map's top left corner is on screen
    private double _zoom = 12;
    private Point _origin;
    private bool _fitPending = true;

    // Panning with the middle or right button
    private Point? _dragStart;
    private Point _dragOrigin;
    // The right button is down and hasn't moved past ClickSlop pixels yet: let go, it's a click
    private bool _rightClick;
    private const double ClickSlop = 4;
    // The left button is down, working a tool
    private bool _toolDown;
    private (int X, int Y) _hover = (-1, -1);

    private static readonly IBrush Backdrop = new SolidColorBrush(Color.FromRgb(24, 24, 28));
    private static readonly IBrush FloorBrush = new SolidColorBrush(FloorCodeBrushes.FloorColor);
    private static readonly IBrush BuriedBrush = new SolidColorBrush(Color.FromArgb(170, 16, 16, 20));
    private static readonly IBrush UnknownBrush = new SolidColorBrush(Color.FromRgb(220, 40, 40));
    private static readonly IBrush MissingTextureBrush = new SolidColorBrush(Color.FromRgb(120, 120, 128));
    private static readonly IBrush BrokenBrush = new SolidColorBrush(Color.FromRgb(255, 140, 0));
    private static readonly IBrush MarkerBackBrush = new SolidColorBrush(Color.FromArgb(220, 24, 24, 28));
    private static readonly IPen UnknownMarkerPen = new Pen(UnknownBrush, 2);
    private static readonly IPen BrokenMarkerPen = new Pen(BrokenBrush, 2);
    private static readonly IBrush ThingDotBrush = new SolidColorBrush(Color.FromRgb(240, 200, 64));
    private static readonly IBrush StartBrush = new SolidColorBrush(Color.FromRgb(64, 220, 96));
    private static readonly IPen GridPen = new Pen(new SolidColorBrush(Color.FromArgb(48, 255, 255, 255)), 1);
    private static readonly IPen HoverPen = new Pen(Brushes.White, 2);
    private static readonly IPen TriggerPen = new Pen(new SolidColorBrush(Color.FromRgb(255, 160, 32)), 2, new DashStyle([2, 2], 0));
    private static readonly IPen MapEdgePen = new Pen(new SolidColorBrush(Color.FromArgb(96, 255, 255, 255)), 1);
    private static readonly IPen SelectionPen = new Pen(new SolidColorBrush(Color.FromRgb(80, 200, 255)), 2, new DashStyle([3, 2], 0));
    private static readonly IBrush SelectionBrush = new SolidColorBrush(Color.FromArgb(40, 80, 200, 255));
    private static readonly IBrush FacingBrush = new SolidColorBrush(Color.FromRgb(255, 90, 60));
    private static readonly IBrush PatrolBrush = new SolidColorBrush(Color.FromRgb(80, 220, 255));
    private static readonly IBrush SkillBadgeBrush = new SolidColorBrush(Color.FromArgb(200, 120, 60, 160));
    private static readonly IBrush AmbushBadgeBrush = new SolidColorBrush(Color.FromArgb(210, 180, 40, 40));
    private static readonly IBrush ZoneBadgeBrush = new SolidColorBrush(Color.FromArgb(170, 30, 30, 30));
    private static readonly IBrush BreakableBadgeBrush = new SolidColorBrush(Color.FromArgb(220, 190, 110, 30));
    private static readonly IBrush ParticlesBadgeBrush = new SolidColorBrush(Color.FromArgb(220, 200, 60, 170));
    private static readonly IBrush StoryBadgeBrush = new SolidColorBrush(Color.FromArgb(220, 40, 130, 70));
    private static readonly IPen WallSpritePen = new Pen(new SolidColorBrush(Color.FromRgb(196, 150, 90)), 3);
    private static readonly IPen WallSpriteTickPen = new Pen(new SolidColorBrush(Color.FromRgb(196, 150, 90)), 2);
    private static readonly IPen SwitchLinkPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 255, 220, 60)), 2);
    private static readonly IPen TagHighlightPen = new Pen(new SolidColorBrush(Color.FromRgb(255, 220, 60)), 2);
    private static readonly Typeface LabelFont = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TilesProperty)
        {
            _fitPending = true;
            SetHover(-1, -1);
        }
        else if (change.Property == ControllerProperty)
        {
            if (change.OldValue is ToolController old)
                old.Changed -= OnControllerChanged;
            if (change.NewValue is ToolController controller)
                controller.Changed += OnControllerChanged;
        }
        else if (change.Property == CameraProperty)
        {
            if (change.OldValue is Camera3D old)
                old.Changed -= OnCameraChanged;
            if (change.NewValue is Camera3D camera)
                camera.Changed += OnCameraChanged;
        }
        else if (change.Property == OverlayProperty)
        {
            if (change.OldValue is IMapOverlay old)
                old.Changed -= OnControllerChanged;
            if (change.NewValue is IMapOverlay overlay)
                overlay.Changed += OnControllerChanged;
        }
    }

    /// <summary>A spot in tiles on screen</summary>
    private Point ToScreen(double x, double y) => new(_origin.X + x * _zoom, _origin.Y + y * _zoom);

    /// <summary>
    /// Scrolls so a spot (in tiles) is in view, when it's near the edge or off it, zoomed in
    /// enough to follow it (the whole level is too small to)
    /// </summary>
    public void KeepInView(double x, double y)
    {
        if (Bounds.Width <= 0 || Tiles == null)
            return;
        if (_fitPending)
            Fit();
        const double FollowZoom = 16;
        var point = ToScreen(x, y);
        double margin = Math.Min(Bounds.Width, Bounds.Height) * 0.2;
        if (_zoom < FollowZoom || point.X < margin || point.Y < margin || point.X > Bounds.Width - margin || point.Y > Bounds.Height - margin)
        {
            _zoom = Math.Max(_zoom, FollowZoom);
            _origin = new Point(Bounds.Width / 2 - x * _zoom, Bounds.Height / 2 - y * _zoom);
            InvalidateVisual();
        }
    }

    private void OnCameraChanged(object? sender, EventArgs e)
    {
        if (ShowCamera)
            InvalidateVisual();
    }

    private void OnControllerChanged(object? sender, EventArgs e) => InvalidateVisual();

    /// <summary>Scrolls a tile to the middle, zooming in if the level's too small to make it out</summary>
    public void CenterOn(int x, int y)
    {
        if (_fitPending)
            Fit();
        _zoom = Math.Max(_zoom, 24);
        _origin = new Point(Bounds.Width / 2 - (x + 0.5) * _zoom, Bounds.Height / 2 - (y + 0.5) * _zoom);
        InvalidateVisual();
    }

    /// <summary>Zooms so the whole level fits, centred</summary>
    public void FitToView()
    {
        Fit();
        InvalidateVisual();
    }

    private void Fit()
    {
        if (Tiles is not { } tiles || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        _zoom = Math.Clamp(Math.Min(Bounds.Width / tiles.Width, Bounds.Height / tiles.Height) * 0.95, MinZoom, MaxZoom);
        _origin = new Point((Bounds.Width - tiles.Width * _zoom) / 2, (Bounds.Height - tiles.Height * _zoom) / 2);
        _fitPending = false;
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Backdrop, new Rect(Bounds.Size));
        if (Tiles is not { } tiles)
            return;
        if (_fitPending)
            Fit();

        // Only the tiles on screen
        int x0 = Math.Max(0, (int)Math.Floor(-_origin.X / _zoom)), y0 = Math.Max(0, (int)Math.Floor(-_origin.Y / _zoom));
        int x1 = Math.Min(tiles.Width - 1, (int)Math.Floor((Bounds.Width - _origin.X) / _zoom));
        int y1 = Math.Min(tiles.Height - 1, (int)Math.Floor((Bounds.Height - _origin.Y) / _zoom));

        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    DrawTile(context, tiles, x, y);
            if (ShowThings)
                DrawExtraThings(context, tiles);
        }

        // Flats are drawn in place of the floor (DrawTile); here only their numbers
        if (ShowFlats) DrawPlaneValues(context, tiles, MapConstants.FlatPlane, x0, y0, x1, y1, fill: false);
        if (ShowHeights) DrawPlaneValues(context, tiles, MapConstants.HeightPlane, x0, y0, x1, y1);
        if (ShowZones) DrawZones(context, tiles, x0, y0, x1, y1);
        if (ShowStories) DrawPlaneValues(context, tiles, MapConstants.StoryPlane, x0, y0, x1, y1);
        if (ShowTags)
        {
            DrawPlaneValues(context, tiles, MapConstants.TagPlane, x0, y0, x1, y1);
            DrawSwitchLinks(context, tiles);
        }

        if (ShowFloorCodes) DrawFloorCodes(context, tiles, x0, y0, x1, y1);

        // Links object-plane values make: all of them with the tags, else those of the tile under the pointer
        if (ShowTags || ShowThings && _hover.X >= 0)
            DrawObjectLinks(context, tiles, all: ShowTags);

        // Everything that shares the tag of the tile under the pointer
        if (_hover.X >= 0 && tiles[MapConstants.TagPlane, _hover.X, _hover.Y] is var hoverTag and not 0
            && tiles.TaggedTiles().TryGetValue(hoverTag, out var sameTag))
        {
            foreach (var (tx, ty) in sameTag)
                context.DrawRectangle(null, TagHighlightPen, TileRect(tx, ty).Deflate(1.5));
        }

        if (ShowGrid && _zoom >= 8)
        {
            for (int x = x0; x <= x1 + 1; x++)
                context.DrawLine(GridPen, new Point(_origin.X + x * _zoom, _origin.Y + y0 * _zoom), new Point(_origin.X + x * _zoom, _origin.Y + (y1 + 1) * _zoom));
            for (int y = y0; y <= y1 + 1; y++)
                context.DrawLine(GridPen, new Point(_origin.X + x0 * _zoom, _origin.Y + y * _zoom), new Point(_origin.X + (x1 + 1) * _zoom, _origin.Y + y * _zoom));
        }

        // Over the grid, so they aren't lost in it
        if (ShowFloorCodes) DrawFloorCodeEdges(context, tiles, x0, y0, x1, y1);

        context.DrawRectangle(null, MapEdgePen, new Rect(_origin, new Size(tiles.Width * _zoom, tiles.Height * _zoom)));
        Overlay?.Render(context, ToScreen, _zoom);
        if (Controller?.Selection is { } selection)
            DrawSelection(context, selection, x0, y0, x1, y1);
        if (_hover.X >= 0)
        {
            // What the tool would cover: the brush, the stamp, else the tile
            var area = Controller?.HoverArea(_hover.X, _hover.Y) ?? new Editing.TileRect(_hover.X, _hover.Y, _hover.X, _hover.Y);
            context.DrawRectangle(null, HoverPen, new Rect(_origin.X + area.Left * _zoom, _origin.Y + area.Top * _zoom, area.Width * _zoom, area.Height * _zoom));
        }
        if (ShowCamera && Camera is { } camera)
            DrawCamera(context, camera);
    }

    /// <summary>
    /// The selection tinted, edged where it meets what isn't selected; a rectangle as one box.
    /// Only the part on screen is drawn tile by tile.
    /// </summary>
    private void DrawSelection(DrawingContext context, TileSelection selection, int x0, int y0, int x1, int y1)
    {
        if (selection.IsRectangle)
        {
            var rect = new Rect(_origin.X + selection.Left * _zoom, _origin.Y + selection.Top * _zoom, selection.Width * _zoom, selection.Height * _zoom);
            context.DrawRectangle(SelectionBrush, SelectionPen, rect);
            return;
        }

        int left = Math.Max(x0, selection.Left), right = Math.Min(x1, selection.Right);
        int top = Math.Max(y0, selection.Top), bottom = Math.Min(y1, selection.Bottom);
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                if (!selection.Contains(x, y))
                    continue;
                var rect = TileRect(x, y);
                context.FillRectangle(SelectionBrush, rect);
                if (!selection.Contains(x, y - 1)) context.DrawLine(SelectionPen, rect.TopLeft, rect.TopRight);
                if (!selection.Contains(x, y + 1)) context.DrawLine(SelectionPen, rect.BottomLeft, rect.BottomRight);
                if (!selection.Contains(x - 1, y)) context.DrawLine(SelectionPen, rect.TopLeft, rect.BottomLeft);
                if (!selection.Contains(x + 1, y)) context.DrawLine(SelectionPen, rect.TopRight, rect.BottomRight);
            }
        }
    }

    private static readonly IBrush CameraBrush =new SolidColorBrush(Color.FromRgb(255, 120, 200));
    private static readonly IPen CameraPen = new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 120, 200)), 1.5);

    /// <summary>The 3D view's eye: a dot, and the edges of what it sees along the ground</summary>
    private void DrawCamera(DrawingContext context, Camera3D camera)
    {
        var eye = new Point(_origin.X + camera.Position.X * _zoom, _origin.Y + camera.Position.Z * _zoom);
        double reach = Math.Max(_zoom * 3, 30);

        // The view is wider than it is tall; about the editor's usual 3D pane
        double half = Math.Atan(Math.Tan(Camera3D.FieldOfViewY * Math.PI / 360) * 1.4);
        double yaw = camera.Yaw * Math.PI / 180;
        Point Toward(double angle) => new(eye.X + Math.Cos(angle) * reach, eye.Y - Math.Sin(angle) * reach);

        context.DrawLine(CameraPen, eye, Toward(yaw + half));
        context.DrawLine(CameraPen, eye, Toward(yaw - half));
        context.DrawLine(CameraPen, Toward(yaw + half), Toward(yaw - half));
        context.DrawEllipse(CameraBrush, null, eye, 5, 5);
    }

    private Rect TileRect(int x, int y) => new(_origin.X + x * _zoom, _origin.Y + y * _zoom, _zoom, _zoom);

    private static readonly IPen ExtraThingPen = new Pen(new SolidColorBrush(Color.FromRgb(120, 200, 255)), 1.5);
    private static readonly IPen PickedExtraThingPen = new Pen(Brushes.White, 2.5);

    /// <summary>
    /// A UWMF level's things the object plane can't hold (MapAsset.ExtraThings): each where it
    /// stands, its sprite (or a dot) in a blue ring, so they show apart from the plane's; the one
    /// the free-thing tool has picked in a white ring, with the way it faces
    /// </summary>
    private void DrawExtraThings(DrawingContext context, MapTiles tiles)
    {
        var things = tiles.Map.ExtraThings;
        int picked = Controller?.Tool == EditTool.FreeThing ? Controller.SelectedExtra : -1;
        for (int i = 0; i < things.Count; i++)
        {
            var thing = things[i];
            var rect = new Rect(_origin.X + (thing.X - 0.5) * _zoom, _origin.Y + (thing.Y - 0.5) * _zoom, _zoom, _zoom);
            if (!rect.Intersects(new Rect(Bounds.Size)))
                continue;
            if (_zoom >= 6 && Art?.ThingSprite(thing.Class) is { } sprite)
                context.DrawImage(sprite, new Rect(sprite.Size), rect);
            else
                context.DrawEllipse(ThingDotBrush, null, rect.Center, rect.Width * 0.2, rect.Height * 0.2);
            if (_zoom >= 10 && tiles.Content.IsRotating(thing.Class))
                context.DrawGeometry(thing.Patrol ? PatrolBrush : FacingBrush, null, FacingMark(rect, thing.Angle));
            context.DrawEllipse(null, i == picked ? PickedExtraThingPen : ExtraThingPen, rect.Center, rect.Width * 0.45, rect.Height * 0.45);
        }
    }

    private void DrawTile(DrawingContext context, MapTiles tiles, int x, int y)
    {
        var rect = TileRect(x, y);
        var kind = tiles.KindAt(x, y);

        if (!ShowWalls || kind == TileKind.Floor)
        {
            // With flats showing, the floor's own texture, over the floor where it's see-through
            context.FillRectangle(FloorBrush, rect);
            if (ShowFlats && kind == TileKind.Floor && tiles.FloorFlat(x, y) is { } flat && Art?.Flat(flat) is { } flatTexture)
                context.DrawImage(flatTexture, new Rect(flatTexture.Size), rect);
            // Its code's color, under the things so they stay clear
            if (ShowFloorCodes && tiles.FloorMarkAt(x, y) is { } mark)
                context.FillRectangle(FloorCodeBrushes.Tint(mark), rect);
        }

        if (ShowWalls)
        {
            switch (kind)
            {
                case TileKind.Wall:
                    var wall = tiles.Wall(x, y)!;
                    if (tiles.Diagonal(x, y) is { } diagonal)
                    {
                        // The solid half in the wall's texture, the open half as floor
                        context.FillRectangle(FloorBrush, rect);
                        using (context.PushGeometryClip(SolidHalf(rect, diagonal.Shape)))
                            DrawTexture(context, wall.North, rect);
                    }
                    else
                    {
                        DrawTexture(context, wall.North, rect);
                        if (Buried(tiles, x, y))
                            context.FillRectangle(BuriedBrush, rect);
                    }

                    // Its patch over it, the wall showing through where the patch is see-through
                    if (tiles.PatchDef(x, y) is { } patch && Art?.Flat(patch.Texture) is { } patchPicture)
                        context.DrawImage(patchPicture, new Rect(patchPicture.Size), rect);
                    else if (tiles.Patch(x, y) != 0 && tiles.PatchDef(x, y) == null && _zoom >= 12)
                        DrawBadge(context, rect, "?", UnknownBrush, bottom: true);     // a patch the mapdefs don't know

                    // A wall that breaks, to a hit or an action
                    if (_zoom >= 12 && tiles.IsBreakable(x, y))
                        DrawBadge(context, rect, "B", BreakableBadgeBrush, bottom: false);
                    break;

                case TileKind.Door:
                    // A strip through the middle of its tile, along the way it slides
                    context.FillRectangle(FloorBrush, rect);
                    var door = tiles.Door(x, y)!;
                    var strip = door.Vertical
                        ? new Rect(rect.X + rect.Width * 0.3, rect.Y, rect.Width * 0.4, rect.Height)
                        : new Rect(rect.X, rect.Y + rect.Height * 0.3, rect.Width, rect.Height * 0.4);
                    DrawTexture(context, door.Vertical ? door.East : door.North, strip);
                    break;

                case TileKind.Unknown:
                    context.FillRectangle(UnknownBrush, rect);
                    break;
            }
        }

        if (!ShowThings)
            return;

        if (tiles.Thing(x, y) is { } thing)
        {
            var content = tiles.Content;
            if (content.IsWallSprite(thing.Class))
                DrawWallSprite(context, rect, thing.Angles, content.WallSpriteOffset(thing.Class));
            else if (content.BrokenThingReason(thing.Class) != null)
                DrawMarker(context, rect, "!", BrokenBrush, BrokenMarkerPen);
            else if (Art?.ThingSprite(thing.Class) is { } sprite)
            {
                if (_zoom >= 6)
                    context.DrawImage(sprite, new Rect(sprite.Size), rect);
                else
                    context.DrawEllipse(ThingDotBrush, null, rect.Center, rect.Width * 0.2, rect.Height * 0.2);

                // Which way an enemy faces, and whether it patrols
                if (_zoom >= 10 && content.IsRotating(thing.Class))
                    context.DrawGeometry(thing.Patrol != 0 ? PatrolBrush : FacingBrush, null, FacingMark(rect, thing.Angles));
            }
            else
            {
                // Nothing to see in the game (a patrol point): the way it points
                context.DrawGeometry(ThingDotBrush, null, Arrow(rect.Deflate(rect.Width * 0.2), thing.Angles));
            }

            // One that throws particles out (actordefs particles, or a state's)
            if (_zoom >= 12 && content.RunsParticles(thing.Class))
                DrawBadge(context, rect, "*", ParticlesBadgeBrush, bottom: false);

            // The skills it's on, when it's not on all of them
            if (thing.MinSkill > 0 && _zoom >= 16)
                DrawBadge(context, rect, (thing.MinSkill + 1).ToString(CultureInfo.InvariantCulture) + "+", SkillBadgeBrush, bottom: true);

            // The story it stands on, when it isn't the player's (plane 6, or the floor under it)
            if (_zoom >= 16 && tiles.ThingStory(x, y) is var story && story != tiles.PlayerStory)
                DrawBadge(context, rect, "s" + story.ToString(CultureInfo.InvariantCulture), StoryBadgeBrush, bottom: true, left: true);
        }
        else if (tiles.IsValueTile(x, y))
        {
            // The value of the code or link west of it
            if (_zoom >= 12)
                DrawBadge(context, rect, "+", CodeBadgeBrush, bottom: true);
        }
        else if (tiles.MapInfoKind(tiles[1, x, y]) is { } code)
        {
            if (_zoom >= 12)
                DrawBadge(context, rect, CodeGlyph(code), CodeBadgeBrush, bottom: true);
        }
        else if (tiles.PlayerStart(x, y) is { } start)
            context.DrawGeometry(StartBrush, null, Arrow(rect, start.Angles));
        else if (tiles.Trigger(x, y) is not null)
            context.DrawRectangle(null, TriggerPen, rect.Deflate(2));
        else if (!tiles.ObjectKnown(x, y))
            DrawMarker(context, rect, "?", UnknownBrush, UnknownMarkerPen);

        // An ambush floor: whoever stands on it waits deaf until they see the player (the floor
        // codes layer marks it its own way)
        if (ShowWalls && !ShowFloorCodes && _zoom >= 12 && tiles.IsAmbush(x, y))
            DrawBadge(context, rect, "A", AmbushBadgeBrush, bottom: false);
    }

    /// <summary>A map-info code's badge letter: colors, flats, a link, a hint, a value, or other</summary>
    private static string CodeGlyph(string kind)
    {
        if (Assets.MapInfoCodes.HintText(kind) != null)
            return "H";
        return kind.ToLowerInvariant() switch
        {
            Assets.MapInfoCodes.CeilingFloorColors => "C",
            Assets.MapInfoCodes.CeilingFloorFlats => "F",
            Assets.MapInfoCodes.TagLink => "L",
            Assets.MapInfoCodes.Value => "V",
            _ => "#",
        };
    }

    /// <summary>
    /// A line from each tile that names another by its object-plane value (a switch link, a smart
    /// switch, a teleporter, an enemy's link) to that tile: all of them, or only those to and from
    /// the tile under the pointer
    /// </summary>
    private void DrawObjectLinks(DrawingContext context, MapTiles tiles, bool all)
    {
        foreach (var link in tiles.Links())
        {
            if (!link.OnThisFloor || link.ToX >= tiles.Width || link.ToY >= tiles.Height)
                continue;
            bool hovered = (link.X, link.Y) == _hover || (link.ToX, link.ToY) == _hover || (link.ValueX, link.ValueY) == _hover;
            if (!all && !hovered)
                continue;

            var pen = hovered ? LinkHoverPen : LinkPens[(int)link.Kind % LinkPens.Length];
            var to = TileRect(link.ToX, link.ToY).Center;
            context.DrawLine(pen, TileRect(link.X, link.Y).Center, to);
            context.DrawEllipse(pen.Brush, null, to, 3, 3);
        }
    }

    // A color for each kind of link (ObjectLinkKind's order), and the one for those of the tile under the pointer
    private static readonly IPen[] LinkPens =
    [
        new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 140, 60)), 2),
        new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 100, 200)), 2),
        new Pen(new SolidColorBrush(Color.FromArgb(150, 120, 220, 120)), 1.5),
        new Pen(new SolidColorBrush(Color.FromArgb(200, 120, 160, 255)), 2),
        new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 80, 80)), 2),
        new Pen(new SolidColorBrush(Color.FromArgb(200, 80, 230, 230)), 2),
    ];
    private static readonly IPen LinkHoverPen = new Pen(new SolidColorBrush(Color.FromRgb(255, 255, 255)), 2.5);
    private static readonly IBrush CodeBadgeBrush = new SolidColorBrush(Color.FromArgb(210, 40, 110, 150));

    /// <summary>A small labelled box in a corner of the tile: top left, bottom right, or (<paramref name="left"/>) bottom left</summary>
    private void DrawBadge(DrawingContext context, Rect rect, string label, IBrush background, bool bottom, bool left = false)
    {
        var text = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, LabelFont,
            Math.Clamp(_zoom * 0.28, 8, 13), Brushes.White);
        var box = new Rect(bottom && !left ? rect.Right - text.Width - 4 : rect.X + 1, bottom ? rect.Bottom - text.Height - 1 : rect.Y + 1,
            text.Width + 3, text.Height);
        context.FillRectangle(background, box);
        context.DrawText(text, new Point(box.X + 1.5, box.Y));
    }

    /// <summary>
    /// An object-plane value that shows nothing: a box inset in the tile with its glyph ("?" for a
    /// code the mapdefs don't know, "!" for a thing whose class or sprite is missing); just the box
    /// when the tile's too small for the glyph
    /// </summary>
    private void DrawMarker(DrawingContext context, Rect rect, string glyph, IBrush brush, IPen pen)
    {
        var box = rect.Deflate(Math.Max(1, rect.Width * 0.15));
        context.FillRectangle(MarkerBackBrush, box);
        context.DrawRectangle(null, pen, box);
        if (_zoom < 10)
            return;

        var text = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, LabelFont, box.Height * 0.8, brush);
        context.DrawText(text, new Point(box.Center.X - text.Width / 2, box.Center.Y - text.Height / 2));
    }

    /// <summary>A notch on the tile's edge the way the thing faces (0 east, 90 north)</summary>
    private static StreamGeometry FacingMark(Rect rect, int angles)
    {
        double radians = angles * Math.PI / 180, r = rect.Width / 2;
        Point At(double angle, double length) => new(rect.Center.X + Math.Cos(angle) * length, rect.Center.Y - Math.Sin(angle) * length);
        return Polygon([At(radians, r), At(radians + 0.45, r * 0.62), At(radians - 0.45, r * 0.62)]);
    }

    /// <summary>
    /// A wall sprite's panel: across the tile, at right angles to the way it faces, moved
    /// toward its front by its offset (32 texels is the tile's edge), with a tick on its front
    /// </summary>
    private void DrawWallSprite(DrawingContext context, Rect rect, int angles, int offset)
    {
        double radians = angles * Math.PI / 180;
        var front = new Vector(Math.Cos(radians), -Math.Sin(radians));
        var along = new Vector(-front.Y, front.X);
        var middle = rect.Center + front * (offset / 64.0 * rect.Width);
        double half = rect.Width * (angles % 90 == 0 ? 0.5 : 0.7071);

        using (context.PushClip(rect))
        {
            context.DrawLine(WallSpritePen, middle - along * half, middle + along * half);
            context.DrawLine(WallSpriteTickPen, middle, middle + front * rect.Width * 0.18);
        }
    }

    /// <summary>
    /// The light zones: each tile dimmed to its zone's light and tinted with its color, with the
    /// zone's number when there's room
    /// </summary>
    private void DrawZones(DrawingContext context, MapTiles tiles, int x0, int y0, int x1, int y1)
    {
        var zones = tiles.Zones;
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                int id = tiles[MapConstants.ZonePlane, x, y];
                if (id == 0)
                    continue;

                var rect = TileRect(x, y);
                context.FillRectangle(ZoneBrush(zones.GetValueOrDefault(id)), rect);
                if (_zoom >= 40)
                    DrawBadge(context, rect, $"z{id}", ZoneBadgeBrush, bottom: false);
            }
        }
    }

    private readonly Dictionary<ZoneProperties, IBrush> _zoneBrushes = [];
    private static readonly IBrush UndefinedZoneBrush = new SolidColorBrush(Color.FromArgb(90, 255, 0, 255));

    private IBrush ZoneBrush(ZoneProperties? zone)
    {
        if (zone == null)
            return UndefinedZoneBrush;     // a zone game-info doesn't define: lit as the level
        if (_zoneBrushes.TryGetValue(zone, out var brush))
            return brush;

        // Dark as the zone is dark, in its tint
        double light = Math.Clamp(zone.Light ?? 255, 0, 255) / 255.0;
        var tint = TryParseColor(zone.Color) ?? Colors.White;
        byte alpha = (byte)Math.Clamp(40 + (1 - light) * 180, 0, 230);
        var color = Color.FromArgb(alpha, (byte)(tint.R * light), (byte)(tint.G * light), (byte)(tint.B * light));
        return _zoneBrushes[zone] = new SolidColorBrush(color);
    }

    private static Color? TryParseColor(string? text)
        => !string.IsNullOrWhiteSpace(text) && Color.TryParse(text.Trim(), out var color) ? color : null;

    /// <summary>
    /// A line from each switch, trigger and breakable wall with actions to everything that shares
    /// its tag: what it sets off
    /// </summary>
    private void DrawSwitchLinks(DrawingContext context, MapTiles tiles)
    {
        var tagged = tiles.TaggedTiles();
        foreach (var (tag, tagTiles) in tagged)
        {
            foreach (var (sx, sy) in tagTiles.Where(tile => tiles.ActsOnTag(tile.X, tile.Y)))
            {
                var from = TileRect(sx, sy).Center;
                foreach (var (tx, ty) in tagTiles)
                {
                    if ((tx, ty) == (sx, sy))
                        continue;
                    var to = TileRect(tx, ty).Center;
                    context.DrawLine(SwitchLinkPen, from, to);
                    context.DrawEllipse(SwitchLinkPen.Brush, null, to, 3, 3);
                }
            }
        }
    }

    /// <summary>
    /// A wall with walls (or the map's edge) all round, which no one in the level can see: drawn
    /// dimmed, so the level's shape shows through the solid mass around it
    /// </summary>
    private static bool Buried(MapTiles tiles, int x, int y)
    {
        bool Solid(int tx, int ty) => tx < 0 || ty < 0 || tx >= tiles.Width || ty >= tiles.Height || tiles.KindAt(tx, ty) == TileKind.Wall;
        return Solid(x - 1, y) && Solid(x + 1, y) && Solid(x, y - 1) && Solid(x, y + 1);
    }

    private void DrawTexture(DrawingContext context, string name, Rect rect)
    {
        if (Art?.Texture(name) is { } texture)
            context.DrawImage(texture, new Rect(texture.Size), rect);
        else
            context.FillRectangle(MissingTextureBrush, rect);
    }

    /// <summary>The wall's solid triangle: its solid corner and the two corners beside it</summary>
    private static StreamGeometry SolidHalf(Rect rect, WallShape shape)
    {
        var corners = shape switch
        {
            WallShape.SolidNW => new[] { rect.TopLeft, rect.TopRight, rect.BottomLeft },
            WallShape.SolidNE => new[] { rect.TopRight, rect.BottomRight, rect.TopLeft },
            WallShape.SolidSW => new[] { rect.BottomLeft, rect.TopLeft, rect.BottomRight },
            WallShape.SolidSE => new[] { rect.BottomRight, rect.BottomLeft, rect.TopRight },
            _ => new[] { rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft },
        };
        return Polygon(corners);
    }

    /// <summary>An arrow across the tile pointing the way the game's angle does (0 east, 90 north)</summary>
    private static StreamGeometry Arrow(Rect rect, int angles)
    {
        double radians = angles * Math.PI / 180, r = rect.Width * 0.4;
        Point At(double angle, double length) => new(rect.Center.X + Math.Cos(angle) * length, rect.Center.Y - Math.Sin(angle) * length);
        return Polygon([At(radians, r), At(radians + 2.5, r), At(radians + Math.PI, r * 0.3), At(radians - 2.5, r)]);
    }

    private static StreamGeometry Polygon(Point[] points)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(points[0], true);
        foreach (var point in points.Skip(1))
            g.LineTo(point);
        g.EndFigure(true);
        return geometry;
    }

    private static readonly IPen HiddenAreaPen = new Pen(new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)), 1);
    private static readonly IBrush AreasMeetBrush = new SolidColorBrush(Color.FromRgb(255, 40, 220));
    private static readonly IPen SameCodePen = new Pen(Brushes.White, 2);
    private static readonly IPen SameCodeBackPen = new Pen(new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)), 4);

    /// <summary>
    /// The floor codes over their colors (DrawTile puts those down): each area's number or special
    /// code's letter when there's room, and a hatch on the areas hidden from the automap
    /// </summary>
    private void DrawFloorCodes(DrawingContext context, MapTiles tiles, int x0, int y0, int x1, int y1)
    {
        // Another plane's numbers go in the middle: the codes make way for them at the top
        bool atTop = ShowFlats || ShowHeights || ShowStories || ShowTags;
        var labels = new Dictionary<string, (FormattedText Text, FormattedText Shadow)>();
        FormattedText Label(string label, IBrush brush) => new(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            LabelFont, atTop ? Math.Clamp(_zoom * 0.28, 8, 13) : Math.Clamp(_zoom * 0.4, 8, 18), brush);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                if (tiles.FloorMarkAt(x, y) is not { } mark)
                    continue;

                var rect = TileRect(x, y);
                if (mark.Kind == FloorMarkKind.HiddenArea && _zoom >= 6)
                {
                    context.DrawLine(HiddenAreaPen, new Point(rect.X, rect.Center.Y), new Point(rect.Center.X, rect.Y));
                    context.DrawLine(HiddenAreaPen, rect.BottomLeft, rect.TopRight);
                    context.DrawLine(HiddenAreaPen, new Point(rect.Center.X, rect.Bottom), new Point(rect.Right, rect.Center.Y));
                }
                if (_zoom < (mark.IsArea ? 20 : 12))
                    continue;

                // A thing isn't written over: an area's color says enough, a special code goes in the corner
                if (ShowThings && tiles.Thing(x, y) != null)
                {
                    if (!mark.IsArea)
                        DrawBadge(context, rect, mark.Label, FloorCodeBrushes.Swatch(mark), bottom: false);
                    continue;
                }

                if (!labels.TryGetValue(mark.Label, out var label))
                    labels[mark.Label] = label = (Label(mark.Label, Brushes.White), Label(mark.Label, Brushes.Black));
                var at = new Point(rect.Center.X - label.Text.Width / 2, atTop ? rect.Y + 1 : rect.Center.Y - label.Text.Height / 2);
                context.DrawText(label.Shadow, at + new Point(1, 1));
                context.DrawText(label.Text, at);
            }
        }
    }

    /// <summary>
    /// A bright line where two areas meet with no door between (usually a slip of the brush), and
    /// an outline round every tile with the floor code of the one under the pointer
    /// </summary>
    private void DrawFloorCodeEdges(DrawingContext context, MapTiles tiles, int x0, int y0, int x1, int y1)
    {
        var meetPen = new Pen(AreasMeetBrush, Math.Clamp(_zoom * 0.2, 1, 4));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                var rect = TileRect(x, y);
                if (tiles.AreasMeet(x, y, x + 1, y)) context.DrawLine(meetPen, rect.TopRight, rect.BottomRight);
                if (tiles.AreasMeet(x, y, x, y + 1)) context.DrawLine(meetPen, rect.BottomLeft, rect.BottomRight);
            }
        }

        if (_hover.X < 0 || tiles.FloorMarkAt(_hover.X, _hover.Y) == null)
            return;
        int code = tiles[0, _hover.X, _hover.Y];
        bool Same(int x, int y) => x >= 0 && y >= 0 && x < tiles.Width && y < tiles.Height && tiles[0, x, y] == code;
        // The dark line under all of them first, so it doesn't cut into the light one at the corners
        foreach (var pen in new[] { SameCodeBackPen, SameCodePen })
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (!Same(x, y))
                        continue;
                    var rect = TileRect(x, y);
                    if (!Same(x, y - 1)) context.DrawLine(pen, rect.TopLeft, rect.TopRight);
                    if (!Same(x, y + 1)) context.DrawLine(pen, rect.BottomLeft, rect.BottomRight);
                    if (!Same(x - 1, y)) context.DrawLine(pen, rect.TopLeft, rect.BottomLeft);
                    if (!Same(x + 1, y)) context.DrawLine(pen, rect.TopRight, rect.BottomRight);
                }
            }
        }
    }

    /// <summary>A plane's non-zero values: each value its own color, with its number when there's room</summary>
    private void DrawPlaneValues(DrawingContext context, MapTiles tiles, int plane, int x0, int y0, int x1, int y1, bool fill = true)
    {
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                int value = tiles[plane, x, y];
                if (value == 0)
                    continue;

                var rect = TileRect(x, y);
                if (fill)
                    context.FillRectangle(ValueBrush(plane, value), rect);
                if (_zoom < 20)
                    continue;

                // Flats read as floor/ceiling indices, heights as stories (3-5, 1-2,4-8)
                var label = plane switch
                {
                    MapConstants.FlatPlane => $"{value & 0xff}/{value >> 8}",
                    MapConstants.HeightPlane => PFWolf.Definitions.StoryBlocks.Format(value),
                    MapConstants.StoryPlane => "s" + value.ToString(CultureInfo.InvariantCulture),
                    _ => value.ToString(CultureInfo.InvariantCulture),
                };
                double size = Math.Min(_zoom * 0.35, 16) * (label.Length > 4 ? 0.65 : 1);
                var text = new FormattedText(label, CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, LabelFont, size, Brushes.White);
                context.DrawText(text, new Point(rect.Center.X - text.Width / 2, rect.Center.Y - text.Height / 2));
            }
        }
    }

    private readonly Dictionary<(int, int), IBrush> _valueBrushes = [];

    private IBrush ValueBrush(int plane, int value)
    {
        if (!_valueBrushes.TryGetValue((plane, value), out var brush))
        {
            // Spread the hues so neighbouring values look different
            double hue = (value * 0.618034 + plane * 0.17) % 1.0;
            var color = HsvColor.ToRgb(hue * 360, 0.75, 0.9);
            _valueBrushes[(plane, value)] = brush = new SolidColorBrush(Color.FromArgb(110, color.R, color.G, color.B));
        }
        return brush;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        var point = e.GetCurrentPoint(this);
        var position = point.Position;

        if (point.Properties.IsLeftButtonPressed && Controller != null && !e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            var (x, y) = SpotAt(position);
            _toolDown = true;
            e.Pointer.Capture(this);
            Controller.SelectMode = SelectModeFor(e.KeyModifiers);
            Controller.Constrain = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            Controller.PressAt(x, y);
        }
        else
        {
            // Middle or right button (or Alt with the left): pan
            _dragStart = position;
            _dragOrigin = _origin;
            _rightClick = point.Properties.IsRightButtonPressed;
            e.Pointer.Capture(this);
        }
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_toolDown)
        {
            _toolDown = false;
            Controller?.Release();
        }

        // A right press that didn't pan: the tile's right-click menu
        bool menu = _rightClick && e.InitialPressMouseButton == MouseButton.Right;
        _rightClick = false;
        _dragStart = null;
        e.Pointer.Capture(null);
        if (menu && Tiles is { } tiles && TileAt(e.GetPosition(this)) is var (x, y) && x >= 0 && y >= 0 && x < tiles.Width && y < tiles.Height)
        {
            TileContextRequested?.Invoke(this, new TileEventArgs(x, y));
            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_toolDown)
        {
            _toolDown = false;
            Controller?.Release();
        }
        _dragStart = null;
        _rightClick = false;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var position = e.GetPosition(this);
        if (_dragStart is { } start)
        {
            var moved = position - start;
            if (Math.Abs(moved.X) > ClickSlop || Math.Abs(moved.Y) > ClickSlop)
                _rightClick = false;
            _origin = _dragOrigin + moved;
            InvalidateVisual();
        }

        UpdateHover(position);
        if (Controller != null && (_toolDown || Controller.IsPasting))
        {
            var (x, y) = SpotAt(position);
            Controller.Constrain = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            Controller.MoveAt(x, y);
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_dragStart == null && !_toolDown)
            SetHover(-1, -1);
    }

    /// <summary>Shift adds to the selection, Ctrl takes from it</summary>
    private static SelectMode SelectModeFor(KeyModifiers modifiers)
        => modifiers.HasFlag(KeyModifiers.Shift) ? SelectMode.Add
            : modifiers.HasFlag(KeyModifiers.Control) ? SelectMode.Subtract
            : SelectMode.Replace;

    /// <summary>Where a point is on the level, in tiles with their fractions (which may be off it)</summary>
    private (double X, double Y) SpotAt(Point position)
        => ((position.X - _origin.X) / _zoom, (position.Y - _origin.Y) / _zoom);

    /// <summary>The tile under a point, which may be off the level</summary>
    private (int X, int Y) TileAt(Point position)
        => ((int)Math.Floor((position.X - _origin.X) / _zoom), (int)Math.Floor((position.Y - _origin.Y) / _zoom));

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var position = e.GetPosition(this);

        // Shift scrolls across, Alt up and down (a sideways wheel or touchpad scrolls across too)
        bool across = e.KeyModifiers.HasFlag(KeyModifiers.Shift) || e.Delta.Y == 0;
        if (across || e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            // Some mice and drivers send a Shift+wheel turn as a sideways one already
            double turn = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
            _origin += across ? new Vector(turn * WheelScroll, 0) : new Vector(0, turn * WheelScroll);
            InvalidateVisual();
            UpdateHover(position);
            e.Handled = true;
            return;
        }

        var zoom = Math.Clamp(_zoom * Math.Pow(1.2, e.Delta.Y), MinZoom, MaxZoom);

        // Keep the point under the pointer where it is
        _origin = position - (position - _origin) * (zoom / _zoom);
        _zoom = zoom;
        InvalidateVisual();
        UpdateHover(position);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        e.Handled = true;
        if (EditKeys.Transform(e.Key, e.KeyModifiers) is { } transform)
        {
            Controller?.Transform(transform);
            return;
        }
        switch (e.Key)
        {
            case Key.Home:
                FitToView();
                break;
            case Key.C when ctrl:
                Controller?.Copy();
                break;
            case Key.X when ctrl:
                Controller?.Cut();
                break;
            case Key.V when ctrl:
                Controller?.StartPaste(Math.Max(_hover.X, 0), Math.Max(_hover.Y, 0));
                break;
            case Key.A when ctrl:
                Controller?.SelectAll();
                break;
            case Key.D when ctrl:
                Controller?.Duplicate();
                break;
            case Key.Left or Key.Right or Key.Up or Key.Down when e.KeyModifiers == KeyModifiers.None:
                var (dx, dy) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, -1), _ => (0, 1) };
                Controller?.Nudge(dx, dy);
                break;
            case Key.Delete:
                Controller?.Delete();
                break;
            case Key.Escape:
                Controller?.Escape();
                break;
            case Key.V when e.KeyModifiers == KeyModifiers.None && ShowCamera && _hover.X >= 0:
                // The 3D view's camera onto the tile, still facing the same way
                Camera?.PlaceOn(_hover.X, _hover.Y, Camera.Yaw, Tiles is { } placed ? placed.PlayerStory - 1 : 0);
                break;
            case >= Key.A and <= Key.Z when e.KeyModifiers == KeyModifiers.None:
                ToolKeyPressed?.Invoke(this, e.Key.ToString());
                break;
            default:
                e.Handled = false;
                break;
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (e.PreviousSize.Width <= 0)
            _fitPending = true;
    }

    private void UpdateHover(Point position)
    {
        if (Tiles is not { } tiles)
            return;

        int x = (int)Math.Floor((position.X - _origin.X) / _zoom), y = (int)Math.Floor((position.Y - _origin.Y) / _zoom);
        if (x < 0 || y < 0 || x >= tiles.Width || y >= tiles.Height)
            x = y = -1;
        SetHover(x, y);
    }

    private void SetHover(int x, int y)
    {
        if (_hover == (x, y))
            return;
        _hover = (x, y);
        InvalidateVisual();
        TileHovered?.Invoke(this, new TileEventArgs(x, y));
    }
}
