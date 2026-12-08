namespace Aetheria.Game;

public sealed class World
{
    public Dictionary<string, GameMap> Maps { get; } = [];
    public World()
    {
        Maps.Add("world", BuildOverworld());
        foreach (var realm in Lore.Realms)
        {
            Maps.Add($"city-{realm.Id}", BuildCity(realm));
            for (var floor = 1; floor <= 3; floor++)
                Maps.Add($"dungeon-{realm.Id}-{floor}", BuildDungeon(realm, floor));
        }
        Maps.Add("sanctum", BuildSanctum());
    }

    private static char[][] Grid(int width, int height, char fill) =>
        Enumerable.Range(0, height).Select(_ => Enumerable.Repeat(fill, width).ToArray()).ToArray();

    private static string[] Rows(char[][] grid) => grid.Select(row => new string(row)).ToArray();

    private static void Rect(char[][] grid, int x, int y, int width, int height, char tile)
    {
        for (var j = y; j < y + height; j++)
            for (var i = x; i < x + width; i++)
                grid[j][i] = tile;
    }

    private static void Road(char[][] grid, int x, int y, int toX, int toY, char tile = '=')
    {
        while (x != toX || y != toY)
        {
            grid[y][x] = grid[y][x] == '~' ? '+' : tile;
            if (x != toX) x += Math.Sign(toX - x);
            else y += Math.Sign(toY - y);
        }
        grid[y][x] = tile;
    }

    private static GameMap BuildOverworld()
    {
        var grid = Grid(96, 76, '~');
        var random = new Random(1986);
        for (var y = 2; y < 74; y++)
        {
            for (var x = 2; x < 94; x++)
            {
                var radius = Math.Pow((x - 47.0) / 46, 2) + Math.Pow((y - 38.0) / 36, 2);
                var edge = 0.045 * Math.Sin(x * .5) + .035 * Math.Cos(y * .7);
                if (radius > 1 + edge) continue;
                var n = random.NextDouble();
                grid[y][x] = radius > .88 ? ':' : n < .24 ? 't' : n < .30 ? ',' : '.';
                if (y < 20 && x > 54 && n < .48) grid[y][x] = '^';
                if (x < 27 && y > 45) grid[y][x] = n < .22 ? '^' : n < .45 ? 't' : '*';
                if (y > 52 && x is > 30 and < 58) grid[y][x] = n < .18 ? '~' : n < .4 ? ',' : '.';
                if (Math.Pow((x - 59) / 6.0, 2) + Math.Pow((y - 29) / 4.0, 2) < 1) grid[y][x] = '~';
                if (x is > 72 and < 84 && y is > 22 and < 48 && n < .35) grid[y][x] = '^';
            }
        }
        List<Entity> entities = [];
        foreach (var realm in Lore.Realms)
        {
            Road(grid, realm.X, realm.Y, 47, 39);
            Road(grid, realm.X, realm.Y, realm.DungeonX, realm.DungeonY, '.');
            Rect(grid, realm.X - 1, realm.Y - 1, 3, 3, '.');
            entities.Add(new($"gate-{realm.Id}", "city", realm.City, realm.X, realm.Y, realm.Id));
            entities.Add(new($"cave-{realm.Id}", "dungeon", realm.Dungeon, realm.DungeonX, realm.DungeonY, realm.Id));
        }
        Road(grid, 47, 39, 47, 30, '=');
        entities.Add(new("sanctum-gate", "sanctum", "The First Light", 47, 30));
        return new("world", "The Verdant Reach", "world", "woodland", Rows(grid), entities);
    }

    private static GameMap BuildCity(Realm realm)
    {
        var grid = Grid(31, 25, '.');
        for (var y = 0; y < 25; y++)
            for (var x = 0; x < 31; x++)
                if (x == 0 || y == 0 || x == 30 || y == 24) grid[y][x] = '#';
        Rect(grid, 14, 1, 3, 23, '=');
        Rect(grid, 1, 11, 29, 3, '=');
        foreach (var (x, y) in new[] { (3, 3), (21, 3), (3, 16), (21, 16) })
        {
            Rect(grid, x, y, 7, 5, 'H');
            Rect(grid, x + 1, y + 2, 5, 3, '_');
            grid[y + 4][x + 3] = '_';
            Road(grid, x + 3, y + 5, x + 3, 12);
        }
        Rect(grid, 11, 5, 9, 5, '_');
        Rect(grid, 13, 6, 5, 3, ';');
        grid[7][15] = '_';
        grid[23][15] = '=';
        grid[24][15] = '=';
        var treeOffset = Array.IndexOf(Lore.Realms, realm) % 3;
        foreach (var (x, y) in new[] { (2, 9), (28, 9), (10, 20), (20, 20), (11, 3), (19, 3) })
            grid[y][x] = realm.Biome == "snow" ? '*' : treeOffset == 1 ? ',' : 't';
        var index = Array.IndexOf(Lore.Realms, realm);
        var random = new Random(4100 + index * 97);
        for (var i = 0; i < 50; i++)
        {
            var x = random.Next(1, 30);
            var y = random.Next(1, 24);
            if (grid[y][x] != '.') continue;
            grid[y][x] = realm.Biome switch
            {
                "snow" => i % 3 == 0 ? 't' : '*',
                "coast" => i % 4 == 0 ? ':' : 'f',
                "marsh" => i % 2 == 0 ? ',' : 't',
                "highland" => i % 4 == 0 ? ',' : 'f',
                "meadow" => i % 3 == 0 ? ',' : 'f',
                _ => i % 3 == 0 ? 'f' : 't'
            };
        }
        List<Entity> entities =
        [
            new($"exit-{realm.Id}", "exit", "Leave town", 15, 23, realm.Id),
            new($"elder-{realm.Id}", "elder", realm.Elder, 15, 11, realm.Id),
            new($"shrine-{realm.Id}", "shrine", $"Shrine of {Lore.Virtues.First(v => v.Id == realm.Virtue).Name}", 15, 7, realm.Id),
            new($"merchant-{realm.Id}", "merchant", "Provisions & equipment", 6, 7, realm.Id),
            new($"inn-{realm.Id}", "inn", "The Wayfarer's Rest", 24, 7, realm.Id),
            new($"sage-{realm.Id}", "sage", "A traveling scholar", 6, 20, realm.Id),
            new($"well-{realm.Id}", "well", "Village well", 24, 20, realm.Id)
        ];
        return new($"city-{realm.Id}", realm.City, "city", realm.Biome, Rows(grid), entities, realm.Id);
    }

