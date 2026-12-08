namespace Aetheria.Game;

public sealed class GameEngine(World world)
{
    public GameState NewGame(string? name = null)
    {
        var state = new GameState { X = 48, Y = 39 };
        if (!string.IsNullOrWhiteSpace(name))
            state.Hero.Name = new string(name.Trim().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'').Take(24).ToArray());
        if (state.Hero.Name.Length == 0) state.Hero.Name = "The Wanderer";
        state.Journal.Add(new("A light in the hollow", "The Veil is unraveling. Seek the eight city elders, recover each dungeon's seal, and attune to the virtues at the city shrines. Begin in Hearthmere, just north of you.", 1));
        Say(state, "You arrive at Hearthmere. A bell rings beyond the trees. Your journey begins.", "story");
        Reveal(state);
        return state;
    }

    public void Act(GameState s, GameAction action)
    {
        if (action.Command == "close") { s.Dialogue = null; return; }
        if (s.Dialogue is not null)
        {
            if (action.Command == "choose") Choose(s, action.Choice);
            return;
        }
        if (s.Battle is not null)
        {
            switch (action.Command)
            {
                case "attack": Attack(s); break;
                case "guard": EnemyTurn(s, true); break;
                case "flee": Flee(s); break;
                case "cast": Cast(s, action.Target); break;
                case "potion": Potion(s, action.Target); break;
                default: Say(s, "Face your foe: strike, cast, guard, use a potion, or retreat.", "warning"); break;
            }
            Reveal(s);
            return;
        }
        switch (action.Command)
        {
            case "move": Move(s, action.Dx, action.Dy); break;
            case "interact": Interact(s, action.Target); break;
            case "camp": Camp(s); break;
            case "cast": Cast(s, action.Target); break;
            case "potion": Potion(s, action.Target); break;
            default: Say(s, "That action is not available here.", "warning"); break;
        }
        Reveal(s);
    }

    public object View(GameState s)
    {
        var map = world.Maps[s.MapId];
        var explored = s.Explored.GetValueOrDefault(s.MapId) ?? [];
        var entities = map.Entities.Where(e => !s.Flags.Contains($"removed:{e.Id}")).ToArray();
        return new
        {
            hero = s.Hero, s.X, s.Y, s.Turn, s.Day, s.Won,
            map = new { map.Id, map.Name, map.Kind, map.Theme, map.Tiles, map.Width, map.Height, map.Floor, map.Realm,
                entities = entities.Where(e => explored.Contains(e.Y * map.Width + e.X)) },
            explored,
            nearby = entities.Where(e => Distance(s, e) <= 1),
            battle = s.Battle is null ? null : new { state = s.Battle, creature = Lore.Creature(s.Battle.CreatureId) },
            s.Dialogue, messages = s.Messages.TakeLast(35), s.Journal,
            virtues = Lore.Virtues,
            realms = Lore.Realms.Select(r => new
            {
                r.Id, r.City, r.Dungeon, r.Virtue, r.X, r.Y, r.DungeonX, r.DungeonY, r.Biome,
                seal = s.Flags.Contains($"seal:{r.Id}"), attuned = s.Flags.Contains($"attuned:{r.Id}"),
                quest = s.Flags.Contains($"quest:{r.Id}"), visited = s.Flags.Contains($"visited:city-{r.Id}")
            }),
            spells = Lore.Spells, bestiary = Lore.Creatures,
            objective = Objective(s),
            seals = Lore.Realms.Count(r => s.Flags.Contains($"seal:{r.Id}")),
            attuned = Lore.Realms.Count(r => s.Flags.Contains($"attuned:{r.Id}")),
            worldMap = world.Maps["world"].Tiles
        };
    }

    private static string Objective(GameState s)
    {
        if (s.Won) return "The Reach remembers your light. Your story is now part of its own.";
        if (Lore.Realms.All(r => s.Flags.Contains($"attuned:{r.Id}")))
            return "Enter the First Light at [47, 30]. Face the Unmaker and restore the Heart.";
        var ready = Lore.Realms.FirstOrDefault(r => s.Flags.Contains($"seal:{r.Id}") && !s.Flags.Contains($"attuned:{r.Id}"));
        if (ready is not null) return $"Visit the Shrine of {Lore.Virtues.First(v => v.Id == ready.Virtue).Name} in {ready.City}. Reach 60 virtue and attune your seal.";
        var current = Lore.Realms.FirstOrDefault(r => s.MapId.Contains(r.Id, StringComparison.Ordinal));
        if (current is not null && !s.Flags.Contains($"quest:{current.Id}")) return $"Speak with {current.Elder} in {current.City} to begin the path of {current.Virtue}.";
        if (current is not null) return $"Recover the {current.Virtue} seal on depth III of {current.Dungeon} [{current.DungeonX}, {current.DungeonY}].";
        return "Speak to the elders of the eight cities. A seal lies beneath each dungeon; a virtue lives in each choice.";
    }

    private void Move(GameState s, int dx, int dy)
    {
        if (dx is < -1 or > 1 || dy is < -1 or > 1 || Math.Abs(dx) + Math.Abs(dy) != 1)
        {
            Say(s, "Move one tile north, south, east, or west.", "warning");
            return;
        }
        var map = world.Maps[s.MapId];
        if (!map.Walkable(s.X + dx, s.Y + dy)) { Say(s, "The way is blocked.", "muted"); return; }
        s.X += dx; s.Y += dy;
        Tick(s);
        Reveal(s);
        var enemy = map.Entities.FirstOrDefault(e => e.Kind is "monster" or "boss" && Distance(s, e) <= 1 && !s.Flags.Contains($"removed:{e.Id}"));
        if (enemy is not null) { BeginBattle(s, enemy.Ref, enemy.Id, enemy.Kind == "boss"); return; }
        if (map.Kind == "world" && !s.Won && s.Turn > 8 && map.Tiles[s.Y][s.X] is '.' or 't' or ',' or '*' && Roll(s, 100) < 7)
        {
            string[] pool = s.Hero.Level switch
            {
                <= 2 => ["rat", "wolf", "slime"],
                <= 4 => ["wolf", "bandit", "spider", "skeleton"],
                <= 6 => ["ghoul", "sentinel", "wisp", "goblin"],
                _ => ["drake", "shade", "troll", "wyrm"]
            };
            BeginBattle(s, pool[Roll(s, pool.Length)]);
        }
        if (map.Kind == "city" && s.Y == 24) LeaveCity(s, map.Realm);
    }

    private static int Distance(GameState s, Entity entity) => Math.Abs(s.X - entity.X) + Math.Abs(s.Y - entity.Y);

    private void Interact(GameState s, string target)
    {
        var map = world.Maps[s.MapId];
        var nearby = map.Entities.Where(e => Distance(s, e) <= 1 && !s.Flags.Contains($"removed:{e.Id}")).OrderBy(e => Distance(s, e));
        var entity = string.IsNullOrEmpty(target) ? nearby.FirstOrDefault() : nearby.FirstOrDefault(e => e.Id == target);
        if (entity is null) { Say(s, "Step next to a person, entrance, shrine, or coffer, then interact.", "muted"); return; }
        switch (entity.Kind)
        {
            case "city":
                Enter(s, $"city-{entity.Ref}", 15, 22);
                Say(s, $"Welcome to {map.Entities.First(e => e.Id == entity.Id).Name}. Find the elder in the central square.", "story");
                break;
            case "dungeon":
                Enter(s, $"dungeon-{entity.Ref}-1", 3, 3);
                Say(s, "The surface falls silent behind you. Three depths stand between you and the seal.", "story");
                break;
            case "exit": LeaveCity(s, entity.Ref); break;
            case "exitSanctum": Enter(s, "world", 47, 31); break;
            case "stairsDown": Enter(s, $"dungeon-{map.Realm}-{map.Floor + 1}", 3, 3); break;
            case "stairsUp":
                if (map.Floor == 1)
                {
                    var realm = Lore.Realm(map.Realm);
                    Enter(s, "world", realm.DungeonX, realm.DungeonY);
                }
                else Enter(s, $"dungeon-{map.Realm}-{map.Floor - 1}", 29, 21);
                break;
            case "elder": Elder(s, Lore.Realm(entity.Ref)); break;
            case "shrine": Shrine(s, Lore.Realm(entity.Ref)); break;
            case "merchant":
                s.Dialogue = new("The road ahead", "Provisions & equipment", "Honest goods for uncertain times. Weapon and armor upgrades apply to every battle.",
                [
                    new("buy:food", "Trail rations +20 / 12 gold"),
                    new("buy:potion", "Healing draught +1 / 18 gold"),
                    new("buy:ether", "Aether vial +1 / 22 gold"),
                    new("buy:weapon", $"Temper weapon / {WeaponCost(s)} gold (rank {s.Hero.Weapon}/3)"),
                    new("buy:armor", $"Reinforce armor / {ArmorCost(s)} gold (rank {s.Hero.Armor}/3)")
                ]);
                break;
            case "inn":
                s.Dialogue = new("A moment of peace", "The Wayfarer's Rest", "A warm bed, clean bandages, and a quiet place to recover. A night's rest restores health and mana, and removes poison.",
                    [new("inn", "Stay the night / 10 gold")]);
                break;
            case "sage":
                s.Dialogue = new("On the nature of light", "Traveling scholar",
                    "Each elder presents a choice (+25 virtue for the deeper lesson; +10 for the easier path). Each guardian carries a seal (+20 virtue). At 60 virtue, meditate at the matching city shrine. Offerings can mend an incomplete path. Attune all eight seals, then seek the First Light north of Hearthmere. Roads are safe from wandering monsters. Fire stills regeneration; frost weakens attacks; radiance banishes the dead.", []);
                break;
            case "well":
                if (s.Flags.Add($"well:{entity.Ref}:{s.Day}"))
                { s.Hero.Mana = Math.Min(s.Hero.MaxMana, s.Hero.Mana + 8); Say(s, "Cool springwater restores 8 aether. You may drink here once each day.", "good"); }
                else Say(s, "The well's blessing will return tomorrow.", "muted");
                break;
            case "chest":
                s.Flags.Add($"removed:{entity.Id}");
                var gold = 22 + map.Floor * 10;
                s.Hero.Gold += gold; s.Hero.Potions++;
                Say(s, $"An ancient coffer yields {gold} gold and a healing draught.", "loot");
                Tick(s);
                break;
            case "monster": case "boss": BeginBattle(s, entity.Ref, entity.Id, entity.Kind == "boss"); break;
            case "sanctum":
                if (Lore.Realms.All(r => s.Flags.Contains($"attuned:{r.Id}")))
                { Enter(s, "sanctum", 12, 21); Say(s, "Eight lights become one. The First Light opens.", "story"); }
                else Say(s, "Eight empty hollows surround the gate. Attune all eight seals at the city shrines to enter.", "warning");
                break;
            case "heart":
                if (!s.Flags.Contains("removed:sanctum-boss")) { Say(s, "The Unmaker still binds the Heart. Face it first.", "warning"); break; }
                s.Won = true;
                s.Journal.Add(new("The dawn you made", "You restored the Heart of Aetheria. Not through strength alone, but through eight virtues lived. The roads are open; your journey may continue.", s.Day));
                s.Dialogue = new("The dawn you made", "The Heart of Aetheria", "The Veil lifts. Across the Reach, bells answer one another. You did not find the light by becoming perfect. You found it by choosing, again and again, to be kind, truthful, brave, fair, generous, faithful, steadfast, and willing to learn. Aetheria remembers.", []);
                Say(s, "The Heart is restored. You have completed the Eightfold Path.", "good");
                break;
        }
    }

    private void Enter(GameState s, string mapId, int x, int y)
    {
        s.MapId = mapId; s.X = x; s.Y = y;
        s.Flags.Add($"visited:{mapId}");
        Tick(s);
        Reveal(s);
    }

    private void LeaveCity(GameState s, string realmId)
    {
        var realm = Lore.Realm(realmId);
        Enter(s, "world", realm.X, realm.Y);
        Say(s, $"You leave {realm.City} behind. The Reach stretches before you.", "muted");
    }

    private static void Elder(GameState s, Realm realm)
    {
        if (s.Flags.Contains($"quest:{realm.Id}"))
        {
            s.Dialogue = new("The path continues", realm.Elder,
                $"Your choice has become part of {realm.City}'s story. The seal of {realm.Virtue} waits on the third depth of {realm.Dungeon}, at [{realm.DungeonX}, {realm.DungeonY}] on your atlas. Return it to our shrine; 60 virtue will awaken its light.", []);
            return;
        }
        s.Dialogue = new($"A lesson in {realm.Virtue}", realm.Elder, realm.Trouble,
            [new($"quest:{realm.Id}:good", $"{realm.GoodChoice} (+25 {realm.Virtue})"),
             new($"quest:{realm.Id}:other", $"{realm.OtherChoice} (+10 {realm.Virtue}, +20 gold)")]);
    }

    private static void Shrine(GameState s, Realm realm)
    {
        var virtue = Lore.Virtues.First(v => v.Id == realm.Virtue);
        var attuned = s.Flags.Contains($"attuned:{realm.Id}");
        List<Choice> choices = [];
        if (!attuned) choices.Add(new($"attune:{realm.Id}", "Meditate upon the seal"));
        if (s.Hero.Virtues[virtue.Id] < 100)
            choices.Add(new($"offer:{realm.Id}", $"Make an offering / 15 gold (+5 {virtue.Name})"));
        s.Dialogue = new($"Shrine of {virtue.Name}", "The Eightfold Path",
            $"{virtue.Principle} Your {virtue.Name}: {s.Hero.Virtues[virtue.Id]}/100. " +
            (attuned ? "This seal already shines with your light. Further service can deepen your mastery to 100." : $"Attunement requires its dungeon seal and 60 {virtue.Name}."),
            choices);
    }

    private void Choose(GameState s, string choice)
    {
        if (s.Dialogue is null || !s.Dialogue.Choices.Any(c => c.Id == choice)) return;
        s.Dialogue = null;
        var parts = choice.Split(':');
        switch (parts[0])
        {
            case "quest":
            {
                var realm = Lore.Realm(parts[1]);
                if (!s.Flags.Add($"quest:{realm.Id}")) return;
                var good = parts[2] == "good";
                AddVirtue(s, realm.Virtue, good ? 25 : 10);
                if (!good) s.Hero.Gold += 20;
                s.Hero.Xp += 15;
                s.Journal.Add(new($"{realm.City}: a choice made", (good ? realm.GoodChoice : realm.OtherChoice) + $" Seek the seal within {realm.Dungeon} [{realm.DungeonX}, {realm.DungeonY}].", s.Day));
                Say(s, $"{realm.Elder} thanks you. {realm.Virtue} grows by {(good ? 25 : 10)}. You gain 15 experience.", "good");
                LevelUp(s);
                Tick(s);
                break;
            }
            case "attune":
            {
                var realm = Lore.Realm(parts[1]);
                if (!s.Flags.Contains($"seal:{realm.Id}")) { Say(s, $"First recover the seal from {realm.Dungeon}.", "warning"); break; }
                if (s.Hero.Virtues[realm.Virtue] < 60) { Say(s, $"Your {realm.Virtue} must reach 60. Learn from the elder or make offerings.", "warning"); break; }
                if (!s.Flags.Add($"attuned:{realm.Id}")) break;
                AddVirtue(s, realm.Virtue, 20);
                s.Hero.Hp = s.Hero.MaxHp; s.Hero.Mana = s.Hero.MaxMana; s.Hero.Poisoned = false;
                s.Journal.Add(new($"The light of {realm.Virtue}", $"The {realm.City} shrine awakened. Another part of the Eightfold Path is complete.", s.Day));
                Say(s, $"The seal of {realm.Virtue} awakens. Health and aether are restored.", "good");
                break;
            }
            case "offer":
            {
                var realm = Lore.Realm(parts[1]);
                if (Spend(s, 15)) { AddVirtue(s, realm.Virtue, 5); Say(s, $"Your offering supports the people of {realm.City}. +5 {realm.Virtue}.", "good"); }
                break;
            }
            case "inn":
                if (Spend(s, 10))
                {
                    s.Hero.Hp = s.Hero.MaxHp; s.Hero.Mana = s.Hero.MaxMana; s.Hero.Poisoned = false; s.Turn += 20;
                    Say(s, "You wake rested. Health and aether restored; poison cured.", "good");
                }
                break;
            case "buy": Buy(s, parts[1]); break;
        }
    }

    private static int WeaponCost(GameState s) => 55 + s.Hero.Weapon * 50;
    private static int ArmorCost(GameState s) => 45 + s.Hero.Armor * 45;
    private static bool Spend(GameState s, int amount)
    {
        if (s.Hero.Gold < amount) { Say(s, "You do not have enough gold.", "warning"); return false; }
        s.Hero.Gold -= amount; return true;
    }

    private static void Buy(GameState s, string item)
    {
        switch (item)
        {
            case "food": if (Spend(s, 12)) { s.Hero.Food += 20; Say(s, "You pack 20 trail rations.", "loot"); } break;
            case "potion": if (Spend(s, 18)) { s.Hero.Potions++; Say(s, "A healing draught joins your pack.", "loot"); } break;
            case "ether": if (Spend(s, 22)) { s.Hero.Ether++; Say(s, "An aether vial joins your pack.", "loot"); } break;
            case "weapon":
                if (s.Hero.Weapon >= 3) { Say(s, "Your weapon is already masterworked.", "muted"); break; }
                if (Spend(s, WeaponCost(s))) { s.Hero.Weapon++; Say(s, "The smith tempers your blade. Attack +4.", "loot"); }
                break;
            case "armor":
                if (s.Hero.Armor >= 3) { Say(s, "Your armor is already masterworked.", "muted"); break; }
                if (Spend(s, ArmorCost(s))) { s.Hero.Armor++; Say(s, "The smith reinforces your armor. Defense +2.", "loot"); }
                break;
        }
    }

    private void Camp(GameState s)
    {
        if (world.Maps[s.MapId].Kind is "dungeon" or "sanctum") { Say(s, "It is not safe to camp beneath the earth. Use draughts or mending light.", "warning"); return; }
        if (s.Hero.Food < 3) { Say(s, "Camping requires 3 rations. Visit a town provisioner.", "warning"); return; }
        s.Hero.Food -= 3;
        s.Hero.Hp = Math.Min(s.Hero.MaxHp, s.Hero.Hp + s.Hero.MaxHp / 2);
        s.Hero.Mana = Math.Min(s.Hero.MaxMana, s.Hero.Mana + s.Hero.MaxMana / 2);
        s.Hero.Poisoned = false; s.Turn += 12;
        Say(s, "Beside a small fire, you gather your strength. Half your health and aether restored; poison cured.", "good");
    }

    private void BeginBattle(GameState s, string creatureId, string entityId = "", bool boss = false)
    {
        var creature = Lore.Creature(creatureId);
        s.Battle = new() { CreatureId = creatureId, EntityId = entityId, Hp = creature.Hp, MaxHp = creature.Hp, Boss = boss };
        Say(s, $"{creature.Name} {(boss ? "rises to challenge you" : "bars your way")}. Weakness: {creature.Weakness}.", "combat");
    }

    private void Attack(GameState s)
    {
        var b = s.Battle!;
        var foe = Lore.Creature(b.CreatureId);
        var critical = Roll(s, 100) < 12;
        var damage = Math.Max(2, s.Hero.Attack + Roll(s, 5) - foe.Defense);
        if (critical) damage *= 2;
        b.Hp -= damage;
        Say(s, $"{(critical ? "A perfect strike! " : "")}Your blade deals {damage} damage.", "combat");
        if (!Victory(s)) EnemyTurn(s);
    }

    private void Cast(GameState s, string spellId)
    {
        var spell = Lore.Spells.FirstOrDefault(p => p.Id == spellId);
        if (spell is null) { Say(s, "That spell is unknown.", "warning"); return; }
        if (s.Hero.Level < spell.Level) { Say(s, $"{spell.Name} unlocks at level {spell.Level}.", "warning"); return; }
        if (s.Hero.Mana < spell.Cost) { Say(s, "Not enough aether. Use a vial, rest, or cast the free Aether spark.", "warning"); return; }
        if (s.Battle is null && spell.Element is "fire" or "frost" or "radiant" or "aether" or "protection")
        { Say(s, "That spell requires an opponent.", "warning"); return; }
        if (s.Battle is not null && spell.Id == "recall") { Say(s, "Hearthward cannot be cast in battle. Retreat first.", "warning"); return; }
        s.Hero.Mana -= spell.Cost;
        switch (spell.Id)
        {
            case "mend":
                var amount = 20 + s.Hero.Level * 2;
                s.Hero.Hp = Math.Min(s.Hero.MaxHp, s.Hero.Hp + amount);
                Say(s, $"Mending light restores up to {amount} health.", "good");
                break;
            case "cleanse": s.Hero.Poisoned = false; s.Hero.Hp = Math.Min(s.Hero.MaxHp, s.Hero.Hp + 10); Say(s, "Purifying light removes poison and restores up to 10 health.", "good"); break;
            case "recall": Enter(s, "world", 48, 39); Say(s, "A silver thread leads you home to Hearthmere.", "story"); return;
            case "ward": s.Battle!.Ward = 3; Say(s, "Runes surround you. Damage halved for three enemy turns.", "good"); break;
            default:
                var battle = s.Battle!;
                var creature = Lore.Creature(battle.CreatureId);
                var power = spell.Id switch { "spark" => 5, "ember" => 13, "frost" => 17, "sunlance" => 25, _ => 0 };
                var damage = power + s.Hero.Level * 2 + Roll(s, 4);
                var weak = creature.Weakness == spell.Element;
                if (weak) damage = damage * 3 / 2;
                battle.Hp -= damage;
                if (spell.Id == "frost") battle.Chilled = 2;
                Say(s, $"{spell.Name} deals {damage} damage{(weak ? " - weakness exploited!" : ".")}", "combat");
                if (Victory(s)) return;
                break;
        }
        if (s.Battle is not null) EnemyTurn(s, burned: spell.Element == "fire");
        else Tick(s);
    }

    private void Potion(GameState s, string type)
    {
        if (type is not ("" or "health" or "ether"))
        {
            Say(s, "Choose a healing draught or an aether vial.", "warning");
            return;
        }
        if (type == "ether")
        {
            if (s.Hero.Ether == 0) { Say(s, "No aether vials remain.", "warning"); return; }
            s.Hero.Ether--; s.Hero.Mana = Math.Min(s.Hero.MaxMana, s.Hero.Mana + 22);
            Say(s, "An aether vial restores up to 22 aether.", "good");
        }
        else
        {
            if (s.Hero.Potions == 0) { Say(s, "No healing draughts remain.", "warning"); return; }
            s.Hero.Potions--; s.Hero.Hp = Math.Min(s.Hero.MaxHp, s.Hero.Hp + 35); s.Hero.Poisoned = false;
            Say(s, "A healing draught restores up to 35 health and cures poison.", "good");
        }
        if (s.Battle is not null) EnemyTurn(s);
        else Tick(s);
    }

    private void EnemyTurn(GameState s, bool guard = false, bool burned = false)
    {
        var b = s.Battle!;
        var foe = Lore.Creature(b.CreatureId);
        b.Round++; s.Turn++;
        var damage = Math.Max(2, foe.Attack + Roll(s, 5) - s.Hero.Defense);
        if (foe.Ability == "fury" && b.Round % 3 == 0) { damage += 5; Say(s, $"{foe.Name} unleashes a furious assault!", "warning"); }
        if (b.Chilled > 0) { damage = Math.Max(1, damage * 2 / 3); b.Chilled--; }
        if (guard || b.Ward > 0) damage = Math.Max(1, damage / 2);
        if (b.Ward > 0) b.Ward--;
        s.Hero.Hp -= damage;
        Say(s, $"{foe.Name} hits for {damage}{(guard ? " (guarded)" : "")}.", "danger");
        if (guard) { s.Hero.Mana = Math.Min(s.Hero.MaxMana, s.Hero.Mana + 3); Say(s, "You steady yourself and recover 3 aether.", "muted"); }
        if (foe.Ability == "poison" && Roll(s, 100) < 25) { s.Hero.Poisoned = true; Say(s, "Venom takes hold. Heal with a draught, Purify, or rest.", "warning"); }
        if (foe.Ability == "drain" && b.Round % 3 == 0) { s.Hero.Mana = Math.Max(0, s.Hero.Mana - 3); Say(s, "Your foe drains 3 aether.", "warning"); }
        if (foe.Ability == "regenerate" && !burned) { b.Hp = Math.Min(b.MaxHp, b.Hp + 4); Say(s, "Your foe regenerates 4 health. Fire can stop it.", "muted"); }
        if (s.Hero.Poisoned) { s.Hero.Hp -= 2; Say(s, "Poison deals 2 damage.", "danger"); }
        if (s.Hero.Hp <= 0) Defeat(s);
    }

    private bool Victory(GameState s)
    {
        var b = s.Battle!;
        if (b.Hp > 0) return false;
        var foe = Lore.Creature(b.CreatureId);
        s.Turn++;
        s.Hero.Xp += foe.Xp; s.Hero.Gold += foe.Gold;
        if (b.EntityId.Length > 0) s.Flags.Add($"removed:{b.EntityId}");
        Say(s, $"{foe.Name} falls. +{foe.Xp} experience, +{foe.Gold} gold.", "loot");
        if (b.Boss && world.Maps[s.MapId].Realm is { Length: > 0 } realmId && s.Flags.Add($"seal:{realmId}"))
        {
            var realm = Lore.Realm(realmId);
            AddVirtue(s, realm.Virtue, 20);
            s.Journal.Add(new($"The seal of {realm.Virtue}", $"You overcame {foe.Name} in {realm.Dungeon}. Return the seal to {realm.City}'s shrine.", s.Day));
            Say(s, $"You recover the seal of {realm.Virtue}. +20 {realm.Virtue}.", "good");
        }
        s.Battle = null;
        LevelUp(s);
        return true;
    }

    private void Flee(GameState s)
    {
        if (Roll(s, 100) < (s.Battle!.Boss ? 50 : 75))
        {
            s.Battle = null;
            var map = world.Maps[s.MapId];
            if (map.Kind == "dungeon") { s.X = 3; s.Y = 3; }
            else if (map.Kind == "sanctum") { s.X = 12; s.Y = 21; }
            Tick(s); Say(s, "You retreat to safety. The foe remains for another day.", "muted");
        }
        else { Say(s, "Your foe cuts off your retreat!", "warning"); EnemyTurn(s); }
    }

    private static void LevelUp(GameState s)
    {
        while (s.Hero.Xp >= s.Hero.Level * 35)
        {
            s.Hero.Xp -= s.Hero.Level * 35; s.Hero.Level++;
            s.Hero.MaxHp += 9; s.Hero.MaxMana += 5;
            s.Hero.Hp = s.Hero.MaxHp; s.Hero.Mana = s.Hero.MaxMana;
            Say(s, $"Level {s.Hero.Level}! Health and aether restored. Your strength grows.", "good");
        }
    }

    private void Defeat(GameState s)
    {
        var loss = Math.Min(s.Hero.Gold, 12);
        s.Hero.Gold -= loss;
        s.Hero.Hp = s.Hero.MaxHp; s.Hero.Mana = s.Hero.MaxMana / 2; s.Hero.Poisoned = false;
        s.Battle = null; s.Dialogue = null; s.MapId = "city-hearth"; s.X = 15; s.Y = 20;
        Say(s, $"Sister Elowen finds you and brings you to Hearthmere. You lose {loss} gold, but no seals or virtues. Rise again.", "story");
        Reveal(s);
    }

    private void Tick(GameState s)
    {
        s.Turn++;
        if (world.Maps[s.MapId].Kind != "world" || s.Turn % 12 != 0) return;
        if (s.Hero.Food > 0) s.Hero.Food--;
        else
        {
            s.Hero.Hp = Math.Max(1, s.Hero.Hp - 2);
            Say(s, "Your pack is empty. Hunger costs 2 health; a provisioner sells rations.", "warning");
        }
    }

    private void Reveal(GameState s)
    {
        var map = world.Maps[s.MapId];
        if (!s.Explored.TryGetValue(s.MapId, out var seen)) { seen = []; s.Explored[s.MapId] = seen; }
        var radius = map.Kind is "dungeon" or "sanctum" ? 6 : map.Kind == "city" ? 40 : 9;
        for (var y = Math.Max(0, s.Y - radius); y <= Math.Min(map.Height - 1, s.Y + radius); y++)
            for (var x = Math.Max(0, s.X - radius); x <= Math.Min(map.Width - 1, s.X + radius); x++)
                if ((x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y) <= radius * radius)
                    seen.Add(y * map.Width + x);
    }

    private static void AddVirtue(GameState s, string virtue, int amount) => s.Hero.Virtues[virtue] = Math.Clamp(s.Hero.Virtues[virtue] + amount, 0, 100);
    private static int Roll(GameState s, int max)
    {
        var n = s.RandomState;
        n ^= n << 13; n ^= n >> 17; n ^= n << 5;
        s.RandomState = n == 0 ? 314159265 : n;
        return (int)(s.RandomState % (uint)max);
    }

    private static void Say(GameState s, string text, string tone = "normal")
    {
        s.Messages.Add(new(text, tone));
        if (s.Messages.Count > 60) s.Messages.RemoveAt(0);
    }
}
