using System.Runtime.InteropServices;
using PFWolf.Assets;
using PFWolf.Constants;

namespace PFWolf.Tests;

/// <summary>
/// The pixels DrawPost and DrawPatch put in a screen column: which texel row each screen row
/// shows, for 64-texel textures and wider (sharper) ones. docs/dev/hires-textures-plan.md
/// </summary>
public class WallPostDrawingTests
{
    private const int Width = 4, Height = 128;
    private const int Pixel = 1 << RenderState.HalfShift;      // half a story is given in 256ths of a pixel

    private byte[] _screen = null!;
    private GCHandle _pinned;
    private RenderState _render = null!;
    private WallPosts _posts = null!;

    private static readonly byte[] Unshaded = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();

    [SetUp]
    public void MakeScreen()
    {
        // A 4x128 view of color 0, the eyes half a story up
        _screen = new byte[Width * Height];
        _pinned = GCHandle.Alloc(_screen, GCHandleType.Pinned);
        var video = new VideoManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")))
        {
            BufferPitch = Width,
            YLookup = Enumerable.Range(0, Height).Select(y => (uint)(y * Width)).ToArray(),
        };
        _render = new RenderState(new TextureAsset { RawData = new byte[64 * 64] }, Lighting.NoShade)
        {
            VbufPtr = _pinned.AddrOfPinnedObject(),
            ViewWidth = Width, ViewHeight = Height, ViewEyeZ = 32, PixelAngle = new short[Width],
            ViewX = (int)(10.5 * MapConstants.TileGlobal), ViewY = (int)(10.5 * MapConstants.TileGlobal), HeightNumerator = 0x10000,
        };
        _render.SizeCovers(Width);
        var map = new MapManager(new Lazy<AssetManager>(() => throw new InvalidOperationException("no assets in this test")), null!, new GameSession(), null)
        {
            TileMap = new ushort[MapConstants.ClassicMapSize, MapConstants.ClassicMapSize],
        };
        var lighting = new Lighting(null!, video, null!, new LightingHooks(() => 0, () => { }, _ => { }));
        lighting.SetShading(null);
        var sky = new SkyAndFlats(null!, null!, video, map, lighting, new ActorLights(null!, null!, lighting, new GameSession()),
            _render, new GameSession(), _ => null);
        _posts = new WallPosts(video, map, lighting, sky, _render, null!, new GameSession(),
            (int _, int _, string _, out bool mirrored) => { mirrored = false; return null; });
    }

    [TearDown]
    public void Unpin() => _pinned.Free();

    // A texture whose every column has row r (from the bottom) colored first + r
    private static TextureAsset Rows(int width, int height, int first = 1)
    {
        var data = new byte[width * height];
        for (int x = 0; x < width; x++)
            for (int r = 0; r < height; r++)
                data[x * height + height - 1 - r] = (byte)(first + r);
        return new TextureAsset { Width = width, Height = height, RawData = data };
    }

    private byte[] Column(int x) => Enumerable.Range(0, Height).Select(y => _screen[y * Width + x]).ToArray();

    // What each screen row from the bottom (row 127) up shows
    private byte[] Upward(int x) => Column(x).Reverse().ToArray();

    [Test]
    public void A_128_Wide_Texture_Shows_Each_Of_Its_128_Rows_Up_A_Story()
    {
        // Arrange: a story 128 pixels high (half 64), floor at the bottom row
        _render.CenterY = Height - 64;

        // Act
        _posts.DrawPost(1, 64 * Pixel, 0, 1, Rows(128, 128), 0, Rows(128, 128), 0, Unshaded, 0);

        // Assert: a screen row a texel, rows 0 to 127
        Assert.That(Upward(1), Is.EqualTo(Enumerable.Range(1, 128).Select(i => (byte)i).ToArray()));
    }

    [Test]
    public void A_64_Wide_Texture_Still_Takes_64_Rows_A_Story()
    {
        // Arrange: the same 128-pixel story, a tall wall's two-story texture
        _render.CenterY = Height - 64;

        // Act
        _posts.DrawPost(1, 64 * Pixel, 0, 1, Rows(64, 128), 0, Rows(64, 128), 0, Unshaded, 0);

        // Assert: its bottom 64 rows, each 2 screen rows high, as before
        Assert.That(Upward(1), Is.EqualTo(Enumerable.Range(0, 128).Select(k => (byte)(1 + k / 2)).ToArray()));
    }

    [Test]
    public void A_128_Wide_Texture_Twice_As_Tall_Is_Two_Stories()
    {
        // Arrange: two stories of 64 pixels (half 32), floor at the bottom row
        _render.CenterY = Height - 32;

        // Act
        _posts.DrawPost(1, 32 * Pixel, 0, 2, Rows(128, 256), 0, Rows(128, 256), 0, Unshaded, 0);

        // Assert: 64 pixels a story shows every other one of the 256 rows, all the way up
        Assert.That(Upward(1), Is.EqualTo(Enumerable.Range(0, 128).Select(k => (byte)(1 + 2 * k)).ToArray()));
    }

    [Test]
    public void The_Players_Story_And_Those_Above_Each_Take_Their_Own_Textures_Rows_A_Story()
    {
        // Arrange: two stories of 64 pixels; a 64x64 jamb below, a 128x128 wall over it
        _render.CenterY = Height - 32;

        // Act
        _posts.DrawPost(1, 32 * Pixel, 0, 2, Rows(64, 64, first: 1), 0, Rows(128, 128, first: 100), 0, Unshaded, 0);

        // Assert: the jamb's 64 rows, then the wall's story from its own bottom, every other row
        var expected = Enumerable.Range(0, 64).Select(k => (byte)(1 + k))
            .Concat(Enumerable.Range(0, 64).Select(k => (byte)(100 + 2 * k)));
        Assert.That(Upward(1), Is.EqualTo(expected.ToArray()));
    }

