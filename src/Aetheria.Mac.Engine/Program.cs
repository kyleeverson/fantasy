using System.Text.Json;
using Aetheria.Game;

if (args.Length != 1 || !Path.IsPathFullyQualified(args[0]))
{
    Console.Error.WriteLine("Usage: Aetheria.Engine <absolute-save-directory>");
    return 2;
}

var world = new World();
var store = new GameStore(new GameEngine(world), world, args[0]);
var journey = new Guid("ae7e8100-0000-4000-8000-000000000001");
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var commands = new HashSet<string>(["move", "interact", "attack", "guard", "flee", "camp", "cast", "potion", "choose", "close"], StringComparer.Ordinal);

while (await Console.In.ReadLineAsync() is { } line)
{
    try
    {
        var request = JsonSerializer.Deserialize<Request>(line, json)
            ?? throw new InvalidDataException("The engine request is empty.");
        GameState state;
        switch (request.Operation)
        {
            case "load":
                state = await store.Execute(journey);
                break;
            case "action":
                if (request.Action is not { } action || !commands.Contains(action.Command))
                    throw new InvalidDataException("Unknown game action.");
                state = await store.Execute(journey, action);
                break;
            case "new":
                state = await store.Execute(journey, reset: true, name: request.Name);
                break;
            case "import":
                state = await store.Import(journey, RequirePath(request.Path));
                break;
            case "export":
                await store.Export(journey, RequirePath(request.Path));
                state = await store.Execute(journey);
                break;
            default:
                throw new InvalidDataException("Unknown engine operation.");
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            ok = true,
            state,
            map = world.Maps[state.MapId],
            objective = GameEngine.Objective(state),
            catalog = request.Operation is "load" or "new" or "import" ? new
            {
                virtues = Lore.Virtues,
                realms = Lore.Realms,
                creatures = Lore.Creatures,
                spells = Lore.Spells,
                atlas = world.Maps["world"],
                dungeons = world.Maps.Values.Where(m => m.Kind == "dungeon")
            } : null
        }, json));
    }
    catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { ok = false, error = ex.Message }, json));
    }
}
return 0;

static string RequirePath(string? path) =>
    !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path)
        ? path : throw new InvalidDataException("Choose an absolute file path.");

internal sealed record Request(string Operation, GameAction? Action = null, string? Name = null, string? Path = null);
