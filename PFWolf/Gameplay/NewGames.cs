using PFWolf.Assets;

namespace PFWolf.Gameplay;

/// <summary>
/// Starting a new game (NewGame): the game's state afresh, no hub levels kept, the one local
/// player starting as their class; and the skill being played, or that demos are played on.
/// </summary>
internal sealed class NewGames(
    GameEngineManager engine,
    InventoryManager inventory,
    Hubs hubs,
    Players playersManager,
    PlayerClassRules classes,
    GameSession session,
    Loadouts? loadouts = null)
{
    /// <summary>The skill being played (game-info skills, by GameState.difficulty); an ordinary one if it's missing</summary>
    internal SkillInfo CurrentSkill =>
        engine.GetGameInfo().Skills.Values.ElementAtOrDefault(session.GameState.Difficulty) ?? new SkillInfo();

    /// <summary>
    /// The skill demos are recorded and played back on (they only replay right on the skill they
    /// were made on): game-info's demos.skill, else the hardest (last) skill
    /// </summary>
    internal short DemoSkill
    {
        get
        {
            var gameInfo = engine.GetGameInfo();
            var keys = gameInfo.Skills.Keys.ToList();
            var index = gameInfo.Demos.Skill == null ? -1
                : keys.FindIndex(k => k.Equals(gameInfo.Demos.Skill, StringComparison.OrdinalIgnoreCase));
            if (index < 0 && gameInfo.Demos.Skill != null)
                Console.WriteLine($"game-info demos.skill '{gameInfo.Demos.Skill}' isn't one of the skills; using the hardest");
            return (short)(index >= 0 ? index : Math.Max(keys.Count - 1, 0));
        }
    }

    /// <summary>The class the next new game is played as (the `PlayerClass` command); null for the default</summary>
    internal string? NewGamePlayerClass;

    /// <summary>The weapons new games are started with (the `loadout` command); null for the class's own</summary>
    internal IReadOnlyList<string>? NewGameLoadout;

    /// <summary>
    /// Starts a game as <paramref name="playerClass"/>: when null, the `PlayerClass` command's pick,
    /// else game-info's first player class; with the weapons picked (game-info loadout), if any were.
    /// With neither a class nor weapons asked for, the `loadout` command's, if the class can have them.
    /// </summary>
    internal void NewGame(short difficulty, EpisodeInfo epInfo, MapInfo mapInfo, string? playerClass = null, IReadOnlyList<string>? loadout = null)
    {
        if (playerClass == null)
        {
            playerClass = NewGamePlayerClass ?? classes.DefaultPlayerClass;
            loadout ??= loadouts?.Check(playerClass, NewGameLoadout);
        }
        session.GameState = new GameState();
        session.LevelRatios = [];       // the win tally averages only this game's floors
        hubs.ResetHubs();            // no levels kept, no floors been on (Gameplay/Hubs.cs)
        session.GameState.Difficulty = difficulty;
        playersManager.ResetPlayers();         // just the local player, until anyone joins (Gameplay/Players.cs)
        inventory.ClearShared();
        playersManager.StartPlayer(playerClass, loadout);
        session.GameState.Cluster = mapInfo.Cluster;
        session.GameState.MapOn = epInfo.StartMap;
        session.GameState.Entrance = "";       // by no entrance in particular: the level's own start
        session.ShowQuickInstructions = true;   // game-info quick-instructions, once its view is up
        session.QuickSaveUsed = false;          // no quicksave of this game's to offer after a death yet

        session.GameChosen = true;
    }
}