    [Test]
    public void A_Short_Wide_Texture_Repeats_Up_The_Story()
    {
        // Arrange: a 128x64 texture is half a story of square texels
        _render.CenterY = Height - 64;

        // Act
        _posts.DrawPost(1, 64 * Pixel, 0, 1, Rows(128, 64), 0, Rows(128, 64), 0, Unshaded, 0);

        // Assert: its 64 rows twice
        var once = Enumerable.Range(1, 64).Select(i => (byte)i);
        Assert.That(Upward(1), Is.EqualTo(once.Concat(once).ToArray()));
    }

    // A texture a power of two high is drawn by a loop of its own; the same picture three times over
    // (192 or 384 high, which isn't one) goes through the other, and must come out the same
    [Test]
    public void Power_Of_Two_Textures_Draw_The_Same_Pixels_As_Others(
        [Values(64, 128)] int size, [Values(-2, 0)] int firststory, [Values(0, -5, 37)] int scrollrow, [Values(1, 2)] int story,
        [Values(3 * Pixel, 21 * Pixel + 97, 64 * Pixel, 300 * Pixel + 5)] int half)
    {
        // Arrange: a jamb below and another wall above it, seen from a story up
        _render.FineRows = true;
        _render.CenterY = Height / 2;
        _render.ZBase = (story - 1) * GameConstants.TextureSize;
        TextureAsset Thrice(TextureAsset once) => new()
        {
            Width = size, Height = size * 3,
            RawData = Enumerable.Range(0, size).SelectMany(x => Enumerable.Repeat(once.RawData.Skip(x * size).Take(size), 3).SelectMany(c => c)).ToArray(),
        };
        var lower = Rows(size, size, first: 1);
        var upper = Rows(size, size, first: 120);

        // Act
        _posts.DrawPost(1, half, firststory, 3, lower, 700, upper, 900, Unshaded, 0, scrollrow, 2, Height - 3);
        _posts.DrawPost(2, half, firststory, 3, Thrice(lower), 700, Thrice(upper), 900, Unshaded, 0, scrollrow, 2, Height - 3);

        // Assert
        Assert.That(Column(1).Any(pixel => pixel != 0), Is.True);
        Assert.That(Column(1), Is.EqualTo(Column(2)));
    }

    [Test]
    public void A_Patch_128_Wide_Covers_One_Story_A_Texel_A_Row()
    {
        // Arrange: a 128-pixel story of color 0 under a 128x128 patch with row 5 clear
        _render.CenterY = Height - 64;
        var patch = Rows(128, 128);
        for (int x = 0; x < 128; x++)
            patch.RawData[x * 128 + 127 - 5] = 0xff;

        // Act: on the player's story (map story 0, so story 1)
        _posts.DrawPatch(1, 64 * Pixel, 0, 1, patch, 0, 1, Unshaded, 0);

        // Assert
        var expected = Enumerable.Range(0, 128).Select(r => r == 5 ? (byte)0 : (byte)(1 + r)).ToArray();
        Assert.That(Upward(1), Is.EqualTo(expected));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(97)]
    [TestCase(255)]
    public void A_Half_Story_Between_Whole_Pixels_Draws_Each_Story_Up_To_Its_Top(int fraction)
    {
        // Arrange: three stories of 40-odd pixels, a tall level's rows; a texture of three stories,
        // so a row past the top (or under the bottom) would show a texel from the wrong end
        _render.FineRows = true;
        _render.CenterY = Height - 21;
        int half = 20 * Pixel + fraction;

        // Act
        _posts.DrawPost(1, half, 0, 3, Rows(64, 192), 0, Rows(64, 192), 0, Unshaded, 0);

        // Assert: from the bottom up to the top row, each row's texel is the one at its height
        int top = _render.RowAtHalf(half, 3), bottom = _render.RowAtHalf(half, 0) - 1;
        Assert.That((_screen[(top - 1) * Width + 1], _screen[Math.Min(bottom + 1, Height - 1) * Width + 1]), Is.EqualTo(((byte)0, bottom == Height - 1 ? _screen[bottom * Width + 1] : (byte)0)));
        for (int y = top; y <= bottom; y++)
        {
            double up = (_render.CenterY - (y + 1)) / (half / (double)Pixel) * 32 + 32;     // texels over the floor
            Assert.That(_screen[y * Width + 1], Is.InRange(1, 192));
            Assert.That(_screen[y * Width + 1], Is.EqualTo(1 + Math.Floor(up)).Within(1), $"row {y}");
        }
    }

    [TestCase(0, 64, 0)]
    [TestCase(3, 64, 0)]
    [TestCase(4, 64, 1)]
    [TestCase(-1, 64, -1)]                  // below the floor rounds down, as the old texel steps did
    [TestCase(-4, 64, -1)]
    [TestCase(-5, 64, -2)]
    [TestCase(2, 128, 1)]
    [TestCase(1, 256, 1)]
    public void A_Texel_Row_Is_So_Many_256ths_Of_A_Story_Up(long s, int storytexels, long row)
    {
        Assert.That(WallPosts.TexelRow(s, storytexels), Is.EqualTo(row));
    }
}
