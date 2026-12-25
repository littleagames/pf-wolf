using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Extensions;
using PFWolf.Fonts;

namespace PFWolf.Ui;

/// <summary>What the level-end and victory screens need from the game</summary>
/// <param name="ViewColorBorder">Paints the status bar's border in the view color, if it isn't already</param>
/// <param name="GiveEveryone">Gives every player the level's bonus points (each machine gives each player theirs alike)</param>
/// <param name="DrawScore">Draws the score on the status bar</param>
/// <param name="DrawPlayBorder">Draws the border round the view again</param>
/// <param name="GameWon">After the victory tally: the menu's Save Game goes grey</param>
/// <param name="EndText">The won game's end text</param>
/// <param name="MapDisplayName">A map's name as the game shows it (PlayScreen.GetMapDisplayName)</param>
/// <param name="NewUnlocks">Whether anything's been unlocked since the last tally (Gameplay/Unlocks.cs TakeNews)</param>
/// <param name="Objective">A level objective's done and total (Gameplay/Objectives.cs), null for one the level hasn't</param>
/// <param name="Objectives">All the level's objectives' done and total, kept with its ratios for the victory tally</param>
/// <param name="Item">How many of an inventory item the player holds and its inventory.maxamount; null for no such item</param>
/// <param name="PreviousRecord">The finished level's best before this finish (records.cfg), for the silver stars</param>
/// <param name="IsUnlocked">Whether a name's unlocked (progress.cfg), for intermission.yaml unlock-pics</param>
/// <param name="CountsAllKills">game-info stealth unseen-no-kills-counts-all</param>
/// <param name="ScriptText">What the scripts say on the tally (game.ontally), shown at intermission.yaml's `script` value; null for nothing</param>
/// <param name="Stat">A stat by name (Gameplay/StatValues.cs), for the tallies in a wider scope: game.objective.intel, episode.kill</param>
internal sealed record IntermissionHooks(Action ViewColorBorder, Action<int> GiveEveryone, Action DrawScore, Action DrawPlayBorder,
    Action GameWon, Action EndText, Func<string, string> MapDisplayName, Func<bool>? NewUnlocks = null,
    Func<string, (int Done, int Total)?>? Objective = null,
    Func<IEnumerable<(string Name, int Done, int Total)>>? Objectives = null,
    Func<string, (int Held, int Max)?>? Item = null,
    Func<Gameplay.LevelResult?>? PreviousRecord = null,
    Func<string, bool>? IsUnlocked = null,
    Func<bool>? CountsAllKills = null,
    Func<string?>? ScriptText = null,
    Func<string, Gameplay.StatValue?>? Stat = null);

/// <summary>
/// One of the level-end screen's tallies after the treasure ratio (intermission.yaml
/// objective.NAME, stealth): done of total, shown as a percentage or as done/total
/// </summary>
internal readonly record struct ExtraTally(string Name, int Done, int Total, bool AsCount)
{
    /// <summary>Where it counts up to: done, or its percentage (100 with nothing to do)</summary>
    internal int Target => AsCount ? Done : Total > 0 ? Done * 100 / Total : 100;

    internal string Text(int value) => AsCount ? $"{value}/{Total}" : value.ToString();

    internal bool Perfect => AsCount ? Done >= Total : Target >= 100;
}

