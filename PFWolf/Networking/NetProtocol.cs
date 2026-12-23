using LiteNetLib.Utils;

namespace PFWolf.Networking;

/*
=============================================================================

                                NETWORK PROTOCOL

A game with others has no server: one player hosts (NetSession.Host) and the rest join them
(NetSession.Join), finding the host on the local network (LanBrowser) or by its address.

Every message starts with a NetMessage byte. Connecting sends a Hello as the connection's own
data, so the host can turn a player away (another version, other content, a full or started
game) before they're in; the reason comes back with the refusal.

=============================================================================
*/

internal static class NetProtocol
{
    /// <summary>Changes whenever a message changes: players with different ones can't play together</summary>
    public const int Version = 25;    // 25: the weapon in hand's layers in the mid-game join's player state, and weapons that have them (A_Overlay); 24: how far each player's view is up for their vehicle in the mid-game join's player state, and vehicles that walk; 23: the weapons each player picked to start with (game-info loadout) in the Hello, the lobby, joining and the mid-game join's player state, and the drop weapon button; 22: no message change, but a game-info weapon-limit plays differently in a version without it; 21: the crouch button, and whether each player's crouching in the mid-game join's player state; 20: no message change, but blasts, missiles stepping each tic, STEPBACK walking, pushwalls joining areas and the other Blake parity fixes play differently (0.9.5); 19: no message change, but the enemy door-wait, Blake noise, area and bonus fixes play differently, so 0.9.3 and 0.9.4 would fall out of step (0.9.4); 18: each player's vehicle in the mid-game join's player state (net state v20), and a used thing acting as its user (0.9.3); 17: actors' shoves (knockback) in the mid-game join's level body (save v46); 16: moving pushwalls' stories and actors' stories, and a seventh map plane, in the mid-game join's level body (save v44, v45); 15: 64 bits of buttons in a TicCmd, quick turns in the join's player state; 14: NoShots, the level's own colors and LevelAI's waits in the mid-game join's level body (save v32, v35, v36); 13: the level's entrance in the mid-game join's game state (save v29); 12: the level's size in the mid-game join's level body (save v28); 11: scrollers in the mid-game join's level body (save v27); 10: Prop Hunt's hide and hunt times in the lobby settings; 9: Prop Hunt (a new game mode, disguises in the join state); 8: game modes (teams, score limit, objectives); 7: 16-bit TileMap in the level body (save v25); 6: the mid-game join's level body has translations (save v23); 5: factions, targets and shooters (v22)

    /// <summary>The port games are hosted on, and looked for on the local network</summary>
    public const int DefaultPort = 10645;

    /// <summary>What starts every message that isn't over a connection (finding games)</summary>
    public const string Magic = "PFWOLF";

    /// <summary>How long a player can go unheard from before they're taken as gone (ms)</summary>
    public const int DisconnectTimeoutMs = 10000;

    /// <summary>The longest name a player can have</summary>
    public const int MaxNameLength = 16;

    /// <summary>The longest chat line</summary>
    public const int MaxChatLength = 60;

    public static NetDataWriter Message(NetMessage type)
    {
        var writer = new NetDataWriter();
        writer.Put((byte)type);
        return writer;
    }

    /// <summary>A player's name as it's shown: trimmed to MaxNameLength, and never empty</summary>
    public static string CleanName(string? name)
    {
        name = new string((name ?? "").Where(c => c >= ' ' && c < 127).ToArray()).Trim();
        if (name.Length > MaxNameLength)
            name = name[..MaxNameLength].TrimEnd();
        return name.Length == 0 ? "Player" : name;
    }
}

internal enum NetMessage : byte
{
    // Not over a connection: finding games on the local network
    DiscoveryRequest = 1,   // Magic, Version
    DiscoveryReply,         // Magic, HostInfo

    // Host to players
    Welcome,                // your slot
    Lobby,                  // LobbyState
    StartGame,              // StartGameInfo

    // Players to host
    LobbyChange,            // your class, ready

    // Either way: a player says something (the host passes it on to everyone)
    Chat,                   // from slot, text

    // Playing (Networking/NetPlay.cs): each machine sends its player's controls for a frame; the
    // host sends everyone's, once it has them all, and every machine plays that frame with them
    Cmd,                    // player to host: level, step, TicCmd
    Tics,                   // host to all: TicBundle
    Checksum,               // player to host: level, step, the game's state summed up
    Notice,                 // host to all: a line to show (someone left, someone is out of sync)
    JoinState,              // host to a player joining mid-game: the game, and the game as it stands
}

/// <summary>Why a game couldn't be joined, as the host's refusal or the connection's end says</summary>
internal static class NetRefusal
{
    public static NetDataWriter Write(string reason)
    {
        var writer = new NetDataWriter();
        writer.Put(NetProtocol.Magic);
        writer.Put(reason);
        return writer;
    }

    public static string? Read(NetDataReader? reader)
    {
        if (reader == null || reader.AvailableBytes == 0)
            return null;
        try
        {
            return reader.GetString() == NetProtocol.Magic ? reader.GetString() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
