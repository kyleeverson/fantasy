using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Aetheria.Game;
using WpfPoint = System.Windows.Point;

namespace Aetheria;

public sealed class MapControl : FrameworkElement
{
    public World? World { get; set; }
    public GameState? State { get; set; }
    public bool IsAtlas { get; init; }
    public string AtlasMapId { get; set; } = "world";
    public string SelectedRealm { get; set; } = "";
    public event Action<int, int>? TileSelected;
    private int originX, originY;
    private double tileSize = 32;

    public MapControl()
    {
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        SizeChanged += (_, _) => InvalidateVisual();
        MouseLeftButtonDown += (_, e) =>
        {
            Focus();
            var p = e.GetPosition(this);
            if (IsAtlas) TileSelected?.Invoke((int)(p.X / ActualWidth * 96), (int)(p.Y / ActualHeight * 76));
            else TileSelected?.Invoke((int)(p.X / tileSize) + originX, (int)(p.Y / tileSize) + originY);
            e.Handled = true;
        };
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        Rect(dc, 0, 0, ActualWidth, ActualHeight, "#17271B");
        if (World is null || State is null || ActualWidth <= 0 || ActualHeight <= 0) return;
        if (IsAtlas)
        {
            if (AtlasMapId == "world") DrawAtlas(dc);
            else DrawDungeonAtlas(dc);
            return;
        }
        var s = State;
        var map = World.Maps[s.MapId];
        tileSize = Math.Clamp(Math.Min(ActualWidth / 27, ActualHeight / 19), 20, 36);
        if (map.Kind == "world") tileSize *= 2;
        var scale = tileSize / 32;
        var cols = (int)Math.Ceiling(ActualWidth / tileSize);
        var rows = (int)Math.Ceiling(ActualHeight / tileSize);
        originX = map.Width < cols ? -(cols - map.Width) / 2 : Math.Clamp(s.X - cols / 2, 0, map.Width - cols);
        originY = map.Height < rows ? -(rows - map.Height) / 2 : Math.Clamp(s.Y - rows / 2, 0, map.Height - rows);
        var seen = s.Explored.GetValueOrDefault(s.MapId) ?? [];
        var dungeon = map.Kind is "dungeon" or "sanctum";
        dc.PushTransform(new ScaleTransform(scale, scale));
        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < cols; x++)
            {
                var tx = x + originX; var ty = y + originY;
                if (tx < 0 || ty < 0 || tx >= map.Width || ty >= map.Height)
                { Rect(dc, x * 32, y * 32, 32, 32, "#101C15"); continue; }
                DrawTile(dc, tx, ty, x * 32, y * 32, map);
                var distance = Math.Sqrt(Math.Pow(tx - s.X, 2) + Math.Pow(ty - s.Y, 2));
                if (!seen.Contains(ty * map.Width + tx))
                    Rect(dc, x * 32, y * 32, 32, 32, dungeon ? "#F5101C18" : "#D914251C");
                else if (dungeon && distance > 6) Rect(dc, x * 32, y * 32, 32, 32, "#B3101C18");
                else if (map.Kind == "world" && distance > 4.5) Rect(dc, x * 32, y * 32, 32, 32, "#44172A18");
            }
        }
        var entities = map.Entities.Where(e => !s.Flags.Contains($"removed:{e.Id}")
            && seen.Contains(e.Y * map.Width + e.X)
            && (!dungeon || Math.Pow(e.X - s.X, 2) + Math.Pow(e.Y - s.Y, 2) <= 36)).ToArray();
        foreach (var e in entities) DrawEntity(dc, (e.X - originX) * 32, (e.Y - originY) * 32, e);
        var hx = (s.X - originX) * 32; var hy = (s.Y - originY) * 32;
        var selection = new Pen(Theme.Gold, 1);
        dc.DrawRectangle(null, selection, new Rect(hx + 1, hy + 1, 30, 30));
        DrawHero(dc, hx, hy - 3);
        foreach (var e in entities)
        {
            if (!(map.Kind == "world" && e.Kind is "city" or "dungeon" or "sanctum")
                && !(map.Kind == "city" && e.Kind is "elder" or "shrine" or "merchant" or "inn"
                    && Math.Abs(e.X - s.X) + Math.Abs(e.Y - s.Y) < 7)) continue;
            Label(dc, e.Kind switch { "merchant" => "Provisions", "inn" => "Inn", _ => e.Name },
                (e.X - originX) * 32 + 16, (e.Y - originY) * 32 - 18, 12);
        }
        dc.Pop();
    }

    private static double Noise(int x, int y, int seed = 0)
    {
        unchecked
        {
            var n = (uint)((x + 137) * 374761393 ^ (y + 71) * 668265263 ^ (seed + 1) * 1274126177);
            n = (n ^ (n >> 13)) * 1274126177;
            return (n ^ (n >> 16)) / (double)uint.MaxValue;
        }
    }

    private static void DrawTile(DrawingContext dc, int tx, int ty, int x, int y, GameMap map)
    {
        var tile = map.Tiles[ty][tx] == '%' ? '#' : map.Tiles[ty][tx];
        var n = Noise(tx, ty);
        var dungeon = map.Kind is "dungeon" or "sanctum";
        var snow = map.Kind == "world" ? tx < 27 && ty > 45 : map.Theme == "snow";
        var grass = snow ? "#91A18D" : n < .3 ? "#465A36" : n < .65 ? "#4B603B" : "#50623C";
        var stone = map.Theme switch { "coast" => "#555D59", "highland" => "#615548", "meadow" => "#646044", "marsh" => "#43564C", "snow" => "#535E62", "astral" => "#4A4E52", _ => "#515344" };
        var color = tile switch
        {
            '~' => "#2C4B48", '_' => dungeon ? stone : "#7B7C5C",
            '#' => dungeon ? "#303D34" : "#626A52",
            'H' => map.Theme switch { "coast" => "#627778", "highland" => "#8B7157", "meadow" => "#938254", "marsh" => "#647C6B", "snow" => "#74898A", _ => "#656E4C" },
            ':' => "#A09C70", ';' => "#6E7863", '*' => "#97A797", _ => grass
        };
        Rect(dc, x, y, 32, 32, color);
        if (tile == '~')
        {
            for (var i = 0; i < 3; i++)
                Rect(dc, x + (int)(Noise(tx, ty, i + 10) * 23), y + 5 + (int)(Noise(tx, ty, i + 20) * 23), 6 + i, 1, i % 2 == 0 ? "#49675A" : "#34594E");
            return;
        }
        for (var i = 0; i < 5; i++)
            Rect(dc, x + (int)(Noise(tx, ty, i + 30) * 29), y + (int)(Noise(tx, ty, i + 40) * 29), 2, 1, snow ? "#B4BFA6" : dungeon ? "#5C604C" : "#71804A");
        switch (tile)
        {
            case 't':
                Tree(dc, x + 2, y - 3, snow);
                if (n > .65) Tree(dc, x + 15, y + 8, snow);
                break;
            case '^':
                Polygon(dc, "#303E35", (x - 2, y + 31), (x + 13, y + 1), (x + 19, y + 3), (x + 34, y + 31));
                Polygon(dc, "#66745C", (x + 13, y + 3), (x + 31, y + 30), (x + 15, y + 25));
                Polygon(dc, "#B2B6A0", (x + 13, y + 3), (x + 9, y + 12), (x + 14, y + 10), (x + 19, y + 13));
                break;
            case '+':
                Rect(dc, x, y, 32, 32, "#2C4B48"); Rect(dc, x + 3, y, 26, 32, "#938867");
                for (var j = 2; j < 32; j += 5) Rect(dc, x + 4, y + j, 24, 1, "#605E43");
                Rect(dc, x + 1, y, 3, 32, "#514F37"); Rect(dc, x + 28, y, 3, 32, "#514F37");
                break;
            case '=':
                if (map.Kind == "world")
                {
                    Rect(dc, x + 7, y + 7, 18, 18, "#999366");
                    bool Road(int xx, int yy) => xx >= 0 && yy >= 0 && xx < map.Width && yy < map.Height && map.Tiles[yy][xx] is '=' or '+';
                    if (Road(tx - 1, ty)) Rect(dc, x, y + 7, 16, 18, "#999366");
                    if (Road(tx + 1, ty)) Rect(dc, x + 16, y + 7, 16, 18, "#999366");
                    if (Road(tx, ty - 1)) Rect(dc, x + 7, y, 18, 16, "#999366");
                    if (Road(tx, ty + 1)) Rect(dc, x + 7, y + 16, 18, 16, "#999366");
                }
                else
                {
                    Rect(dc, x, y, 32, 32, "#9B9771");
                    for (var j = 0; j < 32; j += 8)
                    { Rect(dc, x, y + j, 32, 1, "#888661"); Rect(dc, x + (j % 16 == 0 ? 15 : 5), y + j, 1, 8, "#898861"); }
                }
                break;
            case '#':
                Rect(dc, x, y, 32, 3, dungeon ? "#58604B" : "#8C9070");
                for (var j = 4; j < 32; j += 10)
                { Rect(dc, x, y + j, 32, 1, "#26372B"); Rect(dc, x + (j % 20 == 0 ? 9 : 22), y + j, 1, 10, "#26372B"); }
                break;
            case 'H':
                for (var j = 2; j < 32; j += 7)
                { Rect(dc, x, y + j, 32, 2, "#424E36"); Rect(dc, x + (j % 14 == 0 ? 10 : 22), y + j, 2, 7, "#525E40"); Rect(dc, x + 2, y + j + 2, 9, 1, "#A09B6A"); }
                break;
            case '_':
                Rect(dc, x, y + 31, 32, 1, "#3E4638"); Rect(dc, x + 31, y, 1, 32, "#404739"); Rect(dc, x + 3, y + 4, 7, 1, "#72735B");
                break;
            case ',': case 'f':
                for (var i = 0; i < 5; i++)
                {
                    var xx = x + 3 + (int)(Noise(tx, ty, i + 90) * 25); var yy = y + 3 + (int)(Noise(tx, ty, i + 100) * 25);
                    Rect(dc, xx, yy, 1, 5, "#8E9B60");
                    Rect(dc, xx - 1, yy - 1, 3, 2, tile == ',' ? "#83935A" : i % 2 == 0 ? "#B8B087" : "#B8A2A3");
                }
                break;
            case ';':
                Rect(dc, x + 2, y + 2, 28, 28, "#767F6B"); Rect(dc, x + 14, y + 6, 3, 20, "#A1A48A"); Rect(dc, x + 6, y + 14, 20, 3, "#A1A48A");
                break;
            case '<': case '>':
                Rect(dc, x + 4, y + 5, 24, 24, "#252E29");
                for (var i = 0; i < 5; i++) Rect(dc, x + 6, y + 7 + i * 4, 20 - i * 2, 3, tile == '<' ? "#939079" : "#6D7360");
                break;
        }
    }

    private static void Tree(DrawingContext dc, double x, double y, bool snow)
    {
        Rect(dc, x + 10, y + 23, 4, 9, "#514D33");
        Polygon(dc, "#2C492E", (x + 2, y + 22), (x + 7, y + 11), (x + 13, y), (x + 19, y + 11), (x + 24, y + 21), (x + 16, y + 26), (x + 7, y + 25));
        Polygon(dc, snow ? "#8FA087" : "#5D7643", (x + 4, y + 18), (x + 10, y + 7), (x + 13, y + 2), (x + 18, y + 13), (x + 20, y + 18), (x + 13, y + 22));
        Rect(dc, x + 10, y + 9, 3, 3, snow ? "#B2BCA0" : "#71834B");
    }

    private static void DrawHero(DrawingContext dc, double x, double y)
    {
        Rect(dc, x + 5, y + 27, 22, 4, "#701C2A23");
        Rect(dc, x + 10, y + 26, 5, 4, "#453F32"); Rect(dc, x + 19, y + 26, 4, 4, "#453F32");
        Polygon(dc, "#355866", (x + 11, y + 11), (x + 22, y + 11), (x + 26, y + 28), (x + 7, y + 28));
        Polygon(dc, "#5C8990", (x + 12, y + 13), (x + 20, y + 12), (x + 23, y + 27), (x + 11, y + 28));
        Rect(dc, x + 12, y + 11, 9, 5, "#D0B38B");
        Polygon(dc, "#86A99C", (x + 10, y + 11), (x + 11, y + 6), (x + 15, y + 3), (x + 21, y + 4), (x + 25, y + 10), (x + 23, y + 14), (x + 21, y + 10), (x + 12, y + 10));
        Rect(dc, x + 14, y + 4, 6, 3, "#ABC0A4"); Rect(dc, x + 14, y + 9, 8, 2, "#2B4240");
        Rect(dc, x + 12, y + 17, 10, 2, "#B9A36B"); Rect(dc, x + 16, y + 17, 3, 3, "#DED09A");
        Rect(dc, x + 27, y + 13, 2, 13, "#C0C6B3"); Rect(dc, x + 25, y + 24, 6, 2, "#BB9E61");
    }

    private static void DrawEntity(DrawingContext dc, double x, double y, Entity e)
    {
        switch (e.Kind)
        {
            case "city":
                Rect(dc, x + 5, y + 11, 23, 18, "#9D9C7C"); Rect(dc, x + 8, y + 13, 17, 14, "#B7B08C");
                Rect(dc, x + 2, y + 6, 7, 23, "#8D9474"); Rect(dc, x + 24, y + 6, 7, 23, "#8D9474");
                Polygon(dc, "#465E51", (x, y + 8), (x + 5, y), (x + 11, y + 8));
                Polygon(dc, "#465E51", (x + 22, y + 8), (x + 27, y), (x + 33, y + 8));
                Rect(dc, x + 13, y + 20, 7, 10, "#384B36"); Rect(dc, x + 15, y + 12, 3, 3, "#D0B978");
                Rect(dc, x + 28, y - 4, 1, 6, "#A6A581"); Rect(dc, x + 29, y - 4, 5, 3, "#C5AA6D");
                break;
            case "dungeon":
                Polygon(dc, "#76806A", (x - 3, y + 29), (x + 4, y + 10), (x + 15, y + 2), (x + 26, y + 9), (x + 35, y + 29));
                Rect(dc, x + 9, y + 15, 15, 15, "#25372B"); Rect(dc, x + 12, y + 11, 9, 17, "#25372B");
                Rect(dc, x + 7, y + 24, 2, 5, "#C4A269"); Rect(dc, x + 25, y + 24, 2, 5, "#C4A269");
                break;
            case "sanctum": case "heart":
                Polygon(dc, "#D6CA8C", (x + 16, y - 3), (x + 20, y + 10), (x + 30, y + 16), (x + 20, y + 21), (x + 16, y + 34), (x + 11, y + 21), (x + 1, y + 16), (x + 11, y + 10));
                Polygon(dc, "#F1E4AB", (x + 16, y + 5), (x + 20, y + 16), (x + 16, y + 26), (x + 12, y + 16));
                break;
            case "chest":
                Rect(dc, x + 5, y + 15, 23, 13, "#6A5034"); Rect(dc, x + 5, y + 12, 23, 8, "#A39058");
                Rect(dc, x + 5, y + 19, 23, 2, "#D0B56D"); Rect(dc, x + 15, y + 17, 4, 6, "#D3BF7B"); break;
            case "shrine":
                Rect(dc, x + 3, y + 26, 27, 4, "#A9AD8B"); Rect(dc, x + 6, y + 22, 21, 4, "#8E9B7C"); Rect(dc, x + 10, y + 8, 13, 14, "#BDC0A1");
                Rect(dc, x + 8, y + 5, 17, 4, "#D0CCAB"); Polygon(dc, "#E5D39A", (x + 16, y - 2), (x + 20, y + 3), (x + 16, y + 8), (x + 12, y + 3)); break;
            case "well":
                Rect(dc, x + 6, y + 18, 21, 13, "#A7A184"); Rect(dc, x + 9, y + 19, 15, 5, "#355950");
                Rect(dc, x + 7, y + 8, 2, 15, "#675D3F"); Rect(dc, x + 25, y + 8, 2, 15, "#675D3F");
                Polygon(dc, "#64744E", (x + 3, y + 10), (x + 16, y + 1), (x + 31, y + 10)); break;
            case "monster": case "boss": DrawCreature(dc, x, y, Lore.Creature(e.Ref)); break;
            case "elder": case "merchant": case "inn": case "sage":
                var robe = e.Kind switch { "elder" => "#B0AA83", "merchant" => "#AD895C", "inn" => "#AC7F70", _ => "#8D9BA4" };
                Rect(dc, x + 11, y + 13, 11, 14, robe); Rect(dc, x + 9, y + 19, 15, 9, robe); Rect(dc, x + 12, y + 6, 9, 9, "#C7AF84");
                Rect(dc, x + 11, y + 4, 12, 5, e.Kind == "elder" ? "#D1C9A2" : "#5F6E4A"); Rect(dc, x + 18, y + 9, 2, 2, "#46503A");
                Rect(dc, x + 11, y + 28, 4, 3, "#444A33"); Rect(dc, x + 20, y + 28, 4, 3, "#444A33");
                if (e.Kind == "elder") { Rect(dc, x + 27, y + 13, 2, 18, "#A79869"); Rect(dc, x + 26, y + 10, 4, 4, "#D0C28C"); }
                break;
            case "exit": case "exitSanctum":
                Polygon(dc, "#99C4B684", (x + 12, y + 9), (x + 20, y + 9), (x + 20, y + 19), (x + 26, y + 19), (x + 16, y + 29), (x + 6, y + 19), (x + 12, y + 19)); break;
        }
    }

    private static void DrawCreature(DrawingContext dc, double x, double y, Creature creature)
    {
        var color = creature.Color;
        Rect(dc, x + 4, y + 27, 24, 3, "#70111A17");
        if (creature.Family is "Beast" or "Dragonkin" or "Giant")
        {
            Polygon(dc, color, (x + 3, y + 23), (x + 5, y + 12), (x + 15, y + 10), (x + 23, y + 12), (x + 28, y + 18), (x + 28, y + 25), (x + 9, y + 27));
            Rect(dc, x + 5, y + 24, 5, 6, "#6C7158"); Rect(dc, x + 22, y + 24, 4, 6, "#6C7158");
            Polygon(dc, color, (x + 3, y + 15), (x + 3, y + 5), (x + 9, y + 10), (x + 14, y + 6), (x + 14, y + 15));
            Rect(dc, x + 2, y + 14, 12, 9, color); Rect(dc, x + 4, y + 15, 3, 2, "#F1D899"); Rect(dc, x + 2, y + 21, 3, 2, "#343B2F");
            if (creature.Family == "Dragonkin") Polygon(dc, color, (x + 16, y + 15), (x + 23, y + 2), (x + 28, y + 18));
        }
        else if (creature.Family == "Ooze")
        {
            Polygon(dc, color, (x + 2, y + 27), (x + 4, y + 17), (x + 9, y + 12), (x + 22, y + 11), (x + 28, y + 19), (x + 30, y + 27));
            Rect(dc, x + 8, y + 15, 5, 2, "#C4D48E"); Rect(dc, x + 9, y + 21, 3, 3, "#273B29"); Rect(dc, x + 20, y + 21, 3, 3, "#273B29");
        }
        else
        {
            Polygon(dc, "#756786", (x + 8, y + 14), (x + 24, y + 14), (x + 28, y + 29), (x + 20, y + 26), (x + 16, y + 30), (x + 11, y + 26), (x + 4, y + 29));
            Rect(dc, x + 8, y + 6, 16, 15, color); Rect(dc, x + 5, y + 15, 5, 9, color); Rect(dc, x + 23, y + 15, 4, 9, color);
            Rect(dc, x + 11, y + 11, 4, 3, "#303A32"); Rect(dc, x + 19, y + 11, 3, 3, "#303A32"); Rect(dc, x + 14, y + 18, 6, 2, "#4C4A3E");
            if (creature.Family is "Guardian" or "Veilborn")
            {
                Polygon(dc, color, (x + 8, y + 10), (x + 3, y + 2), (x + 11, y + 5));
                Polygon(dc, color, (x + 23, y + 10), (x + 29, y + 2), (x + 21, y + 5)); Rect(dc, x + 10, y + 22, 12, 2, "#BEA469");
            }
        }
    }

    private void DrawAtlas(DrawingContext dc)
    {
        if (World is null || State is null) return;
        var sx = ActualWidth / 96; var sy = ActualHeight / 76;
        var map = World.Maps["world"];
        var seen = State.Explored.GetValueOrDefault(map.Id) ?? [];
        bool Seen(int x, int y) => seen.Contains(y * map.Width + x);
        for (var y = 0; y < 76; y++)
            for (var x = 0; x < 96; x++)
            {
                if (!Seen(x, y)) continue;
                var color = map.Tiles[y][x] switch { '~' => "#294742", '^' => "#7C8769", 't' => "#354F36", ':' => "#9B9B6A", '=' or '+' => "#A39C6C", '*' => "#91A48A", _ => "#536C44" };
                Rect(dc, x * sx, y * sy, sx + .3, sy + .3, color);
            }
        foreach (var r in Lore.Realms)
        {
            var selected = SelectedRealm == r.Id;
            if (Seen(r.X, r.Y))
            {
                Rect(dc, r.X * sx - 4, r.Y * sy - 4, 9, 9, "#263B29");
                Rect(dc, r.X * sx - 2, r.Y * sy - 2, 5, 5, State.Flags.Contains($"attuned:{r.Id}") ? "#EDDEA4" : "#C6C6A0");
                Label(dc, r.City, r.X * sx, r.Y * sy - 22, selected ? 15 : 13);
            }
            if (Seen(r.DungeonX, r.DungeonY))
            {
                Polygon(dc, State.Flags.Contains($"seal:{r.Id}") ? "#E1C282" : "#A0AE8C", (r.DungeonX * sx, r.DungeonY * sy - 4), (r.DungeonX * sx + 4, r.DungeonY * sy), (r.DungeonX * sx, r.DungeonY * sy + 4), (r.DungeonX * sx - 4, r.DungeonY * sy));
                if (selected) Label(dc, r.Dungeon, r.DungeonX * sx, r.DungeonY * sy + 10, 12);
            }
        }
        if (Seen(47, 30))
        {
            Label(dc, "THE FIRST LIGHT", 47 * sx, 30 * sy - 18, 11);
            Rect(dc, 47 * sx - 3, 30 * sy - 3, 7, 7, "#E1D7A3");
        }
        var px = State.X; var py = State.Y;
        var realm = Lore.Realms.FirstOrDefault(r => r.Id == World.Maps[State.MapId].Realm);
        if (realm is not null)
        { px = State.MapId.StartsWith("city-", StringComparison.Ordinal) ? realm.X : realm.DungeonX; py = State.MapId.StartsWith("city-", StringComparison.Ordinal) ? realm.Y : realm.DungeonY; }
        if (State.MapId == "sanctum") { px = 47; py = 30; }
        dc.DrawEllipse(null, new Pen(Theme.Color("#F0DFA0"), 2), new WpfPoint(px * sx, py * sy), 8, 8);
        Rect(dc, px * sx - 2, py * sy - 2, 5, 5, "#FFECB3");
    }

    private void DrawDungeonAtlas(DrawingContext dc)
    {
        if (World is null || State is null || !World.Maps.TryGetValue(AtlasMapId, out var map) || map.Kind != "dungeon") return;
        var seen = State.Explored.GetValueOrDefault(map.Id) ?? [];
        dc.PushTransform(new ScaleTransform(ActualWidth / map.Width / 32, ActualHeight / map.Height / 32));
        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                if (!seen.Contains(y * map.Width + x)) continue;
                DrawTile(dc, x, y, x * 32, y * 32, map);
                var tile = map.Tiles[y][x];
                if (tile == '<')
                    Polygon(dc, "#E5CC83", (x * 32 + 16, y * 32 + 3), (x * 32 + 8, y * 32 + 13),
                        (x * 32 + 13, y * 32 + 13), (x * 32 + 13, y * 32 + 23), (x * 32 + 19, y * 32 + 23),
                        (x * 32 + 19, y * 32 + 13), (x * 32 + 24, y * 32 + 13));
                else if (tile == '>')
                    Polygon(dc, "#91C6BC", (x * 32 + 16, y * 32 + 29), (x * 32 + 8, y * 32 + 19),
                        (x * 32 + 13, y * 32 + 19), (x * 32 + 13, y * 32 + 9), (x * 32 + 19, y * 32 + 9),
                        (x * 32 + 19, y * 32 + 19), (x * 32 + 24, y * 32 + 19));
            }
        if (State.MapId == map.Id)
            dc.DrawRectangle(null, new Pen(Theme.Gold, 2), new Rect(State.X * 32 + 1, State.Y * 32 + 1, 30, 30));
        dc.Pop();
    }

    public static ImageSource CreatureArt(Creature creature) => Drawing(dc => DrawCreature(dc, 0, 0, creature));
    public static ImageSource Portrait() => Drawing(dc =>
    {
        Rect(dc, 0, 0, 64, 72, "#253B31");
        Polygon(dc, "#3B626B", (0, 72), (5, 48), (17, 34), (45, 34), (59, 51), (64, 72));
        Polygon(dc, "#597F7F", (16, 40), (12, 23), (18, 10), (30, 4), (44, 10), (53, 25), (47, 43));
        Polygon(dc, "#9AA994", (17, 31), (20, 17), (29, 11), (39, 13), (46, 27), (44, 43), (33, 51), (23, 44));
        Polygon(dc, "#C8AC83", (20, 29), (25, 23), (38, 24), (43, 31), (42, 44), (33, 51), (24, 43));
        Rect(dc, 22, 30, 20, 4, "#344E49"); Rect(dc, 37, 35, 3, 2, "#3C4940");
        Polygon(dc, "#668E8B", (15, 42), (30, 51), (45, 42), (48, 54), (34, 62), (17, 54));
        Rect(dc, 16, 54, 31, 3, "#C3AB70"); Rect(dc, 29, 53, 7, 6, "#D5C28A");
    });
    public static ImageSource Mark() => Drawing(dc =>
    {
        Polygon(dc, "#CAB67E", (20, 0), (36, 10), (36, 34), (20, 46), (4, 34), (4, 10));
        Polygon(dc, "#19271B", (20, 3), (33, 12), (33, 32), (20, 42), (7, 32), (7, 12));
        Polygon(dc, "#CAB67E", (20, 8), (24, 18), (32, 23), (24, 28), (20, 39), (16, 28), (8, 23), (16, 18));
    });
    private static ImageSource Drawing(Action<DrawingContext> draw)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open()) draw(dc);
        group.Freeze();
        var image = new DrawingImage(group); image.Freeze(); return image;
    }
    private static void Rect(DrawingContext dc, double x, double y, double w, double h, string color) =>
        dc.DrawRectangle(Theme.Color(color), null, new Rect(x, y, w, h));
    private static void Polygon(DrawingContext dc, string color, params (double X, double Y)[] points)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(new WpfPoint(points[0].X, points[0].Y), true, true);
            for (var i = 1; i < points.Length; i++) g.LineTo(new WpfPoint(points[i].X, points[i].Y), true, false);
        }
        geometry.Freeze(); dc.DrawGeometry(Theme.Color(color), null, geometry);
    }
    private void Label(DrawingContext dc, string label, double x, double y, double size)
    {
        var text = new FormattedText(label, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(Theme.Serif, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size,
            Theme.Color("#E0D6AC"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
        Rect(dc, x - text.Width / 2 - 6, y - 2, text.Width + 12, text.Height + 4, "#E818291C");
        dc.DrawText(text, new WpfPoint(x - text.Width / 2, y));
    }
}
