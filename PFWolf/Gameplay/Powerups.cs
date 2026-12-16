using PFWolf.Managers;

namespace PFWolf.Gameplay;

/*
=============================================================================

                                POWER-UPS

A Powerup item (actordefs native.yaml: End of Destiny's god mode and Knife Fury) is held as the
tics it has left: picking one up adds its powerup.duration, so another of the same before it's
over adds to what's left, and each tic takes the time off (PlayerStats.TickPowerups). Its count
is kept in a saved game like any item's, so nothing more needs saving; a level change
(inventory.interhubamount 0) or a death ends it.

While it runs:
  powerup.invulnerable  nothing hurts the player, and the screen doesn't flash red
  powerup.weapon        that weapon (if they have it) goes into their hand as they pick it up, and
                        the one they had comes back when it's over, if they're still holding it;
                        a better weapon picked up meanwhile isn't switched to
  powerup.weaponkills   every stab of that weapon kills (its blow powerup.damagetype's death)
  powerup.attacksound   played for that weapon's attacks in place of its own
  powerup.face          the status bar's face: a pic, or a list the face looks around through
  powerup.timerstyle    the time left, m:ss, in that hud-messages style (a message kept up to
                        date in its place, so timers sharing a position stack in the order they
                        started, below a script's clock shown the same way: game.message's key)
  powerup.flash         the screen is kept lit, as a pickup's flash
  powerup.endsound      played as it runs out
  powerup.damagefactor  the share of each hit the player takes (0.5: half), after armor's had its
                        share; several running multiply
  powerup.endgive       an item given as it runs out (a crash after Morphine: a health item, or
                        any other), and powerup.endhealth: health added (below 0, taken off, but
                        never to below 1) as it runs out
  powerup.nightvision   the view is drawn as through night-vision goggles: no shading, zone or
                        fog darkness, every pixel remapped to shades of powerup.viewtint (green,
                        #40FF40, when left out) and brightened (the local player's only)
  powerup.timescale     everything but the players runs at this share of the time (0.5: half
                        speed): enemies, their shots and every other actor, and the level's clock
                        (GameState.TimeCount: a time-limit, animations). The slowest of every
                        player's counts. The world's tics are whole tics, the rest carried over
                        (WorldTics), so demos and games with others play the same everywhere

=============================================================================
*/

/// <summary>What the acting player's running power-ups do (see the notes above)</summary>
internal static class Powerups
{
    internal const string BaseClass = "Powerup";

    /// <summary>The acting player's power-ups that are running</summary>
    internal static IEnumerable<string> Running(InventoryManager inventory) =>
        inventory.GetClassesDerivedFrom(BaseClass).Where(inventory.Has);

    /// <summary>Whether a power-up's property is a true flag</summary>
    internal static bool Flag(InventoryManager inventory, string powerup, string property) =>
        inventory.GetProperty(powerup, property) is { } value && (value is true || bool.TryParse(value.ToString(), out var b) && b);

    /// <summary>Whether one running makes the player unhurt</summary>
    internal static bool Invulnerable(InventoryManager inventory) =>
        Running(inventory).Any(p => Flag(inventory, p, "powerup.invulnerable"));

    /// <summary>The running power-up that put this weapon in hand, if one did</summary>
    internal static string? ForWeapon(InventoryManager inventory, string? weapon) =>
        weapon == null ? null : Running(inventory).FirstOrDefault(p =>
            string.Equals(inventory.GetStringProperty(p, "powerup.weapon"), weapon, StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether one running holds a weapon in the player's hand</summary>
    internal static bool HoldsAWeapon(InventoryManager inventory) =>
        Running(inventory).Any(p => inventory.GetStringProperty(p, "powerup.weapon") is { Length: > 0 });

    /// <summary>The status bar face one running shows, by the face's look-around frame; null for the usual one</summary>
    internal static string? Face(InventoryManager inventory, int faceFrame)
    {
        foreach (var powerup in Running(inventory))
        {
            switch (inventory.GetProperty(powerup, "powerup.face"))
            {
                case string { Length: > 0 } pic:
                    return pic;
                case IList<object> pics when pics.Count > 0:
                    return pics[Math.Abs(faceFrame) % pics.Count]?.ToString();
            }
        }
        return null;
    }

    /// <summary>A power-up's number property, or fallback when it has none (or it isn't one)</summary>
    internal static double Number(InventoryManager inventory, string powerup, string property, double fallback) =>
        inventory.GetProperty(powerup, property) is { } value
        && double.TryParse(value.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? number : fallback;

    /// <summary>The share of a hit the player takes, by every running powerup.damagefactor (1: all of it)</summary>
    internal static double DamageFactor(InventoryManager inventory) =>
        Running(inventory).Aggregate(1.0, (factor, p) => factor * Math.Max(Number(inventory, p, "powerup.damagefactor", 1), 0));

    /// <summary>The running night-vision power-up (powerup.nightvision), if there's one</summary>
    internal static string? NightVision(InventoryManager inventory) =>
        Running(inventory).FirstOrDefault(p => Flag(inventory, p, "powerup.nightvision"));

    /// <summary>The tint a night-vision power-up draws the view in (powerup.viewtint)</summary>
    internal const string DefaultViewTint = "#40FF40";

    /// <summary>
    /// The night-vision remap for a palette: each color's brightness, raised (a quarter more, and
    /// 48 of 255 added, so the darkest corners still show), as that much of the tint, then the
    /// palette's nearest color to it
    /// </summary>
    internal static byte[] NightVisionRemap(Func<byte, byte, byte, byte> closest, IReadOnlyList<(byte R, byte G, byte B)> palette, (byte R, byte G, byte B) tint)
    {
        var remap = new byte[256];
        for (int i = 0; i < 256 && i < palette.Count; i++)
        {
            var (r, g, b) = palette[i];
            double luma = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
            double lit = Math.Min(luma * 1.25 + 48 / 255.0, 1);
            remap[i] = closest((byte)Math.Round(tint.R * lit), (byte)Math.Round(tint.G * lit), (byte)Math.Round(tint.B * lit));
        }
        return remap;
    }

    /// <summary>
    /// The share of the time the world gets, in 256ths: the slowest running powerup.timescale
    /// (256 for none; at least 1, so the world never stops outright)
    /// </summary>
    internal static int TimeScale256(InventoryManager inventory)
    {
        int scale = 256;
        foreach (var p in Running(inventory))
            if (Number(inventory, p, "powerup.timescale", 1) is var share && share < 1)
                scale = Math.Min(scale, Math.Max((int)Math.Round(share * 256), 1));
        return scale;
    }

    /// <summary>
    /// The world's whole tics for <paramref name="tics"/> of the players', at a time scale in
    /// 256ths, carrying what's left of a tic in <paramref name="carry"/> (0-255) to the next frame
    /// </summary>
    internal static uint WorldTics(uint tics, int scale256, ref int carry)
    {
        if (scale256 >= 256)
        {
            carry = 0;
            return tics;
        }
        int total = carry + (int)tics * scale256;
        carry = total & 255;
        return (uint)(total >> 8);
    }

    /// <summary>Tics as the clock shows them: m:ss, the seconds begun counting down from (2100 is 0:30)</summary>
    internal static string TimerText(int tics)
    {
        int seconds = Math.Max(tics, 0) / 70;
        return $"{seconds / 60}:{seconds % 60:00}";
    }

    /// <summary>The key a power-up's timer message goes by (HudMessageManager.ShowKeyed)</summary>
    internal static string TimerKey(string powerup) => "powerup:" + powerup;
}
