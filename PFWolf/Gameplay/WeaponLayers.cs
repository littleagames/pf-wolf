namespace PFWolf.Gameplay;

// Inside the namespace, or PFWolf.Actor would be found first
using Actor = PFWolf.Entities.Actors.Actor;
using ActorSnapshot = PFWolf.Entities.Actors.ActorSnapshot;

/// <summary>Where one picture of the weapon in hand is drawn, from its usual place at the bottom middle of the view</summary>
internal class LayerPlacement
{
    /// <summary>How far right (left, negative) and down (up, negative), in the weapon's texels: 64 of them are its height</summary>
    public double X, Y;

    /// <summary>Drawn turned left to right about where it stands</summary>
    public bool Mirror;

    /// <summary>Doesn't bob as the player walks</summary>
    public bool NoBob;

    /// <summary>Stays put while the weapon goes down or comes up (A_Lower, A_Raise)</summary>
    public bool NoLower;

    internal void Write(BinaryWriter bw)
    {
        bw.Write(X);
        bw.Write(Y);
        bw.Write((byte)((Mirror ? 1 : 0) | (NoBob ? 2 : 0) | (NoLower ? 4 : 0)));
    }

    internal static T Read<T>(BinaryReader br) where T : LayerPlacement, new()
    {
        var place = new T { X = br.ReadDouble(), Y = br.ReadDouble() };
        int flags = br.ReadByte();
        (place.Mirror, place.NoBob, place.NoLower) = ((flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0);
        return place;
    }

    internal void CopyTo(LayerPlacement other) =>
        (other.X, other.Y, other.Mirror, other.NoBob, other.NoLower) = (X, Y, Mirror, NoBob, NoLower);
}

/// <summary>One more picture over the weapon in hand, playing a state of the weapon's class by itself</summary>
internal sealed class WeaponLayer : LayerPlacement
{
    /// <summary>Its number: below 1 it's drawn behind the weapon, above 1 in front, lowest first</summary>
    public required int Number { get; init; }

    /// <summary>An actor of the weapon's class, on the layer's own state</summary>
    public required Actor Sprite { get; init; }

    /// <summary>Put on its state this tic, by an action that ran before its turn: its tics count from the next</summary>
    public bool Fresh;
}

/// <summary>
/// The weapon in hand's layers, as ZDoom's overlays (A_Overlay): more pictures drawn with it,
/// each playing one of the weapon's states on its own clock, so the left gun of a pair can fire
/// while the right one's still coming down. The weapon itself is layer 1.
///
/// They belong to the weapon's actor (Actor.Layers), so whatever puts another weapon in hand, or
/// starts this one afresh, leaves them behind with it. Gameplay/WeaponInHand.cs runs them,
/// Rendering/SpriteDrawing.cs draws them, and a save or a mid-game join keeps them
/// (<see cref="SavedWeaponLayers"/>).
/// </summary>
internal sealed class WeaponLayers
{
    /// <summary>The weapon's own number, as ZDoom's PSP_WEAPON</summary>
    internal const int Weapon = 1;

    /// <summary>Where the weapon itself is drawn</summary>
    public LayerPlacement Main { get; } = new();

    private WeaponLayer[] all = [];

    /// <summary>The layers besides the weapon, lowest number first. Never changed in place, so it can be walked while an action adds or takes off layers</summary>
    public IReadOnlyList<WeaponLayer> All => all;

    internal WeaponLayer? Find(int number) => Array.Find(all, layer => layer.Number == number);

    internal bool Has(Actor actor) => Array.Exists(all, layer => ReferenceEquals(layer.Sprite, actor));

    /// <summary>Where a layer's drawn (the weapon itself for 1), or null when there's none of that number</summary>
    internal LayerPlacement? PlacementOf(int number) => number == Weapon ? Main : Find(number);

    internal void Add(WeaponLayer layer) =>
        all = [.. all.Where(other => other.Number != layer.Number).Append(layer).OrderBy(other => other.Number)];

    /// <summary>Takes off the layers from one number to another; one taking itself off stops where it is (Actor.IsRemoved)</summary>
    internal void Remove(int from, int to)
    {
        foreach (var layer in all)
            if (layer.Number >= from && layer.Number <= to)
                layer.Sprite.IsRemoved = true;
        Prune();
    }

    /// <summary>Drops the layers whose actor's gone (A_ClearOverlays, or an A_Remove of its own)</summary>
    internal void Prune()
    {
        if (Array.Exists(all, layer => layer.Sprite.IsRemoved))
            all = Array.FindAll(all, layer => !layer.Sprite.IsRemoved);
    }
}

/// <summary>The weapon in hand's layers as a save (or someone joining mid-game) has them</summary>
internal sealed record SavedWeaponLayers(LayerPlacement Main, IReadOnlyList<(int Number, LayerPlacement At, ActorSnapshot Sprite)> Layers)
{
    // Anything claiming more than this is garbage
    private const int MaxLayers = 1024;

    /// <summary>Writes a weapon's layers: whether it has any, then where the weapon is and each layer</summary>
    internal static void Write(BinaryWriter bw, Actor? weapon)
    {
        bw.Write(weapon?.Layers != null);
        if (weapon?.Layers is not { } layers)
            return;
        layers.Main.Write(bw);
        bw.Write(layers.All.Count);
        foreach (var layer in layers.All)
        {
            bw.Write(layer.Number);
            layer.Write(bw);
            ActorSnapshot.Capture(layer.Sprite).Write(bw);
        }
    }

    internal static SavedWeaponLayers? Read(BinaryReader br)
    {
        if (!br.ReadBoolean())
            return null;
        var main = LayerPlacement.Read<LayerPlacement>(br);
        int count = br.ReadInt32();
        if (count is < 0 or > MaxLayers)
            throw new InvalidDataException($"Bad count of weapon layers: {count}.");
        var layers = new List<(int, LayerPlacement, ActorSnapshot)>(count);
        for (int i = 0; i < count; i++)
            layers.Add((br.ReadInt32(), LayerPlacement.Read<LayerPlacement>(br), ActorSnapshot.Read(br)));
        return new(main, layers);
    }

    /// <summary>Puts the layers on a weapon just made again; those of a class that's gone, or another weapon's, are left out</summary>
    internal void ApplyTo(Actor weapon, Func<string, Actor?> create)
    {
        var layers = weapon.Layers = new WeaponLayers();
        Main.CopyTo(layers.Main);
        foreach (var (number, at, snapshot) in Layers)
        {
            if (!string.Equals(snapshot.ClassName, weapon.Name, StringComparison.OrdinalIgnoreCase) || create(snapshot.ClassName) is not { } sprite)
                continue;
            snapshot.ApplyTo(sprite);
            var layer = new WeaponLayer { Number = number, Sprite = sprite };
            at.CopyTo(layer);
            layers.Add(layer);
        }
    }
}
