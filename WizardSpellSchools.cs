namespace DndCharacterSheet;

internal static class WizardSpellSchools
{
    // Wizard spells of levels 1–4 in the schools used by the 2014 subclass restrictions.
    private static readonly Dictionary<string, string> Schools = new(StringComparer.OrdinalIgnoreCase);

    static WizardSpellSchools()
    {
        Add("Abjuration", "Alarm|Mage Armor|Protection from Evil and Good|Shield|Absorb Elements|Snare|" +
            "Arcane Lock|Protection from Poison|Counterspell|Dispel Magic|Glyph of Warding|Magic Circle|Nondetection|" +
            "Protection from Energy|Intellect Fortress|Banishment|Mordenkainen's Private Sanctum|Private Sanctum|Stoneskin");
        Add("Evocation", "Burning Hands|Chromatic Orb|Magic Missile|Thunderwave|Witch Bolt|Earth Tremor|Tasha's Caustic Brew|" +
            "Aganazzar's Scorcher|Continual Flame|Darkness|Gust of Wind|Melf's Acid Arrow|Acid Arrow|Scorching Ray|Shatter|Warding Wind|" +
            "Fireball|Lightning Bolt|Melf's Minute Meteors|Sending|Wall of Sand|Wall of Water|Fire Shield|Ice Storm|Otiluke's Resilient Sphere|" +
            "Resilient Sphere|Sickening Radiance|Storm Sphere|Vitriolic Sphere|Wall of Fire");
        Add("Enchantment", "Charm Person|Sleep|Tasha's Hideous Laughter|Hideous Laughter|" +
            "Crown of Madness|Hold Person|Suggestion|Tasha's Mind Whip|Enemies Abound|Charm Monster|Confusion");
        Add("Illusion", "Disguise Self|Illusory Script|Silent Image|Color Spray|" +
            "Blur|Invisibility|Magic Mouth|Mirror Image|Nystul's Magic Aura|Arcanist's Magic Aura|Magic Aura|Phantasmal Force|Shadow Blade|" +
            "Fear|Hypnotic Pattern|Major Image|Greater Invisibility|Hallucinatory Terrain|Phantasmal Killer");
    }

    internal static string? For(string spell) => Schools.GetValueOrDefault(spell);

    private static void Add(string school, string spells)
    {
        foreach (var spell in spells.Split('|'))
            Schools.Add(spell, school);
    }
}
