namespace Aetheria.Game;

public static class Lore
{
    public static readonly Virtue[] Virtues =
    [
        new("mercy", "Mercy", "#8dcca6", "Strength is the hand that lifts another."),
        new("candor", "Candor", "#8fc8e3", "Speak truth, especially when it costs you."),
        new("valor", "Valor", "#e7a16d", "Courage is a choice, not an absence of fear."),
        new("justice", "Justice", "#b8a0dd", "Let fairness outweigh convenience."),
        new("generosity", "Generosity", "#e5cc83", "What you share becomes more than what you keep."),
        new("honor", "Honor", "#dca0b3", "Keep faith when no one is watching."),
        new("resolve", "Resolve", "#79c6c2", "Take the next step when the way is hardest."),
        new("humility", "Humility", "#b8c5a1", "There is wisdom in being willing to learn.")
    ];

    public static readonly Realm[] Realms =
    [
        new("hearth", "Hearthmere", "The Hollow Root", "mercy", 48, 38, 56, 44, "Sister Elowen",
            "A wounded wolf waits at our gate. The watch wants it put down. I believe even a frightened creature deserves kindness.",
            "Tend the wolf and release it into the wild.", "Pay the watch to relocate it safely.", "rootwarden", "woodland"),
        new("glass", "Glasshaven", "The Whispering Vault", "candor", 25, 22, 32, 15, "Archivist Iven",
            "The town's founding ledger names a thief as our celebrated founder. The council would rather bury the page.",
            "Read the whole truth in the public square.", "Preserve the page quietly in the archive.", "echo", "coast"),
        new("ember", "Emberwatch", "Cinderdeep", "valor", 64, 17, 72, 12, "Captain Sera",
            "Our youngest guard is frozen with fear. A beacon beyond the wall must be lit before nightfall.",
            "Walk beside the guard and face the dark together.", "Light the beacon alone to spare the guard.", "cinderlord", "highland"),
        new("scale", "Scalebridge", "The Iron Tribunal", "justice", 78, 34, 84, 40, "Arbiter Neris",
            "A hungry child stole a loaf. The baker demands punishment, but a merchant owes the family a week's wages.",
            "Recover the wages and repay the baker fairly.", "Buy the loaf yourself and close the case.", "ironjudge", "highland"),
        new("sun", "Sunmeadow", "The Gilded Sepulcher", "generosity", 70, 54, 77, 60, "Gardener Oren",
            "The harvest is thin. Our seed grain could feed the travelers tonight, but planting season is close.",
            "Share the grain and help sow a communal field.", "Give the travelers directions to a richer town.", "goldwraith", "meadow"),
        new("oath", "Oathfen", "The Drowned Keep", "honor", 44, 59, 49, 65, "Warden Thale",
            "A lost signet could buy a season's comfort. Its owner is a rival of this town, but a promise is a promise.",
            "Return the signet and honor the old promise.", "Entrust the signet to a neutral messenger.", "drownedking", "marsh"),
        new("frost", "Frostveil", "The Stillwater Abyss", "resolve", 19, 51, 12, 57, "Waykeeper Anja",
            "Snow has buried the mountain trail. The last supply sled is stranded, and our rescuers are exhausted.",
            "Join the rescuers and finish the journey.", "Offer supplies so the rescuers can try tomorrow.", "frostwyrm", "snow"),
        new("moss", "Mossrest", "The Forgotten Below", "humility", 14, 33, 9, 25, "Elder Moss",
            "A young apprentice has found a flaw in my oldest teaching. The village is waiting for my answer.",
            "Listen to the apprentice and learn together.", "Let the apprentice teach a separate class.", "forgotten", "woodland")
    ];

