using Aetheria.Game;
using System.Text.Json;
using System.Text.Json.Nodes;

var world = new World();
var engine = new GameEngine(world);
var assertions = 0;
void Check(bool condition, string message)
{
    assertions++;
    if (!condition) throw new Exception($"FAILED: {message}");
}
void Test(string name, Action test)
{
    test();
    Console.WriteLine($"PASS {name}");
}
void Place(GameState state, string map, int x, int y)
{
    state.MapId = map; state.X = x; state.Y = y; state.Dialogue = null; state.Battle = null;
}
void Action(GameState state, string command, string target = "", string choice = "") =>
    engine.Act(state, new(command, Target: target, Choice: choice));
void Choose(GameState state, string choice) => Action(state, "choose", choice: choice);

Test("All 34 maps and every interactive location are reachable", () =>
{
    Check(world.Maps.Count == 34, "One overworld, eight cities, 24 dungeon floors, and a final sanctuary");
    foreach (var map in world.Maps.Values)
    {
        Check(map.Tiles.All(row => row.Length == map.Width), $"{map.Id} is rectangular");
        var start = map.Kind switch { "world" => new Point(48, 39), "city" => new(15, 22), "sanctum" => new(12, 21), _ => new(3, 3) };
        var seen = Reachable(map, start);
        foreach (var entity in map.Entities)
            Check(seen.Contains(new(entity.X, entity.Y)), $"{map.Id}: {entity.Name} is reachable");
    }
    Check(world.Maps.Values.Where(m => m.Kind == "dungeon").Select(m => string.Join("", m.Tiles)).Distinct().Count() == 24,
        "All 24 dungeon floor layouts are distinct");
    Check(world.Maps.Values.Where(m => m.Kind == "city").Select(m => string.Join("", m.Tiles)).Distinct().Count() == 8,
        "All eight city layouts are distinct");
});

Test("New game, name sanitization, movement, and adjacent interaction", () =>
{
    var s = engine.NewGame("<script>Hero</script>");
    Check(!s.Hero.Name.Contains('<') && s.Hero.Name.Length <= 24, "Player names are sanitized");
    Check(s.Explored["world"].Contains(s.Y * 96 + s.X), "Starting tile is explored");
    engine.Act(s, new("move", 1, 1));
    Check(s.X == 48 && s.Y == 39, "Diagonal moves are rejected");
    engine.Act(s, new("move", int.MinValue, int.MaxValue));
    Check(s.X == 48 && s.Y == 39, "Out-of-range direction inputs are safely rejected");
    Action(s, "interact", "gate-glass");
    Check(s.MapId == "world", "Remote interactions are rejected");
    Action(s, "interact");
    Check(s.MapId == "city-hearth" && s.X == 15 && s.Y == 22, "Enter adjacent Hearthmere");
    Place(s, "city-hearth", 1, 1);
    engine.Act(s, new("move", -1, 0));
    Check(s.X == 1, "Walls block movement");
});

Test("Elder choices, repeat protection, and virtue shrine gates", () =>
{
    var s = engine.NewGame();
    Place(s, "city-hearth", 15, 12);
    Action(s, "interact", "elder-hearth");
    Choose(s, "quest:glass:good");
    Check(!s.Flags.Contains("quest:glass"), "Cannot forge a dialogue choice");
    Choose(s, "quest:hearth:good");
    Check(s.Hero.Virtues["mercy"] == 40, "The deeper lesson adds 25 virtue");
    Check(s.Hero.Xp == 15, "A lesson grants experience");
    Choose(s, "quest:hearth:good");
    Check(s.Hero.Virtues["mercy"] == 40, "Lessons cannot be farmed");
    Place(s, "city-hearth", 15, 8);
    Action(s, "interact", "shrine-hearth"); Choose(s, "attune:hearth");
    Check(!s.Flags.Contains("attuned:hearth"), "No attunement without a seal");
    s.Flags.Add("seal:hearth");
    Action(s, "interact", "shrine-hearth"); Choose(s, "attune:hearth");
    Check(!s.Flags.Contains("attuned:hearth"), "No attunement below 60 virtue");
    s.Hero.Virtues["mercy"] = 60; s.Hero.Hp = 1;
    Action(s, "interact", "shrine-hearth"); Choose(s, "attune:hearth");
    Check(s.Flags.Contains("attuned:hearth") && s.Hero.Virtues["mercy"] == 80, "Seal attunes at 60 and adds 20");
    Check(s.Hero.Hp == s.Hero.MaxHp, "Attunement restores vitality");
    Action(s, "interact", "shrine-hearth");
    Check(!s.Dialogue!.Choices.Any(c => c.Id == "attune:hearth"), "Attunement is one-time");
    Choose(s, "offer:hearth");
    for (var i = 0; i < 3; i++)
    {
        Action(s, "interact", "shrine-hearth"); Choose(s, "offer:hearth");
    }
    Check(s.Hero.Virtues["mercy"] == 100, "Optional service after attunement can reach full mastery");
    Action(s, "interact", "shrine-hearth");
    Check(s.Dialogue!.Choices.Count == 0, "Mastered shrines accept no further paid offerings");
});

