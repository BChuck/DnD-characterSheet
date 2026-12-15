namespace DndCharacterSheet;

internal static class StoreItemCurses
{
    private const string RemoveCurse = "Be targeted by Remove Curse or equivalent magic.";
    private const string Adjudicated = "Confirm with the DM that the effect has ended.";

    internal static ItemCurse? Find(string name, string choice) => name switch
    {
        "Armor of Vulnerability" => new(CurseTrigger.Attuned, false, false, true,
            "The curse persists even when the armor is taken off. You are vulnerable to the physical damage types the armor does not resist.",
            RemoveCurse, Vulnerabilities: PhbDomainRules.WeaponDamage.Contains(choice, StringComparer.OrdinalIgnoreCase)
                ? string.Join(", ", PhbDomainRules.WeaponDamage.Where(type => !type.Equals(choice, StringComparison.OrdinalIgnoreCase))) : ""),
        "Demon Armor" => new(CurseTrigger.Equipped, true, true, true,
            "The armor cannot be taken off. You have disadvantage on attacks and saving throws against demons.", RemoveCurse),
        "Berserker Axe" => new(CurseTrigger.Attuned, false, true, true,
            "Keep the axe within reach. Other weapons have disadvantage unless the nearest known foe is at least 60 feet away. Taking hostile damage calls for a DC 15 Wisdom save against going berserk.", RemoveCurse),
        "Shield of Missile Attraction" => new(CurseTrigger.Attuned, false, false, true,
            "Ranged weapon attacks targeting someone within 10 feet of you target you instead. Taking off the shield does not end the curse.", RemoveCurse),
        "Necklace of Hunger" => new(CurseTrigger.EquippedAndAttuned, false, false, false,
            "While wearing the attuned necklace, you have disadvantage on Charisma checks and beasts are hostile to you.",
            "Take off the necklace or end attunement, or confirm the DM cleared the effect.", EndsWithTrigger: true),
        "The Traveling Chest" => new(CurseTrigger.Attuned, false, true, true,
            "The chest follows you across planes and you cannot voluntarily end its attunement.",
            "Confirm the DM has ended the chest’s bond."),
        "Skrivena Moc, Whispering Blade" => new(CurseTrigger.Equipped, true, true, false,
            "The blade cannot be dropped once wielded. Lose 1d4 Charisma each week until it is detached. Thereafter regain 1 Charisma per long rest.",
            "Confirm the blade has been detached under the DM’s ruling."),
        "Draconic Diorama" => Manual("Carrying the diorama compels you to amass wealth. A DC 13 Charisma save is needed to willingly part with it.",
            "Succeed on the DC 13 Charisma save to part with it, or confirm the compulsion has ended.", lockInventory: true),
        "Unliving Rune" => Manual("While attached, you register as undead and rise as a zombie 1d4 rounds after death. It consumes one Hit Die use at dawn.",
            "Peel off the rune during a short rest and take 1d6 necrotic damage, or confirm it was otherwise removed.", lockInventory: true),
        "Air Charm" => Consumed("Releasing the charm attracts a djinni seeking a favor."),
        "Earth Charm" => Consumed("Releasing the charm attracts a dao demanding your service."),
        "Fire Charm" => Consumed("Releasing the charm attracts an efreeti demanding a gift."),
        "Water Charm" => Consumed("Releasing the charm attracts a marid or water elemental seeking to recruit you."),
        "Scrap of Forbidden Text" => Consumed("Eating the scrap draws the attention of an aberration with its own plans."),
        "Archaic Creed" => Manual("The fiend that wrote the creed can observe through its summoned familiar and command it while you sleep or are unconscious."),
        "Borrower’s Bookmark" => Manual("Books sent away with the bookmark go to an entity that learns their contents, your identity, and your location."),
        "Enchanted Music Sheet" => Manual("While you have temporary HP from the music, saves against charm and fright from celestials, fiends, and fey have disadvantage. Empowering the music can attract a fey."),
        "Star Heart" => Manual("Each clone can develop complications. Roll on the Star Heart Clone table after creating one."),
        "Deck of Many Things" => Manual("Apply this only if a drawn card curses you. Record the card and use its specific ending condition."),
        _ => null
    };

    private static ItemCurse Manual(string description, string removal = Adjudicated, bool lockInventory = false) =>
        new(CurseTrigger.Manual, false, lockInventory, false, description, removal);

    private static ItemCurse Consumed(string description) =>
        new(CurseTrigger.Consumed, false, false, false, description, Adjudicated);
}
