using NukedOPL3Sharp;
using OpenTK.Audio.OpenAL;
using SDL2;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using PFWolf.Assets;
using PFWolf.Assets.Sounds;
using PFWolf.Loaders;

namespace PFWolf.Managers;

internal class AudioManager
{
    // Number of sound channels any sound may take
    private const int SourceCount = 16;

    // Voices kept back for named channels (a sound-seq entry's channel, and WeaponChannel), after
    // the SourceCount shared ones in _sources
    private const int ChannelCount = 4;

    /// <summary>
    /// The local player's weapon: each shot cuts off the last, as on Wolf4SDL's reserved player
    /// weapon channel (and DOS's one digitized channel), so a held chaingun retriggers rather than
    /// piling its shots up
    /// </summary>
    public const string WeaponChannel = "weapon";

    // IMF music is boosted as it's synthesized (ImfMusicSource), then brought back down here
    private const float MusicGain = 0.75f;

    // Streaming playback: how many buffers (100ms each) to prime before starting playback,
    // and the max look-ahead depth.
    private const int MusicStreamPrimedBuffers = 2;
    private const int MusicStreamQueueDepth = 6;

    private ALDevice _device;
    private ALContext _context;

    // Keyed by variant ("Digitized:name", "AdLib:name", ...), since the same sound can play
    // from a different device once one is switched off.
    private readonly Dictionary<string, int> _buffers = [];
    // The running pack's own sound sequences, found on first use (empty when it has none)
    private SoundSequenceAsset? _packSoundSeq;

    // The buffer each sound name last played, for Stop and IsPlaying.
    private readonly Dictionary<string, int> _lastBufferForSound = [];

    private bool _pcSoundEnabled = true;
    private bool _adLibSoundEnabled = true;
    private bool _digitizedSoundEnabled = true;
    private bool _musicEnabled = true;

    /// <summary>Whether sounds may fall back to their PC speaker variant.</summary>
    public bool PcSoundEnabled
    {
        get => _pcSoundEnabled;
        set => SetSoundDevice(ref _pcSoundEnabled, value);
    }

    /// <summary>Whether sounds may fall back to their AdLib variant.</summary>
    public bool AdLibSoundEnabled
    {
        get => _adLibSoundEnabled;
        set => SetSoundDevice(ref _adLibSoundEnabled, value);
    }

    /// <summary>Whether sounds may play their digitized variant.</summary>
    public bool DigitizedSoundEnabled
    {
        get => _digitizedSoundEnabled;
        set => SetSoundDevice(ref _digitizedSoundEnabled, value);
    }

    /// <summary>
    /// Whether music plays. While off, <see cref="PlayMusic"/> still records the track, and
    /// switching music back on starts it.
    /// </summary>
    public bool MusicEnabled
    {
        get => _musicEnabled;
        set
        {
            if (_musicEnabled == value)
                return;
            _musicEnabled = value;
            if (!value)
                StopMusicStream();
            else if (!string.IsNullOrEmpty(_requestedMusicTrack))
                PlayMusic(_requestedMusicTrack);
        }
    }

    /// <summary>The top of the <see cref="SoundVolume"/> and <see cref="MusicVolume"/> scale.</summary>
    public const int MaxVolume = 10;

    private int _soundVolume = MaxVolume;
    private int _musicVolume = MaxVolume;

    /// <summary>Sound effects volume, 0 (silent) to <see cref="MaxVolume"/>.</summary>
    public int SoundVolume
    {
        get => _soundVolume;
        set
        {
            _soundVolume = Math.Clamp(value, 0, MaxVolume);
            if (!IsActive)
                return;
            var gain = VolumeGain(_soundVolume);
            for (var i = 0; i < _sources.Length; i++)
                AL.Source(_sources[i], ALSourcef.Gain, _sourceVolumes[i] * _sourceMuffles[i] * gain);
            for (var layer = 0; layer < AmbientLayers; layer++)
                for (var voice = 0; voice < AmbientMixer.Voices; voice++)
                    ApplyAmbientGain(layer, voice);
            for (var i = 0; i < _loopSources.Length; i++)
                ApplyLoopGain(i);
        }
    }

