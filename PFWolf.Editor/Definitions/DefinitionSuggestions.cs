using PFWolf.Assets;
using PFWolf.Assets.Sounds;
using PFWolf.Definitions;
using PFWolf.Editor.Data;

namespace PFWolf.Editor.Definitions;

/// <summary>The names a definition's fields can take, from the loaded game: its textures, pictures, classes, sounds...</summary>
public class DefinitionSuggestions
{
    protected readonly GameContent? _content;
    private readonly Dictionary<FieldHint, IReadOnlyList<string>> _lists = [];

    public DefinitionSuggestions(GameContent? content) => _content = content;

    public virtual IReadOnlyList<string> For(FieldHint hint)
    {
        if (_content == null || hint is FieldHint.None)
            return [];
        if (!_lists.TryGetValue(hint, out var list))
            _lists[hint] = list = Build(_content, hint);
        return list;
    }

    private static IReadOnlyList<string> Build(GameContent content, FieldHint hint)
    {
        var assets = content.Assets;
        IEnumerable<string> names = hint switch
        {
            FieldHint.Texture => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<TextureAsset>(name)).Select(name => name.ToUpperInvariant()),
            FieldHint.Picture => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<GraphicAsset>(name)),
            FieldHint.Class => content.Actors.Keys,
            FieldHint.Flag => content.Actors.Values.SelectMany(actor => actor.Flags),
            // GARDA1 -> GARD: the name less its frame letter and view number
            FieldHint.Sprite => assets.AssetNames.Where(name => !name.Contains('/') && name.Length > 2 && char.IsDigit(name[^1]) && char.IsLetter(name[^2])
                                                                && assets.Exists<SpriteAsset>(name))
                .Select(name => name[..^2].ToUpperInvariant()),
            FieldHint.Art => assets.AssetNames.Where(name => !name.Contains('/')
                                                             && (assets.Exists<SpriteAsset>(name) || assets.Exists<TextureAsset>(name) || assets.Exists<GraphicAsset>(name)))
                .Select(name => name.ToUpperInvariant()),
            FieldHint.Music => content.MusicNames,
            FieldHint.Map => content.Maps.Select(map => map.Name.ToUpperInvariant()),
            FieldHint.Font => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<FontAsset>(name)),
            FieldHint.Sound => new[] { "sound-seq", $"{content.PackId}/sound-seq" }
                .Where(assets.Exists<SoundSequenceAsset>)
                .SelectMany(name => assets.Find<SoundSequenceAsset>(name)!.SoundInfo.Keys),
            // A sound-seq sound's devices' sounds, by the names AUDIOT, VSWAP and sounds/ files give them
            FieldHint.DigitizedSound => assets.AssetNames.Where(name => !name.Contains('/')
                                                                        && (assets.Exists<Wolf3dDigitizedAudio>(name) || assets.Exists<SoundFileAsset>(name)))
                .Select(name => name.ToUpperInvariant()),
            FieldHint.AdLibSound => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<AdLibSound>(name)).Select(name => name.ToUpperInvariant()),
            FieldHint.PcSound => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<PcSound>(name)).Select(name => name.ToUpperInvariant()),
            FieldHint.Movie => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<JamMovieAsset>(name)),
            FieldHint.Palette => assets.AssetNames.Where(name => !name.Contains('/') && assets.Exists<Palette>(name)),
            FieldHint.Weather => content.WeatherNames,
            FieldHint.Faction => content.FactionNames,
            FieldHint.Translation => content.TranslationNames,
            FieldHint.DamageType => content.DamageTypesDealt,
            FieldHint.Puzzle => content.PuzzleNames,
            // colors.yaml's names; a color field takes #RRGGBB or a palette index as well, typed
            FieldHint.Color => assets.FindInGamePackIfAny<ColorThemeAsset>("colors")?.Colors.Keys.AsEnumerable() ?? [],
            FieldHint.MessageStyle => assets.FindInGamePackIfAny<HudMessageStylesAsset>("hud-messages")?.Styles.Keys.AsEnumerable() ?? [],
            FieldHint.SwitchAction => GameActions.All.Where(action => action.Use.HasFlag(ActionUse.Switch)).Select(action => action.Name),
            _ => [],
        };
        return names.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
