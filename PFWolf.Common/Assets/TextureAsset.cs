using System;
using System.Collections.Generic;
using System.Text;

namespace PFWolf.Assets
{
    /// <summary>
    /// A wall texture, stored column by column: column x starts at x * Height, top pixel first.
    /// VSWAP walls are 64x64. Ones from a pack's textures/ folder can be any size. Its width
    /// always spans a tile; its texels are square, so one wider than 64 is that much sharper,
    /// and it spans a story per <see cref="StoryTexels"/> rows from the floor up (a 64x128 is
    /// two stories, a 128x128 one story, a 128x256 two).
    /// </summary>
    public record TextureAsset : Asset
    {
        public const int StorySize = 64;

        public int Width { get; init; } = StorySize;
        public int Height { get; init; } = StorySize;

        /// <summary>
        /// How many of its rows make one story: its width (square texels across a tile), or 64
        /// for one 64 wide or narrower. docs/dev/hires-textures-plan.md
        /// </summary>
        public int StoryTexels => StoryTexelsFor(Width);

        /// <summary><see cref="StoryTexels"/> for a texture this many texels wide</summary>
        public static int StoryTexelsFor(int width) => width > StorySize ? width : StorySize;

        /// <summary>
        /// Made from a picture with clear pixels (now 0xFF), which a door jamb shows its wall
        /// through. VSWAP walls never are: 0xFF is an ordinary color in them.
        /// </summary>
        public bool Masked { get; init; }

        /// <summary>A texture from a picture, which is stored row by row.</summary>
        public static TextureAsset FromGraphic(GraphicAsset graphic)
        {
            int width = graphic.Width, height = graphic.Height;
            // Clear pixels become 0xFF, which flats show through (as sprites do)
            var columns = new byte[width * height];
            var mask = graphic.OpacityMask;
            bool masked = false;
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    bool clear = mask != null && mask[y * width + x] == 0;
                    masked |= clear;
                    columns[x * height + y] = clear ? (byte)0xff : graphic.RawData[y * width + x];
                }

            return new TextureAsset { RawData = columns, Width = width, Height = height, Masked = masked };
        }

        /// <summary>
        /// The bottom story as a 64x64 texture (itself, if that's all it is), with the columns
        /// scaled to fit, for things that only show one story, like the automap.
        /// </summary>
        public byte[] BottomStory()
        {
            if (Width == StorySize && Height == StorySize)
                return RawData;

            var story = new byte[StorySize * StorySize];
            int rows = Math.Min(Height, StoryTexels);
            for (int x = 0; x < StorySize; x++)
            {
                int column = x * Width / StorySize * Height;
                for (int y = 0; y < StorySize; y++)
                    story[x * StorySize + y] = RawData[column + Height - rows + y * rows / StorySize];
            }
            return story;
        }
    }
}
