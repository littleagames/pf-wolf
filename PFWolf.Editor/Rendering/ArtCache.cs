using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PFWolf.Assets;
using PFWolf.Editor.Data;

namespace PFWolf.Editor.Rendering;

/// <summary>A picture as palette indices, row by row from the top; Opaque says which pixels show (null: every one)</summary>
public sealed record IndexedPicture(int Width, int Height, byte[] Indices, bool[]? Opaque);

/// <summary>
/// The game's wall textures and sprites as bitmaps in its palette, each made once
/// </summary>
public sealed class ArtCache(GameContent content) : IDisposable
{
    /// <summary>How many of a sprite's pixels make one of the game's (spritedefs' scale), 1 if there's no such sprite</summary>
    public double SpriteScale(string name) => content.Find<SpriteAsset>(name)?.Scale ?? 1;

    private readonly Dictionary<string, Bitmap?> _textures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Bitmap?> _sprites = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<byte, Bitmap?> _swatches = [];

    /// <summary>
    /// A class's sprite drawn through a color translation, each row through its band's table (a
    /// band's rows counted from the sprite's first row with anything drawn, as the game counts
    /// them); not kept, since the translation may be being edited
    /// </summary>
    public Bitmap? RecoloredThing(string className, SpriteTranslation translation)
    {
        if (content.ThingSprite(className) is not { Width: > 0, Height: > 0 } sprite)
            return null;
        int width = sprite.Width, height = sprite.Height;
        bool masked = sprite.OpacityMask.Length > 0;
        int top = Enumerable.Range(0, height).FirstOrDefault(y => !masked || Enumerable.Range(0, width).Any(x => sprite.OpacityMask[y * width + x] != 0));
        return MakeBitmap(width, height, (x, y) => translation.ForRow(y - top)[sprite.RawData[y * width + x]],
            masked ? (x, y) => sprite.OpacityMask[y * width + x] != 0 : null);
    }

    /// <summary>
    /// The colors a translation changes, side by side (up to 32 of them, evenly picked): each as
    /// it is over what it becomes; null when it changes none
    /// </summary>
    public Bitmap? RecolorStrip(SpriteTranslation translation)
    {
        var table = translation.Tables[^1];
        var changed = Enumerable.Range(0, 256).Where(i => table[i] != i).ToList();
        if (changed.Count == 0)
            return null;
        const int columns = 32, cell = 3, height = 16;
        var picked = changed.Count <= columns ? changed : [.. Enumerable.Range(0, columns).Select(i => changed[i * changed.Count / columns])];
        return MakeBitmap(picked.Count * cell, height, (x, y) => y < height / 2 ? (byte)picked[x / cell] : table[picked[x / cell]], null);
    }

    /// <summary>A 16x16 square of one of the palette's colors (the Colors page's)</summary>
    public Bitmap? Swatch(byte index)
    {
        const int size = 16;
        if (!_swatches.TryGetValue(index, out var swatch))
            _swatches[index] = swatch = MakeBitmap(size, size, (_, _) => index, null);
        return swatch;
    }

    /// <summary>A wall texture's bottom story (what a map tile shows), or null when there's no such texture</summary>
    public Bitmap? Texture(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;
        if (_textures.TryGetValue(name, out var bitmap))
            return bitmap;

        if (content.Find<TextureAsset>(name) is { } texture)
        {
            // Stored column by column
            var pixels = texture.BottomStory();
            int size = TextureAsset.StorySize;
            bitmap = MakeBitmap(size, size, (x, y) => pixels[x * size + y], null);
        }

        _textures[name] = bitmap;
        return bitmap;
    }

    /// <summary>A flat's see-through palette index (as the engine's FLATMASK and sprites have)</summary>
    public const byte FlatMask = 0xff;

