using System.Collections.Concurrent;
using System.Text.Json;

namespace Aetheria.Game;

public sealed class GameStore(GameEngine engine, IWebHostEnvironment environment, ILogger<GameStore> logger)
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> gates = new();
    private readonly string directory = Path.Combine(environment.ContentRootPath, "App_Data", "saves");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<object> Execute(Guid id, GameAction? action = null, bool reset = false, string? name = null)
    {
        var gate = gates.GetOrAdd(id, _ => new(1, 1));
        await gate.WaitAsync();
        try
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, $"{id:N}.json");
            GameState state;
            if (!reset && File.Exists(path))
            {
                try
                {
                    state = JsonSerializer.Deserialize<GameState>(await File.ReadAllTextAsync(path), JsonOptions)
                        ?? throw new JsonException("The saved journey is empty.");
                    if (state.Version != 1) throw new JsonException("Unsupported save version.");
                }
                catch (JsonException ex)
                {
                    logger.LogError(ex, "Unable to load saved journey {Id}; preserving the save file", id);
                    throw new InvalidDataException("Your saved journey could not be read. The original file has been preserved. Start a new journey to reset it.", ex);
                }
            }
            else state = engine.NewGame(name);
            if (action is not null) engine.Act(state, action);
            var temporary = path + ".tmp";
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(state, JsonOptions));
            File.Move(temporary, path, true);
            return engine.View(state);
        }
        finally { gate.Release(); }
    }
}
