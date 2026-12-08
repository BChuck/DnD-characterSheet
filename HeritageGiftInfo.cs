namespace DndCharacterSheet;

internal static class HeritageGiftInfo
{
    private const string Guide = "Level Up: Advanced 5e Adventurer’s Guide";
    private sealed record Gift(string Heritage, string Name, string Pages, string Description, params string[] Benefits);

    private static readonly Gift[] Gifts =
    [
        new("Dragonborn", "Draconic Armor", "28", "Hardened scales and retractable claws give you natural weapons and protection.",
            "Claws: Unarmed strikes deal 1d4 + Strength modifier slashing damage. Extending or retracting your claws takes no action.",
            "Resist the damage type of your Dragon Breath.",
            "While unarmored, your AC is 13 + Dexterity modifier. You can still use a shield."),
        new("Dragonborn", "Draconic Fins", "28", "Your body is adapted to swimming and seeing underwater.",
            "Swim speed 30 feet. You can hold your breath for up to 15 minutes.",
            "Darkvision 60 feet, extending to 120 feet underwater.",
            "While unarmored, your AC is 12 + Dexterity modifier. You can still use a shield."),
        new("Dragonborn", "Draconic Wings", "28–29", "Your wings let you take flight, though staying airborne tires you.",
            "Fly speed 30 feet while you aren’t wearing medium or heavy armor.",
            "Gain one level of fatigue whenever you spend three full consecutive rounds airborne without landing. A short or long rest removes fatigue gained this way."),
        new("Dwarf", "Dwarven Stability", "30", "You are difficult to topple or shove.",
            "Resist poison damage and gain an expertise die on saves against poison.",
            "Gain an expertise die on saves against being knocked prone or shoved."),
        new("Dwarf", "Dwarven Toughness", "31", "A burst of resilience helps you take a hit.",
            "As a bonus action, gain 1d10 + your level in temporary hit points for one minute. Use once per long rest.",
            "Resist poison damage and gain an expertise die on saves against poison."),
        new("Elf", "Mystic Rapport", "33", "Your sensitivity to magic lets you reach out mentally.",
            "Gain Arcana proficiency.",
            "Send telepathic messages within 30 feet to targets who share a language with you. They gain no ability to reply telepathically."),
        new("Elf", "Prescient Vision", "33", "Glimpse a possible future and use it to change a roll.",
            "As a bonus action, roll and record a d20. Before the end of your next short or long rest, use your reaction to replace the final d20 on an attack, save, or check by a creature you can see within 60 feet.",
            "The replacement leaves expertise dice in place. After using the feature, finish a short or long rest before using it again."),
        new("Elf", "Preternatural Awareness", "33", "Keen senses and an instinct for danger keep you alert.",
            "Gain Perception proficiency and add your Wisdom modifier to initiative rolls.",
            "You can’t be surprised while conscious, including during Trance."),
        new("Gnome", "Gnomish Agility", "36", "You are skilled at dodging larger opponents.",
            "Gain +1 AC against creatures in a size category larger than yours."),
        new("Gnome", "Into Mist", "36", "Disappear briefly to escape notice or recover after being hit.",
            "Become invisible as a bonus action or as a reaction immediately after taking damage. It lasts until the end of your next turn.",
            "It ends early if you attack, deal damage, cast a spell, or force a saving throw. Recharge on a short or long rest."),
        new("Halfling", "Burrowing Claws", "37–38", "Shovel-like claws let you dig through loose ground and double as natural weapons.",
            "Burrow 10 feet through nonmagical sand, loose earth, loamy soil, mud, or snow. You can’t burrow through solid rock.",
            "Digging a supported 5-foot-square tunnel in earth, soil, or snow slows you to 5 feet every 15 minutes.",
            "Claw strikes deal 1d4 + Strength modifier slashing damage."),
        new("Halfling", "Tuft Feet", "38", "Large, calloused feet keep you steady and protect you from hazards underfoot.",
            "Gain an expertise die on checks and saves to resist being knocked prone.",
            "You are immune to damage from sharp terrain hazards and ignore difficult terrain they cause. Other difficult terrain reduces your movement speed by 5 feet rather than halving it."),
        new("Halfling", "Twilight-Touched", "38", "See in darkness and reach out to others without speaking aloud.",
            "Darkvision 30 feet.",
            "Communicate telepathically with one visible creature at a time within 30 feet that shares a language with you."),
        new("Human", "Diehard Survivor", "40", "Endure scarce supplies and stay alive longer when brought down.",
            "Go without Supply for a number of days equal to your Constitution modifier without gaining fatigue. Afterwards, you need twice the Supply for the same number of days.",
            "You die after four failed death saves instead of three."),
        new("Human", "Ingenious Focus", "40", "Intense concentration helps you maintain spells and perform reliable work in your field.",
            "Immediately reroll a failed Constitution save to maintain concentration and use the new result. Uses equal your Intelligence modifier (minimum one), restored on a long rest.",
            "Choose two proficient tools or one proficient skill from Animal Handling, Arcana, Culture, Engineering, History, Medicine, Nature, or Religion. On checks with those choices, you may treat a natural d20 roll below 10 as 10."),
        new("Human", "Spirited Traveler", "40", "You excel at running past danger and resisting travel fatigue.",
            "When you Dash, your movement that turn doesn’t provoke opportunity attacks. During that movement gain an expertise die on Acrobatics checks to avoid hazards and on Dexterity saves. Recharge on a short rest.",
            "Ignore the first level of fatigue you would gain between long rests, except fatigue from finishing a long rest without Supply.",
            "Gain an expertise die on saves against fatigue from marching more than eight hours."),
        new("Orc", "Acclimatized", "42–43", "Your family’s home terrain shapes how you travel and what damage you can withstand.",
            "Choose Arctic, Desert, Mountain, or Swamp. Ignore natural difficult terrain of that type and gain an expertise die on Survival checks there.",
            "Resistance by terrain: Arctic grants cold, Desert fire, Mountain lightning, and Swamp poison."),
        new("Orc", "Ancestral Blessing", "43", "Your ancestors’ blessing grants divine protection and magic.",
            "Resist radiant damage. Know the Resistance cantrip and cast Shield once per long rest."),
        new("Orc", "Magic Adept", "43", "Innate magic gives you access to Wizard spells.",
            "Choose one Wizard cantrip now.",
            "At level 3, choose a 1st- or 2nd-level Wizard spell to cast once per long rest without material components. A 1st-level choice can be cast at 2nd level if the spell allows.",
            "Use the spellcasting ability of your highest-level spellcasting class, or Charisma if you have none."),
        new("Planetouched", "Aasimar", "45–46", "Celestial ancestry grants protective and restorative gifts.",
            "Resist radiant damage, know Guidance, and speak, read, write, and sign Celestial.",
            "As an action, touch a willing creature to restore hit points equal to your level. Use once per long rest."),
        new("Planetouched", "Tiefling", "46", "Infernal ancestry grants fire resistance and magic.",
            "Resist fire damage and know Produce Flame. Charisma is your spellcasting ability for these spells.",
            "At level 3, cast Arcane Riposte once per long rest, dealing fire damage only. At level 5, cast Heat Metal once per long rest without material components.")
    ];

    internal static string[] Options(string heritage) =>
        Gifts.Where(gift => gift.Heritage == heritage).Select(gift => gift.Name).ToArray();

    internal static ChoiceInfo Describe(string name)
    {
        var gift = Gifts.FirstOrDefault(gift => gift.Name == name);
        return gift is null
            ? new("Heritage Gift", "Choose one gift in addition to the traits your heritage already grants. The gift can add defenses, movement, spells, or another ability.", [], Guide + " · p. 23")
            : new(gift.Name, gift.Description, gift.Benefits, $"{Guide} · pp. {gift.Pages}");
    }

    internal static ChoiceInfo DescribeTerrain(string terrain)
    {
        var resistance = terrain switch
        {
            "Arctic" => "Cold",
            "Desert" => "Fire",
            "Mountain" => "Lightning",
            "Swamp" => "Poison",
            _ => ""
        };
        return resistance.Length == 0 ? Describe("Acclimatized")
            : new(terrain, "This terrain reflects where your family learned to thrive.",
                [$"Resist {resistance.ToLowerInvariant()} damage.", "Ignore natural difficult terrain of this type and gain an expertise die on Survival checks there."],
                Guide + " · p. 43");
    }
}
