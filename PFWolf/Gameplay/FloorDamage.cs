using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <param name="HurtPlayer">Hurts a player (no attacker: the floor)</param>
/// <param name="HurtMonster">Hurts an enemy</param>
/// <param name="Flats">The mapdefs flats (their damage table)</param>
/// <param name="FloorTexture">The texture a tile's floor shows (MapManager.FlatTextureName)</param>
internal sealed record FloorDamageHooks(Action<Entities.Actors.PlayerPawn, int> HurtPlayer, Action<Entities.Actors.Monster, int> HurtMonster,
    Func<Assets.MapFlatsTranslation> Flats, Func<int, int, string?> FloorTexture);

/// <summary>
/// Floors that hurt (mapdefs flats `damage`, by texture name: Midnight Assault's electrified
/// water, CheckDamagingFloors): every so many tics of the level clock, each living player and
/// (unless the floor says not) each shootable enemy standing on one takes its damage. A switch
/// turns one on or off by changing the floor's texture (A_ChangeTexture).
/// It goes by the clock alone and remembers nothing, so someone joining a game partway, and a
/// loaded save, are hurt just when everyone else would be.
/// </summary>
internal sealed class FloorDamage(MapManager map, GameSession session, FloorDamageHooks hooks)
{
    /// <summary>Each frame, after everyone's moved</summary>
    /// <param name="tics">How far the level's clock goes on at the end of the frame (the level loop's WorldTics)</param>
    internal void Tick(int tics)
    {
        int before = session.GameState.TimeCount;
        int now = before + tics;
        var flats = hooks.Flats();
        if (flats.Damage.Count == 0 || now == before)
            return;

        foreach (var pawn in map.Players.ToList())
        {
            if (pawn.State.Health > 0 && DamageAt(flats, pawn.TileX, pawn.TileY, before, now) is { } damage)
                hooks.HurtPlayer(pawn, damage.Amount);
        }

        foreach (var monster in map.GetActors().OfType<Entities.Actors.Monster>().ToList())
        {
            if (!monster.IsRemoved && monster.Hitpoints > 0 && monster.RuntimeFlags.Has(ObjFlags.Shootable)
                && DamageAt(flats, monster.TileX, monster.TileY, before, now) is { Enemies: true } damage)
                hooks.HurtMonster(monster, damage.Amount);
        }
    }

    // The tile's floor's damage, if it hurts and its interval comes round this frame
    Assets.MapFloorDamage? DamageAt(Assets.MapFlatsTranslation flats, int x, int y, int before, int now)
    {
        if (!map.InMap(x, y))
            return null;
        if (flats.DamageFor(hooks.FloorTexture(x, y)) is not { Amount: > 0 } damage)
            return null;
        int every = Math.Max(damage.Tics, 1);
        return now / every > before / every ? damage : null;
    }
}
