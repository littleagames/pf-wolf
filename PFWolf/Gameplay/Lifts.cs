using PFWolf.Constants;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>
/// A platform lift on the move (docs/dev/lifts-plan.md): the tiles with its tag, each a column
/// whose top (its lower block's stop; 0 for the ground) is the platform, riders standing on the
/// story over it. Its platform rises or sinks smoothly (Level, in texels), its tiles' blocks and its
/// riders' story following the whole story nearest it (Top), then (with a wait) it goes back to Home.
/// </summary>
internal sealed class MovingLift
{
    public ushort Tag;
    public byte Top;                    // the platform's top now, in stories up from the ground (0: the ground)
    public byte Target;                 // where it's going
    public byte Home;                   // where it goes back to after the wait (Target, for one way)
    public short Level;                 // the platform's height now, in texels up from the ground (Top is the whole story nearest it)
    public byte Speed;                  // texels a tic
    public short Wait;                  // tics it waits at Target before going back to Home
    public short Waiting;               // tics left of that wait; -1 while it moves
    public bool Monsters;               // enemies set it off by stepping on (lifts-plan phase 4)
    public string StartSound = "", StopSound = "";

    /// <summary>How far the platform is over (or under) Top, in texels: what its riders are raised by (-32 to 32)</summary>
    public int Rise => Level - Top * GameConstants.TextureSize;

    public void Write(BinaryWriter bw)
    {
        bw.Write(Tag);
        bw.Write(Top);
        bw.Write(Target);
        bw.Write(Home);
        bw.Write(Level);
        bw.Write(Speed);
        bw.Write(Wait);
        bw.Write(Waiting);
        bw.Write(Monsters);
        bw.Write(StartSound);
        bw.Write(StopSound);
    }

    public static MovingLift Read(BinaryReader br)
    {
        var lift = new MovingLift
        {
            Tag = br.ReadUInt16(),
            Top = br.ReadByte(),
            Target = br.ReadByte(),
            Home = br.ReadByte(),
            Level = br.ReadInt16(),
            Speed = br.ReadByte(),
            Wait = br.ReadInt16(),
            Waiting = br.ReadInt16(),
            Monsters = br.ReadBoolean(),
            StartSound = br.ReadString(),
            StopSound = br.ReadString(),
        };
        int max = GameConstants.MaxWallStories - 1;
        if (lift.Top > max || lift.Target > max || lift.Home > max || lift.Level < 0 || lift.Level > max * GameConstants.TextureSize || lift.Speed == 0)
            throw new InvalidDataException($"Bad moving lift (tag {lift.Tag}).");
        return lift;
    }

    public MovingLift Clone() => (MovingLift)MemberwiseClone();
}

/// <summary>What lifts need from the game</summary>
/// <param name="PlaySoundAt">Plays a sound from a tile</param>
/// <param name="PlayerMoved">A player's story changed under them (their view and the like catch up)</param>
internal sealed record LiftHooks(Action<string, int, int>? PlaySoundAt = null, Action<Entities.Actors.PlayerPawn>? PlayerMoved = null);

/*
=============================================================================

                                PLATFORM LIFTS

A_Lift(mode, stories[, speed[, wait[, "start sound"[, "stop sound"[, "monsters"]]]]]) on a switch
or trigger works the tiles with its tag; game.lift(tag, ...) and an actor's A_Lift(tag, ...)
name the tag. mode is up or down (by stories) or to (the story the riders end up on). A lift's
platform moves smoothly, Speed texels a tic; half way between two stories each tile's block from
the ground (none at the ground) grows or shrinks a story, the level's solid tiles are worked out
again, and whoever and whatever stands on the platform's story goes up or down a story with it.
In between, its riders' views and sprites are raised or lowered by how far the platform is from
that story (RideRise), so the ride looks smooth; seen from elsewhere the blocks step. It stops below a tile's upper block, a story under it (room for the
riders), and below story 8; it won't go below the ground. With a wait (tics, 105 when left out) it
goes back after it; a negative wait leaves it there. A player riding it can't step off a moving
lift's tiles.

=============================================================================
*/

internal sealed class Lifts(MapManager map, GameSession session)
{
    /// <summary>What the lifts need from the game: set once it's made (MapManager makes the lifts)</summary>
    internal LiftHooks Hooks { get; set; } = new();

    internal const int DefaultSpeed = 2;            // texels a tic: a story in 32 tics
    internal const int DefaultWait = 105;           // tics at the top (a second and a half)

    /// <summary>The lifts on the move, in the order they were set off</summary>
    internal readonly List<MovingLift> Moving = [];

    internal void Clear() => Moving.Clear();

