# Aetheria: The Eightfold Path

An original, single-player **Windows and macOS desktop fantasy RPG** with a shared **.NET 10 game engine**. Windows uses native WPF controls and C# drawing; the new **Mac version 1.1.0** uses native Apple AppKit controls and Swift drawing. **No browser, ASP.NET server, WebView, JavaScript, or internet connection is needed to play.** The existing Windows release remains version 1.0.0.

## Play on Mac

Open **`artifacts/osx-arm64/Aetheria.app`** on an Apple Silicon Mac, or **`artifacts/osx-x64/Aetheria.app`** on an Intel Mac. Both require **macOS 15 or newer** and include their own .NET runtime. For distribution, use the matching **`Aetheria-1.1.0-osx-arm64.zip`** or **`Aetheria-1.1.0-osx-x64.zip`** in the same directory. Unzip it and drag **Aetheria.app** to Applications, then launch it normally.

For a drag-to-Applications installer, open **`artifacts/osx-arm64/Aetheria-1.1.0-osx-arm64.dmg`** (Apple Silicon) or **`artifacts/osx-x64/Aetheria-1.1.0-osx-x64.dmg`** (Intel). Quit any running copy, drag **Aetheria.app** onto **Applications**, eject the disk image, then launch the installed app. Replacing an older copy preserves your saves.

