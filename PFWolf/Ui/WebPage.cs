using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;

namespace PFWolf.Ui;

/// <summary>The web pages menus open in the player's browser, by their names in PFWolf.csproj</summary>
internal static class WebPage
{
    /// <summary>The address PFWolf.csproj gives a page (its AssemblyMetadata), or null in a build that doesn't name one</summary>
    internal static string? Address(string name) => typeof(WebPage).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == name)?.Value;

    /// <summary>
    /// An address for the menu font, which fits about 30 letters a line: without its https://,
    /// split before its path ("www.littleagames.com\n/pf-wolf/docs/mods/")
    /// </summary>
    internal static string ShortText(string url)
    {
        var text = url.Replace("https://", "").Replace("http://", "");
        var slash = text.IndexOf('/');
        return slash > 0 && slash < text.Length - 1 ? $"{text[..slash]}\n{text[slash..]}" : text;
    }

    /// <summary>Opens an address in the player's browser; false when none could be started</summary>
    internal static bool Open(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            Console.WriteLine($"Couldn't open {url} in a browser: {e.Message}");
            return false;
        }
    }
}
