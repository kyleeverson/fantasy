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

Test("All 74 maps and every interactive location are reachable", () =>
{
    Check(world.Maps.Count == 74, "One overworld, eight cities, 64 dungeon floors, and a final sanctuary");
    foreach (var map in world.Maps.Values)
    {
        Check(map.Tiles.All(row => row.Length == map.Width), $"{map.Id} is rectangular");
        var up = map.Entities.FirstOrDefault(e => e.Kind == "stairsUp");
        var start = map.Kind switch { "world" => new Point(48, 39), "city" => new(15, 22), "sanctum" => new(12, 21), _ => new(up!.X, up.Y) };
        var seen = Reachable(map, start);
        foreach (var entity in map.Entities)
            Check(seen.Contains(new(entity.X, entity.Y)), $"{map.Id}: {entity.Name} is reachable");
    }
    Check(world.Maps.Values.Where(m => m.Kind == "dungeon").Select(m => string.Join("", m.Tiles)).Distinct().Count() == 64,
        "All 64 dungeon floor layouts are distinct");
    Check(world.Maps.Values.Where(m => m.Kind == "city").Select(m => string.Join("", m.Tiles)).Distinct().Count() == 8,
        "All eight city layouts are distinct");
});

Test("Dungeon stairs, bosses, narrow passages and secret walls", () =>
{
    var rebuilt = new World();
    foreach (var realm in Lore.Realms)
    {
        var previousStairs = new HashSet<Point>();
        for (var depth = 1; depth <= 8; depth++)
        {
            var map = world.Maps[$"dungeon-{realm.Id}-{depth}"];
            Check(map.Tiles.SequenceEqual(rebuilt.Maps[map.Id].Tiles) && map.Entities.SequenceEqual(rebuilt.Maps[map.Id].Entities),
                $"{map.Id}: layout and entities remain fixed across restarts");
            var up = map.Entities.Single(e => e.Kind == "stairsUp");
            var down = map.Entities.SingleOrDefault(e => e.Kind == "stairsDown");
            Check((down is not null) == (depth < 8), $"{map.Id}: only the final floor has no down staircase");
            Check(map.Entities.Count(e => e.Kind == "boss") == (depth is 4 or 8 ? 1 : 0), $"{map.Id}: bosses appear only on floors 4 and 8");
            var stairs = map.Entities.Where(e => e.Kind is "stairsUp" or "stairsDown").Select(e => new Point(e.X, e.Y)).ToHashSet();
            Check(!stairs.Overlaps(previousStairs) && stairs.Count == (depth < 8 ? 2 : 1), $"{map.Id}: stair positions differ from the previous floor");
            previousStairs = stairs;
            for (var y = 0; y < map.Height - 1; y++)
                for (var x = 0; x < map.Width - 1; x++)
                    Check(!(map.Walkable(x, y) && map.Walkable(x + 1, y) && map.Walkable(x, y + 1) && map.Walkable(x + 1, y + 1)),
                        $"{map.Id}: corridors are one tile wide");
            var goal = down is null ? map.Entities.Single(e => e.Kind == "boss") : down;
            var route = Path(map, new(up.X, up.Y), new(goal.X, goal.Y));
            Check(route.Any(p => map.Tiles[p.Y][p.X] == '%'), $"{map.Id}: progress requires a hidden wall");
            var secret = route.First(p => map.Tiles[p.Y][p.X] == '%');
            var routeIndex = route.IndexOf(secret);
            var before = routeIndex == 0 ? new Point(up.X, up.Y) : route[routeIndex - 1];
            var state = engine.NewGame();
            Place(state, map.Id, before.X, before.Y);
            engine.Act(state, new("move", secret.X - before.X, secret.Y - before.Y));
            Check(state.X == secret.X && state.Y == secret.Y, $"{map.Id}: secret walls can be walked through");
        }
    }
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

Test("Overworld exploration matches the closer view and preserves earlier discoveries", () =>
{
    var s = engine.NewGame();
    var map = world.Maps["world"];
    var seen = s.Explored["world"];
    for (var dy = -5; dy <= 5; dy++)
        for (var dx = -5; dx <= 5; dx++)
            Check(seen.Contains((s.Y + dy) * map.Width + s.X + dx) == (dx * dx + dy * dy <= 20.25),
                $"Starting visibility at offset {dx},{dy}");
    var prior = seen.ToHashSet();
    engine.Act(s, new("move", 1, 0));
    Check(s.X == 49 && prior.IsSubsetOf(seen), "Moving retains previously explored tiles");
    Check(seen.Contains(s.Y * map.Width + s.X + 4), "Moving reveals newly visible tiles");
    Check(!seen.Contains(s.Y * map.Width + s.X + 5), "Moving does not reveal beyond the closer view");
    Place(s, "city-hearth", 15, 12);
    Action(s, "camp");
    Check(s.Explored["city-hearth"].Contains(12 * world.Maps["city-hearth"].Width + 25), "City visibility remains unchanged");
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

Test("Dungeon combat scales vitality, damage and experience by floor", () =>
{
    foreach (var depth in new[] { 1, 4, 8 })
    {
        var map = world.Maps[$"dungeon-hearth-{depth}"];
        var entity = map.Entities.Single(e => e.Kind == (depth == 1 ? "monster" : "boss") && (depth != 1 || e.Id.EndsWith("-foe-a")));
        var creature = Lore.Creature(entity.Ref);
        var s = engine.NewGame();
        s.Hero.MaxHp = s.Hero.Hp = 10000;
        Place(s, map.Id, entity.X, entity.Y);
        Action(s, "interact", entity.Id);
        Check(s.Battle is { } battle && battle.Difficulty == depth && battle.Hp == creature.Hp * depth && battle.MaxHp == creature.Hp * depth,
            $"Floor {depth}: vitality and difficulty scale exactly");
        s.RandomState = 1;
        Action(s, "guard");
        var expected = Math.Max(1, Math.Max(2, (creature.Attack + 4) * depth - s.Hero.Defense) / 2);
        Check(s.Hero.Hp == 10000 - expected, $"Floor {depth}: enemy damage scales before defense and guarding");
        s.Battle!.Hp = 1;
        Action(s, "attack");
        Check(s.Messages.Any(m => m.Text.Contains($"+{creature.Xp * depth} experience")), $"Floor {depth}: experience scales exactly");
        Check(s.Flags.Contains("seal:hearth") == (depth == 8), $"Floor {depth}: only the final guardian grants the seal");
    }
});

Test("Bestiary records encounters and battle outcomes", () =>
{
    var s = engine.NewGame();
    void Encounter()
    {
        var foe = world.Maps["dungeon-hearth-1"].Entities.Single(e => e.Id == "dungeon-hearth-1-foe-a");
        Place(s, "dungeon-hearth-1", foe.X, foe.Y);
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
    var chest = world.Maps["dungeon-hearth-1"].Entities.Single(e => e.Kind == "chest");
    Place(s, "dungeon-hearth-1", chest.X, chest.Y);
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

Test("Provisioner supports repeated purchases and preserves them across reloads", () =>
{
    var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aetheria-shop-{Guid.NewGuid():N}");
    var id = Guid.NewGuid();
    var store = new GameStore(engine, world, directory);
    try
    {
        var s = store.Execute(id, reset: true).GetAwaiter().GetResult();
        s = store.Execute(id, new("interact")).GetAwaiter().GetResult();
        foreach (var point in Path(world.Maps[s.MapId], new(s.X, s.Y), new(6, 8)))
            s = store.Execute(id, new("move", point.X - s.X, point.Y - s.Y)).GetAwaiter().GetResult();
        s = store.Execute(id, new("interact", Target: "merchant-hearth")).GetAwaiter().GetResult();
        Check(s.Dialogue?.Text.Contains("Gold: 65") == true, "Shop displays starting gold");
        var prices = s.Dialogue!.Choices.Select(c => c.Text).ToArray();
        foreach (var (choice, gold) in new[] { ("buy:food", 53), ("buy:potion", 35), ("buy:ether", 13), ("buy:food", 1) })
        {
            s = store.Execute(id, new("choose", Choice: choice)).GetAwaiter().GetResult();
            s = new GameStore(engine, world, directory).Execute(id).GetAwaiter().GetResult();
            Check(s.Hero.Gold == gold && s.Dialogue?.Text.Contains($"Gold: {gold}") == true,
                $"{choice}: updated gold and open dialogue survive reload");
            Check(s.Dialogue!.Choices.Select(c => c.Text).SequenceEqual(prices), $"{choice}: shop prices remain unchanged");
        }
        Check(s.Hero.Food == 80 && s.Hero.Potions == 4 && s.Hero.Ether == 3, "All purchases persist in inventory");
        var before = (s.Hero.Gold, s.Hero.Food, s.Hero.Potions, s.Hero.Ether);
        foreach (var choice in new[] { "buy:food", "buy:potion", "buy:ether" })
        {
            s = store.Execute(id, new("choose", Choice: choice)).GetAwaiter().GetResult();
            Check((s.Hero.Gold, s.Hero.Food, s.Hero.Potions, s.Hero.Ether) == before
                && s.Dialogue?.Text.Contains("You do not have enough gold.") == true,
                $"{choice}: unaffordable purchase gives feedback without changing inventory");
        }
        s = store.Execute(id, new("close")).GetAwaiter().GetResult();
        Check(s.Dialogue is null && new GameStore(engine, world, directory).Execute(id).GetAwaiter().GetResult().Dialogue is null,
            "Closing the shop persists");
        s = store.Execute(id, new("interact", Target: "merchant-hearth")).GetAwaiter().GetResult();
        s = store.Execute(id, new("choose", Choice: "buy:weapon")).GetAwaiter().GetResult();
        Check(s.Dialogue is null && s.Hero.Weapon == 0, "Equipment choices still close the shop even when unaffordable");
    }
    finally
    {
        if (Directory.Exists(directory)) { foreach (var file in Directory.GetFiles(directory)) File.Delete(file); Directory.Delete(directory); }
    }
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
        oldSave["version"] = 1;
        oldSave.Remove("bestiary");
        File.WriteAllText(source, oldSave.ToJsonString());
        var imported = store.Import(id, source).GetAwaiter().GetResult();
        Check(imported.Hero.Name == "Web traveler" && imported.MapId == legacy.MapId, "The original web JSON format imports to the desktop");
        Check(imported.Hero.Weapon == 1 && imported.Hero.Virtues["mercy"] == 60 && imported.Flags.Contains("quest:hearth"),
            "Equipment, virtues, and quest flags survive migration");
        Check(imported.Version == 2 && imported.Battle?.Hp == 12 && imported.Battle.EntityId == legacy.Battle.EntityId,
            "A legacy battle can resume after migration");
        var migratedUp = world.Maps[legacy.MapId].Entities.Single(e => e.Kind == "stairsUp");
        Check(imported.X == migratedUp.X && imported.Y == migratedUp.Y && imported.Explored.ContainsKey(legacy.MapId),
            "Legacy dungeon position and exploration migrate safely");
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

Test("Automatic migration backs up legacy saves and preserves an active guardian", () =>
{
    var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aetheria-v1-{Guid.NewGuid():N}");
    Directory.CreateDirectory(directory);
    var store = new GameStore(engine, world, directory);
    var id = Guid.NewGuid();
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    try
    {
        var legacy = engine.NewGame("Legacy");
        legacy.Version = 1;
        Place(legacy, "dungeon-hearth-3", 29, 21);
        legacy.Hero.Level = 10;
        legacy.Battle = new() { CreatureId = "rootwarden", EntityId = "dungeon-hearth-3-boss", Hp = 1, MaxHp = 76, Boss = true };
        var original = JsonSerializer.Serialize(legacy, options);
        File.WriteAllText(store.SavePath(id), original);
        var migrated = store.Execute(id).GetAwaiter().GetResult();
        Check(File.ReadAllText(store.SavePath(id) + ".pre-dungeons-v2.bak") == original, "The original save is backed up before automatic migration");
        Check(migrated.Battle is { Difficulty: 1, GrantsSeal: true }, "An active legacy guardian retains its original strength and reward");
        var finished = store.Execute(id, new("attack")).GetAwaiter().GetResult();
        Check(finished.Flags.Contains("seal:hearth"), "Winning the legacy guardian still grants the seal");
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
            var battleMap = s.MapId;
            var foe = Lore.Creature(s.Battle.CreatureId);
            var worstDamage = Math.Max(2, (foe.Attack + 4) * s.Battle.Difficulty - s.Hero.Defense)
                + (foe.Ability == "fury" ? 5 * s.Battle.Difficulty : 0)
                + (s.Hero.Poisoned ? 2 : 0);
            var protectedDamage = s.Battle.Ward > 0 ? worstDamage / 2 + 2 : worstDamage;
            if (worstDamage > 25 && s.Battle.Ward == 0 && s.Hero.Level >= 2 && s.Hero.Mana >= 4
                && s.Hero.Hp > worstDamage / 2 + 3) Action(s, "cast", "ward");
            else if (s.Hero.Hp <= protectedDamage + 15 || s.Hero.Hp < s.Hero.MaxHp / 2)
            {
                if (s.Hero.Mana >= 4) Action(s, "cast", "mend");
                else if (s.Hero.Potions > 0) Action(s, "potion");
                else Action(s, "attack");
            }
            else if (s.Hero.Mana < 8 && s.Hero.Ether > 0) Action(s, "potion", "ether");
            else
            {
                var spell = foe.Weakness switch { "fire" => "ember", "frost" when s.Hero.Level >= 2 => "frost", "radiant" when s.Hero.Level >= 3 => "sunlance", _ => "ember" };
                var definition = Lore.Spells.First(p => p.Id == spell);
                if (s.Hero.Mana < definition.Cost && s.Hero.Ether > 0) Action(s, "potion", "ether");
                else if (s.Hero.Mana >= definition.Cost && s.Hero.Attack < 25) Action(s, "cast", spell);
                else Action(s, "attack");
            }
            if (s.MapId != battleMap)
                throw new Exception($"Defeated by {foe.Name} on {battleMap}: level {s.Hero.Level}, potions {s.Hero.Potions}, aether {s.Hero.Ether}. {string.Join(" | ", s.Messages.TakeLast(8).Select(m => m.Text))}");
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
            if (world.Maps[s.MapId].Kind == "dungeon")
            {
                if (s.Hero.Poisoned && s.Hero.Potions > 0) Action(s, "potion");
                while (s.Hero.Hp < s.Hero.MaxHp * 3 / 4 && s.Hero.Mana >= 4) Action(s, "cast", "mend");
                if (s.Hero.Mana < 16 && s.Hero.Ether > 0) Action(s, "potion", "ether");
            }
            var route = Path(world.Maps[s.MapId], new(s.X, s.Y), new(x, y));
            if (route.Count == 0) throw new Exception($"No route to {x},{y} in {s.MapId}");
            var next = route[0];
            engine.Act(s, new("move", next.X - s.X, next.Y - s.Y));
            Fight();
            Check(s.MapId == mapId, $"Campaign did not require rescue in {mapId} at level {s.Hero.Level}, targeting {x},{y}");
        }
    }
    void Use(string entityId)
    {
        var e = world.Maps[s.MapId].Entities.First(e => e.Id == entityId);
        Walk(e.X, e.Y);
        Action(s, "interact", entityId);
        Fight();
    }
    // Train and stock supplies on the surface before attempting eightfold guardians.
    var overworld = world.Maps["world"];
    var training = (from y in Enumerable.Range(1, overworld.Height - 2)
                    from x in Enumerable.Range(1, overworld.Width - 2)
                    where overworld.Tiles[y][x] is '.' or 't' or ',' or '*'
                        && overworld.Tiles[y][x + 1] is '.' or 't' or ',' or '*'
                        && !overworld.Entities.Any(e => Math.Abs(e.X - x) + Math.Abs(e.Y - y) < 3)
                    orderby Math.Abs(x - s.X) + Math.Abs(y - s.Y)
                    select new Point(x, y)).First();
    Walk(training.X, training.Y);
    var trainingTurns = 0;
    while (s.Hero.Level < 35)
    {
        if (++trainingTurns > 50000) throw new Exception("Surface training did not reach level 35");
        if (s.Hero.Food < 6)
        {
            Walk(48, 38); Action(s, "interact", "gate-hearth");
            Use("merchant-hearth");
            while (s.Hero.Food < 100 && s.Hero.Gold >= 12) Choose(s, "buy:food");
            Action(s, "close");
            Use("inn-hearth"); if (s.Hero.Gold >= 10) Choose(s, "inn"); else Action(s, "close");
            Use("exit-hearth"); Walk(training.X, training.Y);
        }
        if ((s.Hero.Hp < s.Hero.MaxHp * 3 / 4 || s.Hero.Mana < s.Hero.MaxMana / 2 || s.Hero.Poisoned) && s.Hero.Food >= 3)
            Action(s, "camp");
        var target = s.X == training.X ? training.X + 1 : training.X;
        Walk(target, training.Y);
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
        while (s.Hero.Ether < 12 && s.Hero.Gold >= 22)
            Choose(s, "buy:ether");
        Action(s, "close");
        Use($"inn-{realm.Id}"); Choose(s, "inn");
        Use($"exit-{realm.Id}");
        Walk(realm.DungeonX, realm.DungeonY); Action(s, "interact", $"cave-{realm.Id}");
        for (var depth = 1; depth <= 8; depth++)
        {
            var id = $"dungeon-{realm.Id}-{depth}";
            Use($"{id}-chest");
            Use($"{id}-foe-a");
            Use($"{id}-foe-b");
            if (depth is 4 or 8) Use($"{id}-boss");
            if (depth < 8) Use($"{id}-down");
        }
        Check(s.Flags.Contains($"seal:{realm.Id}"), $"{realm.City}: guardian drops its seal");
        for (var depth = 8; depth >= 1; depth--) Use($"dungeon-{realm.Id}-{depth}-up");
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