The Mac edition includes the complete adventure, native map rendering, combat and spells, dialogue, vitality, aether and experience (toward the next level) bars, a battle panel that replaces the Wanderer section during combat (your vitality and aether bars, the enemy's vitality bar plus a blow-by-blow account of each attack), virtue progression with color-coded progress bars (a tick marks the 60-point awakening threshold; ✦ marks an awakened virtue), atlas, chronicle, bestiary, character panel, and native save file pickers. It runs the shared .NET engine as a private local child process over standard input/output, not an HTTP server. No Terminal window or separately installed .NET is needed to play.

The bestiary tracks unique creature types encountered and, for each, victories, defeats and successful retreats. Battle history starts with this update; older saves retain their progress but cannot reconstruct past encounters. An active battle in an older save is recorded when loaded.

Use **Hide Chronicle** on the main screen (or **View > Show Chronicle**, Command-L) to toggle the message panel. The setting is remembered, and messages continue to accumulate while the panel is hidden.

The overworld uses a closer view, revealing a smaller area around the hero. The atlas retains previously explored terrain and locations; select a visited dungeon, then click a floor thumbnail on the right to see its explored layout. Undiscovered areas and secret passages remain hidden. On Mac, dungeons use a first-person view with a local minimap. Use W/S or the up/down arrows to move forward/back, and A/D or the left/right arrows to turn. Click a nearby minimap tile to interact or move. Stairs with a gold up arrow lead up or back to the surface; blue down arrows lead deeper. Stand on or next to a staircase and interact to use it.

Each dungeon has eight maze levels with single-tile corridors and secret passages disguised as walls. Stairs occupy fixed, seeded positions that vary by level. Guardians wait on levels 4 and 8; the level-8 guardian carries the seal. Dungeon creatures' vitality, attack power (before defense), and experience rewards are multiplied by the dungeon level. The deeper levels are especially demanding: train, improve equipment, and bring ample aether and healing supplies. Existing journeys retain their progress; older dungeon layouts and exploration are reset, and a traveler already underground resumes at that level's up staircase. An automatic backup is kept before an old save is upgraded.

These builds are **ad-hoc signed locally, not Developer ID signed or notarized**. Downloaded copies may be blocked by Gatekeeper. For a build you trust, use macOS System Settings > Privacy & Security > Open Anyway when available. Public distribution should use Developer ID signing and Apple notarization; local signature verification is not a substitute.

Quit Aetheria before replacing it with a newer version. To uninstall, move the app to Trash. Saves are outside the app bundle, so replacing or removing the app preserves your journey.

## Build a Mac application

On macOS, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Apple's Xcode Command Line Tools (`xcode-select --install`), then run:

```sh
bash build-macos.sh             # Apple Silicon
bash build-macos.sh osx-x64     # Intel
open artifacts/osx-arm64/Aetheria.app
```

The build produces a self-contained `.app` bundle and a versioned ZIP under `artifacts/<runtime>/`. It compiles the AppKit client with Apple's Swift compiler, bundles the matching .NET engine, and applies and verifies local ad-hoc signatures. Build on a Mac; the Windows project and installer do not change. Update both `src/Aetheria.Mac/Info.plist` version fields and the Mac engine project's `Version` for a new Mac release.

To rebuild the app and package a compressed, verified `.dmg` with an Applications shortcut and installation instructions:

```sh
bash build-macos-installer.sh             # Apple Silicon
bash build-macos-installer.sh osx-x64     # Intel
```

The installer script uses macOS's built-in `hdiutil` and needs no additional packaging tools. Disk images carry the same ad-hoc signing and notarization limitations as the ZIP releases.

## Play on Windows

Run **`artifacts/installer/Aetheria-Setup-1.0.0-win-x64.exe`** to install the game for your Windows account. Setup creates Start menu shortcuts, optionally adds a desktop shortcut, and registers an uninstaller in Windows Settings > Apps. No administrator access or separate .NET installation is required.

The installer supports Windows 10 22H2 and newer 64-bit Windows versions. It installs to `%LOCALAPPDATA%\Programs\Aetheria`. Re-running the same or a newer installer updates the program in place; older installers will not replace a newer installed version. Close the game before installing or uninstalling. **Saved journeys are kept during updates and uninstalling.**

Alternatively, double-click the portable **`artifacts/win-x64/Aetheria.exe`** after publishing. Both the game and installer are unsigned; Windows may show its normal warning for unsigned downloaded applications.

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

## Build the Windows installer

Install the .NET 10 SDK and [NSIS 3](https://nsis.sourceforge.io/Download), then run:

```powershell
.\build-installer.ps1
```

The script publishes the self-contained x64 game, reads `Version` and `FileVersion` from its project, and builds **`artifacts/installer/Aetheria-Setup-1.0.0-win-x64.exe`**. NSIS is found on `PATH` or in its standard Windows installation folders. Installer compiler warnings fail the build. Change the project's numeric `Version` when releasing an update; do not rename a setup file to imply a new version.

The installer source is `installer/Aetheria.nsi`. It packages only the game executable and README, not save files, debug symbols, or development tools. Installation is per-user; the uninstaller removes only known program files, shortcuts, and its own Windows app registration. It never recursively deletes an installation directory or touches `%LOCALAPPDATA%\Aetheria\saves`.

NSIS can also cross-build setup on macOS (`brew install makensis`) or Linux. After publishing the x64 game, supply absolute paths and the project's versions to the compiler, for example from the repository root:

```sh
mkdir -p artifacts/installer
makensis -WX -DAPP_VERSION=1.0.0 -DAPP_FILE_VERSION=1.0.0.0 \
  "-DAPP_DIR=$PWD/artifacts/win-x64" \
  "-DOUTPUT_FILE=$PWD/artifacts/installer/Aetheria-Setup-1.0.0-win-x64.exe" \
  installer/Aetheria.nsi
```

For unattended deployment under the player's account, setup and uninstall support `/S`. An unattended installation does not launch the game or create the optional desktop shortcut on a fresh install. If the game is running, setup/uninstall exits with an error instead of closing it. No network access is needed during installation.

## Controls

| Action | Key |
|---|---|
| Move one tile | WASD / arrow keys (Mac dungeons: W/S move, A/D turn) |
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
| New / import / export journey | Ctrl+N / Ctrl+O / Ctrl+Shift+S (Mac: Command instead of Ctrl) |

All actions are also available through buttons or the menu. Click a nearby tile to walk toward it, or click an adjacent person or entrance to interact; in Mac dungeons, use the minimap for tile selection. The window is resizable, the map adapts to its viewport, and field notes scroll. Mac also supports **Command+R** to reload; laptops may require Fn for F1/F5. Native Windows sound feedback is opt-in under Help.

The game is turn-based. Nothing moves or attacks while you read or choose a spell.

## The adventure

The Veil is unraveling across the Verdant Reach. A wanderer must recover eight seals and awaken their matching virtues before facing the Unmaker at the First Light.

The complete campaign contains a **96 x 76 overworld, eight distinct cities, 64 distinct dungeon floors, a final sanctuary, 23 creature types, eight spells, shops, inns, wells, loot, equipment upgrades, leveling, poison, elemental weaknesses, and a playable ending**. The map art, setting, characters, and writing are original.

| City | Virtue | Eight-depth dungeon | Guardian |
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
- Provisioners stay open while you buy rations, healing draughts, and aether vials, showing your remaining gold after each purchase.
- Inns fully restore health and aether for 10 gold. Camping restores half the maximum of each for 3 rations. Wells restore 8 aether once per game day.
- Defeat returns you to Hearthmere, costs at most 12 gold, and preserves virtues, seals, and upgrades. Hunger cannot reduce health below 1.

## Saves and migration

Every action atomically autosaves. On Windows:

```text
%LOCALAPPDATA%\Aetheria\saves\ae7e8100000040008000000000000001.json
```

On Mac:

```text
~/Library/Application Support/Aetheria/saves/ae7e8100000040008000000000000001.json
```

The Windows app allows one running instance per Windows session. The Mac app holds an exclusive file lock for the active journey; a second copy cannot write to the same save. Each operating-system account has its own save folder.

**Journey > Export saved journey** creates a portable JSON copy. **Journey > Import saved journey** validates and loads a JSON save. Importing or starting over requires confirmation and retains the previous save as a `.bak` file in the save folder. You can import that backup to restore it. Invalid saves produce an explicit error and do not replace the active save. Gameplay pauses after an autosave failure; F5 retries loading without pretending that the failed action was saved.

**Windows, Mac, and original web-version saves use the same version-one JSON format.** Export on one platform and import on the other to transfer a journey; saves are not automatically synchronized. For web saves, copy the desired JSON file from the old **`src/Aetheria/App_Data/saves/`** directory, then choose **Journey > Import saved journey**. Those old save files are not deleted. Browser cookies are no longer used.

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
src/Aetheria.Mac.Engine/
  Program.cs          Local JSON-lines host for the shared .NET engine/store
src/Aetheria.Mac/
  main.swift          Native AppKit entry point
  App.swift           Mac window, controls, menus, dialogue, file pickers and guides
  MapView.swift       Native tile-map and atlas drawing
  Models.swift        Typed engine protocol and local process connection
  Info.plist          Mac bundle identity, version and minimum OS
tests/Aetheria.Checks/ Dependency-free, cross-platform gameplay checks
tests/check-macos.py   Packaged Mac engine protocol and save regression checks
installer/Aetheria.nsi Per-user Windows setup and uninstaller
build-installer.ps1    Publish and build a versioned Windows setup executable
build-macos.sh         Build self-contained Apple Silicon or Intel app and ZIP
```

## Verify

```powershell
dotnet build Aetheria.slnx
dotnet run --project tests/Aetheria.Checks
```

The checks run without Windows or a graphical desktop. They cover every map and point of interest, movement, dialogue validation, virtues, spell effects, combat, shops, loot, resting, defeat, sanctuary gates, concurrent saves, save reloads, corrupt-save preservation, desktop import/export and web-save compatibility, backup recovery, and a full legal-action campaign from a new character to the ending.

After building the Mac app, run the packaged engine checks with Python 3 and the native UI smoke check in a logged-in Mac desktop session:

```sh
python3 tests/check-macos.py artifacts/osx-arm64/Aetheria.app
artifacts/osx-arm64/Aetheria.app/Contents/MacOS/Aetheria --smoke-test
```

The protocol checks cover commands, combat, dialogue choices, save round trips, reload, malformed requests, and corrupt/missing import files without replacing the active save. The native check opens a real AppKit window, renders the map, performs movement and spellcasting through the packaged .NET engine, creates and transfers journeys, checks the vitality, aether, experience and eight virtue progress bars, fights a battle through the battle panel, opens each field guide, and checks resized layout. Both use temporary saves, never your real journey. Add `--snapshot /absolute/path/preview.png` to capture the native window content during the UI check. Only execute the Intel app's checks on an Intel Mac or a Mac with Rosetta available.

Before distributing a Mac release, also exercise real keyboard/mouse input, dialogue choices, battle buttons, file picker cancel/replace behavior, a second application copy, save-failure recovery, upgrading the app bundle, and launching a downloaded/notarized build on a clean machine. Ad-hoc signing does not verify Gatekeeper approval.

Compilation and headless checks do not replace a Windows UI smoke test. On Windows, verify startup, resizing, keyboard and mouse movement, combat and spell selection, modal dialogue, native file dialogs, and save recovery before distributing a release. Installer release checks should cover a clean standard-user install, desktop-shortcut selection, reinstall/upgrade, downgrade rejection, refusal while the game is running, silent installation, and uninstall with a saved journey still present.
