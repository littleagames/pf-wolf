using System.Runtime.InteropServices;
using PFWolf.Assets;
using PFWolf.Managers;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// spritedefs' scales in the game's drawing: a sprite of N times the pixels at scale N draws
/// exactly as the sprite it was blown up from. docs/dev/hires-textures-plan.md, Sprites.
/// </summary>
public class HiResSpriteDrawingTests
{
    private const int Width = 160, Height = 120;

    private byte[] _screen = null!;
    private GCHandle _pinned;
    private RenderState _render = null!;
    private VideoManager _video = null!;

    private static readonly byte[] Unshaded = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

    [SetUp]
    public void MakeScreen()
    {
        _screen = new byte[Width * Height];
        _pinned = GCHandle.Alloc(_screen, GCHandleType.Pinned);
        _video = new VideoManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")))
        {
            BufferPitch = Width,
            YLookup = Enumerable.Range(0, Height).Select(y => (uint)(y * Width)).ToArray(),
        };
        _render = new RenderState(new TextureAsset { RawData = new byte[64 * 64] }, Unshaded)
        {
            VbufPtr = _pinned.AddrOfPinnedObject(),
            ScreenOfs = 0,
            ViewWidth = Width,
            ViewHeight = Height,
            BaseCenterY = Height / 2,
            WallHeight = new short[Width],
        };
    }

    [TearDown]
    public void Unpin() => _pinned.Free();

    // 64x64 of colors 1-200 with a see-through checker of holes, and an odd shape (a sloping edge)
    private static SpriteAsset Sprite(bool offset = false)
    {
        var rng = new Random(7);
        var raw = new byte[64 * 64];
        var mask = new byte[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                raw[y * 64 + x] = (byte)rng.Next(1, 200);
                mask[y * 64 + x] = (byte)(x + y / 2 > 8 && x < 60 - y / 3 && (x * y) % 7 != 0 ? 1 : 0);
            }
        return new SpriteAsset { Width = 64, Height = 64, RawData = raw, OpacityMask = mask, HasOffset = offset, Offset = new Point { X = 20, Y = 50 } };
    }

    // Each pixel made n x n, at scale n (its offset, if any, n times as far)
    private static SpriteAsset BlownUp(SpriteAsset sprite, int n)
    {
        int w = sprite.Width * n, h = sprite.Height * n;
        var raw = new byte[w * h];
        var mask = new byte[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                raw[y * w + x] = sprite.RawData[y / n * sprite.Width + x / n];
                mask[y * w + x] = sprite.OpacityMask[y / n * sprite.Width + x / n];
            }
        return sprite with
        {
            Width = (short)w, Height = (short)h, RawData = raw, OpacityMask = mask, Scale = n,
            Offset = new Point { X = sprite.Offset.X * n, Y = sprite.Offset.Y * n },
        };
    }

    private byte[] Draw(SpriteAsset sprite, Action<SpriteScaler> draw)
    {
        Array.Clear(_screen);
        // its scale by spritedefs, as a mod gives it (one listed nowhere is 1 once loaded)
        var assets = new AssetManager();
        var definitions = new SpriteDefinitionsAsset();
        definitions.Scales["SPR"] = sprite.Scale.ToString(System.Globalization.CultureInfo.InvariantCulture);
        assets.UseAssets("test", [("SPR", sprite with { Scale = 1 }), ("spritedefs", definitions)]);
        draw(new SpriteScaler(assets, _video, null!, _render, half => Height / 2 + half));
        return (byte[])_screen.Clone();
    }

    private static VisibleObject Thing(short viewHeight, short viewX, double z) =>
        new() { ShapeNum = "SPR", ViewHeight = viewHeight, ViewX = viewX, Z = z, Bright = true };