    internal void Register()
    {
        Entities.MapTriggerRegistry.Register("A_Lift", (trigger, args) => Start(trigger.Tag, args));
        Entities.Actors.ActorActionRegistry.Register("A_Lift", (_, args) =>
        {
            if (ushort.TryParse(args.ElementAtOrDefault(0), out var tag))
                Start(tag, args[1..]);
            else
                Console.WriteLine($"A_Lift from an actor: \"{args.ElementAtOrDefault(0)}\" isn't a tag");
        });
    }

    /// <summary>The lift with a tag on the move, if it is</summary>
    internal MovingLift? MovingWithTag(ushort tag) => Moving.FirstOrDefault(l => l.Tag == tag);

    /// <summary>
    /// A lift's tiles: those with its tag that are floor (not a wall, door or trigger tile: the
    /// switch that sets it off has its tag too)
    /// </summary>
    internal IEnumerable<(int X, int Y)> Tiles(ushort tag) => map.TaggedTiles(tag).Where(t => IsLiftTile(t.X, t.Y));

    /// <summary>Whether a tile's one of the lift with a tag's</summary>
    internal bool OnLift(int x, int y, ushort tag) => map.InMap(x, y) && map.GetTag(x, y) == tag && IsLiftTile(x, y);

    bool IsLiftTile(int x, int y) =>
        !map.IsWallCode(x, y) && (map.TileMap[x, y] & GameConstants.BitDoor) == 0 && map.GetTrigger(x, y) == null;

    /// <summary>A lift's top now: its first tile's (<see cref="Column"/>); null with no tiles</summary>
    internal int? TopOf(ushort tag)
    {
        foreach (var (x, y) in Tiles(tag))
            return Column(x, y).Top;
        return null;
    }

    /// <summary>
    /// A lift tile's column: the top of its block from the ground (a wall's default one too; 0 for
    /// none: the platform's the ground), and the block over it, if any. A tile whose only block
    /// starts above the ground has that block over it, and its platform at the ground.
    /// </summary>
    internal (int Top, (int Start, int Stop)? Over) Column(int x, int y) => map.BlockSpan(x, y) switch
    {
        (1, var stop) => (stop, map.UpperSpan(x, y)),
        { } overhead => (0, overhead),
        null => (0, null),
    };

    // Sets a lift tile's column to a top, keeping the block over it
    void SetColumn(int x, int y, int top)
    {
        var over = Column(x, y).Over;
        if (top == 0)
            map.SetBlocks(x, y, over?.Start ?? 0, over?.Stop ?? 0, 0, 0);
        else
            map.SetBlocks(x, y, 1, top, over?.Start ?? 0, over?.Stop ?? 0);
    }

    /// <summary>
    /// Sets the lift with a tag off (A_Lift's arguments after the tag): false if it has no tiles,
    /// is moving already, the mode or story is wrong, or it has nowhere to go
    /// </summary>
    internal bool Start(ushort tag, string[] args)
    {
        if (tag == 0 || MovingWithTag(tag) != null || TopOf(tag) is not { } top)
            return false;

        string mode = (args.ElementAtOrDefault(0) ?? "").Trim().ToLowerInvariant();
        int stories = int.TryParse(args.ElementAtOrDefault(1), out var n) ? n : 1;
        int target = mode switch
        {
            "up" => top + stories,
            "down" => top - stories,
            "to" => stories - 1,            // the riders' story
            _ => -1,
        };
        if (target < 0)
        {
            Console.WriteLine($"A_Lift: \"{mode}\" with {stories} isn't somewhere to go (up or down by stories, or to a story)");
            return false;
        }
        target = Math.Min(target, Highest(tag));
        if (target == top)
            return false;

        int speed = int.TryParse(args.ElementAtOrDefault(2), out var s) && s > 0 ? Math.Min(s, GameConstants.TextureSize) : DefaultSpeed;
        int wait = int.TryParse(args.ElementAtOrDefault(3), out var w) ? w : DefaultWait;
        var lift = new MovingLift
        {
            Tag = tag, Top = (byte)top, Level = (short)(top * GameConstants.TextureSize), Target = (byte)target, Home = (byte)(wait < 0 ? target : top),
            Speed = (byte)speed, Wait = (short)Math.Clamp(wait, -1, short.MaxValue), Waiting = -1,
            StartSound = (args.ElementAtOrDefault(4) ?? "").Trim(), StopSound = (args.ElementAtOrDefault(5) ?? "").Trim(),
            Monsters = args.Skip(6).Any(a => a.Trim().Equals("monsters", StringComparison.OrdinalIgnoreCase)),
        };
        Moving.Add(lift);
        PlayAtLift(lift, lift.StartSound);
        return true;
    }

    /// <summary>The highest top a lift can reach: a story under its tiles' lowest upper block, below story 8</summary>
    internal int Highest(ushort tag)
    {
        int highest = GameConstants.MaxWallStories - 1;
        foreach (var (x, y) in Tiles(tag))
            if (Column(x, y).Over is var (start, _))
                highest = Math.Min(highest, start - 2);
        return Math.Max(highest, 0);
    }

