using PFWolf.Loaders;
using SDL2;

namespace PFWolf.Ui;

/// <summary>
/// What the window shows while startup reads the assets, before the game's palette, fonts and
/// pictures are there to draw with: the Little A Games logo (who makes PFWolf) over the PFWolf
/// icon and a progress bar, drawn straight to the window with its own SDL renderer.
/// <see cref="Hold"/> keeps it up long enough to be seen; <see cref="Close"/> takes the renderer
/// away before VideoManager.Init makes the game's (a window has one at a time).
/// </summary>
internal sealed class LoadingScreen
{
    // Where each step starts, as a share of the whole startup, from timing Wolf3D's: reading
    // pfwolf.pk3 (its YAML and pictures) is most of it. The names are AssetManager.Load's
    // progress steps, plus Starting for what GameHost does after it; a step not here moves the
    // bar part of the way on.
    private static readonly Dictionary<string, double> StepStarts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Opening the mods"] = 0.02,
        ["Reading pfwolf.pk3"] = 0.05,
        ["Reading pfwolf.pk3 and the mods"] = 0.05,
        ["Reading the sounds and music"] = 0.65,
        ["Reading the levels"] = 0.70,
        ["Reading the pictures"] = 0.75,
        ["Reading the walls and sprites"] = 0.80,
        [Starting] = 0.90,
    };

    /// <summary>The last step, after the assets are read: scripts, checks and the game's setup</summary>
    internal const string Starting = "Starting";

    /// <summary>The least time the logo is up, in milliseconds, unless a key or click cuts it short</summary>
    private const uint LogoTime = 2000;

    private static readonly SDL.SDL_Color Background = new() { r = 0, g = 0, b = 0, a = 255 };
    private static readonly SDL.SDL_Color Frame = new() { r = 96, g = 96, b = 96, a = 255 };
    private static readonly SDL.SDL_Color Fill = new() { r = 200, g = 24, b = 24, a = 255 };

    private readonly record struct Picture(IntPtr Texture, int Width, int Height);

    private IntPtr _renderer;
    private Picture _logo, _icon;
    private double _progress;
    private uint _shownAt;

    /// <summary>Shows the empty bar in the window; does nothing on SDL's dummy driver (headless runs)</summary>
    internal void Open(IntPtr window)
    {
        if (window == IntPtr.Zero || Managers.VideoManager.Headless)
            return;

        _renderer = SDL.SDL_CreateRenderer(window, -1, SDL.SDL_RendererFlags.SDL_RENDERER_ACCELERATED);
        if (_renderer == IntPtr.Zero)
            _renderer = SDL.SDL_CreateRenderer(window, -1, SDL.SDL_RendererFlags.SDL_RENDERER_SOFTWARE);
        if (_renderer == IntPtr.Zero)
            return;     // nothing to show it with, so startup goes on without it

        SDL.SDL_GetRendererOutputSize(_renderer, out _, out int height);
        _logo = LoadPicture(_renderer, "little-a-games.png", LogoHeight(height));
        _icon = LoadPicture(_renderer, "pfwolf-icon.png", IconSize(height));

        // The window opens hidden (VideoManager.OpenWindow), so it's shown with this in it rather
        // than blank; drawn again once shown, as a hidden window's first frame may not stay
        Draw();
        SDL.SDL_ShowWindow(window);
        Draw();
        _shownAt = SDL.SDL_GetTicks();
    }

    /// <summary>Moves the bar to where the named step starts</summary>
    internal void Step(string step)
    {
        _progress = StepStarts.TryGetValue(step, out var start)
            ? Math.Max(_progress, start)
            : _progress + (1.0 - _progress) / 4;
        Draw();
    }

    /// <summary>
    /// Waits, the bar full, until the logo has been up for <see cref="LogoTime"/>: not at all when
    /// loading took that long. A key, a click or closing the window ends it, one from while loading
    /// too; they stay in SDL's queue for the game to read.
    /// </summary>
    internal void Hold()
    {
        if (_renderer == IntPtr.Zero)
            return;

        _progress = 1;
        while (true)
        {
            Draw();     // each time round, so a window uncovered meanwhile isn't left blank
            if (SDL.SDL_GetTicks() - _shownAt >= LogoTime
                || Waiting(SDL.SDL_EventType.SDL_KEYDOWN)
                || Waiting(SDL.SDL_EventType.SDL_MOUSEBUTTONDOWN)
                || Waiting(SDL.SDL_EventType.SDL_QUIT))
                return;
            SDL.SDL_Delay(15);
        }

        static bool Waiting(SDL.SDL_EventType type) => SDL.SDL_HasEvent(type) == SDL.SDL_bool.SDL_TRUE;
    }

    /// <summary>Takes the renderer off the window, leaving the last picture there until the game draws</summary>
    internal void Close()
    {
        if (_logo.Texture != IntPtr.Zero)
            SDL.SDL_DestroyTexture(_logo.Texture);
        if (_icon.Texture != IntPtr.Zero)
            SDL.SDL_DestroyTexture(_icon.Texture);
        if (_renderer != IntPtr.Zero)
            SDL.SDL_DestroyRenderer(_renderer);
        _logo = _icon = default;
        _renderer = IntPtr.Zero;
    }

    private static int LogoHeight(int windowHeight) => Math.Max(64, windowHeight / 3);
    private static int IconSize(int windowHeight) => Math.Max(24, windowHeight / 12);

    private void Draw()
    {
        if (_renderer == IntPtr.Zero)
            return;

        // Keeps Windows from calling the window "Not Responding"; what's pumped waits in SDL's
        // queue for the game to read
        SDL.SDL_PumpEvents();

        if (SDL.SDL_GetRendererOutputSize(_renderer, out int width, out int height) != 0 || width <= 0 || height <= 0)
            return;

        SetColor(Background);
        SDL.SDL_RenderClear(_renderer);

        // The logo a third of the window high, over the icon and the bar side by side, all centered
        int barWidth = width * 2 / 5;
        int barHeight = Math.Max(6, height / 50);
        int logoHeight = LogoHeight(height);
        int iconSize = IconSize(height);
        int iconGap = iconSize / 3;
        int rowGap = height / 12;
        int top = (height - (logoHeight + rowGap + iconSize)) / 2;
        int rowTop = top + logoHeight + rowGap;
        int rowLeft = (width - (iconSize + iconGap + barWidth)) / 2;

        DrawPicture(_logo, width / 2, top, logoHeight);
        DrawPicture(_icon, rowLeft + iconSize / 2, rowTop, iconSize);

        int border = Math.Max(1, barHeight / 6);
        var frame = new SDL.SDL_Rect { x = rowLeft + iconSize + iconGap, y = rowTop + (iconSize - barHeight) / 2, w = barWidth, h = barHeight };
        SetColor(Frame);
        SDL.SDL_RenderFillRect(_renderer, ref frame);

        var inside = new SDL.SDL_Rect { x = frame.x + border, y = frame.y + border, w = frame.w - border * 2, h = frame.h - border * 2 };
        SetColor(Background);
        SDL.SDL_RenderFillRect(_renderer, ref inside);

        var fill = inside with { w = (int)(inside.w * Math.Clamp(_progress, 0, 1)) };
        if (fill.w > 0)
        {
            SetColor(Fill);
            SDL.SDL_RenderFillRect(_renderer, ref fill);
        }

        SDL.SDL_RenderPresent(_renderer);
    }

    private void DrawPicture(Picture picture, int centerX, int top, int height)
    {
        if (picture.Texture == IntPtr.Zero)
            return;
        int width = height * picture.Width / picture.Height;
        var rect = new SDL.SDL_Rect { x = centerX - width / 2, y = top, w = width, h = height };
        SDL.SDL_RenderCopy(_renderer, picture.Texture, IntPtr.Zero, ref rect);
    }

    private void SetColor(SDL.SDL_Color color) => SDL.SDL_SetRenderDrawColor(_renderer, color.r, color.g, color.b, color.a);

    // A picture embedded from icons/ (PFWolf.csproj) as a texture, or nothing without it
    private static Picture LoadPicture(IntPtr renderer, string name, int drawnHeight)
    {
        using var stream = typeof(LoadingScreen).Assembly.GetManifestResourceStream(name);
        if (stream == null)
            return default;
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var image = ImageDecoder.Decode(bytes.ToArray());

        // Smooth scaling blends only the nearest pixels, which breaks up thin lines drawn much
        // smaller than they are, so the picture is halved to near its drawn size first
        while (image.Height >= drawnHeight * 2)
            image = Halve(image);

        SDL.SDL_SetHint(SDL.SDL_HINT_RENDER_SCALE_QUALITY, "1");
        unsafe
        {
            fixed (byte* pixels = image.Pixels)
            {
                // ABGR8888 is R, G, B, A in memory on little-endian machines
                var surface = SDL.SDL_CreateRGBSurfaceWithFormatFrom((IntPtr)pixels, image.Width, image.Height,
                    32, image.Width * 4, SDL.SDL_PIXELFORMAT_ABGR8888);
                if (surface == IntPtr.Zero)
                    return default;
                var texture = SDL.SDL_CreateTextureFromSurface(renderer, surface);
                SDL.SDL_FreeSurface(surface);
                return new Picture(texture, image.Width, image.Height);
            }
        }
    }

    /// <summary>The picture at half size: each pixel four's average, their colors counting by how solid they are</summary>
    internal static RgbaImage Halve(RgbaImage image)
    {
        int width = image.Width / 2, height = image.Height / 2;
        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int r = 0, g = 0, b = 0, alpha = 0;
                for (int i = 0; i < 4; i++)
                {
                    var from = image[x * 2 + i % 2, y * 2 + i / 2];
                    r += from.R * from.A;
                    g += from.G * from.A;
                    b += from.B * from.A;
                    alpha += from.A;
                }

                // A clear pixel keeps its color: smooth scaling blends it into its neighbors' edges
                var clear = image[x * 2, y * 2];
                int to = (y * width + x) * 4;
                pixels[to] = alpha == 0 ? clear.R : (byte)(r / alpha);
                pixels[to + 1] = alpha == 0 ? clear.G : (byte)(g / alpha);
                pixels[to + 2] = alpha == 0 ? clear.B : (byte)(b / alpha);
                pixels[to + 3] = (byte)(alpha / 4);
            }
        }
        return new RgbaImage(width, height, pixels);
    }
}