    [TestCase(2, 64 * 8, 80, 0.0, false)]
    [TestCase(2, 37 * 8, 51, 0.0, false)]
    [TestCase(2, 211 * 8 + 5, 90, 10.0, false)]     // nearer than the view is high, raised
    [TestCase(2, 13 * 8, 3, -7.5, true)]            // far, at the left edge, lowered, its own offset
    [TestCase(4, 64 * 8, 80, 0.0, false)]
    [TestCase(4, 97 * 8 + 3, 120, 22.0, true)]
    public void A_Thing_At_Scale_N_Draws_As_The_Sprite_It_Was_Blown_Up_From(int n, int viewHeight, int viewX, double z, bool offset)
    {
        // Arrange
        var sprite = Sprite(offset);
        var thing = Thing((short)viewHeight, (short)viewX, z);

        // Act
        var expected = Draw(sprite, scaler => scaler.ScaleShape(thing));
        var actual = Draw(BlownUp(sprite, n), scaler => scaler.ScaleShape(thing));

        // Assert
        Assert.That(expected.Count(color => color != 0), Is.GreaterThan(0));
        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void A_Mirrored_Sprite_Draws_As_The_Other_Turned_About_Where_It_Stands(bool offset)
    {
        // Arrange: two screen pixels to each of its own, standing in the middle of the view
        var sprite = Sprite(offset);
        var thing = Thing(64 * 8, Width / 2, 0);

        // Act
        var drawn = Draw(sprite, scaler => scaler.ScaleShape(thing));
        var mirrored = Draw(sprite.Mirror(), scaler => scaler.ScaleShape(thing));

        // Assert
        Assert.That(drawn.Count(color => color != 0), Is.GreaterThan(0));
        Assert.That(mirrored, Is.EqualTo(drawn.Chunk(Width).SelectMany(row => row.Reverse()).ToArray()));
        Assert.That(mirrored, Is.Not.EqualTo(drawn));
    }

    [TestCase(2, 121)]
    [TestCase(2, 77)]
    [TestCase(4, 121)]
    public void The_Weapon_At_Scale_N_Draws_As_The_Sprite_It_Was_Blown_Up_From(int n, int height)
    {
        // Arrange
        var sprite = Sprite();

        // Act
        var expected = Draw(sprite, scaler => scaler.SimpleScaleShape(Width / 2, "SPR", height));
        var actual = Draw(BlownUp(sprite, n), scaler => scaler.SimpleScaleShape(Width / 2, "SPR", height));

        // Assert
        Assert.That(expected.Count(color => color != 0), Is.GreaterThan(0));
        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void The_Weapon_Turned_Round_Draws_As_Its_Mirror_Image()
    {
        // Arrange: a layer's "mirror" (A_OverlayFlags), an odd way across the view
        var sprite = Sprite(offset: true);

        // Act
        var expected = Draw(sprite.Mirror(), scaler => scaler.SimpleScaleShape(Width / 3, "SPR", 121));
        var actual = Draw(sprite, scaler => scaler.SimpleScaleShape(Width / 3, "SPR", 121, mirror: true));

        // Assert
        Assert.That(expected.Count(color => color != 0), Is.GreaterThan(0));
        Assert.That(actual, Is.EqualTo(expected));
        Assert.That(actual, Is.Not.EqualTo(Draw(sprite, scaler => scaler.SimpleScaleShape(Width / 3, "SPR", 121))));
    }

    [Test]
    public void A_Wall_Sprites_Column_At_Scale_N_Draws_As_The_Sprite_It_Was_Blown_Up_From()
    {
        // Arrange: as WallSpriteDrawing draws one column, at a half of 45 pixels
        var sprite = Sprite();
        var big = BlownUp(sprite, 2);
        const int half = 45;
        void Column(SpriteScaler scaler, SpriteAsset s, int column)
        {
            int top = Height / 2 + half - SpriteScaler.TexelsToPixels(s.Origin.Y, half, s.Scale);
            scaler.ScaleColumn(10, (short)top, SpriteScaler.FracStep(half, s.Scale), s, column, Unshaded, 0);
        }

        // Act: the same spot across the panel, column 20 of 64 and 40 of 128
        var expected = Draw(sprite, scaler => Column(scaler, sprite, 20));
        var actual = Draw(big, scaler => Column(scaler, big, 40));

        // Assert
        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCase(37, 2.0)]
    [TestCase(64, 4.0)]
    [TestCase(29, 1.5)]
    public void Steps_Offsets_And_Raising_Scale_Down_By_The_Sprites_Scale(int half, double scale)
    {
        // Assert: N times the pixels at scale N come to the same screen pixels
        Assert.That(SpriteScaler.FracStep(half, 1) / scale, Is.EqualTo(SpriteScaler.FracStep(half, scale)).Within(1));
        Assert.That(SpriteScaler.TexelsToPixels((int)(32 * scale), half, scale), Is.EqualTo(SpriteScaler.TexelsToPixels(32, half)));
        Assert.That(SpriteScaler.RaisedTop(200, (int)(64 * scale), 5, half, scale), Is.EqualTo(SpriteScaler.RaisedTop(200, 64, 5, half)));
    }

    [Test]
    public void The_Presenter_Shows_A_Sharper_Sprite_At_The_Games_Size()
    {
        // Arrange
        var sprite = Sprite();

        // Act
        var shape = TextPresenter.ShrunkSprite(BlownUp(sprite, 2));

        // Assert
        Assert.That((shape.Width, shape.Height), Is.EqualTo((64, 64)));
        Assert.That(shape.Pixels, Is.EqualTo(sprite.RawData));
        Assert.That(shape.Mask, Is.EqualTo(sprite.OpacityMask));
    }
}
