using PFWolf.Assets;

namespace PFWolf.Tests;

public class TextureAssetTests
{
    [Test]
    public void A_Picture_With_Clear_Pixels_Makes_A_Masked_Texture()
    {
        // Arrange: a 2x2 picture, its top right pixel clear
        var picture = new GraphicAsset([1, 2, 3, 4], 2, 2) { OpacityMask = [1, 0, 1, 1] };

        // Act
        var texture = TextureAsset.FromGraphic(picture);

        // Assert: column by column, the clear pixel is 0xFF
        Assert.That(texture.Masked, Is.True);
        Assert.That(texture.RawData, Is.EqualTo(new byte[] { 1, 3, 0xff, 4 }));
    }

    [Test]
    public void A_Picture_With_No_Clear_Pixels_Makes_An_Opaque_Texture()
    {
        Assert.That(TextureAsset.FromGraphic(new GraphicAsset([1, 2, 3, 4], 2, 2)).Masked, Is.False);
        Assert.That(TextureAsset.FromGraphic(new GraphicAsset([1, 2, 3, 4], 2, 2) { OpacityMask = [1, 1, 1, 1] }).Masked, Is.False);
    }

    [TestCase(64, 64, 64)]
    [TestCase(64, 192, 64)]                 // a three-story tall wall
    [TestCase(32, 64, 64)]                  // narrower: not made coarser
    [TestCase(128, 128, 128)]               // square texels: a sharper story
    [TestCase(128, 256, 128)]
    [TestCase(256, 64, 256)]
    public void A_Story_Is_As_Many_Rows_As_The_Texture_Is_Wide(int width, int height, int storytexels)
    {
        var texture = new TextureAsset { Width = width, Height = height, RawData = new byte[width * height] };
        Assert.That(texture.StoryTexels, Is.EqualTo(storytexels));
    }

    [Test]
    public void The_Bottom_Story_Of_A_Sharper_Texture_Is_Its_Bottom_StoryTexels_Rows_Scaled_To_64()
    {
        // Arrange: 128x256, two sharp stories; each pixel's color is its row's from the top
        int width = 128, height = 256;
        var data = new byte[width * height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                data[x * height + y] = (byte)y;
        var texture = new TextureAsset { Width = width, Height = height, RawData = data };

        // Act
        var story = texture.BottomStory();

        // Assert: rows 128 to 254, every other one, in each of the 64 columns
        Assert.That(story, Has.Length.EqualTo(64 * 64));
        Assert.That(Enumerable.Range(0, 64).Select(y => story[5 * 64 + y]), Is.EqualTo(Enumerable.Range(0, 64).Select(y => (byte)(128 + 2 * y))));
    }
}
