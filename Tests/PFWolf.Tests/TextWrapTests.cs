using PFWolf.Fonts;

namespace PFWolf.Tests;

/// <summary>Text broken into lines and cut short with "..." (TextWrap), a character a pixel wide here</summary>
public class TextWrapTests
{
    private static int Width(string text) => text.Length;

    [Test]
    public void Text_Breaks_At_Spaces_And_Newlines()
    {
        Assert.That(TextWrap.Lines("a boss fight in two\nphases", 10, Width), Is.EqualTo(new[] { "a boss", "fight in", "two", "phases" }));
    }

    [Test]
    public void A_Word_Wider_Than_A_Line_Is_Broken()
    {
        Assert.That(TextWrap.Lines("an abcdefghijkl", 5, Width), Is.EqualTo(new[] { "an", "abcde", "fghij", "kl" }));
        Assert.That(TextWrap.Lines("abc", 0, Width), Is.EqualTo(new[] { "a", "b", "c" }), "even with no room at all");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" \r\n ")]
    public void No_Text_Has_No_Lines(string? text)
    {
        Assert.That(TextWrap.Lines(text, 10, Width), Is.Empty);
    }

    [TestCase("a long name", 11, "a long name")]
    [TestCase("a long name", 10, "a long...")]      // no space before the dots
    [TestCase("a long name", 8, "a lon...")]
    public void Text_Is_Shortened_Only_When_It_Must_Be(string text, int width, string shown)
    {
        Assert.That(TextWrap.Shorten(text, width, Width), Is.EqualTo(shown));
    }

    [Test]
    public void The_Last_Line_Kept_Says_There_Is_More()
    {
        List<string> lines = ["one", "two", "three"];
        Assert.That(TextWrap.Cut(lines, 3, 10, Width), Is.EqualTo(lines));
        Assert.That(TextWrap.Cut(lines, 2, 10, Width), Is.EqualTo(new[] { "one", "two..." }));
    }
}