Test("Alternate choices remain recoverable with offerings", () =>
{
    var s = engine.NewGame();
    Place(s, "city-glass", 15, 12);
    Action(s, "interact", "elder-glass"); Choose(s, "quest:glass:other");
    Check(s.Hero.Virtues["candor"] == 25 && s.Hero.Gold == 85, "Alternate choice gives 10 virtue and 20 gold");
    Place(s, "city-glass", 15, 8);
    for (var i = 0; i < 3; i++)
    {
        Action(s, "interact", "shrine-glass"); Choose(s, "offer:glass");
    }
    Check(s.Hero.Virtues["candor"] == 40 && s.Hero.Gold == 40, "Three offerings repair the 15-point difference");
    s.Hero.Gold = 0;
    Action(s, "interact", "shrine-glass"); Choose(s, "offer:glass");
    Check(s.Hero.Virtues["candor"] == 40, "Insufficient gold gives no free virtue");
});

Test("Combat, weakness, regeneration, guarding, and spell restrictions", () =>
{
    var s = engine.NewGame();
    s.Battle = new() { CreatureId = "rootwarden", Hp = 76, MaxHp = 76 };
    Action(s, "cast", "ember");
    Check(s.Battle!.Hp <= 54, "Fire exploits weakness and stops regeneration");
    Check(!s.Messages.Any(m => m.Text.Contains("regenerates")), "Fire suppresses this round's regeneration");
    var mana = s.Hero.Mana;
    Action(s, "guard");
    Check(s.Hero.Mana == Math.Min(s.Hero.MaxMana, mana + 3), "Guard restores three aether");
    Check(s.Messages.Any(m => m.Text.Contains("regenerates")), "Regeneration returns without fire");
    var hp = s.Battle.Hp;
    Action(s, "cast", "sunlance");
    Check(s.Battle.Hp == hp, "Level-locked spells cannot be cast");
    s.Hero.Mana = 0; var round = s.Battle.Round;
    Action(s, "cast", "ember");
    Check(s.Battle.Round == round && s.Hero.Mana == 0, "Unavailable spells do not consume an enemy turn");
    Action(s, "cast", "spark");
    Check(s.Battle.Round == round + 1, "Aether spark works with zero mana");
    s.Battle = null; s.Hero.Mana = 10;
    Action(s, "cast", "ember");
    Check(s.Hero.Mana == 10, "Offensive spells outside battle cost nothing");
});

Test("Bestiary records encounters and battle outcomes", () =>
{
    var s = engine.NewGame();
    void Encounter()
    {
        Place(s, "dungeon-hearth-1", 16, 11);
        Action(s, "interact", "dungeon-hearth-1-foe-a");
        Check(s.Battle?.CreatureId == "rat", "Encounter begins against the expected creature");
    }

    Check(s.Bestiary.Count == 0, "New journeys have an empty bestiary");
    Encounter();
    Check(s.Bestiary.Count == 1 && s.Bestiary.ContainsKey("rat"), "An encounter discovers its creature immediately");
    s.RandomState = 4;
    Action(s, "flee");
    Check(s.Battle is not null && s.Bestiary["rat"].Fled == 0, "A failed retreat is not counted");
    s.RandomState = 1;
    Action(s, "flee");
    Check(s.Battle is null && s.Bestiary["rat"].Fled == 1, "A successful retreat is counted");
    Encounter();
    s.Hero.Hp = 1;
    Action(s, "guard");
    Check(s.Battle is null && s.Bestiary["rat"].Lost == 1, "A defeat is counted");
    Encounter();
    Action(s, "cast", "ember");
    Check(s.Battle is null && s.Bestiary["rat"].Defeated == 1, "A spell victory is counted");
    Check(s.Bestiary.Count == 1 && s.Bestiary["rat"].Fled == 1 && s.Bestiary["rat"].Lost == 1,
        "Repeated encounters retain earlier outcomes without increasing discovery progress");
});

