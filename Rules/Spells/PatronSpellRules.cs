namespace DndCharacterSheet;

internal static class PatronSpellRules
{
    private static readonly Dictionary<string, string[]> Expanded = new()
    {
        ["The Archfey"] = ["Faerie Fire|Sleep", "Calm Emotions|Phantasmal Force", "Blink|Plant Growth", "Dominate Beast|Greater Invisibility", "Dominate Person|Seeming"],
        ["The Fiend"] = ["Burning Hands|Command", "Blindness/Deafness|Scorching Ray", "Fireball|Stinking Cloud", "Fire Shield|Wall of Fire", "Flame Strike|Hallow"],
        ["The Great Old One"] = ["Dissonant Whispers|Hideous Laughter", "Detect Thoughts|Phantasmal Force", "Clairvoyance|Sending", "Dominate Beast|Black Tentacles", "Dominate Person|Telekinesis"],
        ["The Fathomless"] = ["Create or Destroy Water|Thunderwave", "Gust of Wind|Silence", "Lightning Bolt|Sleet Storm", "Control Water|Summon Elemental", "Bigby's Hand|Cone of Cold"],
        ["The Celestial"] = ["Cure Wounds|Guiding Bolt", "Flaming Sphere|Lesser Restoration", "Daylight|Revivify", "Guardian of Faith|Wall of Fire", "Flame Strike|Greater Restoration"],
        ["The Hexblade"] = ["Shield|Wrathful Smite", "Blur|Branding Smite", "Blink|Elemental Weapon", "Phantasmal Killer|Staggering Smite", "Banishing Smite|Cone of Cold"],
        ["The Undying"] = ["False Life|Ray of Sickness", "Blindness/Deafness|Silence", "Feign Death|Speak with Dead", "Aura of Life|Death Ward", "Contagion|Legend Lore"],
        ["The Genie"] = ["Detect Evil and Good", "Phantasmal Force", "Create Food and Water", "Phantasmal Killer", "Creation", "Wish"],
        ["Dao"] = ["Sanctuary", "Spike Growth", "Meld into Stone", "Stone Shape", "Wall of Stone"],
        ["Djinni"] = ["Thunderwave", "Gust of Wind", "Wind Wall", "Greater Invisibility", "Seeming"],
        ["Efreeti"] = ["Burning Hands", "Scorching Ray", "Fireball", "Fire Shield", "Flame Strike"],
        ["Marid"] = ["Fog Cloud", "Blur", "Sleet Storm", "Control Water", "Cone of Cold"],
        ["Bewilderment"] = ["Color Spray|Sleep", "Levitate|Seed Bomb", "Glyph of Warding|Wind Wall", "Confusion|Polymorph", "Insect Plague|Mislead"],
        ["Darkness"] = ["Detect Poison and Disease|Inflict Wounds", "Acid Arrow|Blindness/Deafness", "Bestow Curse|Phantom Steed", "Black Tentacles|Blight", "Cloudkill|Contagion"],
        ["Fire"] = ["Burning Hands|Fog Cloud", "Flaming Sphere|Scorching Ray", "Darklight|Fireball", "Fire Shield|Wall of Fire", "Conjure Elemental|Flame Strike"],
        ["Mobility"] = ["Feather Fall|Thunderwave", "Blur|Mirror Image", "Blink|Whirlwind Kick", "Freedom of Movement|Greater Invisibility", "Storm Kick|Tree Stride"],
        ["Psionics"] = ["Command|Dramatic Sting", "Detect Thoughts|Enthrall", "Nondetection|Sending", "Dominate Beast|Resilient Sphere", "Dominate Person|Modify Memory"],
        ["Stars"] = ["Bane|Guiding Bolt", "Moonbeam|Silence", "Aspect of the Moon|Daylight", "Accelerando|Locate Creature", "Antilife Shell|Wall of Force"]
    };

    internal static readonly string[] NativeLists = ["Bewilderment", "Darkness", "Fire", "Mobility", "Psionics", "Stars"];

    internal static bool NativePatron(string archetype) => archetype is "Alienist" or "Diabolist" or "Spellbound";

    internal static IEnumerable<SpellCatalog.Spell> For(string archetype, bool advanced, HashSet<string> books, string? patronList, string? genie)
    {
        var groups = Expanded.GetValueOrDefault(NativePatron(archetype) ? patronList ?? "" : archetype) ?? [];
        var names = groups.SelectMany(group => group.Split('|')).ToList();
        if (archetype == "The Genie" && genie is not null && Expanded.TryGetValue(genie, out var list))
            names.AddRange(list);
        foreach (var name in names)
        {
            var level = SpellDetails.LevelFor(name, advanced, books);
            var canonicalName = level is not null ? name : name switch
            {
                "Hideous Laughter" => "Tasha's Hideous Laughter",
                "Black Tentacles" => "Evard's Black Tentacles",
                "Acid Arrow" => "Melf's Acid Arrow",
                "Resilient Sphere" => "Otiluke's Resilient Sphere",
                _ => name
            };
            level ??= SpellDetails.LevelFor(canonicalName, advanced, books);
            if (level is { } rank)
                yield return new(canonicalName, rank, "Patron expanded spell list");
        }
    }
}
