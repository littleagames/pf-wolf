using PFWolf.Constants;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What changing story during play needs from the game</summary>
/// <param name="Fade">Fades the local view out now, and back in once the tic's done (as game.fade: GameHost.ScriptFade)</param>
/// <param name="PlayerMoved">A player's been put somewhere else: their tile, area and the like caught up (PlayerMovement.Thrust(0, 0), acting as them)</param>
internal sealed record StoryActionsHooks(
    Action<FadeStyle, int?, string>? Fade = null,
    Action<Entities.Actors.PlayerPawn>? PlayerMoved = null);

/// <summary>
/// Changing story during play (docs/dev/lifts-plan.md): A_SetStory(story[, fade[, x, y]]) for
/// triggers, switches and actordefs states, game.setstory and actor:setstory for scripts. It puts
/// whoever set it off (a player, or the actor running its states) on another story: 1 to 8, or
/// +N / -N from theirs; with a tile, there too. It's refused (nothing happens) when where they'd
/// stand is solid on that story, or the story's out of range. A fade (a screen transition's name,
/// game.fade's) hides it for the player whose view it is. Ladders and hatches are a trigger tile
/// with A_SetStory on it.
/// </summary>
internal sealed class StoryActions(MapManager map, GameSession session, StoryActionsHooks hooks)
{
    internal void Register()
    {
        Entities.MapTriggerRegistry.Register("A_SetStory", (trigger, args) => SetStoryAction(trigger.Activator, args));
        Entities.Actors.ActorActionRegistry.Register("A_SetStory", (actor, args) => SetStoryAction(actor, args));
    }

    /// <summary>A_SetStory's arguments (story, fade, x, y) for an actor: whether it moved</summary>
    internal bool SetStoryAction(Entities.Actors.Actor actor, string[] args)
    {
        if (ParseStory(args.ElementAtOrDefault(0), map.StoryOf(actor)) is not { } story)
        {
            Console.WriteLine($"A_SetStory: \"{args.ElementAtOrDefault(0)}\" isn't a story (1 to {GameConstants.MaxWallStories}, or +N or -N)");
            return false;
        }
        FadeStyle? fade = null;
        if (args.ElementAtOrDefault(1) is { Length: > 0 } name && !string.IsNullOrWhiteSpace(name))
        {
            if (FadeStyles.TryParse(name, out var style))
                fade = style;
            else
                Console.WriteLine($"A_SetStory: \"{name}\" isn't a fade style ({string.Join(", ", FadeStyles.Names)}); no fade");
        }
        (int, int)? tile = int.TryParse(args.ElementAtOrDefault(2), out var x) && int.TryParse(args.ElementAtOrDefault(3), out var y) ? (x, y) : null;
        return SetStory(actor, story, tile, fade);
    }

    /// <summary>A story from its text: 1 to 8, or +N / -N from <paramref name="from"/>; null if it's neither or out of range</summary>
    internal static int? ParseStory(string? text, int from)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        text = text.Trim();
        bool relative = text[0] is '+' or '-';
        if (!int.TryParse(text, out var n))
            return null;
        int story = relative ? from + n : n;
        return story is >= 1 and <= GameConstants.MaxWallStories ? story : null;
    }

    /// <summary>
    /// Puts an actor on a story, on a tile if one's given (else where it is): false, and nothing
    /// changed, if that's solid on the story there. A player's view fades out and back in if a
    /// fade's given and it's this machine's player.
    /// </summary>
    internal bool SetStory(Entities.Actors.Actor actor, int story, (int X, int Y)? tile = null, FadeStyle? fade = null)
    {
        if (actor.IsRemoved || story is < 1 or > GameConstants.MaxWallStories)
            return false;
        var (x, y) = tile ?? (actor.TileX, actor.TileY);
        if (!map.InMap(x, y) || Blocked(actor, x, y, story))
            return false;

        if (fade is { } style && actor is Entities.Actors.PlayerPawn viewer && ReferenceEquals(viewer, session.LocalPlayer.Pawn))
            hooks.Fade?.Invoke(style, null, "Black");
        Move(actor, story, tile);
        return true;
    }

    // Whether something stops the actor standing on a tile on a story: what's solid there (and
    // for a player, another's solid thing or an enemy marked there; its own mark doesn't count)
    bool Blocked(Entities.Actors.Actor actor, int x, int y, int story)
    {
        if (map.StorySolid(x, y, story))
            return true;
        var spot = map.ActorOn(x, y, story);
        return spot switch
        {
            null => false,
            ActorMark mark => !ReferenceEquals(mark.Who, actor) && actor is Entities.Actors.PlayerPawn && MapManager.IsSolidActor(mark.Who),
            _ => true,      // a solid thing, a wall sprite's tile
        };
    }

    void Move(Entities.Actors.Actor actor, int story, (int X, int Y)? tile)
    {
        if (actor is Entities.Actors.PlayerPawn pawn)
        {
            // in the middle of the tile: where they stood in it may be up against a wall on the
            // new story (the tile itself isn't solid there)
            var (x, y) = tile ?? (pawn.TileX, pawn.TileY);
            pawn.SetPosition(x, y);
            pawn.Story = map.OwnStory(story);
            // what's carried goes along: a latched biter
            if (pawn.State.Latch is { } biter && !biter.IsRemoved)
                map.MoveToStory([biter], story);
            hooks.PlayerMoved?.Invoke(pawn);
            return;
        }

        if (actor is Entities.Actors.Monster monster)
            map.UnmarkActorTile(monster);
        if (tile is var (tx, ty))
        {
            actor.SetPosition(tx, ty);
            actor.Distance = 0;         // not still on its way to the tile it was making for
        }
        map.MoveToStory([actor], story);
    }
}