Test("Frost, wards, poison, consumables, and defeat", () =>
{
    var s = engine.NewGame(); s.Hero.Level = 3;
    s.Battle = new() { CreatureId = "ironjudge", Hp = 94, MaxHp = 94 };
    Action(s, "cast", "frost");
    Check(s.Battle!.Chilled == 1, "Frost chills two enemy turns, including this one");
    Action(s, "cast", "ward");
    Check(s.Battle.Ward == 2, "Ward protects three enemy turns, including this one");
    s.Hero.Poisoned = true;
    Action(s, "cast", "cleanse");
    Check(!s.Hero.Poisoned, "Purify removes poison");
    s.Battle = null; s.Hero.Hp = 1; s.Hero.Poisoned = true;
    Action(s, "potion", "health");
    Check(s.Hero.Hp == 36 && !s.Hero.Poisoned && s.Hero.Potions == 2, "Draught heals 35 and cures poison");
    s.Hero.Mana = 0; Action(s, "potion", "ether");
    Check(s.Hero.Mana == 22 && s.Hero.Ether == 1, "Aether vial restores 22");
    s.Flags.Add("seal:hearth"); s.Hero.Hp = 1;
    s.Battle = new() { CreatureId = "unmaker", Hp = 180, MaxHp = 180, Boss = true };
    Action(s, "attack");
    Check(s.Battle is null && s.MapId == "city-hearth" && s.Hero.Hp == s.Hero.MaxHp, "Defeat returns to Hearthmere");
    Check(s.Flags.Contains("seal:hearth"), "Defeat preserves seals");
});

Test("Loot, shops, wells, resting, and empty-pack safety", () =>
{
    var s = engine.NewGame();
    Place(s, "dungeon-hearth-1", 16, 3);
    Action(s, "interact", "dungeon-hearth-1-chest");
    var gold = s.Hero.Gold;
    Action(s, "interact", "dungeon-hearth-1-chest");
    Check(s.Hero.Gold == gold && s.Hero.Potions == 4, "Coffers cannot be looted twice");
    var food = s.Hero.Food; Action(s, "camp");
    Check(s.Hero.Food == food, "Cannot camp in a dungeon");
    Place(s, "city-hearth", 6, 8);
    s.Hero.Gold = 500;
    for (var i = 0; i < 5; i++) { Action(s, "interact", "merchant-hearth"); Choose(s, "buy:weapon"); }
    Check(s.Hero.Weapon == 3 && s.Hero.Gold == 185, "Weapon upgrades stop at rank three");
    Place(s, "city-hearth", 24, 21); s.Hero.Mana = 0;
    Action(s, "interact", "well-hearth"); Action(s, "interact", "well-hearth");
    Check(s.Hero.Mana == 8, "Well works only once each day");
    Place(s, "city-hearth", 24, 8); s.Hero.Poisoned = true; s.Hero.Hp = 2;
    Action(s, "interact", "inn-hearth"); Choose(s, "inn");
    Check(s.Hero.Hp == s.Hero.MaxHp && s.Hero.Mana == s.Hero.MaxMana && !s.Hero.Poisoned, "Inn fully restores and cures poison");
    Place(s, "world", 48, 39); s.Hero.Food = 0; s.Hero.Hp = 1; s.Turn = 11;
    engine.Act(s, new("move", 0, -1));
    Check(s.Hero.Hp == 1, "Starvation never kills the player");
});

Test("The final gate and Heart cannot bypass the Eightfold Path", () =>
{
    var s = engine.NewGame();
    Place(s, "world", 47, 31);
    Action(s, "interact", "sanctum-gate");
    Check(s.MapId == "world", "The final gate is closed to a new character");
    foreach (var realm in Lore.Realms.Take(7)) s.Flags.Add($"attuned:{realm.Id}");
    Action(s, "interact", "sanctum-gate");
    Check(s.MapId == "world", "Seven attunements are not enough");
    s.Flags.Add($"attuned:{Lore.Realms[7].Id}");
    Action(s, "interact", "sanctum-gate");
    Check(s.MapId == "sanctum", "All eight attunements open the gate");
    s.X = 12; s.Y = 4;
    Action(s, "interact", "heart");
    Check(!s.Won, "Reaching the Heart without defeating its guardian is not a win");
    s.Flags.Add("removed:sanctum-boss");
    Action(s, "interact", "heart");
    Check(s.Won && s.Journal.Last().Title == "The dawn you made", "The restored Heart records the ending");
});

