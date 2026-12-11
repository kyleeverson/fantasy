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
            HashSet<Point> previousStairs = [];
            for (var floor = 1; floor <= 8; floor++)
            {
                var dungeon = BuildDungeon(realm, floor, previousStairs);
                Maps.Add(dungeon.Id, dungeon);
                previousStairs = dungeon.Entities.Where(e => e.Kind is "stairsUp" or "stairsDown")
                    .Select(e => new Point(e.X, e.Y)).ToHashSet();
            }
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

    private static GameMap BuildDungeon(Realm realm, int floor, HashSet<Point> previousStairs)
    {
        var grid = Grid(21, 15, '#');
        var random = new Random(1986 + Array.IndexOf(Lore.Realms, realm) * 97 + floor * 31);
        var cells = (from y in Enumerable.Range(0, 7).Select(n => n * 2 + 1)
                     from x in Enumerable.Range(0, 10).Select(n => n * 2 + 1)
                     select new Point(x, y)).ToList();
        var start = cells[random.Next(cells.Count)];
        var visited = new HashSet<Point> { start };
        var stack = new Stack<Point>();
        stack.Push(start);
        grid[start.Y][start.X] = '_';
        Point[] directions = [new(0, -2), new(2, 0), new(0, 2), new(-2, 0)];
        while (stack.TryPeek(out var current))
        {
            var options = directions.Select(d => new Point(current.X + d.X, current.Y + d.Y))
                .Where(p => p.X > 0 && p.X < 20 && p.Y > 0 && p.Y < 14 && !visited.Contains(p)).ToArray();
            if (options.Length == 0) { stack.Pop(); continue; }
            var next = options[random.Next(options.Length)];
            grid[(current.Y + next.Y) / 2][(current.X + next.X) / 2] = '_';
            grid[next.Y][next.X] = '_';
            visited.Add(next);
            stack.Push(next);
        }
        var candidates = cells.Where(p => !previousStairs.Contains(p)).ToArray();
        var up = candidates[random.Next(candidates.Length)];
        var previous = new Dictionary<Point, Point>();
        var distances = new Dictionary<Point, int> { [up] = 0 };
        var queue = new Queue<Point>();
        queue.Enqueue(up);
        Point[] steps = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];
        while (queue.TryDequeue(out var point))
            foreach (var step in steps)
            {
                var next = new Point(point.X + step.X, point.Y + step.Y);
                if (next.X < 0 || next.X >= 21 || next.Y < 0 || next.Y >= 15
                    || grid[next.Y][next.X] == '#' || distances.ContainsKey(next)) continue;
                previous[next] = point;
                distances[next] = distances[point] + 1;
                queue.Enqueue(next);
            }
        var end = candidates.Where(p => p != up).MaxBy(p => distances[p])!;
        var path = new List<Point>();
        for (var p = end; p != up; p = previous[p]) path.Add(p);
        path.Reverse();
        var passages = path.Where(p => p.X % 2 != p.Y % 2).ToArray();
        foreach (var passage in new[] { passages[passages.Length / 3], passages[passages.Length * 2 / 3] })
            grid[passage.Y][passage.X] = '%';
        grid[up.Y][up.X] = '<';
        if (floor < 8) grid[end.Y][end.X] = '>';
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
        var bossPoint = floor == 8 ? end : path.Where(p => p.X % 2 == 1 && p.Y % 2 == 1)
            .Skip(path.Count / 4).FirstOrDefault() ?? end;
        var occupied = new HashSet<Point> { up, end };
        if (floor is 4 or 8) occupied.Add(bossPoint);
        var available = cells.Where(p => !occupied.Contains(p)
                && Math.Abs(p.X - up.X) + Math.Abs(p.Y - up.Y) >= 4
                && Math.Abs(p.X - end.X) + Math.Abs(p.Y - end.Y) >= 4)
            .OrderBy(_ => random.Next()).ToArray();
        List<Entity> entities =
        [
            new($"{id}-up", "stairsUp", floor == 1 ? "Return to the surface" : "Ascend", up.X, up.Y, realm.Id),
            new($"{id}-chest", "chest", "Ancient coffer", available[0].X, available[0].Y, realm.Id),
            new($"{id}-foe-a", "monster", Lore.Creature(pool[(floor - 1) % pool.Length]).Name, available[1].X, available[1].Y, pool[(floor - 1) % pool.Length]),
            new($"{id}-foe-b", "monster", Lore.Creature(pool[floor % pool.Length]).Name, available[2].X, available[2].Y, pool[floor % pool.Length])
        ];
        if (floor < 8) entities.Add(new($"{id}-down", "stairsDown", "Descend deeper", end.X, end.Y, realm.Id));
        if (floor is 4 or 8) entities.Add(new($"{id}-boss", "boss", Lore.Creature(realm.Boss).Name, bossPoint.X, bossPoint.Y, realm.Boss));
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
