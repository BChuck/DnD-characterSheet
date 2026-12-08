namespace DndCharacterSheet;

internal static class SpellShopStock
{
    private static readonly (string Rarity, int Price, int SaveDc, int Attack)[] ScrollTiers =
    [
        ("Common", 10, 13, 5), ("Common", 25, 13, 5), ("Common", 75, 13, 5),
        ("Uncommon", 175, 15, 7), ("Uncommon", 500, 15, 7), ("Rare", 1250, 17, 9),
        ("Rare", 3000, 17, 9), ("Very Rare", 8000, 18, 10), ("Very Rare", 20000, 18, 10),
        ("Legendary", 55000, 19, 11)
    ];

    private static readonly (string Name, int Value, string Usage)[] Components =
    [
        ("Diamond", 300, "Revivify consumes this diamond. Its value as a spell component is 300 gp."),
        ("Diamond", 500, "Raise Dead consumes this diamond. Its value as a spell component is 500 gp."),
        ("Diamond", 1000, "Resurrection consumes this diamond. Its value as a spell component is 1,000 gp."),
        ("Diamonds", 25000, "True Resurrection consumes this parcel of diamonds."),
        ("Diamond dust", 100, "Greater Restoration consumes one 100 gp portion of diamond dust."),
        ("Diamond dust", 25, "Nondetection consumes one 25 gp portion of diamond dust."),
        ("Incense and powdered diamond for Glyph of Warding", 200, "Glyph of Warding consumes this set of materials."),
        ("Diamond for Chromatic Orb", 50, "Chromatic Orb uses a diamond valued at 50 gp or more. The spell leaves the diamond intact."),
        ("Pearl", 100, "Identify uses a pearl valued at 100 gp or more alongside an owl feather. The spell leaves the pearl intact."),
        ("Incense, charcoal, and herbs for Find Familiar", 10, "Find Familiar consumes this set of supplies. A brazier is used for the ritual."),
        ("Gold dust", 25, "Arcane Lock consumes this portion of gold dust."),
        ("Powdered silver", 25, "Ceremony consumes this portion of powdered silver."),
        ("Ruby dust", 50, "Continual Flame consumes this portion of ruby dust."),
        ("Ruby dust", 1500, "Forcecage requires a portion of ruby dust of this value. Consult the selected version of the spell for whether it is consumed."),
        ("Gold-inlaid vial for Summon Elemental", 400, "Summon Elemental uses a gold-inlaid vial with air, a pebble, ash, and water."),
        ("Jade circlet", 1500, "Shapechange uses a jade circlet valued at 1,500 gp or more.")
    ];

    internal static IEnumerable<StoreItem> Reagents() => Components.Select(component =>
        new StoreItem($"{component.Name} ({component.Value:N0} gp value)", "Spell reagent", "", "Standard", component.Value,
            false, 0, component.Usage, "Spell material components"));

    internal static IEnumerable<StoreItem> Scrolls(bool advanced, HashSet<string> books)
    {
        var spells = CharacterOptions.AvailableClasses(advanced, books)
            .SelectMany(option => SpellCatalog.For(option.DisplayName(advanced), advanced, books))
            .DistinctBy(spell => spell.Name, StringComparer.OrdinalIgnoreCase)
            .Where(spell => spell.Level is >= 0 and <= 9);
        foreach (var spell in spells)
        {
            var tier = ScrollTiers[spell.Level];
            var level = spell.Level == 0 ? "Cantrip" : $"Level {spell.Level}";
            var info = SpellDetails.For(spell.Name, spell, advanced, books);
            var casting = string.Join(" · ", info.Benefits.Where(fact =>
                fact.StartsWith("Casting time:", StringComparison.OrdinalIgnoreCase) ||
                fact.StartsWith("Range:", StringComparison.OrdinalIgnoreCase) ||
                fact.StartsWith("Duration:", StringComparison.OrdinalIgnoreCase)));
            var description = $"{level} spell scroll. Scroll save DC {tier.SaveDc}; spell attack +{tier.Attack}. " +
                "Single use. Check whether your class can read the scroll and whether casting requires a spellcasting ability check. " +
                "The listed price is the base scroll price. The DM can include costly materials using a price override.";
            if (casting.Length > 0)
                description += $" {casting}.";
            var effect = info.Benefits.FirstOrDefault(fact => fact.StartsWith("Effect:", StringComparison.OrdinalIgnoreCase));
            if (effect is not null)
                description += $" {effect}";
            yield return new($"Spell Scroll: {spell.Name}", "Scroll", level, tier.Rarity, tier.Price, false, 313,
                description, "Trials & Treasures");
        }
    }
}
