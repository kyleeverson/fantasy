using System.Collections.Concurrent;
using System.Text.Json;

namespace Aetheria.Game;

public sealed class GameStore(GameEngine engine, World world, string directory)
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> gates = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> DialogueChoices = Lore.Realms.SelectMany(r =>
        new[] { $"quest:{r.Id}:good", $"quest:{r.Id}:other", $"attune:{r.Id}", $"offer:{r.Id}" })
        .Concat(["buy:food", "buy:potion", "buy:ether", "buy:weapon", "buy:armor", "inn"]).ToHashSet(StringComparer.Ordinal);

    public string SavePath(Guid id) => Path.Combine(directory, $"{id:N}.json");

    public async Task<GameState> Execute(Guid id, GameAction? action = null, bool reset = false, string? name = null)
    {
        var gate = gates.GetOrAdd(id, _ => new(1, 1));
        await gate.WaitAsync();
        try
        {
            var path = SavePath(id);
            var (state, migrated) = !reset && File.Exists(path) ? await Read(path) : (engine.NewGame(name), false);
            if (action is not null) engine.Act(state, action);
            if (reset) Backup(path);
            if (migrated && !File.Exists(path + ".pre-dungeons-v2.bak"))
                File.Copy(path, path + ".pre-dungeons-v2.bak");
            await Write(path, state);
            return state;
        }
        finally { gate.Release(); }
    }

    public async Task<GameState> Import(Guid id, string source)
    {
        var gate = gates.GetOrAdd(id, _ => new(1, 1));
        await gate.WaitAsync();
        try
        {
            var (state, _) = await Read(source);
            var destination = SavePath(id);
            Backup(destination);
            await Write(destination, state);
            return state;
        }
        finally { gate.Release(); }
    }

    public async Task Export(Guid id, string destination)
    {
        var state = await Execute(id);
        await Write(destination, state);
    }

    private async Task<(GameState State, bool Migrated)> Read(string path)
    {
        try
        {
            var state = JsonSerializer.Deserialize<GameState>(await File.ReadAllTextAsync(path), JsonOptions)
                ?? throw new JsonException("The saved journey is empty.");
            var migrated = state.Version == 1;
            Validate(state, migrated);
            if (migrated) MigrateDungeons(state);
            Validate(state, false);
            if (state.Battle is { } battle) state.Bestiary.TryAdd(battle.CreatureId, new());
            return (state, migrated);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("This saved journey is invalid or unsupported. The original file has been preserved. Import another save or begin a new journey.", ex);
        }
    }

    private void MigrateDungeons(GameState state)
    {
        var map = world.Maps[state.MapId];
        if (map.Kind == "dungeon")
        {
            if (state.Battle is { Boss: true } battle && map.Floor == 3)
                battle.GrantsSeal = true;
            var up = map.Entities.Single(e => e.Kind == "stairsUp");
            state.X = up.X;
            state.Y = up.Y;
        }
        foreach (var id in state.Explored.Keys.Where(id => id.StartsWith("dungeon-", StringComparison.Ordinal)).ToArray())
            state.Explored.Remove(id);
        if (map.Kind == "dungeon") engine.Reveal(state);
        state.Version = 2;
    }

    private void Validate(GameState state, bool legacy)
    {
        if (state.Version != (legacy ? 1 : 2) || !world.Maps.TryGetValue(state.MapId ?? "", out var map)
            || (legacy && map.Kind == "dungeon"
                ? map.Floor > 3 || state.X is < 0 or >= 33 || state.Y is < 0 or >= 25
                : !map.Walkable(state.X, state.Y)) || state.Turn < 0
            || state.Hero is not { Name: not null, Level: >= 1 and <= 10000, MaxHp: > 0 and <= 1000000, MaxMana: > 0 and <= 1000000 } hero
            || hero.Hp <= 0 || hero.Hp > hero.MaxHp || hero.Mana < 0 || hero.Mana > hero.MaxMana
            || hero.Gold < 0 || hero.Food < 0 || hero.Potions < 0 || hero.Ether < 0
            || hero.Weapon is < 0 or > 3 || hero.Armor is < 0 or > 3
            || hero.Virtues is null || Lore.Virtues.Any(v => !hero.Virtues.TryGetValue(v.Id, out var score) || score is < 0 or > 100)
            || state.Flags is null || state.Explored is null || state.Explored.Any(e => e.Value is null)
            || state.Journal is null || state.Journal.Any(e => e is null || e.Title is null || e.Text is null)
            || state.Messages is null || state.Messages.Any(e => e is null || e.Text is null)
            || state.Bestiary is null || state.Bestiary.Any(e => !Lore.Creatures.Any(c => c.Id == e.Key)
                || e.Value is null || e.Value.Defeated < 0 || e.Value.Lost < 0 || e.Value.Fled < 0)
            || state.Battle is { } battle && (battle.Hp <= 0 || battle.MaxHp < battle.Hp
                || battle.Difficulty is < 1 or > 8 || !Lore.Creatures.Any(c => c.Id == battle.CreatureId))
            || state.Dialogue is { } dialogue && (dialogue.Title is null || dialogue.Speaker is null || dialogue.Text is null
                || dialogue.Choices is null || dialogue.Choices.Any(c => c is null || c.Text is null || !DialogueChoices.Contains(c.Id))))
            throw new JsonException("The saved journey contains invalid game data.");
    }

    private static void Backup(string path)
    {
        if (File.Exists(path)) File.Copy(path, path + ".bak", true);
    }

    private static async Task Write(string path, GameState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(state, JsonOptions));
        File.Move(temporary, path, true);
    }
}
