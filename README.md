# Aetheria: The Eightfold Path

An original, single-player **Windows desktop fantasy RPG**, built with **.NET 10 and WPF**. Maps, character panels, combat, dialogue, spellbooks, and field guides are native desktop controls and C# drawing code. **No browser, ASP.NET server, WebView, JavaScript, or internet connection is needed to play.**

## Play on Windows

Double-click **`artifacts/win-x64/Aetheria.exe`** after publishing. This is a self-contained application: the player does not need the .NET runtime installed. Windows may show its normal warning for an unsigned downloaded application; the executable is not code-signed.

To run from source, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows:

```powershell
dotnet run --project src/Aetheria
```

Or run `.\play.ps1`. The executable opens a normal Windows application window, not a local website. WPF requires Windows; it cannot be launched on macOS or Linux.

## Build a Windows application

```powershell
dotnet publish src/Aetheria/Aetheria.csproj -c Release -r win-x64 -p:PublishProfile=Windows
```

Output: **`artifacts/win-x64/Aetheria.exe`**. Copy that executable to a Windows 10/11 x64 computer to play. Saves live in the player's Local AppData directory, not beside the executable, so the game can run from a read-only installation folder.

The equivalent helper is `.\publish-windows.ps1`. For Windows ARM64, use `.\publish-windows.ps1 -Runtime win-arm64`, or replace `win-x64` in the publish command. The solution enables Windows targeting so it can also be cross-built and published on macOS/Linux, although the desktop UI must be run on Windows.

## Controls

| Action | Key |
|---|---|
| Move one tile | WASD / arrow keys |
| Enter, talk, loot, use stairs | E, while on or next to the object |
| Strike in combat | Space / E |
| Guard and recover 3 aether | G |
| Attempt retreat | F |
| Spellbook | C |
| Camp above ground, costs 3 rations | R |
| Healing draught / aether vial | 1 / 2 |
| Atlas / chronicle / bestiary / virtue path | M / J / B / V |
| Help / close field notes | F1 / Escape |
| Reload the saved journey | F5 |
| New / import / export journey | Ctrl+N / Ctrl+O / Ctrl+Shift+S |

All actions are also available through buttons or the menu. Click a nearby tile to walk toward it, or click an adjacent person or entrance to interact. The window is resizable, the map adapts to its viewport, and field notes scroll. Native Windows sound feedback is opt-in under Help.

The game is turn-based. Nothing moves or attacks while you read or choose a spell.

## The adventure

The Veil is unraveling across the Verdant Reach. A wanderer must recover eight seals and awaken their matching virtues before facing the Unmaker at the First Light.

The complete campaign contains a **96 x 76 overworld, eight distinct cities, 24 distinct dungeon floors, a final sanctuary, 23 creature types, eight spells, shops, inns, wells, loot, equipment upgrades, leveling, poison, elemental weaknesses, and a playable ending**. The map art, setting, characters, and writing are original.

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

Each virtue starts at 15. An elder's deeper lesson gives +25; the alternative gives +10 and 20 gold. Recovering a matching dungeon seal grants +20. At **60 virtue**, take the seal to its city's shrine and meditate. Attunement gives another +20 and fully restores health and aether.

Shrine offerings cost 15 gold for +5 virtue, so a different early choice never permanently blocks the campaign. Further offerings after awakening can reach optional **mastery at 100**. Lessons, guardians, chests, and attunements are one-time rewards.

Awaken all eight virtues to enter the **First Light at [47, 30]**. Defeat the Unmaker, then interact with the Heart. You may continue exploring afterward.

**First steps:** press E to enter nearby Hearthmere. Speak to Sister Elowen in the central square. Stock up at the western provisioner, then seek the Hollow Root at [56, 44]. Its guardian is weak to fire. Roads prevent random encounters; dungeon monsters are fixed encounters. The level-3 Hearthward spell returns you home outside combat.

### Combat and survival

- Striking, guarding, casting, and using a consumable each give your opponent a turn. Invalid or unavailable actions consume no resources.
- Matching an elemental weakness adds 50% spell damage. Fire suppresses regeneration for that round; frost weakens two enemy attacks; Runic ward halves damage for three enemy turns.
- Guard halves damage and recovers 3 aether. Aether spark is a free offensive spell, so running out of mana never prevents fighting.
- Poison deals 2 damage per enemy turn. A draught, Purify, camping, inn rest, or shrine attunement cures it.
- Inns fully restore health and aether for 10 gold. Camping restores half the maximum of each for 3 rations. Wells restore 8 aether once per game day.
- Defeat returns you to Hearthmere, costs at most 12 gold, and preserves virtues, seals, and upgrades. Hunger cannot reduce health below 1.

## Saves and migration from the web version

Every action atomically autosaves to:

```text
%LOCALAPPDATA%\Aetheria\saves\ae7e8100000040008000000000000001.json
```

The application allows one running instance per Windows session to protect the active journey. Each Windows user has their own save folder.

**Journey > Export saved journey** creates a portable JSON copy. **Journey > Import saved journey** validates and loads a JSON save. Importing or starting over requires confirmation and retains the previous save as a `.bak` file in the save folder. You can import that backup to restore it. Invalid saves produce an explicit error and do not replace the active save. Gameplay pauses after an autosave failure; F5 retries loading without pretending that the failed action was saved.

Existing web-version saves remain compatible. Copy the desired JSON file from the old **`src/Aetheria/App_Data/saves/`** directory to Windows, then choose **Journey > Import saved journey**. Those old save files are not deleted by the conversion. Browser cookies are no longer used.

## Source layout

```text
src/Aetheria.Core/
  Game/Models.cs       Character, combat, dialogue, and version-one save data
  Game/Lore.cs         Original realms, virtues, monsters, and spells
  Game/World.cs        Deterministic map construction
  Game/GameEngine.cs   Movement, encounters, progression, and all rules
  Game/GameStore.cs    Atomic local persistence, backups, import, and export
src/Aetheria/
  App.xaml            Native application resources and startup
  MainWindow.xaml     Windows desktop game interface
  MainWindow.xaml.cs  Local gameplay commands, menus, and field guides
  MapControl.cs       Native C# pixel-art map and atlas rendering
  FieldWindow.cs      Native modal dialogue and codex windows
  Properties/PublishProfiles/Windows.pubxml
tests/Aetheria.Checks/ Dependency-free, cross-platform gameplay checks
```

## Verify

```powershell
dotnet build Aetheria.slnx
dotnet run --project tests/Aetheria.Checks
```

The checks run without Windows or a graphical desktop. They cover every map and point of interest, movement, dialogue validation, virtues, spell effects, combat, shops, loot, resting, defeat, sanctuary gates, concurrent saves, save reloads, corrupt-save preservation, desktop import/export and web-save compatibility, backup recovery, and a full legal-action campaign from a new character to the ending.

Compilation and headless checks do not replace a Windows UI smoke test. On Windows, verify startup, resizing, keyboard and mouse movement, combat and spell selection, modal dialogue, native file dialogs, and save recovery before distributing a release.
