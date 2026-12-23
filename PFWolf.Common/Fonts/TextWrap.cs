namespace PFWolf.Fonts;

/// <summary>
/// Breaking text into lines that fit a width, and cutting it short with "..." where it doesn't.
/// Each takes how wide a piece of text is (a font's Measure).
/// </summary>
public static class TextWrap
{
    private const string Ellipsis = "...";

    /// <summary>The text in lines no wider than <paramref name="width"/>, broken at spaces (inside a word only when it's wider than a line) and at its newlines</summary>
    public static List<string> Lines(string? text, int width, Func<string, int> measure)
    {
        var lines = new List<string>();
        foreach (var paragraph in (text ?? "").Replace("\r", "").Trim().Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var longer = line.Length == 0 ? word : $"{line} {word}";
                if (measure(longer) <= width)
                {
                    line = longer;
                    continue;
                }

                if (line.Length > 0)
                    lines.Add(line);
                line = word;
                while (line.Length > 1 && measure(line) > width)
                {
                    int fits = Fitting(line, width, measure);
                    lines.Add(line[..fits]);
                    line = line[fits..];
                }
            }
            lines.Add(line);
        }
        return lines.Count == 1 && lines[0].Length == 0 ? [] : lines;
    }

    /// <summary>The text, or as much of it as fits with "..." after it</summary>
    public static string Shorten(string text, int width, Func<string, int> measure)
        => measure(text) <= width ? text : WithEllipsis(text, width, measure);

    /// <summary>The first <paramref name="count"/> lines, the last ending in "..." when there are more</summary>
    public static List<string> Cut(List<string> lines, int count, int width, Func<string, int> measure)
    {
        if (lines.Count <= count || count <= 0)
            return lines;
        return [.. lines.Take(count - 1), WithEllipsis(lines[count - 1], width, measure)];
    }

    private static string WithEllipsis(string text, int width, Func<string, int> measure)
    {
        int length = text.Length;
        while (length > 0 && measure(text[..length].TrimEnd() + Ellipsis) > width)
            length--;
        return text[..length].TrimEnd() + Ellipsis;
    }

    // How many characters fit, one at least
    private static int Fitting(string text, int width, Func<string, int> measure)
    {
        int length = 1;
        while (length < text.Length && measure(text[..(length + 1)]) <= width)
            length++;
        return length;
    }
}
