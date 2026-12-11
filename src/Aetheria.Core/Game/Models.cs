using System.Text.Json.Serialization;

namespace Aetheria.Game;

public sealed record Point(int X, int Y);
public sealed record Virtue(string Id, string Name, string Color, string Principle);
public sealed record Realm(string Id, string City, string Dungeon, string Virtue, int X, int Y,
    int DungeonX, int DungeonY, string Elder, string Trouble, string GoodChoice, string OtherChoice, string Boss, string Biome);
public sealed record Creature(string Id, string Name, string Family, int Tier, int Hp, int Attack,
    int Defense, int Xp, int Gold, string Weakness, string Ability, string Description, string Color);
public sealed record Spell(string Id, string Name, int Cost, int Level, string Element, string Description);
public sealed record Entity(string Id, string Kind, string Name, int X, int Y, string Ref = "");
public sealed record GameMap(string Id, string Name, string Kind, string Theme, string[] Tiles,
    List<Entity> Entities, string Realm = "", int Floor = 0)
{
    public int Width => Tiles[0].Length;
    public int Height => Tiles.Length;
    public bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && Tiles[y][x] is not ('~' or '^' or '#' or 'H');
}

public sealed class Hero
{
    public string Name { get; set; } = "The Wanderer";
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public int Hp { get; set; } = 48;
    public int MaxHp { get; set; } = 48;
    public int Mana { get; set; } = 24;
    public int MaxMana { get; set; } = 24;
    public int Gold { get; set; } = 65;
    public int Food { get; set; } = 40;
    public int Potions { get; set; } = 3;
    public int Ether { get; set; } = 2;
    public int Weapon { get; set; }
    public int Armor { get; set; }
    public bool Poisoned { get; set; }
    public Dictionary<string, int> Virtues { get; set; } = Lore.Virtues.ToDictionary(v => v.Id, _ => 15);
    public int Attack => 7 + Level * 2 + Weapon * 4;
    public int Defense => 1 + Level + Armor * 2;
}

public sealed class Battle
{
    public string CreatureId { get; set; } = "";
    public string EntityId { get; set; } = "";
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Round { get; set; }
    public int Ward { get; set; }
    public int Chilled { get; set; }
    public bool Boss { get; set; }
    public int Difficulty { get; set; } = 1;
    public bool GrantsSeal { get; set; }
}

public sealed class BestiaryEntry
{
    public int Defeated { get; set; }
    public int Lost { get; set; }
    public int Fled { get; set; }
}

public sealed record JournalEntry(string Title, string Text, int Day);
public sealed record Message(string Text, string Tone = "normal");
public sealed record Choice(string Id, string Text);
public sealed record Dialogue(string Title, string Speaker, string Text, List<Choice> Choices);
public sealed record GameAction(string Command, int Dx = 0, int Dy = 0, string Target = "", string Choice = "");

public sealed class GameState
{
    [JsonRequired]
    public int Version { get; set; } = 2;
    [JsonRequired]
    public Hero Hero { get; set; } = new();
    [JsonRequired]
    public string MapId { get; set; } = "world";
    [JsonRequired]
    public int X { get; set; } = 47;
    [JsonRequired]
    public int Y { get; set; } = 39;
    public int Turn { get; set; }
    public uint RandomState { get; set; } = 314159265;
    public Battle? Battle { get; set; }
    public Dictionary<string, BestiaryEntry> Bestiary { get; set; } = [];
    public Dialogue? Dialogue { get; set; }
    public HashSet<string> Flags { get; set; } = [];
    public Dictionary<string, HashSet<int>> Explored { get; set; } = [];
    public List<JournalEntry> Journal { get; set; } = [];
    public List<Message> Messages { get; set; } = [];
    public bool Won { get; set; }
    public int Day => Turn / 120 + 1;
}
