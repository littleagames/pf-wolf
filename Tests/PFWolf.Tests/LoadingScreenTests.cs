using PFWolf.Loaders;
using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>The loading screen's pictures (Ui/LoadingScreen.cs)</summary>
public class LoadingScreenTests
{
    [TestCase("little-a-games.png")]
    [TestCase("pfwolf-icon.png")]
    public void Its_Pictures_Are_Embedded_And_Read(string name)
    {
        using var stream = typeof(LoadingScreen).Assembly.GetManifestResourceStream(name);
        Assert.That(stream, Is.Not.Null);
        using var bytes = new MemoryStream();
        stream!.CopyTo(bytes);

        Assert.That(ImageDecoder.Decode(bytes.ToArray()).Width, Is.GreaterThan(0));
    }

    [Test]
    public void Halving_Averages_Four_Pixels_Without_Clear_Ones_Darkening_Them()
    {
        // Arrange: two solid whites over two clear blacks, then four clear whites
        byte[] row0 = [255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 0, 255, 255, 255, 0];
        byte[] row1 = [0, 0, 0, 0, 0, 0, 0, 0, 255, 255, 255, 0, 255, 255, 255, 0];

        // Act
        var half = LoadingScreen.Halve(new RgbaImage(4, 2, [.. row0, .. row1]));

        // Assert
        Assert.That((half.Width, half.Height), Is.EqualTo((2, 1)));
        Assert.That(half[0, 0], Is.EqualTo(((byte)255, (byte)255, (byte)255, (byte)127)));
        Assert.That(half[1, 0], Is.EqualTo(((byte)255, (byte)255, (byte)255, (byte)0)));
    }
}