    /// <summary>Music volume, 0 (silent) to <see cref="MaxVolume"/>. Applies to the playing track at once.</summary>
    public int MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Math.Clamp(value, 0, MaxVolume);
            if (IsActive)
                AL.Source(_musicSource, ALSourcef.Gain, _musicSourceGain * VolumeGain(_musicVolume));
        }
    }

    // The playing track's own gain, under the volume setting (see PlayMusic)
    private float _musicSourceGain = MusicGain;

    // Loudness is heard roughly logarithmically, so a squared curve makes each step sound
    // about as big as the last; a straight line would bunch the audible change at the bottom.
    private static float VolumeGain(int volume)
    {
        var fraction = volume / (float)MaxVolume;
        return fraction * fraction;
    }

    // Switching a device off silences whatever it's playing now.
    private void SetSoundDevice(ref bool enabled, bool value)
    {
        if (enabled == value)
            return;
        enabled = value;
        _variants.Clear();      // a sound may play from another device now
        if (!value)
            StopAll();
    }

    // The sound channels: the SourceCount shared ones, then ChannelCount kept for named channels
    private int _nextSource;
    private int[] _sources = [];

    // When each of _sources last started a sound (a count of starts), to take the oldest when none is free
    private long[] _startedAt = [];
    private long _starts;

    // Each of _sources' sound-seq volume (0 to 1), under the sound volume setting
    private float[] _sourceVolumes = [];

    /*
    Muffling (Gameplay/SoundMuffling.cs): a placed sound, an effect or a loop, is quieter for each
    shut door between it and the listener. Each keeps where it is and what's left of it; each
    tic (TickMuffling) that moves toward what MuffleAt says now, over MuffleTics, so a door
    opening swells the sound beyond it rather than cutting in.
    */

    /// <summary>What's left of a placed sound from (x, y), in tiles, through shut doors; unset, nothing's muffled</summary>
    public Func<float, float, float>? MuffleAt { get; set; }

    /// <summary>The tics a placed sound takes to go from unmuffled to all but silent, or back</summary>
    internal const int MuffleTics = 8;

    private (float X, float Y)?[] _sourcePlaces = [];       // each of _sources' place (null: at the listener)
    private float[] _sourceMuffles = [];                    // and what's left of it through shut doors

    private float Muffle(float x, float y) => MuffleAt?.Invoke(x, y) ?? 1;

    /// <summary>
    /// Placed sounds' levels move toward what's left of them through shut doors now (a door
    /// opened or shut, the listener moved), by so many tics' worth
    /// </summary>
    public void TickMuffling(int tics)
    {
        if (!IsActive || tics <= 0)
            return;
        float step = tics / (float)MuffleTics;
        float gain = VolumeGain(_soundVolume);
        for (int i = 0; i < _sources.Length; i++)
        {
            if (_sourcePlaces[i] is not { } place)
                continue;
            AL.GetSource(_sources[i], ALGetSourcei.SourceState, out int state);
            if ((ALSourceState)state != ALSourceState.Playing)
            {
                _sourcePlaces[i] = null;        // done: nothing to follow until it plays again
                continue;
            }
            if (MoveToward(ref _sourceMuffles[i], Muffle(place.X, place.Y), step))
            {
                AL.Source(_sources[i], ALSourcef.Gain, _sourceVolumes[i] * _sourceMuffles[i] * gain);
                ApplyDulling(_sources[i], _sourceMuffles[i], ref _sourceDulled[i]);
                ApplySend(_sources[i], _sourceSends[i], _sourceMuffles[i]);
            }
        }
        for (int v = 0; v < _loopSources.Length; v++)
        {
            if (LoopVoicePlaying(v) && MoveToward(ref _loopMuffles[v], Muffle(_loopPlaces[v].X, _loopPlaces[v].Y), step))
            {
                ApplyLoopGain(v);
                ApplyDulling(_loopSources[v], _loopMuffles[v], ref _loopDulled[v]);
                ApplySend(_loopSources[v], _loopSends[v], _loopMuffles[v]);
            }
        }
    }

    // A level a step nearer what it's going to; whether it changed
    private static bool MoveToward(ref float level, float target, float step)
    {
        if (level == target)
            return false;
        level = level < target ? Math.Min(level + step, target) : Math.Max(level - step, target);
        return true;
    }

    /// <summary>What's left of a loop voice through shut doors, for the loops command</summary>
    public float LoopVoiceMuffle(int voice) => voice >= 0 && voice < LoopVoices ? _loopMuffles[voice] : 1;

    // Each named channel's voice (an index into _sources, past the shared ones), given on first use
    private readonly Dictionary<string, int> _channelSources = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _reportedChannels = new(StringComparer.OrdinalIgnoreCase);

    private int _musicSource;
    private readonly Lazy<AssetManager> _assetManager;
    private readonly GameSession _session;
    private string _requestedMusicTrack = "";

    /// <summary>The track last started with <see cref="PlayMusic"/> (playing or paused), or "" if none.</summary>
    public string CurrentMusicTrack => _requestedMusicTrack;

    private Thread? _musicStreamThread;
    private CancellationTokenSource? _musicStreamCts;
    private bool _isPaused;
    private bool _isDisposed;

    // Opening the device takes up to half a second (OpenAL Soft starting its mixer), so it's
    // opened on another thread while startup reads the assets; the first use of sound waits for
    // it to be done (Available)
    private readonly Task _opening;

    // False when OpenAL couldn't be started: the game runs silent and every call here does nothing.
    // Read through Available, which waits for the device to be opened.
    private bool _opened;

    private bool Available
    {
        get
        {
            _opening.GetAwaiter().GetResult();
            return _opened;
        }
    }

    /// <summary>Whether sound is working; false when OpenAL couldn't be started (the game runs silent).</summary>
    public bool IsAvailable => Available;

    private bool IsActive => Available && !_isDisposed;

    public AudioManager(Lazy<AssetManager> assetManager, GameSession session)
    {
        _assetManager = assetManager;
        _session = session;
        for (int layer = 0; layer < AmbientLayers; layer++)
            _ambientMixers[layer] = MakeAmbientMixer(layer);
        _reverbMixer = new ReverbMixer(new ReverbMixerHooks(
            (slot, name) => _effects.LoadReverb(slot, name), (slot, gain) => _effects.SetSlotGain(slot, gain), RouteReverb));
        _opening = Task.Run(Open);
    }

    // The device, its context (current for the whole process, not just this thread) and the sources
    private void Open()
    {
        var failure = TryOpenDevice(out _device, out _context);
        if (failure != null)
        {
            // Startup output is shown on the signon screen, which asks IsAvailable first
            Console.WriteLine($"Sound is off: {failure}");
            return;
        }

        _sources = AL.GenSources(SourceCount + ChannelCount);
        _startedAt = new long[_sources.Length];
        _sourceVolumes = [.. Enumerable.Repeat(1.0f, _sources.Length)];
        _sourcePlaces = new (float, float)?[_sources.Length];
        _sourceMuffles = [.. Enumerable.Repeat(1.0f, _sources.Length)];
        _musicSource = AL.GenSource();
        AL.Source(_musicSource, ALSourceb.SourceRelative, true);
        _ambientSources = AL.GenSources(AmbientLayers * AmbientMixer.Voices);
        foreach (var source in _ambientSources)
        {
            AL.Source(source, ALSourceb.SourceRelative, true);
            AL.Source(source, ALSourceb.Looping, true);
        }
        // Placed loops: in the world, heard as the effects are (their MaxDistance is each loop's radius)
        _loopSources = AL.GenSources(LoopVoices);
        foreach (var source in _loopSources)
        {
            AL.Source(source, ALSourceb.SourceRelative, false);
            AL.Source(source, ALSourceb.Looping, true);
            AL.Source(source, ALSourcef.ReferenceDistance, 1.5f);
            AL.Source(source, ALSourcef.RolloffFactor, 0.35f);
        }
        foreach (var source in _sources)
        {
            AL.Source(source, ALSourceb.SourceRelative, true);
            AL.Source(source, ALSourcef.ReferenceDistance, 1.5f);
            AL.Source(source, ALSourcef.MaxDistance, 16.0f);
            AL.Source(source, ALSourcef.RolloffFactor, 0.35f);
        }
        _sourceDulled = new bool[_sources.Length];
        _sourceSends = [.. Enumerable.Repeat(1.0f, _sources.Length)];
        _effects.Open(_device);
        _opened = true;
    }

    /*
    The reverb (Managers/ReverbMixer.cs, a zone's or a script's: Gameplay/ZoneReverb.cs): every
    game sound, the effects, the channels and the placed loops, sends to the slot the mixer has
    them on, as much of it as its sound-seq reverb says (1 unless it says less). The music and the
    ambient loops never send: they're the space already. A muffled sound's send is dulled as its
    direct sound is.
    */

    private readonly ReverbMixer _reverbMixer;
    private float[] _sourceSends = [];                              // each of _sources' sound-seq reverb
    private readonly float[] _loopSends = [.. Enumerable.Repeat(1.0f, LoopVoices)];
    private bool _reverbEnabled = true;

    /// <summary>The Reverb setting (Options → Sound, s_reverb): off, every sound is dry</summary>
    public bool ReverbEnabled
    {
        get => _reverbEnabled;
        set
        {
            _reverbEnabled = value;
            UpdateReverbMaster();
        }
    }

    // Both slots heard while playing with the setting on; silent while paused (a menu's click is dry)
    private void UpdateReverbMaster()
    {
        if (IsActive)
            _reverbMixer.Master = _reverbEnabled && !_isPaused ? 1 : 0;
    }

    /// <summary>The reverb asked for (a preset's name), or null for none</summary>
    public string? Reverb => _reverbMixer.Requested;

    /// <summary>
    /// The reverb in place of the one there was: a preset's name (ReverbNames: cave,
    /// sewer-pipe...), or dry with null or "none", crossfading over so many tics. Asking for the
    /// one there is changes nothing.
    /// </summary>
    public void SetReverb(string? name, int fadeTics = 0)
    {
        if (IsActive)
            _reverbMixer.Set(name, fadeTics);
    }

    /// <summary>The reverb's crossfade moves on by so many tics</summary>
    public void TickReverb(int tics)
    {
        if (IsActive && !_isPaused)
            _reverbMixer.Tick(tics);
    }

    /// <summary>What reverb there is, for the reverb command: the slots ringing, each at its level</summary>
    public string DescribeReverb()
    {
        if (!IsActive)
            return "No reverb (sound is off)";
        if (!_effects.ReverbAvailable)
            return $"No reverb: {_effects.Description}";
        var slots = _reverbMixer.Describe().ToList();
        string setting = !_reverbEnabled ? " (the Reverb setting is off)" : _isPaused ? " (paused)" : "";
        return slots.Count == 0 ? $"No reverb{setting}" : $"Reverb: {string.Join("; ", slots)}{setting}";
    }

    // Every sound's send to the slot the mixer has them on now (ReverbMixer's Route)
    private void RouteReverb(int slot)
    {
        for (int i = 0; i < _sources.Length; i++)
            _effects.SetSend(_sources[i], slot, _sourceSends[i], _sourceDulled[i] ? AudioEffects.LowpassFor(_sourceMuffles[i]) : null);
        for (int v = 0; v < _loopSources.Length; v++)
            _effects.SetSend(_loopSources[v], slot, _loopSends[v], _loopDulled[v] ? AudioEffects.LowpassFor(_loopMuffles[v]) : null);
    }

    // A source's send as it starts or its muffle moves
    private void ApplySend(int source, float send, float muffle) =>
        _effects.SetSend(source, _reverbMixer.Routed, send, AudioEffects.LowpassFor(muffle));

    // EFX (Managers/AudioEffects.cs): the low-pass that dulls a muffled sound
    private readonly AudioEffects _effects = new();

    /// <summary>
    /// What sound the game has, for the soundinfo command: the device, OpenAL's version and
    /// whether EFX (muffled treble, reverb) is there
    /// </summary>
    public string SoundInfo()
    {
        if (!IsActive)
            return "Sound is off: OpenAL couldn't be started";
        string device = ALC.GetString(_device, AlcGetString.DeviceSpecifier) ?? "?";
        return $"Device: {device}\nOpenAL: {AL.Get(ALGetString.Version)} ({AL.Get(ALGetString.Vendor)}, {AL.Get(ALGetString.Renderer)})\n"
            + _effects.Description;
    }

    /// <summary>Whether EFX is there (muffled sounds dulled, reverb)</summary>
    public bool EffectsAvailable => IsActive && _effects.Available;

    // Each of _sources' and the loop voices' low-pass: on while it's muffled (and EFX is there)
    private bool[] _sourceDulled = [];
    private readonly bool[] _loopDulled = new bool[LoopVoices];

    // A source's low-pass as it's muffled: put on, changed, or taken off; nothing when there's none
    // and it needs none
    private void ApplyDulling(int source, float muffle, ref bool dulled)
    {
        var gainHF = AudioEffects.LowpassFor(muffle);
        if (gainHF == null && !dulled)
            return;
        _effects.SetDirectFilter(source, gainHF);
        dulled = gainHF != null && _effects.Available;
    }

    /// <summary>Whether a loop voice is dulled through shut doors, for the loops command</summary>
    public bool LoopVoiceDulled(int voice) => voice >= 0 && voice < LoopVoices && _loopDulled[voice];

    // The OpenAL library OpenTK loads when the bundled OpenAL Soft won't (NativeLibraries): an
    // OpenAL32.dll beside the exe or in System32 on Windows, the system's elsewhere (OpenAL Soft
    // on Linux, Apple's framework on macOS)
    private static string OpenALFileName =>
        OperatingSystem.IsWindows() ? "OpenAL32.dll"
        : OperatingSystem.IsMacOS() ? "/System/Library/Frameworks/OpenAL.framework/OpenAL"
        : "libopenal.so.1";

    // Opens the default device and makes a context current; on failure, returns why (null when it worked)
    private static string? TryOpenDevice(out ALDevice device, out ALContext context)
    {
        device = ALDevice.Null;
        context = ALContext.Null;
        var bundled = NativeLibraries.LoadBundledOpenAL(typeof(AL).Assembly, out var bundledFailure);
        if (bundled != null)
            OpenALLibraryNameContainer.OverridePath = bundled;
        try
        {
            device = ALC.OpenDevice(null);
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            if (bundled != null)
                return $"{bundled} was loaded, but OpenAL couldn't be started from it ({e.Message}).";
            return $"The bundled OpenAL Soft couldn't be loaded:{Environment.NewLine}  {bundledFailure}{Environment.NewLine}"
                + DescribeLibraryFailure(e);
        }

        if (device == ALDevice.Null)
            return "OpenAL couldn't open an audio device (no sound output, or it's in use / disabled).";

        context = ALC.CreateContext(device, (int[])null!);
        if (context == ALContext.Null || !ALC.MakeContextCurrent(context))
        {
            var error = ALC.GetError(device);
            if (context != ALContext.Null)
                ALC.DestroyContext(context);
            ALC.CloseDevice(device);
            device = ALDevice.Null;
            context = ALContext.Null;
            return $"OpenAL couldn't create an audio context ({error}).";
        }
        return null;
    }

    // Why OpenAL didn't load. OpenTK only says it couldn't, so load the library directly to get
    // the OS's reason; on Windows, also compare the bundled DLL's architecture with this process's.
    private static string DescribeLibraryFailure(Exception e)
    {
        var lines = new List<string> { $"{OpenALFileName} couldn't be loaded ({e.GetType().Name})." };
        var process = RuntimeInformation.ProcessArchitecture;
        lines.Add($"  Process: {process}, OS: {RuntimeInformation.OSArchitecture}");

        if (!OperatingSystem.IsWindows())
        {
            try
            {
                NativeLibrary.Free(NativeLibrary.Load(OpenALFileName));
                lines.Add("  Loading it directly works, so OpenTK looked somewhere else for it.");
            }
            catch (Exception loadError)
            {
                // Carries dlopen's reason: not found, or built for another architecture
                lines.Add($"  {loadError.Message}");
            }
            if (OperatingSystem.IsLinux())
                lines.Add("  Install OpenAL Soft: libopenal1 on Debian/Ubuntu, openal-soft on Fedora and Arch.");
            return string.Join(Environment.NewLine, lines);
        }

        var path = Path.Combine(AppContext.BaseDirectory, OpenALFileName);
        if (!File.Exists(path))
        {
            lines.Add($"  {path} isn't there either, nor one in System32");
            return string.Join(Environment.NewLine, lines);
        }

        var dllArchitecture = PortableExecutableArchitecture(path);
        lines.Add($"  {path}: {new FileInfo(path).Length:N0} bytes, {dllArchitecture ?? "not a readable DLL"}");
        if (dllArchitecture != null && !string.Equals(dllArchitecture, process.ToString(), StringComparison.OrdinalIgnoreCase))
            lines.Add($"  This {process} process can't load a DLL built for {dllArchitecture}: replace it with the {process} build of OpenAL Soft");

        try
        {
            NativeLibrary.Free(NativeLibrary.Load(path));
            lines.Add("  Loading it directly works, so OpenTK looked somewhere else for it.");
        }
        catch (Exception loadError)
        {
            // Carries the OS's reason, e.g. "not a valid Win32 application" or "Access is denied"
            lines.Add($"  {loadError.Message}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    // The CPU a PE file (DLL/EXE) was built for, read from its COFF header; null when it isn't one
    private static string? PortableExecutableArchitecture(string path)
    {
        try
        {
            using var reader = new BinaryReader(File.OpenRead(path));
            if (reader.ReadUInt16() != 0x5A4D) // "MZ"
                return null;
            reader.BaseStream.Position = 0x3C;
            reader.BaseStream.Position = reader.ReadInt32();
            if (reader.ReadUInt32() != 0x00004550) // "PE\0\0"
                return null;
            return reader.ReadUInt16() switch
            {
                0x014C => "X86",
                0x8664 => "X64",
                0xAA64 => "Arm64",
                0x01C4 => "Arm",
                var machine => $"machine 0x{machine:X4}"
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Plays a sound at the listener, with no distance attenuation or panning.
    /// </summary>
    public void Play(string name) => Play(name, null, null);

    /// <summary>
    /// Plays a sound at the listener on a named channel (<see cref="WeaponChannel"/>), cutting
    /// off what that channel played last; it wins over the sound's own sound-seq channel.
    /// </summary>
    public void Play(string name, string channel) => Play(name, null, channel);

    /// <summary>
    /// Plays a sound at a world position (in tiles), attenuated and panned relative to the
    /// listener set by <see cref="SetListener"/>.
    /// </summary>
    public void PlayAt(string name, float x, float y) => Play(name, (x, y), null);

    /// <summary>
    /// Moves the OpenAL listener to the player's world position (in tiles) and facing.
    /// Game space is x east / y south with angle 0 east and 90 north; this maps game x to
    /// AL +X and game y to AL +Z, so facing north looks down AL -Z with east on the right.
    /// </summary>
    public void SetListener(float x, float y, float angleDegrees)
    {
        if (!IsActive)
            return;
        var radians = angleDegrees * MathF.PI / 180.0f;
        AL.Listener(ALListener3f.Position, x, 0.0f, y);
        float[] orientation = [MathF.Cos(radians), 0.0f, -MathF.Sin(radians), 0.0f, 1.0f, 0.0f];
        AL.Listener(ALListenerfv.Orientation, orientation);
    }

    private void Play(string name, (float X, float Y)? position, string? channel)
    {
        if (!IsActive || Resolve(name) is not { } sound)
            return;

        var index = ChannelSource(channel ?? sound.Channel) ?? SharedSource();
        var source = _sources[index];
        _startedAt[index] = ++_starts;
        _sourceVolumes[index] = sound.Volume;
        _sourcePlaces[index] = position;
        _sourceMuffles[index] = position is { } place ? Muffle(place.X, place.Y) : 1;
        _lastBufferForSound[name.ToLowerInvariant()] = sound.Buffer;
        AL.Source(source, ALSourcef.Gain, sound.Volume * _sourceMuffles[index] * VolumeGain(_soundVolume));
        ApplyDulling(source, _sourceMuffles[index], ref _sourceDulled[index]);     // (taken off one reused unmuffled)
        _sourceSends[index] = sound.Reverb;
        ApplySend(source, sound.Reverb, _sourceMuffles[index]);
        AL.Source(source, ALSourcef.Pitch, sound.Pitch);
        StartSource(source, sound.Buffer, position);
        _lastStarted = (source, sound.Buffer);
    }

    // A named channel's voice, given it on first use; null for no channel, or one more than
    // there are voices kept for (that one shares, as an unnamed sound does, with a warning)
    private int? ChannelSource(string? channel)
    {
        if (string.IsNullOrWhiteSpace(channel))
            return null;
        if (_channelSources.TryGetValue(channel, out var index))
            return index;
        if (_channelSources.Count >= ChannelCount)
        {
            if (_reportedChannels.Add(channel))
                WarningLog.Write($"Sound channel {channel} is one more than the {ChannelCount} there can be: its sounds take any free voice");
            return null;
        }
        return _channelSources[channel] = SourceCount + _channelSources.Count;
    }

    /*
    A shared voice for a sound with no channel: a free one, looking on from the one taken last, as
    Wolf4SDL's Mix_GroupAvailable; with all sixteen sounding, the one started longest ago
    (Mix_GroupOldest). Taking the next in turn whether it was free or not cut off a long sound
    (a death scream, a boss's sighting) when a held chaingun went round all of them in a second
    or so.
    */
    private int SharedSource()
    {
        var index = PickSharedSource(SourceCount, _nextSource, _startedAt, i =>
        {
            AL.GetSource(_sources[i], ALGetSourcei.SourceState, out int state);
            return (ALSourceState)state == ALSourceState.Playing;
        });
        _nextSource = index + 1;
        return index;
    }

    /// <summary>
    /// Which of the first <paramref name="count"/> voices a sound with no channel takes: the
    /// first not sounding from <paramref name="next"/> on (round), else the one started longest ago
    /// </summary>
    internal static int PickSharedSource(int count, int next, IReadOnlyList<long> startedAt, Func<int, bool> sounding)
    {
        for (var i = 0; i < count; i++)
        {
            var index = (next + i) % count;
            if (!sounding(index))
                return index;
        }

        var oldest = 0;
        for (var i = 1; i < count; i++)
            if (startedAt[i] < startedAt[oldest])
                oldest = i;
        return oldest;
    }

    /*
    The ambient loop: one sound at a time, looping at the listener on a source of its own (an
    area's ambience, as Midnight Assault's DoAmbience played on its chan_ambient). It isn't one
    of the effects channels, so a new sound never takes it, and WaitSoundDone and
    IsAnySoundPlaying leave it out (a level's exit doesn't wait on it). StopAll stops it, and
    pausing pauses it. It has two voices, so that a change can fade over (Managers/AmbientMixer.cs).

    There are two such loops, layers: the second plays over the first (rain over the wind), each
    with its own mixer and voices, set apart (a zone's ambient-2, game.ambient's layer 2).
    _ambientSources holds the first layer's voices, then the second's.
    */

    /// <summary>How many ambient loops can play at once, one over the other</summary>
    public const int AmbientLayers = 2;

    private int[] _ambientSources = [];
    private readonly float[] _ambientVolumes = [.. Enumerable.Repeat(1.0f, AmbientLayers * AmbientMixer.Voices)];     // each voice's sound-seq volume
    private readonly AmbientMixer[] _ambientMixers = new AmbientMixer[AmbientLayers];
    private readonly (string? Name, int FadeTics)?[] _pausedAmbient = new (string?, int)?[AmbientLayers];   // asked for while paused, for when play goes on

    // A layer's voice's index in _ambientSources
    private static int AmbientVoice(int layer, int voice) => layer * AmbientMixer.Voices + voice;

    private AmbientMixer MakeAmbientMixer(int layer) => new(new AmbientMixerHooks(
        (voice, name) => StartAmbientVoice(AmbientVoice(layer, voice), name),
        voice => AL.SourceStop(_ambientSources[AmbientVoice(layer, voice)]),
        voice => AmbientVoicePlaying(AmbientVoice(layer, voice)),
        (voice, _) => ApplyAmbientGain(layer, voice)));

    /// <summary>The ambient sound asked for (the first layer's), or null for none</summary>
    public string? Ambient => AmbientOf(0);

    /// <summary>A layer's ambient sound asked for (0 the first, 1 the one over it), or null for none</summary>
    public string? AmbientOf(int layer) =>
        _pausedAmbient[layer] is { } asked ? asked.Name : _ambientMixers[layer].Requested;

    /// <summary>
    /// Loops <paramref name="name"/> as the ambient sound in place of the one there was, or stops
    /// it with null, the change fading over <paramref name="fadeTics"/> (70 a second; 0 cuts
    /// over at once). Asking for the one that's playing changes nothing (it goes on where it is);
    /// if it was stopped (StopAll), it starts again. <paramref name="layer"/> 1 is the second
    /// loop, over the first.
    /// </summary>
    public void SetAmbient(string? name, int fadeTics = 0, int layer = 0)
    {
        if (layer < 0 || layer >= AmbientLayers)
            return;
        if (!IsActive || _isPaused)
        {
            _pausedAmbient[layer] = (name, fadeTics);
            return;
        }
        _pausedAmbient[layer] = null;
        _ambientMixers[layer].Set(name, Math.Max(fadeTics, 0));
    }

    /// <summary>
    /// What the ambient loops play, for the ambient command: the voices sounding, each at its
    /// level; the second layer's after a |, when it has any
    /// </summary>
    public string DescribeAmbient()
    {
        var layers = new List<string>();
        for (int layer = 0; layer < AmbientLayers; layer++)
        {
            string? said = !IsActive ? AmbientOf(layer) is { } asked ? $"{asked} (sound is off)" : null
                : _pausedAmbient[layer] is { } paused ? $"{paused.Name ?? "none"} (paused)"
                : _ambientMixers[layer].Describe().ToList() is { Count: > 0 } voices ? string.Join("; ", voices)
                : null;
            if (layer == 0)
                layers.Add(said ?? "none");
            else if (said != null)
                layers.Add($"layer {layer + 1}: {said}");
        }
        if (layers is ["none"])
            return IsActive ? "No ambient sound" : "No ambient sound (sound is off)";
        return $"Ambient: {string.Join(" | ", layers)}";
    }

    /// <summary>The ambient loops' fades move on by so many tics</summary>
    public void TickAmbient(int tics)
    {
        if (IsActive && !_isPaused)
            foreach (var mixer in _ambientMixers)
                mixer.Tick(tics);
    }

    // AmbientMixer's Start: a voice (its index in _ambientSources) loops a sound, from silence
    // until the mixer sets its level
    private bool StartAmbientVoice(int voice, string name)
    {
        var source = _ambientSources[voice];
        AL.SourceStop(source);
        if (Resolve(name) is not { } sound)
            return false;
        _ambientVolumes[voice] = sound.Volume;
        AL.Source(source, ALSourcei.Buffer, sound.Buffer);
        AL.Source(source, ALSourcef.Pitch, sound.Pitch);
        AL.Source(source, ALSourcef.Gain, 0.0f);
        AL.SourcePlay(source);
        return true;
    }

    private bool AmbientVoicePlaying(int voice)
    {
        AL.GetSource(_ambientSources[voice], ALGetSourcei.SourceState, out int state);
        return (ALSourceState)state is ALSourceState.Playing or ALSourceState.Paused;
    }

    // A layer's voice's gain: its fade level, its sound-seq volume and the sound volume setting
    private void ApplyAmbientGain(int layer, int voice)
    {
        int index = AmbientVoice(layer, voice);
        AL.Source(_ambientSources[index], ALSourcef.Gain, _ambientMixers[layer].Level(voice) * _ambientVolumes[index] * VolumeGain(_soundVolume));
    }

    /*
    Looping sounds placed in the world (actordefs loopsound / loop-sound, Gameplay/LoopSounds.cs):
    a pool of voices of their own, so they never take an effect's voice or a channel. Which
    emitters have them, and how loud each is (its fade in or out, its edge), is LoopSounds'
    business; here a voice loops a sound from a place at a level. Like the ambient, they're left
    out of WaitSoundDone and IsAnySoundPlaying; StopAll stops them and pausing pauses them.
    */

    /// <summary>How many placed loops can sound at once</summary>
    public const int LoopVoices = 8;

    private int[] _loopSources = [];
    private readonly float[] _loopVolumes = new float[LoopVoices];      // each voice's sound-seq volume
    private readonly float[] _loopLevels = new float[LoopVoices];       // and the level LoopSounds gave it
    private readonly (float X, float Y)[] _loopPlaces = new (float, float)[LoopVoices];
    private readonly float[] _loopMuffles = [.. Enumerable.Repeat(1.0f, LoopVoices)];     // what's left through shut doors

    /// <summary>
    /// Starts a loop voice looping <paramref name="name"/> from (x, y), in tiles, heard out to
    /// <paramref name="radius"/> tiles, at <paramref name="level"/> (0 to 1, under its sound-seq
    /// volume and the sound volume), from a random place in the sound so two alike aren't heard in
    /// step. False when there's nothing to play (sound off, an unknown or silent sound).
    /// </summary>
    public bool StartLoopVoice(int voice, string name, float x, float y, float radius, float level)
    {
        if (!IsActive || voice < 0 || voice >= _loopSources.Length)
            return false;
        var source = _loopSources[voice];
        AL.SourceStop(source);
        if (Resolve(name, cosmetic: true) is not { } sound)
            return false;
        _loopVolumes[voice] = sound.Volume;
        _loopLevels[voice] = level;
        _loopPlaces[voice] = (x, y);
        _loopMuffles[voice] = Muffle(x, y);
        ApplyDulling(source, _loopMuffles[voice], ref _loopDulled[voice]);
        _loopSends[voice] = sound.Reverb;
        ApplySend(source, sound.Reverb, _loopMuffles[voice]);
        AL.Source(source, ALSourcei.Buffer, sound.Buffer);
        AL.Source(source, ALSourcef.Pitch, sound.Pitch);
        AL.Source(source, ALSourcef.MaxDistance, Math.Max(radius, 1.0f));
        AL.Source(source, ALSource3f.Position, x, 0.0f, y);
        ApplyLoopGain(voice);
        AL.GetBuffer(sound.Buffer, ALGetBufferi.Size, out int bytes);
        AL.GetBuffer(sound.Buffer, ALGetBufferi.Bits, out int bits);
        AL.GetBuffer(sound.Buffer, ALGetBufferi.Channels, out int channels);
        int samples = bits > 0 && channels > 0 ? bytes / (bits / 8 * channels) : 0;
        if (samples > 1)
            AL.Source(source, ALSourcei.SampleOffset, System.Random.Shared.Next(samples));
        AL.SourcePlay(source);
        if (_isPaused)
            AL.SourcePause(source);         // (it goes on as play does: SetPaused)
        return true;
    }

    /// <summary>A loop voice's place (in tiles) and level, as its emitter moves and fades</summary>
    public void MoveLoopVoice(int voice, float x, float y, float level)
    {
        if (!IsActive || voice < 0 || voice >= _loopSources.Length)
            return;
        AL.Source(_loopSources[voice], ALSource3f.Position, x, 0.0f, y);
        _loopPlaces[voice] = (x, y);
        if (_loopLevels[voice] != level)
        {
            _loopLevels[voice] = level;
            ApplyLoopGain(voice);
        }
    }

    /// <summary>Stops a loop voice</summary>
    public void StopLoopVoice(int voice)
    {
        if (IsActive && voice >= 0 && voice < _loopSources.Length)
            AL.SourceStop(_loopSources[voice]);
    }

    /// <summary>Whether a loop voice sounds (paused counts): not once StopAll has stopped it</summary>
    public bool LoopVoicePlaying(int voice)
    {
        if (!IsActive || voice < 0 || voice >= _loopSources.Length)
            return false;
        AL.GetSource(_loopSources[voice], ALGetSourcei.SourceState, out int state);
        return (ALSourceState)state is ALSourceState.Playing or ALSourceState.Paused;
    }

    // A loop voice's gain: its level, what's left of it through shut doors, its sound-seq volume and the sound volume setting
    private void ApplyLoopGain(int voice) =>
        AL.Source(_loopSources[voice], ALSourcef.Gain, _loopLevels[voice] * _loopMuffles[voice] * _loopVolumes[voice] * VolumeGain(_soundVolume));

    /// <summary>
    /// What a sound plays: the buffer (its sound-seq entry's best variant on the devices switched
    /// on, through any random pick or alias), the first channel named along the way, and its
    /// volume and pitch (each the first named along the way, varied by its variance)
    /// </summary>
    private readonly record struct ResolvedSound(int Buffer, string? Channel, float Volume, float Pitch, float Reverb = 1);

    // The sound-seq volume and pitch a sound plays at: each 1 unless an entry along the way names
    // it (the first one does), moved up or down at random by up to its variance. Picked with
    // System.Random, never the game's numbers, so that demos and network games stay in step.
    internal static (float Volume, float Pitch) VolumeAndPitch(float? volume, float? volumeVariance, float? pitch, float? pitchVariance,
        Func<float> random)
    {
        static float Vary(float value, float? variance, Func<float> random) =>
            variance is > 0 ? value + (random() * 2 - 1) * variance.Value : value;
        return (Math.Clamp(Vary(volume ?? 1, volumeVariance, random), 0, 1),
            Math.Clamp(Vary(pitch ?? 1, pitchVariance, random), MinPitch, MaxPitch));
    }

    /// <summary>The range sound-seq pitch is held to (half and double speed are an octave down and up)</summary>
    internal const float MinPitch = 0.25f, MaxPitch = 4.0f;

    // What a sound plays, or null for one that's silent or unknown. A cosmetic sound (a loop,
    // started for where the camera is) picks a random: entry with System.Random, never the game's
    // numbers, which a sound only one machine (or only with sound on) plays mustn't take from.
    private ResolvedSound? Resolve(string name, bool cosmetic = false)
    {
        string? channel = null;
        float? volume = null, volumeVariance = null, pitch = null, pitchVariance = null, reverb = null;
        var soundSeq = _assetManager.Value.Find<SoundSequenceAsset>("sound-seq");
        // The running pack's own sounds (gamepacks/<pack>/sound-seq.yaml) win over the shared ones
        var packSeq = _packSoundSeq ??= (_assetManager.Value.Exists<SoundSequenceAsset>($"{_assetManager.Value.GamePackId}/sound-seq")
            ? _assetManager.Value.FindInGamePack<SoundSequenceAsset>("sound-seq")
            : null) ?? new SoundSequenceAsset();
        if (soundSeq == null && packSeq.SoundInfo.Count == 0)
            // not found
            return null;

        SoundProfile? soundProfile = null;
        for (var indirection = 0; indirection < 8; indirection++)
        {
            if (!(packSeq.SoundInfo.TryGetValue(name, out soundProfile) || soundSeq?.SoundInfo.TryGetValue(name, out soundProfile) == true)
                || soundProfile == null)
            {
                // A sound file, or a digitized, AdLib or PC speaker sound, of that name plays
                // without a sound-seq entry: each variant of the name there is
                var assets = _assetManager.Value;
                if (!assets.Exists<SoundFileAsset>(name) && !assets.Exists<Wolf3dDigitizedAudio>(name)
                    && !assets.Exists<AdLibSound>(name) && !assets.Exists<PcSound>(name))
                    return null;
                soundProfile = new SoundProfile { Digitized = name, AdLib = name, PC = name };
                break;
            }

            if (channel == null && !string.IsNullOrWhiteSpace(soundProfile.Channel))
                channel = soundProfile.Channel;
            volume ??= soundProfile.Volume;
            volumeVariance ??= soundProfile.VolumeVariance;
            pitch ??= soundProfile.Pitch;
            pitchVariance ??= soundProfile.PitchVariance;
            reverb ??= soundProfile.Reverb;

            if (soundProfile.Random.Count > 0)
            {
                name = soundProfile.Random[(cosmetic ? System.Random.Shared.Next(256) : _session.SoundRandom()) % soundProfile.Random.Count];
                continue;
            }

            if (!string.IsNullOrWhiteSpace(soundProfile.Alias))
            {
                name = soundProfile.Alias;
                continue;
            }

            break;
        }

        if (soundProfile == null)
            return null;

        // A variant the game hasn't got is normal (Wolf3D has no digitized ammo pickup, so the
        // AdLib one plays, as id's did); a sound with none of its variants is worth a warning.
        // Which variant plays is worked out once a sound, until a device is switched on or off.
        if (!_variants.TryGetValue(name, out var variant))
        {
            _variantExists ??= VariantExists;
            variant = _variants[name] = BestVariant(soundProfile, _digitizedSoundEnabled, _adLibSoundEnabled, _pcSoundEnabled, _variantExists);
            if (variant == null && BestVariant(soundProfile, true, true, true, _variantExists) == null && _reportedSilent.Add(name))
                WarningLog.Write($"Sound {name} has nothing to play: this game has none of {string.Join(", ",
                    new[] { soundProfile.Digitized, soundProfile.AdLib, soundProfile.PC }.Where(v => !string.IsNullOrWhiteSpace(v)))}");
        }
        if (variant is not { } chosen || FindBuffer(chosen.Device, chosen.Asset) is not int buffer)
            return null;
        var (gain, speed) = VolumeAndPitch(volume, volumeVariance, pitch, pitchVariance, System.Random.Shared.NextSingle);
        return new ResolvedSound(buffer, channel, gain, speed, Math.Clamp(reverb ?? 1, 0, 1));
    }

    // The variant each sound (by its name past any random pick or alias) plays on the devices
    // switched on: emptied when one is switched (SetSoundDevice)
    private readonly Dictionary<string, (SoundDevice Device, string Asset)?> _variants = new(StringComparer.OrdinalIgnoreCase);
    private Func<SoundDevice, string, bool>? _variantExists;

    // Whether the game has a variant: BestVariant's question, kept as one delegate
    private bool VariantExists(SoundDevice device, string asset)
    {
        var game = _assetManager.Value;
        return device switch
        {
            SoundDevice.File => game.Exists<SoundFileAsset>(asset),
            SoundDevice.Digitized => game.Exists<Wolf3dDigitizedAudio>(asset),
            SoundDevice.AdLib => game.Exists<AdLibSound>(asset),
            _ => game.Exists<PcSound>(asset),
        };
    }

    /// <summary>Where a sound's variant comes from</summary>
    internal enum SoundDevice { File, Digitized, AdLib, PC }

    /// <summary>
    /// The variant of a sound that plays: its digitized one (a pk3's sounds/NAME.ogg before the
    /// game's own digitized sound of that name), else its AdLib one, else its PC speaker one,
    /// each only with its device switched on and when the game has it. Null: nothing plays.
    /// </summary>
    internal static (SoundDevice Device, string Asset)? BestVariant(SoundProfile profile, bool digitized, bool adLib, bool pc,
        Func<SoundDevice, string, bool> exists)
    {
        bool Has(SoundDevice device, string? asset) => !string.IsNullOrWhiteSpace(asset) && exists(device, asset);

        if (digitized && Has(SoundDevice.File, profile.Digitized))
            return (SoundDevice.File, profile.Digitized!);
        if (digitized && Has(SoundDevice.Digitized, profile.Digitized))
            return (SoundDevice.Digitized, profile.Digitized!);
        if (adLib && Has(SoundDevice.AdLib, profile.AdLib))
            return (SoundDevice.AdLib, profile.AdLib!);
        if (pc && Has(SoundDevice.PC, profile.PC))
            return (SoundDevice.PC, profile.PC!);
        return null;
    }

    // The sounds already warned about having nothing to play
    private readonly HashSet<string> _reportedSilent = new(StringComparer.OrdinalIgnoreCase);

    // The cached buffer for one variant of a sound, created on first use
    private int? FindBuffer(SoundDevice device, string assetName)
    {
        var key = $"{device}:{assetName.ToLowerInvariant()}";
        if (_buffers.TryGetValue(key, out var buffer))
            return buffer;

        var assets = _assetManager.Value;
        int? created = device switch
        {
            SoundDevice.File => assets.Find<SoundFileAsset>(assetName) is { } file ? CreateBuffer(file) : null,
            SoundDevice.Digitized => assets.Find<Wolf3dDigitizedAudio>(assetName) is { } digi ? CreateBuffer(digi) : null,
            SoundDevice.AdLib => assets.Find<AdLibSound>(assetName) is { } adlib ? CreateBuffer(adlib) : null,
            _ => assets.Find<PcSound>(assetName) is { } speaker ? CreateBuffer(speaker) : null,
        };
        if (created is int made)
            _buffers[key] = made;
        return created;
    }

    // Sources are recycled round-robin, so each play must reset positioning: positional sounds
    // live in world space, everything else sits on the listener (relative, at the origin).
    private static void StartSource(int source, int buffer, (float X, float Y)? position)
    {
        AL.SourceStop(source);
        AL.Source(source, ALSourcei.Buffer, buffer);
        if (position is { } pos)
        {
            AL.Source(source, ALSourceb.SourceRelative, false);
            AL.Source(source, ALSource3f.Position, pos.X, 0.0f, pos.Y);
        }
        else
        {
            AL.Source(source, ALSourceb.SourceRelative, true);
            AL.Source(source, ALSource3f.Position, 0.0f, 0.0f, 0.0f);
        }
        AL.SourcePlay(source);
    }

    public void Stop(string name)
    {
        if (!IsActive || !_lastBufferForSound.TryGetValue(name.ToLowerInvariant(), out var buffer))
            return;
        var source = _sources.FirstOrDefault(s => AL.GetSource(s, ALGetSourcei.Buffer) == buffer);
        if (source != 0)
            AL.SourceStop(source);
    }

    public void StopAll()
    {
        if (!IsActive)
            return;
        foreach (var source in _sources)
            AL.SourceStop(source);
        foreach (var source in _ambientSources)
            AL.SourceStop(source);          // asked for again, it starts afresh (SetAmbient)
        foreach (var source in _loopSources)
            AL.SourceStop(source);          // still wanted, LoopSounds starts them again
        foreach (var mixer in _ambientMixers)
            mixer.Stopped();
        _reverbMixer.Stopped();             // nothing rings on (a level's end); asked for again, it starts afresh
        _heldSound = null;
    }

    /*
    A level's exit (A_Exit, A_SecretExit) and a switch's or trigger's A_ChangeMap wait for the
    sound just played (the switch's) before the level ends, as the original's SD_WaitSoundDone
    did. That waited on its one sound channel, where the level-done sound had cut off whatever
    was playing; here every other channel goes on playing, so only the sound started last is
    waited for, not a door closing or a gun firing as well. The wait comes after the level loop
    has drawn its last frame (WaitHeldSound), so the switch is seen thrown while its sound plays.
    */

    private (int Source, int Buffer)? _lastStarted;
    private (int Source, int Buffer)? _heldSound;

    /// <summary>The sound started last is the one WaitHeldSound waits for (a switch's, as it ends the level)</summary>
    public void HoldLastSound() => _heldSound = _lastStarted;

    /// <summary>Waits for the sound HoldLastSound kept, if it's playing still, and forgets it</summary>
    public void WaitHeldSound()
    {
        var held = _heldSound;
        _heldSound = null;
        if (!IsActive || held is not var (source, buffer))
            return;
        while (SourcePlaying(source, buffer))
            SDL.SDL_Delay(5);
    }

    // Whether the channel plays that buffer still (not a later sound it was given since)
    private bool SourcePlaying(int source, int buffer) =>
        Sounding(source) && AL.GetSource(source, ALGetSourcei.Buffer) == buffer;

    // Each AdLib buffer's samples up to its release tail (AdLibSound.SoundingSamples)
    private readonly Dictionary<int, int> _soundingSamples = [];

    /*
    Whether a channel's sound plays still, as the game sees it. An AdLib sound is rendered with a
    release tail so its note fades rather than clicks off, but the original's channel went free on
    the sound's last tick: waiting through the tail too slowed the level-end tally (a wait on every
    tenth step) to well behind DOS and Wolf4SDL. The tail rings on; it just isn't waited for.
    */
    private bool Sounding(int source)
    {
        AL.GetSource(source, ALGetSourcei.SourceState, out int state);
        if ((ALSourceState)state != ALSourceState.Playing)
            return false;
        return !_soundingSamples.TryGetValue(AL.GetSource(source, ALGetSourcei.Buffer), out var end)
            || AL.GetSource(source, ALGetSourcei.SampleOffset) < end;
    }

    public void WaitSoundDone()
    {
        if (!IsActive)
            return;
        foreach (var source in _sources)
            while (Sounding(source))
                SDL.SDL_Delay(5);
    }

    public bool IsAnySoundPlaying()
    {
        if (!IsActive)
            return false;
        foreach (var source in _sources)
            if (Sounding(source))
                return true;
        return false;
    }

    public bool IsPlaying(string name)
    {
        if (!IsActive || !_lastBufferForSound.TryGetValue(name.ToLowerInvariant(), out var buffer))
            return false;
        var source = _sources.FirstOrDefault(s => AL.GetSource(s, ALGetSourcei.Buffer) == buffer);
        return source != 0 && Sounding(source);
    }

    /// <param name="loop">false plays the track once (Blake Stone's Apogee fanfare); see IsMusicPlaying</param>
    public void PlayMusic(string name, bool loop = true)
    {
        // A pk3's music file (music/NAME.ogg) wins over the game's own IMF song of that name
        var assetManager = _assetManager.Value;
        var musicFile = !string.IsNullOrWhiteSpace(name) && assetManager.Exists<MusicFileAsset>(name)
            ? assetManager.Find<MusicFileAsset>(name)
            : null;
        // No name: a level or screen without music (a standalone game may have none)
        var imfTrack = musicFile == null && !string.IsNullOrWhiteSpace(name) ? assetManager.Find<Wolf3dImfAudio>(name) : null;
        if (musicFile == null && imfTrack == null)
            return;

        StopMusicStream();

        _requestedMusicTrack = name;
        _isPaused = false; // A deliberate request for new music always plays, even if a prior unrelated pause was never lifted.
        if (!_musicEnabled || !IsActive)
            return; // remembered, and started when music is switched back on

        // OPL output is quiet and boosted (MusicSampleGain), then brought back down here; a
        // recording is already mastered, so it plays as it is
        _musicSourceGain = musicFile != null ? 1.0f : MusicGain;
        AL.Source(_musicSource, ALSourcef.Gain, _musicSourceGain * VolumeGain(_musicVolume));

        var cts = new CancellationTokenSource();
        _musicStreamCts = cts;
        _musicStreamThread = new Thread(() =>
        {
            MusicSource source;
            try
            {
                source = musicFile != null ? new FileMusicSource(musicFile) : new ImfMusicSource(imfTrack!);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Music '{name}' can't be played: {e.Message}");
                return;
            }
            using (source)
                StreamMusic(source, loop, cts.Token);
        }) { IsBackground = true, Name = "MusicStream" };
        _musicStreamThread.Start();
    }

    /// <summary>Whether there's a song of this name, as a music file or an IMF song</summary>
    public bool HasMusic(string name)
        => _assetManager.Value.Exists<MusicFileAsset>(name) || _assetManager.Value.Exists<Wolf3dImfAudio>(name);

    /// <summary>
    /// Whether music is still sounding: false once a track played without looping has finished,
    /// or when music is off or stopped
    /// </summary>
    public bool IsMusicPlaying
    {
        get
        {
            if (!IsActive || !_musicEnabled || string.IsNullOrEmpty(_requestedMusicTrack))
                return false;
            if (_musicStreamThread?.IsAlive == true)
                return true;
            AL.GetSource(_musicSource, ALGetSourcei.SourceState, out var stateInt);
            return (ALSourceState)stateInt is ALSourceState.Playing or ALSourceState.Paused;
        }
    }

    // Renders the track a small chunk at a time and feeds it to the music source as queued
    // OpenAL buffers, so playback can start after the first couple of chunks instead of waiting
    // for the whole (often minutes-long) track to be rendered up front. A track that doesn't
    // loop stops being fed at its end; what's queued plays out.
    private void StreamMusic(MusicSource source, bool loop, CancellationToken token)
    {
        var sampleRate = source.SampleRate;
        // 100ms per buffer
        var framesPerChunk = Math.Max(1, sampleRate / 10);
        var buffersPrimed = 0;
        var ended = false;

        while (!token.IsCancellationRequested && !ended)
        {
            var chunk = new short[framesPerChunk * 2];
            var framesWritten = source.Read(chunk, loop);
            ended = framesWritten < framesPerChunk;

            if (token.IsCancellationRequested)
                return;

            if (framesWritten > 0)
            {
                if (framesWritten < framesPerChunk)
                    Array.Resize(ref chunk, framesWritten * 2);

                var bufferId = AL.GenBuffer();
                AL.BufferData(bufferId, ALFormat.Stereo16, chunk, sampleRate);
                AL.SourceQueueBuffers(_musicSource, 1, [bufferId]);
            }

            // Before the source has actually started playing, a Stopped/Initial source reports
            // every queued buffer as immediately "processed" (nothing is consuming them yet), so
            // reclaiming here would delete our own priming buffers before SourcePlay ever runs.
            if (IsMusicSourceActive())
                ReclaimProcessedMusicBuffers();

            if (buffersPrimed < MusicStreamPrimedBuffers)
            {
                buffersPrimed++;
                // A short track that ended before priming plays what it has
                // A SetPaused(false) meanwhile may have started it already; playing it again would rewind it
                if ((buffersPrimed == MusicStreamPrimedBuffers || ended) && !_isPaused && !IsMusicSourcePlaying())
                    AL.SourcePlay(_musicSource);
            }
            else if (!_isPaused && framesWritten > 0 && !IsMusicSourceActive())
            {
                // Starved (decoding fell behind, or a long hitch): OpenAL stops a source that
                // runs out of buffers, so start it again on what's now queued
                AL.SourcePlay(_musicSource);
            }

            while (!token.IsCancellationRequested)
            {
                AL.GetSource(_musicSource, ALGetSourcei.BuffersQueued, out var queuedCount);
                if (queuedCount < MusicStreamQueueDepth)
                    break;
                Thread.Sleep(20);
                if (IsMusicSourceActive())
                    ReclaimProcessedMusicBuffers();
            }
        }
    }

    private bool IsMusicSourceActive()
    {
        AL.GetSource(_musicSource, ALGetSourcei.SourceState, out var stateInt);
        var state = (ALSourceState)stateInt;
        return state is ALSourceState.Playing or ALSourceState.Paused;
    }

    private bool IsMusicSourcePlaying()
    {
        AL.GetSource(_musicSource, ALGetSourcei.SourceState, out var stateInt);
        return (ALSourceState)stateInt == ALSourceState.Playing;
    }

    private void ReclaimProcessedMusicBuffers()
    {
        AL.GetSource(_musicSource, ALGetSourcei.BuffersProcessed, out var processed);
        if (processed <= 0)
            return;
        var processedBuffers = new int[processed];
        AL.SourceUnqueueBuffers(_musicSource, processed, processedBuffers);
        AL.DeleteBuffers(processedBuffers);
    }

    // Stops and joins the streaming thread, then drains any buffers still queued on the music
    // source, so the next PlayMusic/Shutdown starts from a clean slate.
    private void StopMusicStream()
    {
        _musicStreamCts?.Cancel();
        _musicStreamThread?.Join();
        _musicStreamCts?.Dispose();
        _musicStreamCts = null;
        _musicStreamThread = null;

        if (!Available)
            return;
        AL.SourceStop(_musicSource);
        AL.GetSource(_musicSource, ALGetSourcei.BuffersQueued, out var queued);
        if (queued <= 0)
            return;
        var queuedBuffers = new int[queued];
        AL.SourceUnqueueBuffers(_musicSource, queued, queuedBuffers);
        AL.DeleteBuffers(queuedBuffers);
    }

    public void StopMusic()
    {
        StopMusicStream();
        _requestedMusicTrack = "";
    }

    /// <summary>
    /// Pauses the sound effects playing, or plays on the ones paused (Blake Stone's pause key:
    /// bstone's sd_pause_scene_sfx; game-info pause sounds)
    /// </summary>
    public void PauseSounds(bool pause)
    {
        if (!IsActive)
            return;
        foreach (var source in _sources)
        {
            AL.GetSource(source, ALGetSourcei.SourceState, out int state);
            if (pause && (ALSourceState)state == ALSourceState.Playing)
                AL.SourcePause(source);
            else if (!pause && (ALSourceState)state == ALSourceState.Paused)
                AL.SourcePlay(source);
        }
    }

    /// <summary>
    /// Pauses or resumes the current music without restarting its sequence.
    /// </summary>
    public void SetPaused(bool isPaused)
    {
        if (!IsActive)
            return;
        _isPaused = isPaused;
        UpdateReverbMaster();
        if (isPaused)
        {
            AL.SourcePause(_musicSource);
            foreach (var source in _ambientSources)
                AL.SourcePause(source);
            foreach (var source in _loopSources)
            {
                AL.GetSource(source, ALGetSourcei.SourceState, out int loopState);
                if ((ALSourceState)loopState == ALSourceState.Playing)
                    AL.SourcePause(source);
            }
        }
        else
        {
            // Only when it isn't already playing: alSourcePlay on a playing source starts it again
            // from the first buffer still queued, so a screen that resumes on every redraw
            // (Customize Controls, through StartMenuMusic) kept pulling the song back
            if (!string.IsNullOrEmpty(_requestedMusicTrack) && _musicStreamThread is { IsAlive: true }
                && !IsMusicSourcePlaying())
                AL.SourcePlay(_musicSource);
            foreach (var source in _ambientSources)
            {
                AL.GetSource(source, ALGetSourcei.SourceState, out int ambientState);
                if ((ALSourceState)ambientState == ALSourceState.Paused)
                    AL.SourcePlay(source);
            }
            foreach (var source in _loopSources)
            {
                AL.GetSource(source, ALGetSourcei.SourceState, out int loopState);
                if ((ALSourceState)loopState == ALSourceState.Paused)
                    AL.SourcePlay(source);
            }
            for (int layer = 0; layer < AmbientLayers; layer++)
                if (_pausedAmbient[layer] is { } asked)
                    SetAmbient(asked.Name, asked.FadeTics, layer);
        }
    }

    public void Shutdown()
    {
        if (_isDisposed)
            return;
        _isDisposed = true;
        if (!Available)
            return;
        StopMusicStream();
        AL.SourceStop(_musicSource);
        foreach (var source in _ambientSources)
            AL.SourceStop(source);
        foreach (var source in _loopSources)
            AL.SourceStop(source);
        foreach (var source in _sources)
            AL.SourceStop(source);
        AL.DeleteSource(_musicSource);
        AL.DeleteSources(_ambientSources);
        AL.DeleteSources(_loopSources);
        _effects.Shutdown();
        AL.DeleteSources(_sources);
        AL.DeleteBuffers(_buffers.Values.ToArray());
        ALC.MakeContextCurrent(ALContext.Null);
        ALC.DestroyContext(_context);
        ALC.CloseDevice(_device);
    }

    // Sounds' samples made ahead of time, off the game's thread (PrerenderSounds): an AdLib sound
    // takes milliseconds to play through the OPL emulator, enough to drop a frame the first time
    // it's heard. Each is taken out as its buffer is made.
    private readonly ConcurrentDictionary<Asset, Array> _prerendered = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Starts making every sound's samples in the background, so none is made while the game is
    /// being played. Call once the assets are loaded; a sound played before its turn is made then.
    /// </summary>
    public void PrerenderSounds()
    {
        if (!IsActive)
            return;
        var assets = _assetManager.Value;
        var adLib = assets.GetAll<AdLibSound>();
        var digitized = assets.GetAll<Wolf3dDigitizedAudio>();
        var pc = assets.GetAll<PcSound>();
        Task.Run(() =>
        {
            // the slowest to make first
            foreach (var sound in adLib)
                Prerender(sound, sound.ToPcm16);
            foreach (var sound in digitized)
                Prerender(sound, () => sound.ToPcm16(44100));
            foreach (var sound in pc)
                Prerender(sound, sound.ToMono8);
        });
    }

    private void Prerender(Asset sound, Func<Array> render)
    {
        if (_isDisposed)
            return;
        try
        {
            _prerendered.TryAdd(sound, render());
        }
        catch (Exception)
        {
            // left to fail as it's played, where it's reported
        }
    }

    // The sound's samples: made ahead, else now
    private T Samples<T>(Asset sound, Func<T> render) where T : class =>
        _prerendered.TryRemove(sound, out var data) && data is T samples ? samples : render();

    private int CreateBuffer(Wolf3dDigitizedAudio sound)
    {
        var buffer = AL.GenBuffer();
        var data = Samples(sound, () => sound.ToPcm16(44100));
        AL.BufferData(buffer, ALFormat.Mono16, data, 44100);
        return buffer;
    }
    private int CreateBuffer(SoundFileAsset sound)
    {
        var buffer = AL.GenBuffer();
        AL.BufferData(buffer, ALFormat.Mono16, sound.Samples, sound.SampleRate);
        return buffer;
    }
    private int CreateBuffer(AdLibSound sound)
    {
        var buffer = AL.GenBuffer();
        var data = Samples(sound, sound.ToPcm16);
        AL.BufferData(buffer, ALFormat.Mono16, data, 44100);
        _soundingSamples[buffer] = sound.SoundingSamples;
        return buffer;
    }
    private int CreateBuffer(PcSound sound)
    {
        var buffer = AL.GenBuffer();
        var data = Samples(sound, sound.ToMono8);
        AL.BufferData(buffer, ALFormat.Mono8, data, 44100);
        return buffer;
    }
}