    public static readonly Creature[] Creatures =
    [
        new("rat", "Briar rat", "Beast", 1, 15, 5, 0, 10, 5, "fire", "", "Bold scavengers nesting beneath the old roads.", "#bba48a"),
        new("wolf", "Ashen wolf", "Beast", 1, 22, 7, 1, 14, 7, "fire", "", "Silver-eyed hunters driven from the deep woods.", "#b8c4cc"),
        new("slime", "Mire jelly", "Ooze", 1, 20, 6, 2, 13, 6, "frost", "poison", "A living pool of marshwater with a venomous touch.", "#8cae63"),
        new("bandit", "Road reaver", "Outlaw", 2, 30, 9, 2, 20, 15, "frost", "", "Desperate blades who claim the kingless roads.", "#c8a07b"),
        new("spider", "Thornweaver", "Beast", 2, 28, 8, 2, 20, 10, "fire", "poison", "Its silk carries the poison of the Hollow Root.", "#ad8cb5"),
        new("skeleton", "Oathless bones", "Undead", 2, 28, 9, 3, 21, 12, "radiant", "", "An ancient sentinel that has forgotten its oath.", "#dbd4b5"),
        new("wisp", "Lantern wisp", "Spirit", 2, 25, 10, 1, 23, 12, "frost", "drain", "A wandering light that drinks the warmth of spells.", "#8bd7d1"),
        new("goblin", "Cinder imp", "Fae", 3, 36, 12, 3, 28, 16, "frost", "", "A spiteful spark given shape in the buried forges.", "#dc9960"),
        new("ghoul", "Fen ghoul", "Undead", 3, 40, 11, 3, 29, 17, "radiant", "poison", "A drowned wanderer tangled in reeds and regret.", "#90a491"),
        new("sentinel", "Hollow sentinel", "Construct", 3, 45, 12, 5, 32, 20, "frost", "", "A walking suit of armor guarding a vanished court.", "#a2b3c2"),
        new("drake", "Ember drake", "Dragonkin", 4, 55, 15, 4, 40, 25, "frost", "fury", "Young fire-breathers roosting in the high crags.", "#d58b69"),
        new("shade", "Veil shade", "Spirit", 4, 47, 14, 4, 38, 23, "radiant", "drain", "A fragment of the Veil searching for a living name.", "#a895cb"),
        new("troll", "Mossback troll", "Giant", 4, 65, 15, 5, 42, 26, "fire", "regenerate", "Old as the bridges; fire stills its uncanny healing.", "#90a56b"),
        new("wyrm", "Rime serpent", "Dragonkin", 5, 64, 17, 5, 48, 30, "fire", "fury", "An ice-scaled predator from the northern depths.", "#93c5db"),
        new("rootwarden", "The Rootwarden", "Guardian", 3, 76, 11, 3, 65, 55, "fire", "regenerate", "Mercy turned to possession, binding every living root.", "#9caf70"),
        new("echo", "The Untrue Echo", "Guardian", 3, 72, 12, 3, 65, 55, "radiant", "drain", "A thousand convenient lies given a single voice.", "#b3b0df"),
        new("cinderlord", "The Cinder Lord", "Guardian", 4, 88, 14, 4, 75, 60, "frost", "fury", "The fear of failure burns in its iron heart.", "#e7a069"),
        new("ironjudge", "The Iron Judge", "Guardian", 4, 94, 13, 6, 75, 60, "frost", "", "Its scales weigh punishment, never understanding.", "#b0a7c7"),
        new("goldwraith", "The Gilded Wraith", "Guardian", 4, 86, 14, 4, 75, 65, "radiant", "drain", "A miser's dream wearing a crown of stolen sunlight.", "#e3c66e"),
        new("drownedking", "The Drowned King", "Guardian", 5, 100, 15, 5, 85, 65, "radiant", "poison", "Beneath the water, a broken promise still reigns.", "#79b5b2"),
        new("frostwyrm", "The Still Wyrm", "Guardian", 5, 105, 16, 5, 85, 70, "fire", "fury", "The temptation to stop, frozen into ancient scales.", "#aad0e1"),
        new("forgotten", "The Forgotten Sage", "Guardian", 3, 78, 12, 3, 65, 55, "radiant", "drain", "Knowledge without humility became a prison.", "#b0c294"),
        new("unmaker", "The Unmaker", "Veilborn", 8, 180, 22, 7, 200, 150, "radiant", "fury", "The emptiness between good intentions and good deeds.", "#c6a9dc")
    ];

    public static readonly Spell[] Spells =
    [
        new("spark", "Aether spark", 0, 1, "aether", "A modest arcane strike. Never costs mana."),
        new("ember", "Ember", 3, 1, "fire", "A bolt of flame. Stops regeneration for this round."),
        new("mend", "Mending light", 4, 1, "healing", "Restore 20 + twice your level in health."),
        new("ward", "Runic ward", 4, 2, "protection", "Halve incoming damage for three enemy turns."),
        new("frost", "Winter's grasp", 5, 2, "frost", "Ice damage and two turns of weakened attacks."),
        new("cleanse", "Purify", 3, 2, "healing", "Remove poison and restore 10 health."),
        new("sunlance", "Sunlance", 7, 3, "radiant", "A powerful radiant strike against the dark."),
        new("recall", "Hearthward", 9, 3, "travel", "Outside battle, return to Hearthmere's gate.")
    ];

    public static Realm Realm(string id) => Realms.First(r => r.Id == id);
    public static Creature Creature(string id) => Creatures.First(c => c.Id == id);
}