    private readonly Dictionary<string, Bitmap?> _flats = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A texture as a flat (its bottom story, see-through where it's FlatMask), or null when there's no such texture</summary>
    public Bitmap? Flat(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;
        if (_flats.TryGetValue(name, out var bitmap))
            return bitmap;

        if (content.Find<TextureAsset>(name) is { } texture)
        {
            // Stored column by column
            var pixels = texture.BottomStory();
            int size = TextureAsset.StorySize;
            bitmap = MakeBitmap(size, size, (x, y) => pixels[x * size + y], (x, y) => pixels[x * size + y] != FlatMask);
        }

        _flats[name] = bitmap;
        return bitmap;
    }

    /// <summary>The picture a thing's class spawns with, or null when it has none</summary>
    public Bitmap? ThingSprite(string className)
    {
        if (_sprites.TryGetValue(className, out var bitmap))
            return bitmap;

        if (content.ThingSprite(className) is { Width: > 0, Height: > 0 } sprite)
        {
            int width = sprite.Width;
            bitmap = MakeBitmap(width, sprite.Height, (x, y) => sprite.RawData[y * width + x],
                sprite.OpacityMask.Length > 0 ? (x, y) => sprite.OpacityMask[y * width + x] != 0 : null);
        }

        _sprites[className] = bitmap;
        return bitmap;
    }

    /// <summary>
    /// A picture whole, as the art browser shows it: every story of a wall texture or flat, a
    /// sprite by its own name with its see-through pixels clear, a VGA picture; null when there's none
    /// </summary>
    public Bitmap? Whole(ArtKind kind, string name)
    {
        var key = (kind, name.ToLowerInvariant());
        if (_whole.TryGetValue(key, out var bitmap))
            return bitmap;

        // A movie shows its first frame
        if (kind == ArtKind.Movie)
            return _whole[key] = MovieFrames(name) is [var first, ..] ? first : null;

        Asset? asset = kind switch
        {
            ArtKind.Texture or ArtKind.Flat => content.Find<TextureAsset>(name),
            ArtKind.Sprite => content.Find<SpriteAsset>(name),
            _ => content.Find<GraphicAsset>(name),
        };
        bitmap = MakeWhole(kind, asset);
        _whole[key] = bitmap;
        return bitmap;
    }

    private readonly Dictionary<Asset, Bitmap?> _frames = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// An animation's frames drawn whole (as <see cref="Whole"/> draws a picture), first to last;
    /// empty when the name isn't an animation of that kind
    /// </summary>
    public IReadOnlyList<Bitmap?> AnimationFrames(ArtKind kind, string name)
    {
        if (kind == ArtKind.Movie)
            return MovieFrames(name);

        IEnumerable<Asset> frames = kind == ArtKind.Picture
            ? content.Assets.FindAnimation<GraphicAsset>(name)?.Frames.Select(frame => (Asset)frame.Asset) ?? []
            : kind is ArtKind.Texture or ArtKind.Flat
                ? content.Assets.FindAnimation<TextureAsset>(name)?.Frames.Select(frame => (Asset)frame.Asset) ?? []
                : [];
        return frames.Select(frame =>
        {
            // The frames themselves, not by name: a frame can have the animation's own name
            if (!_frames.TryGetValue(frame, out var bitmap))
                _frames[frame] = bitmap = MakeWhole(kind, frame);
            return bitmap;
        }).ToList();
    }

    private readonly Dictionary<string, IReadOnlyList<Bitmap?>> _movies = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A JAM movie's frames, drawn in the palette movies.yaml gives it (else the game's); empty when there's no such movie</summary>
    private IReadOnlyList<Bitmap?> MovieFrames(string name)
    {
        if (_movies.TryGetValue(name, out var cached))
            return cached;
        if (content.Find<JamMovieAsset>(name) is not { } movie)
            return _movies[name] = [];

        var info = content.Assets.FindInGamePackIfAny<MoviesAsset>("movies")?.Movies
            .FirstOrDefault(entry => entry.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
        IReadOnlyList<PaletteColor> palette = !string.IsNullOrEmpty(info?.Palette) && content.Find<Palette>(info.Palette) is { } own ? own.Colors : content.Palette;
        return _movies[name] = movie.DrawFrames()
            .Select(screen => (Bitmap?)Render(new IndexedPicture(JamMovieAsset.ScreenWidth, JamMovieAsset.ScreenHeight, screen, null), palette))
            .ToList();
    }

    private Bitmap? MakeWhole(ArtKind kind, Asset? asset)
    {
        Bitmap? bitmap = null;
        switch (kind)
        {
            case ArtKind.Texture or ArtKind.Flat when asset is TextureAsset { Width: > 0, Height: > 0 } texture:
            {
                // Stored column by column; a flat's FlatMask pixels are see-through
                int height = texture.Height;
                bitmap = MakeBitmap(texture.Width, height, (x, y) => texture.RawData[x * height + y],
                    kind == ArtKind.Flat ? (x, y) => texture.RawData[x * height + y] != FlatMask : null);
                break;
            }
            case ArtKind.Sprite when asset is SpriteAsset { Width: > 0, Height: > 0 } sprite:
            {
                int width = sprite.Width;
                bitmap = MakeBitmap(width, sprite.Height, (x, y) => sprite.RawData[y * width + x],
                    sprite.OpacityMask.Length > 0 ? (x, y) => sprite.OpacityMask[y * width + x] != 0 : null);
                break;
            }
            case ArtKind.Picture when asset is GraphicAsset { Width: > 0, Height: > 0 } picture:
            {
                int width = picture.Width;
                var mask = picture.OpacityMask;
                bitmap = MakeBitmap(width, picture.Height, (x, y) => picture.RawData[y * width + x],
                    mask is { Length: > 0 } ? (x, y) => mask[y * width + x] != 0 : null);
                break;
            }
        }
        return bitmap;
    }

    private readonly Dictionary<(ArtKind, string), Bitmap?> _whole = [];

    /// <summary>
    /// A surface's whole picture as RGBA rows from the top, for the 3D view: every story of a
    /// wall texture, or a thing's sprite with its see-through pixels clear; null when there's none
    /// </summary>
    public (int Width, int Height, byte[] Rgba)? Pixels(TextureRef texture)
    {
        switch (texture.Source)
        {
            case TextureSource.Picture when content.Find<GraphicAsset>(texture.Name) is { Width: > 0, Height: > 0 } picture:
            {
                // Stored row by row
                int width = picture.Width;
                return (width, picture.Height, MakeRgba(width, picture.Height, (x, y) => picture.RawData[y * width + x], null));
            }
            case TextureSource.Picture:
                return Pixels(texture with { Source = TextureSource.Texture });
            case TextureSource.Sky or TextureSource.FloorSky:
                return Pixels(texture with { Source = TextureSource.Picture });
            case TextureSource.Texture when content.Find<TextureAsset>(texture.Name) is { Width: > 0, Height: > 0 } wall:
            {
                // Stored column by column
                int width = wall.Width, height = wall.Height;
                return (width, height, MakeRgba(width, height, (x, y) => wall.RawData[x * height + y], null));
            }
            case TextureSource.Flat when content.Find<TextureAsset>(texture.Name) is { Width: > 0, Height: > 0 } flat:
            {
                // Stored column by column; FlatMask pixels take the floor or ceiling color, or are clear over a sky
                int width = flat.Width, height = flat.Height;
                var rgba = MakeRgba(width, height, (x, y) => flat.RawData[x * height + y], null);
                var fill = texture.Fill;
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        if (flat.RawData[x * height + y] != FlatMask)
                            continue;
                        int at = (y * width + x) * 4;
                        rgba[at] = (byte)(fill.X * 255);
                        rgba[at + 1] = (byte)(fill.Y * 255);
                        rgba[at + 2] = (byte)(fill.Z * 255);
                        rgba[at + 3] = (byte)(fill.W * 255);
                    }
                }
                return (width, height, rgba);
            }
            case TextureSource.Sprite or TextureSource.SpriteView when SpriteOf(texture) is { Width: > 0, Height: > 0 } sprite:
            {
                int width = sprite.Width;
                return (width, sprite.Height, MakeRgba(width, sprite.Height, (x, y) => sprite.RawData[y * width + x],
                    sprite.OpacityMask.Length > 0 ? (x, y) => sprite.OpacityMask[y * width + x] != 0 : null));
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// A surface's picture as <see cref="Pixels"/> has it, but by palette index for the 3D view to
    /// shade as the game does: the index in red, alpha 255 where it shows. A flat's see-through
    /// pixels take its fill color's nearest palette index (VideoManager.ParseColor's), or are clear.
    /// Not for skies (they're never shaded: <see cref="Pixels"/>).
    /// </summary>
    public (int Width, int Height, byte[] Rgba)? IndexedPixels(TextureRef texture)
    {
        switch (texture.Source)
        {
            case TextureSource.Texture when content.Find<TextureAsset>(texture.Name) is { Width: > 0, Height: > 0 } wall:
            {
                int width = wall.Width, height = wall.Height;
                return (width, height, MakeIndexRgba(width, height, (x, y) => wall.RawData[x * height + y], null));
            }
            case TextureSource.Flat when content.Find<TextureAsset>(texture.Name) is { Width: > 0, Height: > 0 } flat:
            {
                int width = flat.Width, height = flat.Height;
                var fill = texture.Fill;
                static byte Byte(float value) => (byte)Math.Clamp(MathF.Round(value * 255), 0, 255);
                byte fillIndex = new Palette { Colors = content.Palette }.ClosestIndex(Byte(fill.X), Byte(fill.Y), Byte(fill.Z));
                bool filled = fill.W > 0.5f;
                return (width, height, MakeIndexRgba(width, height,
                    (x, y) => flat.RawData[x * height + y] is var i && i == FlatMask ? fillIndex : i,
                    (x, y) => filled || flat.RawData[x * height + y] != FlatMask));
            }
            case TextureSource.Sprite or TextureSource.SpriteView when SpriteOf(texture) is { Width: > 0, Height: > 0 } sprite:
            {
                int width = sprite.Width;
                return (width, sprite.Height, MakeIndexRgba(width, sprite.Height, (x, y) => sprite.RawData[y * width + x],
                    sprite.OpacityMask.Length > 0 ? (x, y) => sprite.OpacityMask[y * width + x] != 0 : null));
            }
            default:
                return null;
        }
    }

    // A Sprite texture is a class's spawn sprite; a SpriteView one, a sprite by its own name
    private SpriteAsset? SpriteOf(TextureRef texture)
        => texture.Source == TextureSource.SpriteView ? content.SpriteNamed(texture.Name) : content.ThingSprite(texture.Name);

    private static byte[] MakeIndexRgba(int width, int height, Func<int, int, byte> index, Func<int, int, bool>? opaque)
    {
        var rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (opaque != null && !opaque(x, y))
                    continue;
                int at = (y * width + x) * 4;
                rgba[at] = index(x, y);
                rgba[at + 3] = 255;
            }
        }
        return rgba;
    }