    /// <summary>Each tic: every moving lift moves on, a story at a time, and those done waiting go back</summary>
    internal void Tick()
    {
        for (int i = 0; i < Moving.Count;)
        {
            if (Move(Moving[i]))
                i++;
            else
                Moving.RemoveAt(i);
        }
    }

    // A lift's tic: false once it's done
    bool Move(MovingLift lift)
    {
        if (lift.Waiting >= 0)
        {
            lift.Waiting -= (short)Math.Min(session.Tics, (uint)short.MaxValue);
            if (lift.Waiting >= 0)
                return true;
            lift.Waiting = -1;
            lift.Target = lift.Home;        // and back
            PlayAtLift(lift, lift.StartSound);
            return true;
        }

        // smoothly toward its target; its blocks and riders change story half way between two
        int goal = lift.Target * GameConstants.TextureSize, step = lift.Speed * (int)session.Tics;
        bool up = goal > lift.Level;
        lift.Level = (short)(up ? Math.Min(lift.Level + step, goal) : Math.Max(lift.Level - step, goal));
        int nearest = (lift.Level + (up ? GameConstants.TextureSize / 2 : GameConstants.TextureSize / 2 - 1)) / GameConstants.TextureSize;
        while (lift.Top != nearest)
            Step(lift, nearest > lift.Top ? 1 : -1);
        if (lift.Level != goal)
            return true;

        PlayAtLift(lift, lift.StopSound);
        if (lift.Target != lift.Home)
        {
            lift.Waiting = lift.Wait;
            return true;
        }
        return false;
    }

    // The lift's top moves a story up or down: its tiles' blocks, what's solid, and its riders
    void Step(MovingLift lift, int dir)
    {
        int from = lift.Top, to = from + dir;
        var tiles = Tiles(lift.Tag).ToHashSet();

        // who and what's on the platform now (its story, from + 1), before the blocks change
        var riders = map.GetActors()
            .Where(a => !a.IsRemoved && tiles.Contains((a.TileX, a.TileY)) && map.StoryOf(a) == from + 1)
            .ToList();

        foreach (var (x, y) in tiles)
            SetColumn(x, y, to);
        lift.Top = (byte)to;
        map.ApplyStory();

        var things = new List<Entities.Actors.Actor>();
        foreach (var rider in riders)
        {
            if (rider is Entities.Actors.PlayerPawn pawn)
            {
                pawn.Story = map.OwnStory(to + 1);
                Hooks.PlayerMoved?.Invoke(pawn);
            }
            else
                things.Add(rider);
        }
        map.MoveToStory(things, to + 1);         // each on its new story's grid (the level's: ActorAt[])
    }

    /// <summary>The moving lift a player's riding: on one of its tiles, on its platform's story; null if none</summary>
    internal MovingLift? Riding(Entities.Actors.Actor who)
    {
        foreach (var lift in Moving)
        {
            if (lift.Waiting >= 0 || map.StoryOf(who) != lift.Top + 1)
                continue;
            if (OnLift(who.TileX, who.TileY, lift.Tag))
                return lift;
        }
        return null;
    }

    /// <summary>
    /// How far a lift's riding an actor over (or under) its story's floor, in texels (-32 to 32):
    /// the platform between whole stories, which the rider's view and sprite follow. 0 for one not
    /// on a moving lift's platform.
    /// </summary>
    internal int RideRise(Entities.Actors.Actor who)
    {
        if (Moving.Count == 0)
            return 0;
        foreach (var lift in Moving)
            if (lift.Rise != 0 && map.StoryOf(who) == lift.Top + 1 && OnLift(who.TileX, who.TileY, lift.Tag))
                return lift.Rise;
        return 0;
    }

    void PlayAtLift(MovingLift lift, string sound)
    {
        if (sound.Length == 0 || Hooks.PlaySoundAt == null)
            return;
        foreach (var (x, y) in Tiles(lift.Tag))
        {
            Hooks.PlaySoundAt(sound, x, y);
            return;
        }
    }

    internal void Write(BinaryWriter bw)
    {
        bw.Write(Moving.Count);
        foreach (var lift in Moving)
            lift.Write(bw);
    }

    internal static List<MovingLift> Read(BinaryReader br) =>
        [.. Enumerable.Range(0, Math.Max(br.ReadInt32(), 0)).Select(_ => MovingLift.Read(br))];

    /// <summary>Lifts moving as a level body had them (copies: a hub level's kept body stays as it was)</summary>
    internal void Restore(IEnumerable<MovingLift> lifts)
    {
        Moving.Clear();
        Moving.AddRange(lifts.Select(l => l.Clone()));
    }
}
