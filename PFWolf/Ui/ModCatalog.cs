namespace PFWolf.Ui;

/// <summary>
/// The mod catalog on the docs site (PFWolf.csproj's ModCatalog address): mods to download, which
/// the Mods menu opens in the player's browser
/// </summary>
internal static class ModCatalog
{
    /// <summary>Its address, or null in a build that doesn't name one</summary>
    internal static string? Url { get; } = WebPage.Address("ModCatalog");
}