    private byte[] MakeRgba(int width, int height, Func<int, int, byte> index, Func<int, int, bool>? opaque)
    {
        var palette = content.Palette;
        var rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (opaque != null && !opaque(x, y))
                    continue;
                var i = index(x, y);
                var color = i < palette.Length ? palette[i] : new PaletteColor(255, 0, 255);
                int at = (y * width + x) * 4;
                rgba[at] = color.Red;
                rgba[at + 1] = color.Green;
                rgba[at + 2] = color.Blue;
                rgba[at + 3] = 255;
            }
        }
        return rgba;
    }

    private WriteableBitmap MakeBitmap(int width, int height, Func<int, int, byte> index, Func<int, int, bool>? opaque)
    {
        var palette = content.Palette;
        var argb = new int[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (opaque != null && !opaque(x, y))
                    continue;   // transparent black, premultiplied
                var i = index(x, y);
                var color = i < palette.Length ? palette[i] : new PaletteColor(255, 0, 255);
                argb[y * width + x] = (255 << 24) | (color.Red << 16) | (color.Green << 8) | color.Blue;
            }
        }

        var bitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var buffer = bitmap.Lock())
        {
            for (int y = 0; y < height; y++)
                Marshal.Copy(argb, y * width, buffer.Address + y * buffer.RowBytes, width);
        }
        return bitmap;
    }

    /// <summary>
    /// A picture's palette indices row by row from the top, with which pixels show (null: all
    /// of them), for drawing in a palette other than the game's: the palette browser's preview
    /// </summary>
    public static IndexedPicture? Indexed(GameContent content, ArtKind kind, string name)
    {
        switch (kind)
        {
            case ArtKind.Texture or ArtKind.Flat when content.Find<TextureAsset>(name) is { Width: > 0, Height: > 0 } texture:
            {
                // Stored column by column; a flat's FlatMask pixels are see-through
                int width = texture.Width, height = texture.Height;
                var indices = new byte[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        indices[y * width + x] = texture.RawData[x * height + y];
                var opaque = kind == ArtKind.Flat && indices.Contains(FlatMask) ? indices.Select(index => index != FlatMask).ToArray() : null;
                return new IndexedPicture(width, height, indices, opaque);
            }
            case ArtKind.Sprite when content.Find<SpriteAsset>(name) is { Width: > 0, Height: > 0 } sprite:
                return new IndexedPicture(sprite.Width, sprite.Height, sprite.RawData.ToArray(),
                    sprite.OpacityMask.Length > 0 ? sprite.OpacityMask.Select(mask => mask != 0).ToArray() : null);
            case ArtKind.Picture when content.Find<GraphicAsset>(name) is { Width: > 0, Height: > 0 } picture:
                return new IndexedPicture(picture.Width, picture.Height, picture.RawData.ToArray(),
                    picture.OpacityMask is { Length: > 0 } mask ? mask.Select(value => value != 0).ToArray() : null);
            default:
                return null;
        }
    }

    /// <summary>
    /// Draws a picture in a palette. With <paramref name="highlight"/>, pixels of the colors it
    /// doesn't pick are dimmed to a dark grey, so the ones it picks stand out.
    /// </summary>
    public static WriteableBitmap Render(IndexedPicture picture, IReadOnlyList<PaletteColor> palette, Func<byte, bool>? highlight = null)
    {
        int width = picture.Width, height = picture.Height;
        var argb = new int[width * height];
        for (int i = 0; i < argb.Length; i++)
        {
            if (i >= picture.Indices.Length || picture.Opaque != null && (i >= picture.Opaque.Length || !picture.Opaque[i]))
                continue;   // transparent black, premultiplied
            var index = picture.Indices[i];
            var color = index < palette.Count ? palette[index] : new PaletteColor(255, 0, 255);
            if (highlight != null && !highlight(index))
            {
                int grey = (color.Red * 3 + color.Green * 6 + color.Blue) / 10 / 5 + 16;
                argb[i] = (255 << 24) | (grey << 16) | (grey << 8) | grey;
            }
            else
                argb[i] = (255 << 24) | (color.Red << 16) | (color.Green << 8) | color.Blue;
        }

        var bitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var buffer = bitmap.Lock())
        {
            for (int y = 0; y < height; y++)
                Marshal.Copy(argb, y * width, buffer.Address + y * buffer.RowBytes, width);
        }
        return bitmap;
    }

    public void Dispose()
    {
        foreach (var bitmap in _textures.Values.Concat(_sprites.Values).Concat(_whole.Values).Concat(_frames.Values).Concat(_swatches.Values))
            bitmap?.Dispose();
        _swatches.Clear();
        _textures.Clear();
        _sprites.Clear();
        _whole.Clear();
        _frames.Clear();
    }
}