/// <summary>
/// The level-end screen (intermission.yaml): the floor, time and par, the time bonus and the
/// kill, secret and treasure ratios counted up, with BJ breathing; and the won game's victory
/// tally, victory frames and end screens
/// </summary>
internal sealed class IntermissionScreen(GameEngineManager engine, AssetManager assets, InputManager input, AudioManager audio,
    VideoManager video, GraphicManager graphics, MenuDrawing draw, UiText ui, GameSession session, PlayArea playArea,
    IntermissionHooks hooks)
{
    int lastBreathTime = 0;

    /// <summary>
    /// Fills the screen in the view color from the top down to the bottom status bar's first
    /// line, for the level-end screens drawn over the play area
    /// </summary>
    private void ClearAboveStatusBar() =>
        video.BarScaledCoord(0, 0, video.ScreenWidth,
            video.ScreenYAboveBottom(playArea.StatusLines - 1), "VIEWCOLOR");

    private IntermissionAsset? intermission;
    private static readonly IntermissionAsset NoIntermission = new();

    /// <summary>The game pack's level-end screen settings (intermission.yaml); empty if it has none.</summary>
    internal IntermissionAsset Intermission =>
        intermission ?? (intermission = assets.FindInGamePackIfAny<IntermissionAsset>("intermission")) ?? NoIntermission;

    /// <summary>Plays one of the intermission's sounds; one it leaves out is silent.</summary>
    private void PlayIntermissionSound(string? name)
    {
        if (!string.IsNullOrEmpty(name))
            audio.Play(name);
    }

    internal void LevelCompleted()
    {
        var language = assets.GetText("en-us");
        // intermission.yaml sounds pause-ms
        uint PAUSE_MS = (uint)Math.Max(Intermission.Sounds.PauseMs ?? 0, 0);
        // intermission.yaml scoring
        int PAR_AMOUNT = Math.Max(Intermission.Scoring.TimeBonus ?? 0, 0);
        int PERCENT100AMT = Math.Max(Intermission.Scoring.PerfectBonus ?? 0, 0);

        int i, min, sec, ratio, kr, sr, tr;
        string tempstr = "";
        int bonus, timeleft = 0;

        ClearAboveStatusBar();
        valueAreas.Clear();

        hooks.ViewColorBorder();

        // Laid out in the screen above the status bar, however tall
        using var origin = video.UseUiOriginAboveBottom(playArea.StatusLines);

        if (!string.IsNullOrEmpty(Intermission.Music))
            audio.PlayMusic(Intermission.Music);

        //
        // do the intermission
        //
        input.ClearKeysDown();
        input.StartAck();
        var gameInfo = engine.GetGameInfo();
        var mapInfo = gameInfo.Maps[session.GameState.MapOn];
        foreach (var pic in Intermission.Pics ?? [])
            graphics.DrawPic(pic.Pic, pic.X, pic.Y);
        breathPics = BreathPics(Intermission.Bj, mapInfo);
        bjWhich = 0;
        DrawBJ();

        var extras = ExtraTallies();
        // A level with game-info bonus-screen: its own screen and flat bonus in place of the
        // tally, as Wolf3D's "secret floor completed!" and Spear's "trans grosse defeated!" (the
        // level's bonus-screen-labels). Its ratios are kept, for the episode. and game. stats; the
        // victory tally leaves them out unless its cluster has victory-counts-bonus-floors.
        if (mapInfo.BonusScreen && Intermission.BonusScreen is { } bonusScreen)
        {
            foreach (var pic in bonusScreen.Pics)
                graphics.DrawPic(pic.Pic, pic.X, pic.Y);
            foreach (var label in mapInfo.BonusScreenLabels.Count > 0 ? mapInfo.BonusScreenLabels : bonusScreen.Labels)
                ui.TextAt(label.X, label.Y, LabelStyle(label)).Print(label.Text.ToLanguageText(language));
            WriteValue(bonusScreen.Values, "floor", mapInfo.FloorNumber.ToString());
            WriteValue(bonusScreen.Values, "name", hooks.MapDisplayName(session.GameState.MapOn));
            sec = Math.Min(session.GameState.TimeCount / 70, 99 * 60);
            WriteValue(bonusScreen.Values, "time", $"{sec / 60:00}:{sec % 60:00}");
            WriteValue(bonusScreen.Values, "bonus", bonusScreen.Bonus.ToString());

            video.Update();
            video.FadeIn();

            // Everyone's bonus, with others: each machine gives each player theirs alike
            hooks.GiveEveryone(bonusScreen.Bonus);

            (kr, sr, tr) = Ratios(session.GameState);
            if (hooks.CountsAllKills?.Invoke() == true && UnseenNoKills(session.PlayerState, session.GameState))
                kr = 100;
            KeepLevelRatios(kr, sr, tr, sec);
        }
        else
        {
            foreach (var label in Intermission.Labels ?? [])
                if (label.OnlyWith is not { Length: > 0 } with || extras.Any(e => e.Name.Equals(with, StringComparison.OrdinalIgnoreCase)))
                    ui.TextAt(label.X, label.Y, LabelStyle(label)).Print(label.Text.ToLanguageText(language));
            WriteValue("bonus", "0");
            WriteValue("floor", mapInfo.FloorNumber.ToString());
            WriteValue("name", hooks.MapDisplayName(session.GameState.MapOn));
            if (!string.IsNullOrWhiteSpace(mapInfo.Author))     // a map pack's credit; none, nothing drawn
                WriteValue("author", mapInfo.Author.ToLanguageText(language));
            WriteValue("par", int.SecondsAsTime(mapInfo.ParTime));
            //
            // PRINT TIME
            //
            sec = session.GameState.TimeCount / 70;

            if (sec > 99 * 60)      // 99 minutes max
                sec = 99 * 60;
            if (session.GameState.TimeCount < mapInfo.ParTime * 70)
                timeleft = mapInfo.ParTime - sec;

            min = sec / 60;
            sec %= 60;
            WriteValue("time", $"{min:00}:{sec:00}");

            video.Update();
            video.FadeIn();


            //
            // FIGURE RATIOS OUT BEFOREHAND
            //
            (kr, sr, tr) = Ratios(session.GameState);


            //
            // PRINT TIME BONUS
            //
            bonus = timeleft * PAR_AMOUNT;
            if (bonus != 0)
            {
                for (i = 0; i <= timeleft; i++)
                {
                    tempstr = (i * PAR_AMOUNT).ToString();
                    WriteValue("bonus", tempstr);
                    if ((i % Math.Max(PAR_AMOUNT / 10, 1)) == 0)
                        PlayIntermissionSound(Intermission.Sounds.Tally);
                    video.Update();
                    while (audio.IsAnySoundPlaying())
                        BjBreathe();
                    if (input.CheckAck())
                        goto done;
                }

                video.Update();

                PlayIntermissionSound(Intermission.Sounds.TallyDone);
                while (audio.IsAnySoundPlaying())
                    BjBreathe();
            }

            //
            // KILL RATIO
            //
            // (each ratio counted up only where the layout shows it: Midnight Assault's has no
            // treasure, its dog tags' own pictures in the original)
            if (!Intermission.Values.ContainsKey("kill"))
                goto secretRatio;
            ratio = kr;
            for (i = 0; i <= ratio; i++)
            {
                tempstr = i.ToString();
                WriteValue("kill", tempstr);
                if ((i % 10) == 0)
                    PlayIntermissionSound(Intermission.Sounds.Tally);
                video.Update();
                while (audio.IsAnySoundPlaying())
                    BjBreathe();

                if (input.CheckAck())
                    goto done;
            }
            if (ratio >= 100)
            {
                GameEngineManager.DelayMs(PAUSE_MS);
                audio.StopAll();
                bonus += PERCENT100AMT;
                tempstr = bonus.ToString();
                WriteValue("bonus", tempstr);
                video.Update();
                PlayIntermissionSound(Intermission.Sounds.Perfect);
            }
            else if (ratio == 0)
            {
                GameEngineManager.DelayMs(PAUSE_MS);
                audio.StopAll();
                PlayIntermissionSound(Intermission.Sounds.None);
            }
            else
                PlayIntermissionSound(Intermission.Sounds.TallyDone);

            video.Update();
            while (audio.IsAnySoundPlaying())
                BjBreathe();

            //
            // SECRET RATIO
            //
        secretRatio:
            if (!Intermission.Values.ContainsKey("secret"))
                goto treasureRatio;
            ratio = sr;
            for (i = 0; i <= ratio; i++)
            {
                tempstr = i.ToString();
                WriteValue("secret", tempstr);
                if ((i % 10) == 0)
                    PlayIntermissionSound(Intermission.Sounds.Tally);
                video.Update();
                while (audio.IsAnySoundPlaying())
                    BjBreathe();

                if (input.CheckAck())
                    goto done;
            }
            if (ratio >= 100)
            {
                GameEngineManager.DelayMs(PAUSE_MS);
                audio.StopAll();
                bonus += PERCENT100AMT;
                tempstr = bonus.ToString();
                WriteValue("bonus", tempstr);
                video.Update();
                PlayIntermissionSound(Intermission.Sounds.Perfect);
            }
            else if (ratio == 0)
            {
                GameEngineManager.DelayMs(PAUSE_MS);
                audio.StopAll();
                PlayIntermissionSound(Intermission.Sounds.None);
            }
            else
                PlayIntermissionSound(Intermission.Sounds.TallyDone);
            video.Update();
            while (audio.IsAnySoundPlaying())
                BjBreathe();

            //
            // TREASURE RATIO
            //
        treasureRatio:
            if (!Intermission.Values.ContainsKey("treasure"))
                goto extraTallies;
            ratio = tr;
            for (i = 0; i <= ratio; i++)
            {
                tempstr = i.ToString();
                WriteValue("treasure", tempstr);
                if ((i % 10) == 0)
                    PlayIntermissionSound(Intermission.Sounds.Tally);
                video.Update();
                while (audio.IsAnySoundPlaying())
                    BjBreathe();
                if (input.CheckAck())
                    goto done;
            }
            if (ratio >= 100)
            {
                GameEngineManager.DelayMs(PAUSE_MS);
                audio.StopAll();
                bonus += PERCENT100AMT;
                tempstr = bonus.ToString();
                WriteValue("bonus", tempstr);
                video.Update();
                PlayIntermissionSound(Intermission.Sounds.Perfect);
            }
            else if (ratio == 0)
            {
                GameEngineManager.DelayMs(PAUSE_MS);
                audio.StopAll();
                PlayIntermissionSound(Intermission.Sounds.None);
            }
            else
                PlayIntermissionSound(Intermission.Sounds.TallyDone);
            video.Update();
            while (audio.IsAnySoundPlaying())
                BjBreathe();

            //
            // OBJECTIVES AND STEALTH (Midnight Assault's intel, stealth kills and Kilroys)
            //
        extraTallies:
            foreach (var extra in extras)
                if (!CountUp(extra, PAUSE_MS))
                    goto done;


            //
            // JUMP STRAIGHT HERE IF KEY PRESSED
            //
        done:
            // With game-info stealth unseen-no-kills-counts-all, an infiltration counts every kill
            if (hooks.CountsAllKills?.Invoke() == true && UnseenNoKills(session.PlayerState, session.GameState))
                kr = 100;

            tempstr = kr.ToString();
            WriteValue("kill", tempstr);

            tempstr = sr.ToString();
            WriteValue("secret", tempstr);

            tempstr = tr.ToString();
            WriteValue("treasure", tempstr);

            foreach (var extra in extras)
                WriteValue(extra.Name, extra.Text(extra.Target));

            bonus = LevelBonus(timeleft, PAR_AMOUNT, PERCENT100AMT, kr, sr, tr);

            // Everyone's bonus, with others: each machine gives each player theirs alike
            hooks.GiveEveryone(bonus);
            tempstr = bonus.ToString();
            WriteValue("bonus", tempstr);

            // Anything unlocked this level (intermission.yaml `unlocked`, its text the format:
            // Midnight Assault's "New Levels Unlocked!")
            if (hooks.NewUnlocks?.Invoke() == true)
                WriteValue("unlocked", "");
            if (hooks.ScriptText?.Invoke() is { Length: > 0 } scriptText)
                WriteValue("script", scriptText.ToLanguageText(language));     // a $language key, or the text

            // Midnight Assault's dog tags across the top, and its reward stars
            DrawUnlockPics(mapInfo);
            DrawStars(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["kill"] = kr, ["secret"] = sr, ["treasure"] = tr,
            }.Concat(extras.Where(e => e.Name.StartsWith("objective.", StringComparison.OrdinalIgnoreCase))
                .Select(e => KeyValuePair.Create(e.Name, e.Total > 0 ? e.Done * 100 / e.Total : 100)))
                .ToDictionary(StringComparer.OrdinalIgnoreCase),
                mapInfo.ParTime > 0 && session.GameState.TimeCount < mapInfo.ParTime * 70, session.GameState.TimeCount);

            //
            // SAVE RATIO INFORMATION FOR ENDGAME
            //
            KeepLevelRatios(kr, sr, tr, min * 60 + sec);
        }

        hooks.DrawScore();
        video.Update();

        lastBreathTime = (int)GameEngineManager.GetTimeCount();
        input.StartAck();
        while (!engine.GameParams.NoWait && !input.CheckAck())     // scripted (--nowait): on at once
            BjBreathe();

        //
        // done
        //

        // A level whose end-message ends the game (the Spear demo's last floor) shows it here
        if (!string.IsNullOrEmpty(mapInfo.EndMessage))
        {
            audio.Play("misc/1up");
            draw.Message(mapInfo.EndMessage.ToLanguageText(language));
            input.ClearKeysDown();
            input.Ack();
        }

        video.FadeOut();
        hooks.DrawPlayBorder();
    }

    /// <summary>
    /// The finished level's ratios and counts, kept for the victory tally and the episode. and
    /// game. stats: the latest run through a floor counts
    /// </summary>
    private void KeepLevelRatios(int kr, int sr, int tr, int seconds) =>
        session.LevelRatios[session.GameState.MapOn] = new LevelRatio
        {
            Kill = (short)kr,
            Secret = (short)sr,
            Treasure = (short)tr,
            Time = seconds,
            KillCount = session.GameState.KillCount, KillTotal = session.GameState.KillTotal,
            SecretCount = session.GameState.SecretCount, SecretTotal = session.GameState.SecretTotal,
            TreasureCount = session.GameState.TreasureCount, TreasureTotal = session.GameState.TreasureTotal,
            Objectives = (hooks.Objectives?.Invoke() ?? [])
                .ToDictionary(o => o.Name, o => (o.Done, o.Total), StringComparer.OrdinalIgnoreCase),
        };

    /// <summary>
    /// What the game-info shows when the current cluster is won; an empty one when it has no entry
    /// </summary>
    internal ClusterInfo WonCluster()
        => engine.GetGameInfo().Clusters.GetValueOrDefault(session.GameState.Cluster) ?? new();

    /// <summary>
    /// The color a won cluster fades to (its victory-fade-color), or black
    /// </summary>
    internal static Entities.Color VictoryFadeColor(ClusterInfo cluster)
        => string.IsNullOrEmpty(cluster.VictoryFadeColor)
            ? new Entities.Color { Alpha = 255 }
            : Entities.Color.FromHexRGBA(cluster.VictoryFadeColor);

    /// <summary>
    /// How many steps the slow fade to that color takes (its victory-fade-steps), or Spear's 300
    /// </summary>
    internal static int VictoryFadeSteps(ClusterInfo cluster) => Math.Max(cluster.VictoryFadeSteps ?? 300, 1);

    /// <summary>
    /// The tallies after the treasure ratio that show for this level, in the order intermission.yaml
    /// lists them: each objective.NAME (a count of nothing isn't shown), and stealth when the level
    /// was finished unseen with stealth kills, or with none killed of some there (Midnight
    /// Assault's showStealthStats); and a stat in a wider scope (episode., game. or ever. in front:
    /// Gameplay/StatValues.cs), as an objective is
    /// </summary>
    internal List<ExtraTally> ExtraTallies() =>
        ExtraTallies(Intermission.Values, hooks.Objective, session.PlayerState, session.GameState, hooks.Item, hooks.Stat);

    internal static List<ExtraTally> ExtraTallies(Dictionary<string, IntermissionValue> values,
        Func<string, (int Done, int Total)?>? objective, Entities.PlayerState player, GameState game,
        Func<string, (int Held, int Max)?>? item = null, Func<string, Gameplay.StatValue?>? stat = null)
    {
        var tallies = new List<ExtraTally>();
        foreach (var (name, value) in values)
        {
            if (name.StartsWith("objective.", StringComparison.OrdinalIgnoreCase))
            {
                var counts = objective?.Invoke(name["objective.".Length..]);
                if (value.Count && counts is not { Total: > 0 })
                    continue;
                tallies.Add(new ExtraTally(name, counts?.Done ?? 0, counts?.Total ?? 0, value.Count));
            }
            else if (name.Equals("stealth", StringComparison.OrdinalIgnoreCase)
                && player.Undetected && (player.StealthKills > 0 || (game.KillCount == 0 && game.KillTotal > 0)))
                tallies.Add(new ExtraTally(name, player.StealthKills, game.KillTotal, value.Count));
            else if (ItemTally(name, item) is { } held)
                tallies.Add(held);
            else if (IsWiderScope(name) && stat?.Invoke(name) is { Text: null } scoped && (!value.Count || scoped.Total > 0))
                tallies.Add(new ExtraTally(name, scoped.Done, scoped.Total, value.Count));
        }
        return tallies;
    }

    static bool IsWiderScope(string name) =>
        name.StartsWith("episode.", StringComparison.OrdinalIgnoreCase) || name.StartsWith("game.", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("ever.", StringComparison.OrdinalIgnoreCase);

    /// <summary>item.NAME: how many of an inventory item the player holds of its inventory.maxamount, as done/total (Midnight Assault's dog tags, 3/9)</summary>
    static ExtraTally? ItemTally(string name, Func<string, (int Held, int Max)?>? item) =>
        name.StartsWith("item.", StringComparison.OrdinalIgnoreCase) && item?.Invoke(name["item.".Length..]) is { Max: > 0 } counts
            ? new ExtraTally(name, counts.Held, counts.Max, AsCount: true)
            : null;

    /// <summary>
    /// The victory screen's tallies past time, kill, secret and treasure, in the order
    /// intermission.yaml lists them, over the won cluster's levels: objective.NAME as the
    /// levels' average percentage (a level without it counts 100%, as its own tally would), or
    /// with count: true as the levels' done of their total (none at all isn't shown); item.NAME
    /// as on the level-end screen (Midnight Assault's intel, Kilroys and dog tags)
    /// </summary>
    internal static List<ExtraTally> VictoryTallies(Dictionary<string, IntermissionValue> values, List<LevelRatio> floors,
        Func<string, (int Held, int Max)?>? item)
    {
        var tallies = new List<ExtraTally>();
        foreach (var (name, value) in values)
        {
            if (name.StartsWith("objective.", StringComparison.OrdinalIgnoreCase))
            {
                var objective = name["objective.".Length..];
                var counts = floors.Select(f => f.Objectives.TryGetValue(objective, out var c) ? c : (Done: 0, Total: 0)).ToList();
                if (value.Count)
                {
                    int total = counts.Sum(c => c.Total);
                    if (total > 0)
                        tallies.Add(new ExtraTally(name, counts.Sum(c => c.Done), total, AsCount: true));
                }
                else if (counts.Count > 0)
                {
                    int average = counts.Sum(c => c.Total > 0 ? c.Done * 100 / c.Total : 100) / counts.Count;
                    tallies.Add(new ExtraTally(name, average, 100, AsCount: false));
                }
            }
            else if (ItemTally(name, item) is { } held)
                tallies.Add(held);
        }
        return tallies;
    }

    // Counts a tally up in place with the ratios' sounds, as the kill ratio does; false if a key cut it short
    bool CountUp(ExtraTally tally, uint pauseMs)
    {
        for (int i = 0; i <= tally.Target; i++)
        {
            WriteValue(tally.Name, tally.Text(i));
            if ((i % 10) == 0)
                PlayIntermissionSound(Intermission.Sounds.Tally);
            video.Update();
            while (audio.IsAnySoundPlaying())
                BjBreathe();
            if (input.CheckAck())
                return false;
        }
        if (tally.Perfect || tally.Target == 0)
        {
            GameEngineManager.DelayMs(pauseMs);
            audio.StopAll();
            PlayIntermissionSound(tally.Perfect ? Intermission.Sounds.Perfect : Intermission.Sounds.None);
        }
        else
            PlayIntermissionSound(Intermission.Sounds.TallyDone);
        video.Update();
        while (audio.IsAnySoundPlaying())
            BjBreathe();
        return true;
    }

    /// <summary>A level's kill, secret and treasure ratios in percent; one with none of something is 0</summary>
    internal static (int Kill, int Secret, int Treasure) Ratios(GameState gamestate)
    {
        int kr = 0, sr = 0, tr = 0;
        if (gamestate.KillTotal != 0)
            kr = (gamestate.KillCount * 100) / gamestate.KillTotal;
        if (gamestate.SecretTotal != 0)
            sr = (gamestate.SecretCount * 100) / gamestate.SecretTotal;
        if (gamestate.TreasureTotal != 0)
            tr = (gamestate.TreasureCount * 100) / gamestate.TreasureTotal;
        return (kr, sr, tr);
    }

    /// <summary>The level's bonus: the time left under par at so much a second, and so much for each ratio at 100%</summary>
    internal static int LevelBonus(int timeleft, int parAmount, int perfectAmount, int kr, int sr, int tr)
        => timeleft * parAmount +
            (perfectAmount * ((kr >= 100) ? 1 : 0)) +
            (perfectAmount * ((sr >= 100) ? 1 : 0)) +
            (perfectAmount * ((tr >= 100) ? 1 : 0));

    /// <summary>
    /// Total time (minutes and seconds, 99:99 at most) and average ratios over the floors of the
    /// won cluster that were completed. id divided by a fixed floor count (8, or 20 in Spear),
    /// counting floors never played (Spear's boss floors, a skipped secret floor) as 0%; this
    /// averages the ones played. Bonus-screen floors count only with countBonusFloors.
    /// </summary>
    internal static (int Min, int Sec, int Kill, int Secret, int Treasure) ClusterTotals(
        Dictionary<string, LevelRatio> levelRatios, Dictionary<string, MapInfo> maps, int cluster, bool countBonusFloors = false)
    {
        var floors = ClusterFloors(levelRatios, maps, cluster, countBonusFloors);

        int sec = floors.Sum(f => f.Time);
        int kr = 0, sr = 0, tr = 0;
        if (floors.Count > 0)
        {
            kr = floors.Sum(f => f.Kill) / floors.Count;
            sr = floors.Sum(f => f.Secret) / floors.Count;
            tr = floors.Sum(f => f.Treasure) / floors.Count;
        }

        int min = sec / 60;
        sec %= 60;

        if (min > 99)
            min = sec = 99;
        return (min, sec, kr, sr, tr);
    }

    /// <summary>
    /// The ratios of the won cluster's floors this game completed: its bonus-screen floors (game-info
    /// map bonus-screen) only with countBonusFloors (the cluster's victory-counts-bonus-floors), as
    /// id's tally left out Wolf3D's secret floors and Spear's boss floors and secret areas
    /// </summary>
    internal static List<LevelRatio> ClusterFloors(Dictionary<string, LevelRatio> levelRatios, Dictionary<string, MapInfo> maps, int cluster,
        bool countBonusFloors = false) =>
        levelRatios
            .Where(lr => maps.TryGetValue(lr.Key, out var map) && map.Cluster == cluster && (countBonusFloors || !map.BonusScreen))
            .Select(lr => lr.Value)
            .ToList();

    internal void Victory()
    {
        var language = assets.GetText("en-us");
        int sec;
        int min, kr, sr, tr;
        var screen = Intermission.Victory ?? new VictoryScreen();

        var cluster = WonCluster();
        VictoryFrames(cluster);

        if (!string.IsNullOrEmpty(screen.Music))
            audio.PlayMusic(screen.Music);

        ClearAboveStatusBar();
        valueAreas.Clear();
        hooks.ViewColorBorder();

        // Laid out in the screen above the status bar, until the end text and screens take over
        var origin = video.UseUiOriginAboveBottom(playArea.StatusLines);

        // intermission.yaml victory; a label only-with a tally shows with it
        var maps = engine.GetGameInfo().Maps;
        var extras = VictoryTallies(screen.Values,
            ClusterFloors(session.LevelRatios, maps, session.GameState.Cluster, cluster.VictoryCountsBonusFloors), hooks.Item);
        foreach (var label in screen.Labels.Where(label => string.IsNullOrEmpty(label.OnlyWith)
            || extras.Any(extra => extra.Name.Equals(label.OnlyWith, StringComparison.OrdinalIgnoreCase))))
            ui.TextAt(label.X, label.Y, LabelStyle(label)).Print(label.Text.ToLanguageText(language));
        foreach (var pic in screen.Pics)
            graphics.DrawPic(pic.Pic, pic.X, pic.Y);
        (min, sec, kr, sr, tr) = ClusterTotals(session.LevelRatios, maps, session.GameState.Cluster, cluster.VictoryCountsBonusFloors);

        WriteValue(screen.Values, "time", $"{min:00}:{sec:00}");
        video.Update();

        WriteValue(screen.Values, "kill", kr.ToString());
        WriteValue(screen.Values, "secret", sr.ToString());
        WriteValue(screen.Values, "treasure", tr.ToString());
        foreach (var extra in extras)
            WriteValue(screen.Values, extra.Name, extra.Text(extra.Target));
        if (hooks.NewUnlocks?.Invoke() == true)
            WriteValue(screen.Values, "unlocked", "");

        video.Update();
        video.FadeIn();

        input.Ack();
        origin.Dispose();

        video.FadeOut();
        if (video.HasMargins)
            video.ClearScreen(0);

        hooks.GameWon();

        // The end text, then the ending's pictures; or the other way round (game-info cluster
        // end-text-last: End of Destiny's EndSpear)
        if (cluster.EndTextLast)
        {
            EndScreens(cluster);
            hooks.EndText();
        }
        else
        {
            hooks.EndText();
            EndScreens(cluster);
        }
    }

    /// <summary>
    /// The cluster's victory-frames, each on the view color for its tics (Spear's BJ collapsing),
    /// ending in a quick fade to the victory-fade-color
    /// </summary>
    private void VictoryFrames(ClusterInfo cluster)
    {
        if (cluster.VictoryFrames.Count == 0)
            return;

        if (!string.IsNullOrEmpty(cluster.VictoryMusic))
            audio.PlayMusic(cluster.VictoryMusic);

        for (int i = 0; i < cluster.VictoryFrames.Count; i++)
        {
            var frame = cluster.VictoryFrames[i];
            video.FillScreen("VIEWCOLOR");
            graphics.DrawPic(frame.Pic, frame.X, frame.Y);
            video.Update();
            if (i == 0)
                video.FadeIn();
            // Tics at 70 Hz, as id's VW_WaitVBL counted them: not WaitVBL's 8 ms steps, which
            // cut the collapse (and its music) short, the last frame most of all
            GameEngineManager.DelayTics(frame.Tics);
        }

        video.FadeOut(VictoryFadeColor(cluster), 5);
    }

    /// <summary>
    /// The cluster's end-screens (Spear's EndSpear): each picture fades in with its palette,
    /// shows its captions in turn along the bottom (or waits for a key), then fades out
    /// </summary>
    private void EndScreens(ClusterInfo cluster)
    {
        var language = assets.GetText("en-us");

        foreach (var screen in cluster.EndScreens)
        {
            graphics.DrawPic(screen.Pic, 0, 0);
            video.Update();

            var palette = string.IsNullOrEmpty(screen.Palette) ? null : assets.Find<Palette>(screen.Palette);
            if (palette == null)
                video.FadeIn();
            else
                video.FadeIn(new GamePalette { Colors = palette.ToSDLColors() }, 30);

            if (screen.Captions.Count == 0)
            {
                input.ClearKeysDown();
                input.Ack();
            }

            var style = new TextStyle(UiFonts.SmallFont, screen.CaptionColor, screen.CaptionBackground);
            foreach (var caption in screen.Captions)
            {
                video.Bar(0, screen.CaptionY, 320, 200 - screen.CaptionY, screen.CaptionBackground);
                ui.CenteredText(0, 320, screen.CaptionY, style).CPrint(caption.ToLanguageText(language));
                video.Update();
                input.UserInput((uint)screen.CaptionTics);
            }

            video.FadeOut();
        }
    }

    //
    // Breathe Mr. BJ!!!
    //
    // The first breath comes sooner, once per run, as in the original
    int bjWhich = 0, bjMax = 10;
    List<string> breathPics = [];
    internal void BjBreathe()
    {
        GameEngineManager.DelayMs(5);

        if (Intermission.Bj is not { } bj || breathPics.Count < 2)
            return;

        if ((int)GameEngineManager.GetTimeCount() - lastBreathTime > bjMax)
        {
            bjWhich = (bjWhich + 1) % breathPics.Count;
            DrawBJ();
            video.Update();
            lastBreathTime = (int)GameEngineManager.GetTimeCount();
            bjMax = bj.BreathTics;
        }
    }

    /// <summary>BJ on the level-end screen (intermission.yaml bj), in his current breath</summary>
    private void DrawBJ()
    {
        if (Intermission.Bj is { } bj && breathPics.Count > 0)
            graphics.DrawPic(breathPics[bjWhich % breathPics.Count], bj.X, bj.Y);
    }

    /// <summary>
    /// What BJ breathes through on a level's end screen: the level's game-info intermission-pics
    /// (Midnight Assault's photos of it), else his own; none without a bj
    /// </summary>
    internal static List<string> BreathPics(IntermissionBj? bj, MapInfo map) =>
        bj == null ? [] : map.IntermissionPics.Count > 0 ? map.IntermissionPics : bj.Pics;

    /// <summary>A level-end star: none, silver (bettered the level's best) or gold (perfect)</summary>
    internal enum Star { None, Silver, Gold }

    /// <summary>
    /// A ratio's star (intermission.yaml stars): gold at 100%, silver above the level's best
    /// before (none finished before counts as 0%)
    /// </summary>
    internal static Star RatioStar(int percent, int? before) =>
        percent >= 100 ? Star.Gold : percent > (before ?? 0) ? Star.Silver : Star.None;

    /// <summary>The time's star: gold under par, silver quicker than the level's best before (or with none before)</summary>
    internal static Star TimeStar(bool underPar, int tics, Gameplay.LevelResult? before) =>
        underPar ? Star.Gold : before is not { Time: > 0 } || tics < before.Time ? Star.Silver : Star.None;

    /// <summary>A value's percentage in a level's record (an objective with nothing to do is 100%); null for no record</summary>
    internal static int? RecordPercent(Gameplay.LevelResult? record, string name)
    {
        static int Percent(int done, int total) => total > 0 ? done * 100 / total : 0;
        if (record == null)
            return null;
        if (name.StartsWith("objective.", StringComparison.OrdinalIgnoreCase))
            return record.Objectives.TryGetValue(name["objective.".Length..], out var o) ? (o.Total > 0 ? o.Done * 100 / o.Total : 100) : 0;
        return name.ToLowerInvariant() switch
        {
            "kill" => Percent(record.Kills, record.KillTotal),
            "secret" => Percent(record.Secrets, record.SecretTotal),
            "treasure" => Percent(record.Items, record.ItemTotal),
            _ => 0,
        };
    }

    // intermission.yaml stars: each at its place, by the level's best before this finish
    private void DrawStars(Dictionary<string, int> percents, bool underPar, int tics)
    {
        if (Intermission.Stars is not { } stars)
            return;
        var before = hooks.PreviousRecord?.Invoke();
        foreach (var (name, place) in stars.At)
        {
            var star = name.Equals("time", StringComparison.OrdinalIgnoreCase) ? TimeStar(underPar, tics, before)
                : percents.TryGetValue(name, out var percent) ? RatioStar(percent, RecordPercent(before, name))
                : Star.None;
            if (star != Star.None)
                graphics.DrawPic(star == Star.Gold ? stars.Gold : stars.Silver, place.X, place.Y);
        }
    }

    // intermission.yaml unlock-pics: a picture for each unlock, as it's unlocked or not
    private void DrawUnlockPics(MapInfo map)
    {
        if (Intermission.UnlockPics is not { } row || (row.Clusters.Count > 0 && !row.Clusters.Contains(map.Cluster)))
            return;
        for (int i = 0; i < row.Unlocks.Count; i++)
            graphics.DrawPic(hooks.IsUnlocked?.Invoke(row.Unlocks[i]) == true ? row.Unlocked : row.Locked, row.X + i * row.StepX, row.Y);
    }

    /// <summary>Finished unseen without killing anyone, of some there (Midnight Assault's infiltration)</summary>
    internal static bool UnseenNoKills(Entities.PlayerState player, GameState game) =>
        player.Undetected && game.KillCount == 0 && game.KillTotal > 0;

    /// <summary>A label's style: the screen's, in its own color if it has one</summary>
    private TextStyle LabelStyle(IntermissionLabel label) =>
        IntermissionTextStyle with { Color = label.Color ?? IntermissionTextStyle.Color };

    /// <summary>The level-end screen's text style: intermission.yaml's font and color, else the intermission font's</summary>
    internal TextStyle IntermissionTextStyle =>
        new(Intermission.Font ?? IntermissionStyle.Font, Intermission.Color ?? IntermissionStyle.Color);

    /// <summary>
    /// A number (or time) on the level-end screen, where intermission.yaml's values put it: from
    /// its x, or with its right edge at its right. Left out of the layout, it isn't shown.
    /// </summary>
    private void WriteValue(string name, string text) => WriteValue(Intermission.Values, name, text);

    private void WriteValue(Dictionary<string, IntermissionValue> values, string name, string text)
    {
        if (!values.TryGetValue(name, out var value))
            return;
        var style = IntermissionTextStyle with
        {
            Font = value.Font ?? IntermissionTextStyle.Font,
            Color = value.Color ?? Intermission.ValueColor ?? IntermissionTextStyle.Color,
        };
        text = FormatValue(value, text, format => format.ToLanguageText(assets.GetText("en-us")));
        ui.MeasureText(text, style.Font, out int width, out int height);
        int x = ValueX(value, width);

        // intermission.yaml value-background-pic (that part of the picture) or value-background
        // (the color): the number drawn before goes first
        if (!string.IsNullOrEmpty(Intermission.ValueBackgroundPic) || !string.IsNullOrEmpty(Intermission.ValueBackground))
        {
            bool levelEnd = ReferenceEquals(values, Intermission.Values);
            if (valueAreas.TryGetValue((values, name), out var last))
                ClearValueArea(last.X, last.Y, last.Width, last.Height, levelEnd);
            ClearValueArea(x, value.Y, width, height, levelEnd);
            valueAreas[(values, name)] = (x, value.Y, width, height);
        }
        ui.TextAt(x, value.Y, style).Print(text);
    }

    // A number's place back to the level-end screen's backdrop picture (value-background-pic, as
    // it lies on the screen: pics) or the value-background color
    private void ClearValueArea(int x, int y, int width, int height, bool levelEnd)
    {
        if (levelEnd && Intermission.ValueBackgroundPic is { Length: > 0 } picName)
        {
            var pic = Intermission.Pics?.FirstOrDefault(p => p.Pic.Equals(picName, StringComparison.OrdinalIgnoreCase));
            int picX = pic?.X ?? 0, picY = pic?.Y ?? 0;
            graphics.DrawPicRegion(picName, x - picX, y - picY, width, height, x, y);
        }
        else if (Intermission.ValueBackground is { Length: > 0 } background)
            video.Bar(x, y, width, height, background);
    }

    /// <summary>A value put in its format (a language key or text, {0} for the value); as it is with none</summary>
    internal static string FormatValue(IntermissionValue value, string text, Func<string, string> localize)
    {
        if (string.IsNullOrEmpty(value.Format))
            return text;
        var format = localize(value.Format);
        return format.Contains("{0}") ? format.Replace("{0}", text) : format + text;
    }

    /// <summary>Where a value that wide starts across: from x, back from right, or either side of center</summary>
    internal static int ValueX(IntermissionValue value, int width) =>
        value.Right is { } right ? right - width
        : value.Center is { } center ? center - width / 2
        : value.X;

    // Where each number was last drawn, for value-background to clear (by layout and name)
    private readonly Dictionary<(Dictionary<string, IntermissionValue>, string), (int X, int Y, int Width, int Height)> valueAreas = [];

    /// <summary>The intermission, victory and death cam text when intermission.yaml doesn't set a font or color</summary>
    internal static readonly TextStyle IntermissionStyle = new(FontNames.Intermission, "White");
}