Test("Atomic saves survive new stores, concurrent actions, and separate journeys", () =>
{
    var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aetheria-checks-{Guid.NewGuid():N}");
    var store = new GameStore(engine, world, directory);
    var id = Guid.NewGuid();
    try
    {
        store.Execute(id, reset: true, name: "Persistence").GetAwaiter().GetResult();
        Task.WhenAll(Enumerable.Range(0, 10).Select(_ => store.Execute(id, new("camp")))).GetAwaiter().GetResult();
        var restarted = new GameStore(engine, world, directory);
        var snapshot = JsonSerializer.SerializeToElement(restarted.Execute(id).GetAwaiter().GetResult(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Check(snapshot.GetProperty("hero").GetProperty("name").GetString() == "Persistence", "Name survives a new store instance");
        Check(snapshot.GetProperty("hero").GetProperty("food").GetInt32() == 10, "Concurrent actions never lose resource updates");
        Check(snapshot.GetProperty("turn").GetInt32() == 120, "Concurrent actions all persist their turns");
        var other = JsonSerializer.SerializeToElement(restarted.Execute(Guid.NewGuid()).GetAwaiter().GetResult(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Check(other.GetProperty("hero").GetProperty("food").GetInt32() == 40, "Separate journey IDs have isolated progress");
        var save = restarted.SavePath(id);
        File.WriteAllText(save, "{damaged");
        var reported = false;
        try { restarted.Execute(id).GetAwaiter().GetResult(); }
        catch (InvalidDataException) { reported = true; }
        Check(reported && File.ReadAllText(save) == "{damaged", "A corrupt save is reported and never overwritten");
    }
    finally
    {
        if (Directory.Exists(directory))
        {
            foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }
    }
});

Test("Desktop save import/export preserves web journeys and protects existing progress", () =>
{
    var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aetheria-migration-{Guid.NewGuid():N}");
    Directory.CreateDirectory(directory);
    var store = new GameStore(engine, world, directory);
    var id = Guid.NewGuid();
    var source = System.IO.Path.Combine(directory, "web-journey.json");
    var exported = System.IO.Path.Combine(directory, "exported.json");
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    try
    {
        store.Execute(id, reset: true, name: "Desktop traveler").GetAwaiter().GetResult();
        var legacy = engine.NewGame("Web traveler");
        Place(legacy, "dungeon-hearth-2", 3, 3);
        legacy.Hero.Level = 3; legacy.Hero.MaxHp = 66; legacy.Hero.MaxMana = 34;
        legacy.Hero.Virtues["mercy"] = 60; legacy.Hero.Weapon = 1;
        legacy.Flags.Add("quest:hearth");
        legacy.Battle = new() { CreatureId = "wolf", Hp = 12, MaxHp = 22, EntityId = "dungeon-hearth-2-foe-a" };
        legacy.Explored[legacy.MapId] = [3 * 33 + 3];
        var oldSave = JsonSerializer.SerializeToNode(legacy, options)!.AsObject();
        oldSave.Remove("bestiary");
        File.WriteAllText(source, oldSave.ToJsonString());
        var imported = store.Import(id, source).GetAwaiter().GetResult();
        Check(imported.Hero.Name == "Web traveler" && imported.MapId == legacy.MapId, "The original web JSON format imports to the desktop");
        Check(imported.Hero.Weapon == 1 && imported.Hero.Virtues["mercy"] == 60 && imported.Flags.Contains("quest:hearth"),
            "Equipment, virtues, and quest flags survive migration");
        Check(imported.Battle?.Hp == 12 && imported.Battle.EntityId == legacy.Battle.EntityId, "A battle can resume after import");
        Check(imported.Bestiary.Count == 1 && imported.Bestiary.ContainsKey("wolf"), "Legacy active battles are discovered without inventing outcomes");
        Check(JsonSerializer.Deserialize<GameState>(File.ReadAllText(store.SavePath(id) + ".bak"), options)!.Hero.Name == "Desktop traveler",
            "Import backs up the replaced journey");
        Action(imported, "attack");
        while (imported.Battle is not null) Action(imported, "attack");
        Check(imported.Bestiary["wolf"].Defeated + imported.Bestiary["wolf"].Lost == 1, "A resumed legacy battle records its outcome");
        File.WriteAllText(source, JsonSerializer.Serialize(imported, options));
        imported = store.Import(id, source).GetAwaiter().GetResult();
        store.Export(id, exported).GetAwaiter().GetResult();
        Check(JsonSerializer.Serialize(JsonSerializer.Deserialize<GameState>(File.ReadAllText(exported), options), options)
            == JsonSerializer.Serialize(imported, options), "Export preserves the complete game state");
        var before = File.ReadAllText(store.SavePath(id));
        var malformedDialogue = engine.NewGame();
        malformedDialogue.Dialogue = new("Broken choice", "Unknown", "This is not a valid saved choice.", [new("quest:unknown:good", "Invalid")]);
        var invalidMap = engine.NewGame(); invalidMap.MapId = "nonexistent";
        var invalidBestiary = engine.NewGame(); invalidBestiary.Bestiary["rat"] = new() { Lost = -1 };
        foreach (var invalid in new[] { "{broken", "{}", "{\"version\":2}", "{\"version\":1,\"mapId\":\"nonexistent\"}", "{\"version\":1,\"hero\":null}",
            JsonSerializer.Serialize(malformedDialogue, options), JsonSerializer.Serialize(invalidMap, options), JsonSerializer.Serialize(invalidBestiary, options) })
        {
            File.WriteAllText(source, invalid);
            var rejected = false;
            try { store.Import(id, source).GetAwaiter().GetResult(); }
            catch (InvalidDataException) { rejected = true; }
            Check(rejected && File.ReadAllText(store.SavePath(id)) == before, "Invalid imports never replace the active save");
        }
        var fresh = store.Execute(id, reset: true, name: "A new dawn").GetAwaiter().GetResult();
        Check(fresh.Hero.Name == "A new dawn" && fresh.Flags.Count == 0, "New journey resets progression");
        Check(File.ReadAllText(store.SavePath(id) + ".bak") == before, "Reset retains the previous journey as a backup");
        var restored = store.Import(id, store.SavePath(id) + ".bak").GetAwaiter().GetResult();
        Check(restored.Hero.Name == "Web traveler", "A backup can be imported even when it is the backup being replaced");
    }
    finally
    {
        foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
        Directory.Delete(directory);
    }
});

Test("A complete campaign is winnable using only legal game actions", () =>
{
    var s = engine.NewGame("Dawn");
    var defeats = 0;
    void Fight()
    {
        var limit = 0;
        while (s.Battle is not null)
        {
            if (++limit > 150) throw new Exception("Battle did not terminate");
            if (s.Hero.Hp < Math.Min(s.Hero.MaxHp - 10, 25))
            {
                if (s.Hero.Potions > 0) Action(s, "potion");
                else if (s.Hero.Mana >= 4) Action(s, "cast", "mend");
                else Action(s, "attack");
            }
            else
            {
                var foe = Lore.Creature(s.Battle.CreatureId);
                var spell = foe.Weakness switch { "fire" => "ember", "frost" when s.Hero.Level >= 2 => "frost", "radiant" when s.Hero.Level >= 3 => "sunlance", _ => "ember" };
                var definition = Lore.Spells.First(p => p.Id == spell);
                if (s.Hero.Mana < definition.Cost && s.Hero.Ether > 0) Action(s, "potion", "ether");
                else if (s.Hero.Mana >= definition.Cost && s.Hero.Attack < 25) Action(s, "cast", spell);
                else Action(s, "attack");
            }
            if (s.Messages.Last().Text.StartsWith("Sister Elowen finds")) defeats++;
        }
    }
    void Walk(int x, int y)
    {
        var mapId = s.MapId;
        var limit = 0;
        while (s.X != x || s.Y != y)
        {
            if (++limit > 2000) throw new Exception($"Path did not terminate in {mapId}");
            var route = Path(world.Maps[s.MapId], new(s.X, s.Y), new(x, y));
            if (route.Count == 0) throw new Exception($"No route to {x},{y} in {s.MapId}");
            var next = route[0];
            engine.Act(s, new("move", next.X - s.X, next.Y - s.Y));
            Fight();
            Check(s.MapId == mapId, "Campaign did not require rescue");
        }
    }
    void Use(string entityId)
    {
        var e = world.Maps[s.MapId].Entities.First(e => e.Id == entityId);
        Walk(e.X, e.Y);
        Action(s, "interact", entityId);
        Fight();
    }
    foreach (var realm in Lore.Realms)
    {
        Walk(realm.X, realm.Y); Action(s, "interact", $"gate-{realm.Id}");
        Use($"elder-{realm.Id}"); Choose(s, $"quest:{realm.Id}:good");
        Use($"merchant-{realm.Id}");
        if (s.Hero.Weapon < 3 && s.Hero.Gold >= 55 + s.Hero.Weapon * 50) Choose(s, "buy:weapon");
        else Action(s, "close");
        Use($"merchant-{realm.Id}");
        if (s.Hero.Armor < 3 && s.Hero.Gold >= 45 + s.Hero.Armor * 45 + 30) Choose(s, "buy:armor");
        else Action(s, "close");
        Use($"merchant-{realm.Id}");
        if (s.Hero.Food < 20 && s.Hero.Gold >= 12) Choose(s, "buy:food");
        else Action(s, "close");
        Use($"inn-{realm.Id}"); Choose(s, "inn");
        Use($"exit-{realm.Id}");
        Walk(realm.DungeonX, realm.DungeonY); Action(s, "interact", $"cave-{realm.Id}");
        for (var depth = 1; depth <= 3; depth++)
        {
            var id = $"dungeon-{realm.Id}-{depth}";
            Use($"{id}-chest");
            Use($"{id}-foe-a");
            Use($"{id}-foe-b");
            if (depth < 3) Use($"{id}-down");
            else Use($"{id}-boss");
        }
        Check(s.Flags.Contains($"seal:{realm.Id}"), $"{realm.City}: guardian drops its seal");
        for (var depth = 3; depth >= 1; depth--) Use($"dungeon-{realm.Id}-{depth}-up");
        Walk(realm.X, realm.Y); Action(s, "interact", $"gate-{realm.Id}");
        Use($"shrine-{realm.Id}"); Choose(s, $"attune:{realm.Id}");
        Check(s.Flags.Contains($"attuned:{realm.Id}"), $"{realm.City}: virtue awakens");
        Use($"exit-{realm.Id}");
        Console.WriteLine($"  {realm.City}: seal & shrine complete (level {s.Hero.Level})");
    }
    Walk(47, 30); Action(s, "interact", "sanctum-gate");
    Check(s.MapId == "sanctum", "Eight virtues open the final sanctuary");
    Use("sanctum-boss"); Use("heart");
    Check(s.Won && defeats == 0, "The Heart is restored without death, cheating, or direct state modification");
    Console.WriteLine($"  Journey completed on day {s.Day}, level {s.Hero.Level}, {s.Turn} turns");
});

Console.WriteLine($"\n{assertions} assertions passed. The Eightfold Path is complete.");

static HashSet<Point> Reachable(GameMap map, Point start)
{
    var visited = new HashSet<Point> { start };
    var queue = new Queue<Point>(); queue.Enqueue(start);
    while (queue.TryDequeue(out var p))
        foreach (var next in Neighbors(p))
            if (map.Walkable(next.X, next.Y) && visited.Add(next)) queue.Enqueue(next);
    return visited;
}
static List<Point> Path(GameMap map, Point start, Point end)
{
    var previous = new Dictionary<Point, Point>();
    var visited = new HashSet<Point> { start };
    var queue = new Queue<Point>(); queue.Enqueue(start);
    while (queue.TryDequeue(out var p))
    {
        if (p == end) break;
        foreach (var next in Neighbors(p))
            if (map.Walkable(next.X, next.Y) && visited.Add(next)) { previous[next] = p; queue.Enqueue(next); }
    }
    if (!visited.Contains(end)) return [];
    var result = new List<Point>();
    for (var current = end; current != start; current = previous[current]) result.Add(current);
    result.Reverse(); return result;
}
static IEnumerable<Point> Neighbors(Point p)
{
    yield return new(p.X, p.Y - 1); yield return new(p.X + 1, p.Y);
    yield return new(p.X, p.Y + 1); yield return new(p.X - 1, p.Y);
}
