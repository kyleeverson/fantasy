# Aetheria: The Eightfold Path

An original, single-player fantasy RPG inspired by the exploration and moral growth of classic tile-based adventures. Built with **.NET 10 / ASP.NET Core**, a server-authoritative C# game engine, and a dependency-free HTML Canvas interface. No external assets, API keys, database, or JavaScript build tooling required.

## Play

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then:

```sh
dotnet run --project src/Aetheria --no-launch-profile --urls http://localhost:5180
```

Open **http://localhost:5180**. If your SDK is installed in `~/.dotnet` but is not on `PATH`, use `~/.dotnet/dotnet` instead of `dotnet`. The game is a browser-based RPG, not a console application.

On macOS or Linux, `./play.sh` also starts the game and finds an SDK installed in `~/.dotnet` automatically. Set `AETHERIA_URL` to use a different local port.

### Controls

| Action | Key |
|---|---|
| Move one tile | WASD / arrow keys |
| Enter, talk, loot, use stairs | E, while on or next to the object |
| Strike in combat | Space / E |
| Guard and recover 3 aether | G |
| Retreat | F |
| Spellbook | C |
| Camp (above ground, costs 3 rations) | R |
| Healing draught / aether vial | 1 / 2 |
| Atlas / chronicle / bestiary | M / J / B |
| Help / close panel | ? / Escape |

Buttons, tile clicks, and on-screen directional controls support mouse and touch. Sound is opt-in. The game is turn-based: nothing attacks while you read or choose a spell.

## The adventure

The Veil is unraveling across the Verdant Reach. A wanderer must recover eight seals and awaken their matching virtues before facing the Unmaker at the First Light.

The complete campaign has a **96 x 76 overworld, eight fully mapped cities, 24 dungeon floors, a final sanctuary, 23 creature types, eight spells, shops, inns, wells, loot, equipment upgrades, leveling, poison, elemental weaknesses, and a playable ending**. The map art, setting, characters, and writing are original.

| City | Virtue | Three-depth dungeon | Guardian |
|---|---|---|---|
| Hearthmere | Mercy | The Hollow Root | The Rootwarden |
| Glasshaven | Candor | The Whispering Vault | The Untrue Echo |
| Emberwatch | Valor | Cinderdeep | The Cinder Lord |
| Scalebridge | Justice | The Iron Tribunal | The Iron Judge |
| Sunmeadow | Generosity | The Gilded Sepulcher | The Gilded Wraith |
| Oathfen | Honor | The Drowned Keep | The Drowned King |
| Frostveil | Resolve | The Stillwater Abyss | The Still Wyrm |
| Mossrest | Humility | The Forgotten Below | The Forgotten Sage |

### Growing into a hero

Each virtue starts at 15. An elder's deeper lesson gives +25; the alternative gives +10 and 20 gold. Recovering a matching dungeon seal grants +20. At **60 virtue**, take the seal to its city's shrine and meditate. Attunement gives another +20 and fully restores health and aether. Shrine offerings cost 15 gold for +5 virtue, so a different early choice never permanently blocks the campaign. Further offerings after awakening can reach optional **mastery at 100**, but mastery is not required to finish. Lessons, guardians, chests, and attunements are one-time rewards.

Awaken all eight virtues to enter the **First Light at [47, 30]**. Defeat the Unmaker, then interact with the Heart. You may continue exploring afterward.

**First steps:** press E to enter nearby Hearthmere. Speak to Sister Elowen in the central square. Stock up at the western provisioner, then seek the Hollow Root at [56, 44]. Fire is useful against its guardian. Roads prevent random encounters; dungeon monsters are fixed encounters. There is no fast travel except the level-3 Hearthward spell, which returns you home outside combat.

### Combat and survival

- Striking, guarding, casting, and using a consumable each give your opponent a turn. Invalid or unavailable actions consume no resources.
- Matching an elemental weakness adds 50% spell damage. Fire suppresses regeneration for that round; frost weakens two enemy attacks; Runic ward halves damage for three enemy turns.
- Guard halves damage and recovers 3 aether. Aether spark is a free offensive spell, so running out of mana never prevents fighting.
- Poison deals 2 damage per enemy turn. A draught, Purify, camping, inn rest, or shrine attunement cures it.
- Inns restore all health and aether for 10 gold. Camping restores half the maximum of each for 3 rations. Wells restore 8 aether once per game day.
- Defeat returns you to Hearthmere, costs at most 12 gold, and preserves virtues, seals, and upgrades. Hunger cannot reduce health below 1.

## Saving

Every action is atomically saved to `src/Aetheria/App_Data/saves/<journey-id>.json`. A private, HTTP-only browser cookie selects your journey. Use the same browser and hostname to resume after restarting the server. Separate browsers receive separate adventures. Clearing the cookie loses the association, not the save file. Back up `App_Data/saves` to preserve adventures; it is excluded from version control.

The settings panel can **replace this browser's journey** and set a new character name after explicit confirmation. Corrupt saves are reported and preserved rather than silently discarded.

This is a local, single-server game. Keep it bound to localhost. Internet hosting, account authentication, distributed storage, and multiplayer are outside its scope.

## Project layout

```text
src/Aetheria/
  Game/Models.cs       Character, combat, dialogue, and save data
  Game/Lore.cs         Original realms, virtues, monsters, and spells
  Game/World.cs        Deterministic map construction
  Game/GameEngine.cs   Movement, encounters, progression, and all rules
  Game/GameStore.cs    Per-journey locking and atomic JSON persistence
  Program.cs          HTTP endpoints and static-file hosting
  wwwroot/            Responsive UI, original pixel art, and canvas renderer
tests/Aetheria.Checks/ Dependency-free executable regression checks
```

## Verify

```sh
dotnet build Aetheria.slnx
dotnet run --project tests/Aetheria.Checks
```

Checks cover distinct map layouts and every point of interest, movement and dialogue validation, virtue and seal gates, alternate-path recovery, combat, elemental effects, regeneration, consumables, shops, loot, rest, defeat, final-sanctuary gates, concurrent saves, save reloads, isolated journeys, corrupt-save preservation, and a complete campaign using only legal game actions from a fresh character to the ending.
