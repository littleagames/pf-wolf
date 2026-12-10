namespace PFWolf.Entities.Actors;

/// <summary>
/// An actor's runtime state as it is written to a save game. Class-level data (states, flags,
/// properties, radius) isn't stored: it is rebuilt from actordefs by class name on load. The
/// current frame is stored as its state group plus the frame's position within that group,
/// since frames are resolved objects with no identity of their own across a reload.
/// </summary>
internal sealed record ActorSnapshot
{
    public required string ClassName { get; init; }
    public bool IsPlayer { get; init; }
    public string? StateName { get; init; }
    public int StateFrame { get; init; }
    public short TicCount { get; init; }
    public ActiveType Active { get; init; }
    public ObjDir Dir { get; init; }
    public short Angle { get; init; }
    public short Hitpoints { get; init; }
    public int Speed { get; init; }
    public int Distance { get; init; }
    public short Temp1 { get; init; }
    public short Temp2 { get; init; }
    public short Temp3 { get; init; }
    public short Ammo { get; init; }
    public byte SeekX { get; init; }
    public byte SeekY { get; init; }
    public byte TryDir { get; init; }
    public bool Hidden { get; init; }
    public byte AreaNumber { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public byte TileX { get; init; }
    public byte TileY { get; init; }
    public ushort Tag { get; init; }
    public ObjFlags RuntimeFlags { get; init; }
    public LightOverride? Light { get; init; }
    public List<string> CarriedDrops { get; init; } = [];
    public ushort DeathLink { get; init; }
    public bool Cloaked { get; init; }
    public string? Faction { get; init; }
    public string? Translation { get; init; }
    public double Z { get; init; }
    public double ZSpeed { get; init; }
    public int Suspicion { get; init; }
    public ParticleOverride? Particles { get; init; }
    public int Story { get; init; }
    public int PushX { get; init; }
    public int PushY { get; init; }
    public int DispX { get; init; }
    public int DispY { get; init; }

    public static ActorSnapshot Capture(Actor actor)
    {
        var (stateName, stateFrame) = LocateState(actor);
        return new ActorSnapshot
        {
            ClassName = actor.Name,
            IsPlayer = actor is PlayerPawn,
            StateName = stateName,
            StateFrame = stateFrame,
            // a smart-anim frame's TicCount is always 1: it keeps the frame's countdown instead, plus
            // one, and A_AnimDelay's delay plus one in the high byte (0, none: saves from before it)
            TicCount = actor.CurrentState is { SmartAnim: true }
                ? (short)(Math.Clamp(actor.AnimDelay + 1, 0, 127) << 8 | Math.Clamp(actor.SmartCount + 1, 0, 255))
                : actor.TicCount,
            Active = actor.Active,
            Dir = actor.Dir,
            Angle = actor.Angle,
            Hitpoints = actor.Hitpoints,
            Speed = actor.Speed,
            Distance = actor.Distance,
            Temp1 = actor.Temp1,
            Temp2 = actor.Temp2,
            Temp3 = actor.Temp3,
            // Blake Stone's AI's own (BlakeMonster); written for every actor, so saves keep one layout
            Ammo = (actor as BlakeMonster)?.Ammo ?? 0,
            SeekX = (actor as BlakeMonster)?.SeekX ?? 0,
            SeekY = (actor as BlakeMonster)?.SeekY ?? 0,
            TryDir = (actor as BlakeMonster)?.TryDir ?? (byte)ObjDir.NoDir,
            Hidden = actor.Hidden,
            AreaNumber = actor.AreaNumber,
            X = actor.X,
            Y = actor.Y,
            TileX = actor.TileX,
            TileY = actor.TileY,
            Tag = actor.Tag,
            RuntimeFlags = actor.RuntimeFlags,
            Light = actor.LightState?.Override,
            CarriedDrops = [.. actor.CarriedDrops],
            DeathLink = actor.DeathLink,
            Cloaked = actor.Cloaked,
            Faction = actor.Faction,
            Translation = actor.Translation,
            Z = actor.Z,
            ZSpeed = actor.ZSpeed,
            Suspicion = (actor as Monster)?.Suspicion ?? 0,       // Gameplay/Stealth.cs
            Particles = actor.ParticleState?.Override,            // A_StartEmitter / A_StopEmitter (Rendering/Particles.cs)
            Story = actor.Story,
            // A shove (Monster.Knockback.cs): what's still to come, and how far it's off its walk
            PushX = (actor as Monster)?.PushX ?? 0,
            PushY = (actor as Monster)?.PushY ?? 0,
            DispX = (actor as Monster)?.DispX ?? 0,
            DispY = (actor as Monster)?.DispY ?? 0,
        };
    }

    /// <summary>Copies the saved runtime state onto a freshly created actor of the same class.</summary>
    public void ApplyTo(Actor actor)
    {
        actor.CurrentState = FindState(actor, StateName, StateFrame) ?? actor.CurrentState;
        actor.TicCount = TicCount;
        if (actor.CurrentState is { SmartAnim: true })
            (actor.SmartCount, actor.AnimDelay, actor.TicCount) = ((short)Math.Max((TicCount & 0xff) - 1, 0), (short)((TicCount >> 8 & 0x7f) - 1), 1);
        actor.Active = Active;
        actor.Dir = Dir;
        actor.Angle = Angle;
        actor.Hitpoints = Hitpoints;
        actor.Speed = Speed;
        actor.Distance = Distance;
        actor.Temp1 = Temp1;
        actor.Temp2 = Temp2;
        actor.Temp3 = Temp3;
        if (actor is BlakeMonster blake)
        {
            blake.Ammo = Ammo;
            blake.SeekX = SeekX;
            blake.SeekY = SeekY;
            blake.TryDir = TryDir;
        }
        actor.Hidden = Hidden;
        actor.AreaNumber = AreaNumber;
        actor.X = X;
        actor.Y = Y;
        actor.TileX = TileX;
        actor.TileY = TileY;
        actor.Tag = Tag;
        actor.RuntimeFlags = RuntimeFlags;
        if (Light != null)
            (actor.LightState ??= new ActorLightState()).Override = Light;
        actor.CarriedDrops = [.. CarriedDrops];
        actor.DeathLink = DeathLink;
        actor.Cloaked = Cloaked;
        actor.Faction = Faction;
        actor.Translation = Translation;
        actor.Z = Z;
        actor.ZSpeed = ZSpeed;
        if (actor is Monster monster)
        {
            monster.Suspicion = Suspicion;
            (monster.PushX, monster.PushY, monster.DispX, monster.DispY) = (PushX, PushY, DispX, DispY);
        }
        if (Particles != null)
            (actor.ParticleState ??= new ActorParticleState()).Override = Particles;
        actor.Story = Story;
        actor.SyncPosition();
    }

    public void Write(BinaryWriter bw)
    {
        bw.Write(ClassName);
        bw.Write(IsPlayer);
        bw.Write(StateName ?? "");
        bw.Write(StateFrame);
        bw.Write(TicCount);
        bw.Write((byte)Active);
        bw.Write((byte)Dir);
        bw.Write(Angle);
        bw.Write(Hitpoints);
        bw.Write(Speed);
        bw.Write(Distance);
        bw.Write(Temp1);
        bw.Write(Temp2);
        bw.Write(Temp3);
        bw.Write(Ammo);
        bw.Write(SeekX);
        bw.Write(SeekY);
        bw.Write(TryDir);
        bw.Write(Hidden);
        bw.Write(AreaNumber);
        bw.Write(X);
        bw.Write(Y);
        bw.Write(TileX);
        bw.Write(TileY);
        bw.Write(Tag);
        bw.Write((int)RuntimeFlags);
        bw.Write(Light != null);
        Light?.Write(bw);
        bw.Write(CarriedDrops.Count);
        foreach (var drop in CarriedDrops)
            bw.Write(drop);
        bw.Write(DeathLink);
        bw.Write(Cloaked);
        bw.Write(Faction ?? "");
        bw.Write(Translation ?? "");
        bw.Write(Z);
        bw.Write(ZSpeed);
        bw.Write(Suspicion);
        bw.Write(Particles != null);
        Particles?.Write(bw);
        bw.Write((byte)Story);
        bw.Write(PushX);
        bw.Write(PushY);
        bw.Write(DispX);
        bw.Write(DispY);
    }

    public static ActorSnapshot Read(BinaryReader br)
    {
        var className = br.ReadString();
        var isPlayer = br.ReadBoolean();
        var stateName = br.ReadString();
        return new ActorSnapshot
        {
            ClassName = className,
            IsPlayer = isPlayer,
            StateName = stateName.Length == 0 ? null : stateName,
            StateFrame = br.ReadInt32(),
            TicCount = br.ReadInt16(),
            Active = (ActiveType)br.ReadByte(),
            Dir = (ObjDir)br.ReadByte(),
            Angle = br.ReadInt16(),
            Hitpoints = br.ReadInt16(),
            Speed = br.ReadInt32(),
            Distance = br.ReadInt32(),
            Temp1 = br.ReadInt16(),
            Temp2 = br.ReadInt16(),
            Temp3 = br.ReadInt16(),
            Ammo = br.ReadInt16(),
            SeekX = br.ReadByte(),
            SeekY = br.ReadByte(),
            TryDir = br.ReadByte(),
            Hidden = br.ReadBoolean(),
            AreaNumber = br.ReadByte(),
            X = br.ReadInt32(),
            Y = br.ReadInt32(),
            TileX = br.ReadByte(),
            TileY = br.ReadByte(),
            Tag = br.ReadUInt16(),
            RuntimeFlags = (ObjFlags)br.ReadInt32(),
            Light = br.ReadBoolean() ? LightOverride.Read(br) : null,
            CarriedDrops = [.. Enumerable.Range(0, br.ReadInt32()).Select(_ => br.ReadString())],
            DeathLink = br.ReadUInt16(),
            Cloaked = br.ReadBoolean(),
            Faction = br.ReadString() is { Length: > 0 } faction ? faction : null,
            Translation = br.ReadString() is { Length: > 0 } translation ? translation : null,
            Z = br.ReadDouble(),
            ZSpeed = br.ReadDouble(),
            Suspicion = br.ReadInt32(),
            Particles = br.ReadBoolean() ? ParticleOverride.Read(br) : null,
            Story = br.ReadByte(),
            PushX = br.ReadInt32(),
            PushY = br.ReadInt32(),
            DispX = br.ReadInt32(),
            DispY = br.ReadInt32(),
        };
    }

    // A group's frames are linked in order from its first frame (ActorStateResolver), so a
    // frame's position is how many Next hops it is from there while still inside the group.
    private static (string? StateName, int Frame) LocateState(Actor actor)
    {
        var current = actor.CurrentState;
        if (current == null || !actor.ResolvedStates.TryGetValue(current.StateName, out var frame))
            return (null, 0);

        var visited = new HashSet<ActorStateFrame>();
        for (var index = 0; frame != null && frame.StateName == current.StateName && visited.Add(frame); index++)
        {
            if (frame == current)
                return (current.StateName, index);
            frame = frame.Next;
        }

        return (current.StateName, 0);
    }

    private static ActorStateFrame? FindState(Actor actor, string? stateName, int frameIndex)
    {
        if (stateName == null || !actor.ResolvedStates.TryGetValue(stateName, out var frame))
            return null;

        for (var index = 0; index < frameIndex; index++)
        {
            // The actordefs changed since the save: settle for the last frame still in the group.
            if (frame.Next == null || frame.Next.StateName != stateName)
                break;
            frame = frame.Next;
        }

        return frame;
    }
}
