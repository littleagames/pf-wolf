using PFWolf.Loaders;

namespace PFWolf.Tests;

public class FrameLineTests
{
    [TestCase("TNT1 A -1", "TNT1", "A", "-1", new string[0])]
    [TestCase("GARD ABCD 10", "GARD", "ABCD", "10", new string[0])]
    [TestCase("MISL A 4 bright lighten(3)", "MISL", "A", "4", new[] { "bright", "lighten(3)" })]
    [TestCase("  GARD\tB   2.5  ", "GARD", "B", "2.5", new string[0])]
    [TestCase("GARD A 0 Bright", "GARD", "A", "0", new[] { "Bright" })]
    public void A_Line_Is_Sprite_Letters_Tics_And_Modifiers(string text, string sprite, string letters, string tics, string[] modifiers)
    {
        // Act
        var parsed = FrameLine.TryParse(text, out var line, out var error);

        // Assert
        Assert.That(parsed, Is.True, error);
        Assert.That((line!.Sprite, line.Letters, line.Tics), Is.EqualTo((sprite, letters, tics)));
        Assert.That(line.Modifiers, Is.EqualTo(modifiers));
    }

    [Test]
    public void Each_Letter_Is_A_Frame_And_Tics_Read_As_A_Number()
    {
        // Act
        FrameLine.TryParse("GARD IJK 2.5", out var line, out _);

        // Assert
        Assert.That(line!.FrameLetters, Is.EqualTo(new[] { "I", "J", "K" }));
        Assert.That(line.TicsPerFrame, Is.EqualTo(2.5f));
    }

    [TestCase("GARD")]
    [TestCase("GARD A")]
    [TestCase("GARD A ten")]
    [TestCase("GARD A bright 10")]
    public void A_Line_Without_Sprite_Letters_And_Numeric_Tics_Is_Refused(string text)
    {
        // Act
        var parsed = FrameLine.TryParse(text, out var line, out var error);

        // Assert
        Assert.That(parsed, Is.False);
        Assert.That(line, Is.Null);
        Assert.That(error, Does.Contain("SPRITE LETTERS TICS"));
    }

    [TestCase("goto Chase", "Chase")]
    [TestCase("GoTo  Spawn ", "Spawn")]
    public void Goto_Names_A_State(string text, string state)
    {
        // Act
        var parsed = FrameLine.TryParseGoto(text, out var target, out var error);

        // Assert
        Assert.That(parsed, Is.True);
        Assert.That(target, Is.EqualTo(state));
        Assert.That(error, Is.Empty);
    }

    [TestCase("goto", true)]
    [TestCase("goto Chase Spawn", true)]
    [TestCase("GARD A 10", false)]
    [TestCase("stop", false)]
    public void Goto_Without_One_Name_Is_Refused_And_Anything_Else_Isnt_A_Goto(string text, bool isBadGoto)
    {
        // Act
        var parsed = FrameLine.TryParseGoto(text, out var target, out var error);

        // Assert
        Assert.That(parsed, Is.False);
        Assert.That(target, Is.Null);
        Assert.That(error.Length > 0, Is.EqualTo(isBadGoto));
    }

    [Test]
    public void A_Line_Is_Written_Back_As_Read()
    {
        // Act
        FrameLine.TryParse("  MISL   AB  4  bright ", out var line, out _);

        // Assert
        Assert.That(line!.Format(), Is.EqualTo("MISL AB 4 bright"));
    }
}
