using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Aetheria.Game;
using Microsoft.Win32;

namespace Aetheria;

public partial class MainWindow : Window
{
    private static readonly Guid JourneyId = new("ae7e8100-0000-4000-8000-000000000001");
    private readonly World world = new();
    private readonly GameStore store;
    private readonly string saveDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aetheria", "saves");
    private readonly Dictionary<string, (ProgressBar Bar, TextBlock Score)> virtueControls = [];
    private GameState? state;
    private bool busy;
    private bool blocked;

    public MainWindow()
    {
        InitializeComponent();
        MinWidth = Math.Min(MinWidth, SystemParameters.WorkArea.Width - 30);
        MinHeight = Math.Min(MinHeight, SystemParameters.WorkArea.Height - 30);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 30);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 30);
        store = new(new GameEngine(world), world, saveDirectory);
        Icon = MapControl.Mark();
        HeroPortrait.Source = MapControl.Portrait();
        Map.World = world;
        foreach (var virtue in Lore.Virtues)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 11) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(87) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            var label = new TextBlock { Text = virtue.Name, FontSize = 12, Foreground = Theme.Color(virtue.Color) };
            var bar = new ProgressBar { Maximum = 100, Height = 4, VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.Color(virtue.Color) };
            var score = new TextBlock { Text = "15", FontSize = 11, TextAlignment = TextAlignment.Right, Foreground = Theme.Muted };
            Grid.SetColumn(bar, 1); Grid.SetColumn(score, 2);
            row.Children.Add(label); row.Children.Add(bar); row.Children.Add(score); VirtueRows.Children.Add(row);
            virtueControls.Add(virtue.Id, (bar, score));
        }
        Map.TileSelected += async (x, y) =>
        {
            if (state is null || state.Battle is not null || busy || blocked) return;
            var entity = world.Maps[state.MapId].Entities.FirstOrDefault(e => e.X == x && e.Y == y && !state.Flags.Contains($"removed:{e.Id}"));
            if (entity is not null && Math.Abs(x - state.X) + Math.Abs(y - state.Y) <= 1)
                await RunAction(new("interact", Target: entity.Id));
            else if (x == state.X && y == state.Y) await RunAction(new("interact"));
            else if (Math.Abs(x - state.X) > Math.Abs(y - state.Y)) await RunAction(new("move", Math.Sign(x - state.X), 0));
            else await RunAction(new("move", 0, Math.Sign(y - state.Y)));
        };
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadJourney();
        Map.Focus();
    }

    private async Task LoadJourney()
    {
        if (busy) return;
        await Persist(() => store.Execute(JourneyId));
        await ResolveDialogue();
    }

    private async Task<bool> Persist(Func<Task<GameState>> operation)
    {
        busy = true;
        SaveStatus.Text = "Saving your journey...";
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            state = await operation();
            blocked = false;
            Refresh();
            SaveStatus.Text = "Journey saved on this computer";
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            blocked = true;
            SaveStatus.Text = "Journey not saved - press F5 to retry";
            ShowError(ex.Message + "\n\nGameplay is paused to protect your save. Press F5 to retry, or use Journey > Import saved journey / New journey.");
            return false;
        }
        finally
        {
            busy = false;
            Mouse.OverrideCursor = null;
        }
    }

    private async Task RunAction(GameAction action)
    {
        if (busy || blocked || state is null) return;
        var battle = state.Battle is not null;
        var level = state.Hero.Level;
        if (!await Persist(() => store.Execute(JourneyId, action))) return;
        if (SoundMenu.IsChecked && state is not null && (battle != (state.Battle is not null) || state.Hero.Level > level || action.Command == "cast"))
            SystemSounds.Asterisk.Play();
        await ResolveDialogue();
    }

    private async Task ResolveDialogue()
    {
        while (!blocked && state?.Dialogue is { } dialogue)
        {
            var window = new FieldWindow(this, dialogue.Title, dialogue.Speaker);
            var dialogueText = Theme.Text(dialogue.Text, 18);
            window.Body.Children.Add(dialogueText);
            GameAction result = new("close");
            var failed = false;
            foreach (var choice in dialogue.Choices)
            {
                var button = Theme.Button(choice.Text, async () =>
                {
                    if (choice.Id is "buy:food" or "buy:potion" or "buy:ether")
                    {
                        window.IsEnabled = false;
                        if (!await Persist(() => store.Execute(JourneyId, new("choose", Choice: choice.Id))))
                        {
                            failed = true;
                            window.Close();
                            return;
                        }
                        dialogueText.Text = state!.Dialogue!.Text;
                        window.IsEnabled = true;
                        return;
                    }
                    result = new("choose", Choice: choice.Id);
                    window.Close();
                });
                window.Body.Children.Add(button);
            }
            window.ShowDialog();
            if (failed) break;
            if (!await Persist(() => store.Execute(JourneyId, result))) break;
        }
    }

    private void Refresh()
    {
        if (state is null) return;
        var h = state.Hero;
        var map = world.Maps[state.MapId];
        HeroName.Text = h.Name;
        HeroLevel.Text = $"Level {h.Level} · {(state.Won ? "Lightkeeper" : "Wayfarer")}";
        HealthText.Text = $"{h.Hp} / {h.MaxHp}"; HealthBar.Maximum = h.MaxHp; HealthBar.Value = h.Hp;
        ManaText.Text = $"{h.Mana} / {h.MaxMana}"; ManaBar.Maximum = h.MaxMana; ManaBar.Value = h.Mana;
        XpBar.Maximum = h.Level * 35; XpBar.Value = h.Xp; XpText.Text = $"EXPERIENCE   {h.Xp} / {h.Level * 35}";
        ResourcesText.Text = $"{h.Gold} gold     {h.Food} rations     {h.Attack} attack";
        PotionButton.Content = $"Healing draught  [1]     × {h.Potions}";
        EtherButton.Content = $"Aether vial  [2]     × {h.Ether}";
        PoisonText.Visibility = h.Poisoned ? Visibility.Visible : Visibility.Collapsed;
        MapTitle.Text = map.Name;
        MapSubtitle.Text = map.Kind switch { "world" => "AETHERIA / THE KNOWN WORLD", "city" => "A LIGHT ALONG THE ROAD", "dungeon" => $"BENEATH THE REACH / DEPTH {map.Floor} OF 8", _ => "THE HEART OF AETHERIA" };
        TimeText.Text = $"Day {state.Day} · {new[] { "First light", "High sun", "Golden hour", "Starlight" }[state.Turn % 120 / 30]}";
        var nearby = map.Entities.Where(e => !state.Flags.Contains($"removed:{e.Id}") && Math.Abs(e.X - state.X) + Math.Abs(e.Y - state.Y) <= 1)
            .OrderBy(e => Math.Abs(e.X - state.X) + Math.Abs(e.Y - state.Y)).FirstOrDefault();
        LocationText.Text = $"[{state.X}, {state.Y}]  " + (nearby is null ? map.Name : $"{nearby.Name} · Press E");
        ObjectiveText.Text = GameEngine.Objective(state);
        var seals = Lore.Realms.Count(r => state.Flags.Contains($"seal:{r.Id}"));
        var attuned = Lore.Realms.Count(r => state.Flags.Contains($"attuned:{r.Id}"));
        SealsText.Text = $"{seals} / 8 seals recovered   ·   {attuned} / 8 awakened";
        foreach (var (id, (bar, score)) in virtueControls)
        { bar.Value = h.Virtues[id]; score.Text = h.Virtues[id].ToString(); }
        LogEntries.Children.Clear();
        foreach (var message in state.Messages.TakeLast(35))
        {
            var color = message.Tone switch { "danger" => "#D6A28D", "warning" => "#D4B77D", "good" => "#A7C6A0", "loot" => "#D0BD83", "muted" => "#8A9F7B", _ => "#BDCAA9" };
            LogEntries.Children.Add(new TextBlock { Text = "·  " + message.Text, Foreground = Theme.Color(color), FontSize = 12, Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap });
        }
        LogScroll.ScrollToEnd();
        BattlePanel.Visibility = state.Battle is null ? Visibility.Collapsed : Visibility.Visible;
        if (state.Battle is { } b)
        {
            var creature = Lore.Creature(b.CreatureId);
            EnemyName.Text = creature.Name; EnemyPortrait.Source = MapControl.CreatureArt(creature);
            EnemyDetails.Text = $"{b.Hp} / {b.MaxHp} vitality · Weak to {creature.Weakness}" +
                (b.Ward > 0 ? $" · Ward {b.Ward}" : "") + (b.Chilled > 0 ? " · Chilled" : "");
            EnemyHealth.Maximum = b.MaxHp; EnemyHealth.Value = b.Hp;
            BattleLabel.Text = b.Boss ? "GUARDIAN OF THE DEEP" : "AN ENCOUNTER ON THE PATH";
        }
        InteractButton.Content = state.Battle is null ? "Interact  [E]" : "Strike  [Space]";
        InteractButton.Tag = state.Battle is null ? "interact" : "attack";
        CampButton.Content = state.Battle is null ? "Make camp  [R]" : "Guard  [G]";
        CampButton.Tag = state.Battle is null ? "camp" : "guard";
        Map.State = state; Map.InvalidateVisual();
    }

    private async void ActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string command }) await RunAction(new(command));
    }
    private async void PotionClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string target }) await RunAction(new("potion", Target: target));
    }
    private void PanelClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string panel }) OpenPanel(panel);
    }

    private async void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox || busy) return;
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            if (e.Key == Key.N) { e.Handled = true; await NewJourney(); }
            else if (e.Key == Key.O) { e.Handled = true; await ImportJourney(); }
            else if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Shift) != 0) { e.Handled = true; await ExportJourney(); }
            return;
        }
        GameAction? action = e.Key switch
        {
            Key.W or Key.Up => new("move", 0, -1), Key.S or Key.Down => new("move", 0, 1),
            Key.A or Key.Left => new("move", -1, 0), Key.D or Key.Right => new("move", 1, 0),
            Key.E or Key.Space => new(state?.Battle is null ? "interact" : "attack"),
            Key.G => new("guard"), Key.F => new("flee"), Key.R => new("camp"),
            Key.D1 or Key.NumPad1 => new("potion", Target: "health"), Key.D2 or Key.NumPad2 => new("potion", Target: "ether"),
            _ => null
        };
        if (action is not null)
        {
            e.Handled = true;
            if (!e.IsRepeat || action.Command == "move") await RunAction(action);
            return;
        }
        if (e.Key == Key.F5) { e.Handled = true; await LoadJourney(); return; }
        var panel = e.Key switch { Key.M => "atlas", Key.J => "journal", Key.C => "spells", Key.B => "bestiary", Key.V => "path", Key.F1 => "help", _ => "" };
        if (panel.Length > 0) { e.Handled = true; OpenPanel(panel); }
    }

    private void OpenPanel(string panel)
    {
        if (busy) return;
        if (panel == "help") { Help(); return; }
        if (panel == "about")
        {
            var about = new FieldWindow(this, "Aetheria", "The Eightfold Path");
            about.Body.Children.Add(Theme.Text("An original, native Windows fantasy RPG built with .NET 10 and WPF. No browser, web server, network connection, or WebView is required.", 17));
            about.Body.Children.Add(Theme.Text("Eight cities. Twenty-four dungeon depths. Eight virtues. One shared dawn.", 15, true));
            about.ShowDialog(); return;
        }
        if (state is null || blocked) { ShowError("Your journey is not loaded. Press F5 to retry, or use the Journey menu to import a save or begin again."); return; }
        switch (panel)
        {
            case "atlas": Atlas(); break;
            case "journal": Journal(); break;
            case "spells": Spellbook(); break;
            case "bestiary": Bestiary(); break;
            case "path": VirtuePath(); break;
            case "character": Character(); break;
        }
    }

    private void Spellbook()
    {
        if (state is null) return;
        var window = new FieldWindow(this, "The grimoire", "Eight ways to call the light");
        window.Body.Children.Add(Theme.Text($"Aether: {state.Hero.Mana} / {state.Hero.MaxMana}. {(state.Battle is null ? "Aether answers a steady hand." : "Each spell gives your opponent a turn.")}", 15, true));
        string? selected = null;
        foreach (var spell in Lore.Spells)
        {
            var content = new StackPanel();
            content.Children.Add(Theme.Heading($"{spell.Name}   /   {spell.Element}", 21));
            content.Children.Add(Theme.Text(spell.Description, 13, true));
            var available = state.Hero.Level >= spell.Level && state.Hero.Mana >= spell.Cost
                && !(state.Battle is null && spell.Element is "fire" or "frost" or "radiant" or "aether" or "protection")
                && !(state.Battle is not null && spell.Id == "recall");
            var reason = state.Hero.Level < spell.Level ? $"Requires level {spell.Level}" : state.Hero.Mana < spell.Cost ? "Not enough aether" : available ? "Cast spell" : spell.Id == "recall" ? "Outside battle only" : "Battle only";
            var button = Theme.Button($"{reason}   ·   {spell.Cost} aether   ·   Level {spell.Level}", () => { selected = spell.Id; window.Close(); });
            button.IsEnabled = available; content.Children.Add(button);
            window.Body.Children.Add(Card(content));
        }
        window.ShowDialog();
        if (selected is not null) CastSelected(selected);
    }

    private async void CastSelected(string spell) => await RunAction(new("cast", Target: spell));

    private void Atlas()
    {
        if (state is null) return;
        var window = new FieldWindow(this, "Atlas of the Verdant Reach", "Eight cities. One shared dawn.", 960);
        var atlas = new MapControl { World = world, State = state, IsAtlas = true, Width = 864, Height = 608 };
        var dungeonMaps = world.Maps.Values.Where(m => m.Kind == "dungeon"
                && state.Explored.TryGetValue(m.Id, out var explored)
                && explored.Any(tile => tile >= 0 && tile < m.Width * m.Height))
            .OrderBy(m => m.Name).ThenBy(m => m.Floor).ToArray();
        var dungeonGroups = dungeonMaps.GroupBy(m => m.Realm).Select(group => group.ToArray()).ToArray();
        var picker = new ComboBox { MinWidth = 250, Margin = new Thickness(0, 0, 0, 12) };
        picker.Items.Add("Overworld");
        foreach (var group in dungeonGroups) picker.Items.Add(group[0].Name);
        window.Body.Children.Add(picker);
        var mapRow = new Grid();
        mapRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var sidebarColumn = new ColumnDefinition { Width = new GridLength(0) };
        mapRow.ColumnDefinitions.Add(sidebarColumn);
        mapRow.Children.Add(new Viewbox { Child = atlas, Stretch = Stretch.Uniform, MaxHeight = 440 });
        var thumbnails = new StackPanel();
        var sidebar = new ScrollViewer
        {
            Content = thumbnails, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Height = 440,
            Margin = new Thickness(10, 0, 0, 0), Visibility = Visibility.Collapsed
        };
        Grid.SetColumn(sidebar, 1);
        mapRow.Children.Add(sidebar);
        window.Body.Children.Add(mapRow);
        const string worldNote = "The atlas shows explored areas. Cities are squares; dungeons are diamonds. Your position is ringed in gold. The atlas is a guide, not a teleport.";
        var note = Theme.Text(worldNote, 12, true);
        note.Margin = new Thickness(0, 16, 0, 12); window.Body.Children.Add(note);
        var seen = state.Explored.GetValueOrDefault("world") ?? [];
        bool Seen(int x, int y) => seen.Contains(y * world.Maps["world"].Width + x);
        var discoveredCities = Lore.Realms.Where(r => Seen(r.X, r.Y)).ToArray();
        void Select(Realm realm)
        {
            atlas.SelectedRealm = realm.Id; atlas.InvalidateVisual();
            var dungeon = Seen(realm.DungeonX, realm.DungeonY) ? $"{realm.Dungeon} [{realm.DungeonX}, {realm.DungeonY}]" : "Dungeon not yet explored";
            note.Text = $"{realm.City} [{realm.X}, {realm.Y}] · {dungeon} · Virtue: {realm.Virtue}";
        }
        atlas.TileSelected += (x, y) =>
        {
            if (atlas.AtlasMapId == "world" && x >= 0 && x < world.Maps["world"].Width && y >= 0 && y < world.Maps["world"].Height
                && Seen(x, y) && discoveredCities.MinBy(r => Math.Abs(r.X - x) + Math.Abs(r.Y - y)) is { } realm)
                Select(realm);
        };
        var cities = new WrapPanel();
        foreach (var realm in discoveredCities)
        {
            var button = Theme.Button(realm.City, () => Select(realm));
            button.Width = 190; cities.Children.Add(button);
        }
        window.Body.Children.Add(cities);
        string thumbnailRealm = "";
        var thumbnailBorders = new Dictionary<string, Border>();
        void ShowMap(GameMap selected)
        {
            atlas.AtlasMapId = selected.Id;
            atlas.Height = atlas.Width * selected.Height / selected.Width;
            atlas.InvalidateVisual();
            cities.Visibility = selected.Kind == "world" ? Visibility.Visible : Visibility.Collapsed;
            sidebar.Visibility = selected.Kind == "dungeon" ? Visibility.Visible : Visibility.Collapsed;
            sidebarColumn.Width = selected.Kind == "dungeon" ? new GridLength(160) : new GridLength(0);
            if (selected.Kind == "dungeon" && thumbnailRealm != selected.Realm)
            {
                thumbnailRealm = selected.Realm;
                thumbnails.Children.Clear();
                thumbnailBorders.Clear();
                foreach (var floor in dungeonMaps.Where(m => m.Realm == selected.Realm))
                {
                    var preview = new MapControl
                    {
                        World = world, State = state, IsAtlas = true, AtlasMapId = floor.Id,
                        Width = 126, Height = 90, IsHitTestVisible = false
                    };
                    var border = new Border { Child = preview, BorderThickness = new Thickness(2), BorderBrush = Brushes.Transparent };
                    var content = new StackPanel();
                    content.Children.Add(new TextBlock { Text = $"Level {floor.Floor}", Foreground = Theme.Gold });
                    content.Children.Add(border);
                    var button = new Button { Content = content, Margin = new Thickness(0, 0, 0, 8), HorizontalContentAlignment = HorizontalAlignment.Center };
                    button.Click += (_, _) => ShowMap(floor);
                    thumbnails.Children.Add(button);
                    thumbnailBorders[floor.Id] = border;
                }
            }
            foreach (var (id, border) in thumbnailBorders) border.BorderBrush = id == selected.Id ? Theme.Gold : Brushes.Transparent;
            note.Text = selected.Kind == "world" ? worldNote : "Select a floor thumbnail. Only explored areas are shown. Gold stairs lead up; blue stairs lead down. Your current position is outlined.";
        }
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex < 0) return;
            if (picker.SelectedIndex == 0) ShowMap(world.Maps["world"]);
            else
            {
                var floors = dungeonGroups[picker.SelectedIndex - 1];
                ShowMap(floors.FirstOrDefault(m => m.Id == state.MapId) ?? floors[0]);
            }
        };
        picker.SelectedIndex = 0;
        window.ShowDialog();
    }

    private void Journal()
    {
        if (state is null) return;
        var window = new FieldWindow(this, "The chronicle", "Ink, memory & the open road");
        if (state.Won) window.Body.Children.Add(Theme.Heading("The Heart is restored. Aetheria remembers your light."));
        foreach (var entry in state.Journal.AsEnumerable().Reverse())
        {
            var panel = new StackPanel();
            panel.Children.Add(Theme.Text($"DAY {entry.Day}", 10, true));
            panel.Children.Add(Theme.Heading(entry.Title)); panel.Children.Add(Theme.Text(entry.Text, 14, true));
            window.Body.Children.Add(Card(panel));
        }
        window.ShowDialog();
    }

    private void VirtuePath()
    {
        if (state is null) return;
        var window = new FieldWindow(this, "The Eightfold Path", "Not perfection. Practice.");
        window.Body.Children.Add(Theme.Text("Begin at 15. An elder's deeper lesson gives +25; its guardian's seal gives +20. At 60 virtue, meditate with the seal at its city shrine. Attunement gives +20; further offerings can reach optional mastery at 100.", 15, true));
        foreach (var realm in Lore.Realms)
        {
            var virtue = Lore.Virtues.First(v => v.Id == realm.Virtue);
            var score = state.Hero.Virtues[virtue.Id];
            var attuned = state.Flags.Contains($"attuned:{realm.Id}");
            var panel = new StackPanel();
            var heading = Theme.Heading($"{virtue.Name}   {score}/100   ·   {(attuned ? score == 100 ? "MASTERED" : "AWAKENED" : "BECOMING")}", 22);
            heading.Foreground = Theme.Color(virtue.Color); panel.Children.Add(heading);
            panel.Children.Add(Theme.Text(virtue.Principle, 14, true));
            panel.Children.Add(Theme.Text($"{(state.Flags.Contains($"quest:{realm.Id}") ? "[Done]" : "[  ]")} Elder's lesson in {realm.City} [{realm.X}, {realm.Y}]\n{(state.Flags.Contains($"seal:{realm.Id}") ? "[Done]" : "[  ]")} Seal in {realm.Dungeon} [{realm.DungeonX}, {realm.DungeonY}]\n{(attuned ? "[Done]" : "[  ]")} Meditate at {realm.City}'s shrine", 13));
            window.Body.Children.Add(Card(panel));
        }
        window.Body.Children.Add(Theme.Text("A 15-gold shrine offering grants +5 virtue. Every path remains recoverable. All eight attunements, not mastery, open the First Light at [47, 30].", 14, true));
        window.ShowDialog();
    }

    private void Bestiary()
    {
        if (state is null) return;
        var window = new FieldWindow(this, "Creatures of the Reach", "A field guide to the unfamiliar");
        var encountered = Lore.Creatures.Where(c => state.Bestiary.ContainsKey(c.Id)).ToList();
        window.Body.Children.Add(Theme.Text($"Creatures encountered: {encountered.Count} / {Lore.Creatures.Length}", 15, true));
        window.Body.Children.Add(new ProgressBar { Minimum = 0, Maximum = Lore.Creatures.Length, Value = encountered.Count, Height = 12, Margin = new Thickness(0, 0, 0, 12) });
        if (encountered.Count == 0)
            window.Body.Children.Add(Theme.Text("Your bestiary is empty. Creatures appear here after you encounter them in battle."));
        foreach (var creature in encountered)
        {
            var entry = state.Bestiary[creature.Id];
            var row = new DockPanel();
            var image = new Image { Source = MapControl.CreatureArt(creature), Width = 52, Height = 52, Margin = new Thickness(0, 10, 20, 0), VerticalAlignment = VerticalAlignment.Top };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor); row.Children.Add(image);
            var panel = new StackPanel();
            panel.Children.Add(Theme.Heading(creature.Name, 23));
            panel.Children.Add(Theme.Text($"Defeated: {entry.Defeated} · Lost to: {entry.Lost} · Escaped: {entry.Fled}", 13, true));
            panel.Children.Add(Theme.Text($"{creature.Family} · Tier {creature.Tier} · {creature.Hp} HP · {creature.Attack} attack · {creature.Defense} defense", 12, true));
            panel.Children.Add(Theme.Text(creature.Description));
            panel.Children.Add(Theme.Text($"Weakness: {creature.Weakness}" + (creature.Ability.Length > 0 ? $" · Ability: {creature.Ability}" : ""), 12, true));
            row.Children.Add(panel); window.Body.Children.Add(Card(row));
        }
        window.ShowDialog();
    }

    private void Character()
    {
        if (state is null) return;
        var h = state.Hero;
        var window = new FieldWindow(this, h.Name, "Keeper of a small light");
        window.Body.Children.Add(Theme.Heading($"Level {h.Level} · {(state.Won ? "Lightkeeper" : "Wayfarer")}"));
        window.Body.Children.Add(Theme.Text($"Vitality: {h.Hp}/{h.MaxHp}\nAether: {h.Mana}/{h.MaxMana}\nAttack: {h.Attack}   Defense: {h.Defense}\nWeapon rank: {h.Weapon}/3   Armor rank: {h.Armor}/3\nExperience: {h.Xp}/{h.Level * 35}\nGold: {h.Gold}   Rations: {h.Food}\nHealing draughts: {h.Potions}   Aether vials: {h.Ether}", 17));
        window.Body.Children.Add(Theme.Text("Leveling restores health and aether, adds 9 maximum health and 5 maximum aether, and improves attack and defense. Town smiths can upgrade weapon and armor three times.", 14, true));
        window.ShowDialog();
    }

    private void Help()
    {
        var window = new FieldWindow(this, "A traveler's field guide", "Take your time. The world will wait.");
        foreach (var (title, text) in new[]
        {
            ("Walk the Reach", "WASD / arrow keys: move one tile. E: enter, speak, loot, use stairs while on or beside the object. R: camp for 3 rations. M: atlas. J: chronicle. C: spells. B: bestiary. V: virtue path. 1 / 2: healing draught / aether vial. F1: this guide. F5: reload the saved journey. You can also click a nearby tile to walk toward it."),
            ("Face the dark", "Space / E: strike. G: guard and recover 3 aether. F: retreat. C: choose a spell. Each attack, guard, spell, or potion gives your opponent a turn. Nothing moves while you read or think. Fire stops regeneration for one turn, frost weakens two enemy attacks, and matching a weakness deals 50% more damage. Aether spark never costs mana."),
            ("The Eightfold Path", "Visit every city elder, make a choice, and recover the corresponding seal on a dungeon's eighth depth. With a seal and at least 60 of its virtue, meditate at the city's shrine. Eight awakened virtues open the First Light at [47, 30]. Defeat the Unmaker, then interact with the Heart."),
            ("Stay a little longer", "Roads prevent random encounters. Camping above ground restores half your health and mana and cures poison. Inns fully restore you for 10 gold. Wells restore 8 aether once a day. Defeat returns you to Hearthmere with all seals, virtues, and upgrades intact, costing at most 12 gold."),
            ("A journey of your own", "Every action autosaves in your Windows Local AppData folder. Journey > Export makes a portable JSON backup. Import accepts the original web version's JSON saves, too. New journey and import both keep the previous save as a .bak file. Ctrl+N: new; Ctrl+O: import; Ctrl+Shift+S: export."),
            ("Your first steps", "Press E to enter Hearthmere. Walk north to Sister Elowen in the central square and listen to her story. Gather supplies, then visit the Hollow Root at [56, 44]. Its guardian is weak to fire.")
        })
        { window.Body.Children.Add(Theme.Heading(title)); window.Body.Children.Add(Theme.Text(text, 14, true)); }
        window.ShowDialog();
    }

    private static Border Card(UIElement content) => new()
    {
        Child = content, Background = Theme.Color("#202E21"), BorderBrush = Theme.Color("#415336"),
        BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4),
        Padding = new Thickness(18), Margin = new Thickness(0, 0, 0, 14)
    };

    private async Task NewJourney()
    {
        if (busy) return;
        var window = new FieldWindow(this, "Begin a new story", "Every dawn is a new beginning", 620);
        window.Body.Children.Add(Theme.Text("This replaces your current journey. A backup of the previous save will be kept in the save folder.", 15, true));
        window.Body.Children.Add(Theme.Text("YOUR WANDERER'S NAME", 10));
        var name = new TextBox { MaxLength = 24, Text = "The Wanderer", Margin = new Thickness(0, 0, 0, 18) };
        window.Body.Children.Add(name);
        var confirm = new CheckBox { Content = "Replace my current journey.", Margin = new Thickness(0, 0, 0, 20), Foreground = Theme.Muted };
        window.Body.Children.Add(confirm);
        var accepted = false;
        var start = Theme.Button("Begin a new journey", () => { accepted = true; window.Close(); }, true);
        start.IsEnabled = false;
        confirm.Checked += (_, _) => start.IsEnabled = true;
        confirm.Unchecked += (_, _) => start.IsEnabled = false;
        window.Body.Children.Add(start);
        window.ShowDialog();
        if (accepted) await Persist(() => store.Execute(JourneyId, reset: true, name: name.Text));
    }

    private async Task ImportJourney()
    {
        if (busy) return;
        var dialog = new OpenFileDialog { Title = "Import an Aetheria saved journey", Filter = "Aetheria saved journeys (*.json;*.bak)|*.json;*.bak|All files (*.*)|*.*", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, "Replace your current journey with this saved game? A backup of the current save will be kept.", "Import journey", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        if (await Persist(() => store.Import(JourneyId, dialog.FileName))) await ResolveDialogue();
    }

    private async Task ExportJourney()
    {
        if (busy || state is null || blocked) return;
        var dialog = new SaveFileDialog { Title = "Export your Aetheria journey", Filter = "Aetheria saved journey (*.json)|*.json", DefaultExt = ".json", FileName = "Aetheria-journey.json" };
        if (dialog.ShowDialog(this) != true) return;
        busy = true;
        try
        {
            await store.Export(JourneyId, dialog.FileName);
            SaveStatus.Text = "Journey exported successfully";
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { ShowError("The journey could not be exported.\n\n" + ex.Message); }
        finally { busy = false; }
    }

    private void ShowError(string message) => MessageBox.Show(this, message, "Aetheria - journey needs attention", MessageBoxButton.OK, MessageBoxImage.Warning);
    private async void NewJourneyClick(object sender, RoutedEventArgs e) => await NewJourney();
    private async void ImportClick(object sender, RoutedEventArgs e) => await ImportJourney();
    private async void ExportClick(object sender, RoutedEventArgs e) => await ExportJourney();
    private async void ReloadClick(object sender, RoutedEventArgs e) => await LoadJourney();
    private void ExitClick(object sender, RoutedEventArgs e) => Close();
    private void SaveFolderClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(saveDirectory);
            Process.Start(new ProcessStartInfo("explorer.exe", saveDirectory) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception) { ShowError("The save folder could not be opened.\n\n" + ex.Message); }
    }
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (busy) { e.Cancel = true; SaveStatus.Text = "Please wait for your journey to finish saving."; }
    }
}