    private static GameMap BuildDungeon(Realm realm, int floor)
    {
        var grid = Grid(33, 25, '#');
        foreach (var y in new[] { 1, 10, 19 })
            foreach (var x in new[] { 1, 14, 26 })
                Rect(grid, x, y, 6, 5, '_');
        foreach (var y in new[] { 3, 12, 21 }) Road(grid, 3, y, 29, y, '_');
        foreach (var x in new[] { 3, 16, 29 }) Road(grid, x, 3, x, 21, '_');
        var variant = (Array.IndexOf(Lore.Realms, realm) + floor) % 3;
        if (variant == 0) { grid[3][11] = '#'; grid[16][16] = '#'; }
        if (variant == 1) { grid[12][23] = '#'; grid[8][3] = '#'; }
        if (variant == 2) { grid[7][29] = '#'; grid[21][10] = '#'; }
        var random = new Random(1986 + Array.IndexOf(Lore.Realms, realm) * 97 + floor * 31);
        for (var i = 0; i < 4; i++)
        {
            var x = random.Next(2, 27);
            var y = random.Next(2, 20);
            Rect(grid, x, y, random.Next(3, 6), 3, '_');
            var spine = new[] { 3, 16, 29 }.MinBy(value => Math.Abs(value - x));
            Road(grid, x, y + 1, spine, y + 1, '_');
        }
        grid[3][3] = '<';
        if (floor < 3) grid[21][29] = '>';
        string[] pool = realm.Id switch
        {
            "hearth" or "moss" => ["rat", "wolf", "spider", "troll"],
            "glass" => ["rat", "skeleton", "wisp", "shade"],
            "ember" => ["rat", "goblin", "sentinel", "drake"],
            "scale" => ["bandit", "skeleton", "sentinel", "drake"],
            "sun" => ["rat", "skeleton", "wisp", "shade"],
            "oath" => ["slime", "ghoul", "wisp", "shade"],
            "frost" => ["wolf", "bandit", "sentinel", "wyrm"],
            _ => ["rat", "wolf", "spider", "troll"]
        };
        var id = $"dungeon-{realm.Id}-{floor}";
        List<Entity> entities =
        [
            new($"{id}-up", "stairsUp", floor == 1 ? "Return to the surface" : "Ascend", 3, 3, realm.Id),
            new($"{id}-chest", "chest", "Ancient coffer", 16, 4, realm.Id),
            new($"{id}-foe-a", "monster", Lore.Creature(pool[floor - 1]).Name, 16, 12, pool[floor - 1]),
            new($"{id}-foe-b", "monster", Lore.Creature(pool[floor]).Name, 29, 12, pool[floor])
        ];
        if (floor < 3) entities.Add(new($"{id}-down", "stairsDown", "Descend deeper", 29, 21, realm.Id));
        else entities.Add(new($"{id}-boss", "boss", Lore.Creature(realm.Boss).Name, 29, 21, realm.Boss));
        return new(id, realm.Dungeon, "dungeon", realm.Biome, Rows(grid), entities, realm.Id, floor);
    }

    private static GameMap BuildSanctum()
    {
        var grid = Grid(25, 25, '#');
        Rect(grid, 9, 1, 7, 23, '_');
        Rect(grid, 2, 7, 21, 11, '_');
        for (var y = 8; y <= 16; y += 4)
            for (var x = 5; x <= 19; x += 14)
                grid[y][x] = '#';
        return new("sanctum", "The First Light", "sanctum", "astral", Rows(grid),
        [
            new("sanctum-exit", "exitSanctum", "Return to the Reach", 12, 22),
            new("sanctum-boss", "boss", "The Unmaker", 12, 10, "unmaker"),
            new("heart", "heart", "The Heart of Aetheria", 12, 3)
        ]);
    }
}
