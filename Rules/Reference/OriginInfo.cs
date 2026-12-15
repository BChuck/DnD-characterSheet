namespace DndCharacterSheet;

internal static class OriginInfo
{
    internal sealed record Profile(string Description, string[] Traits, string? Source = null);

    private const string Guide = "Level Up: Adventurer’s Guide";
    private const string SwordCoast = "Sword Coast Adventurer’s Guide";
    private const string Tome = "Mordenkainen’s Tome of Foes";

    private static readonly Dictionary<string, Profile> Advanced = new()
    {
        ["Dragonborn"] = new("Dragonborn carry draconic power in their breath as well as their appearance. Choose the shape and damage type of your breath independently, then use your heritage gift to decide how else that power manifests.",
            ["Medium · 30 ft. walking speed", "Dragon Breath: choose a damage type and either a cone or line"], Guide),
        ["Dwarf"] = new("Dwarves are long-lived and built for hard work. A dwarf can spend part of a long rest crafting with the tools granted by Creator’s Blessing, and can carry heavy armor without losing walking speed.",
            ["Medium · 25 ft. walking speed", "60 ft. darkvision", "Heavy armor and tower shields don’t reduce your Speed", "Dwarven Toughness: +1 maximum HP per level"], Guide),
        ["Elf"] = new("Elves trace their ancestry to the twilight realms. They meditate instead of sleeping and can express their connection to magic through a gift such as telepathy, foresight, or an instinct for danger.",
            ["Medium · 30 ft. walking speed", "60 ft. darkvision", "Expertise die on saves against being charmed", "Trance; magic can’t put you to sleep"], Guide),
        ["Gnome"] = new("Gnomes have an innate talent for illusion and are unusually good at resisting magic aimed at the mind. Their Minor Illusion cantrip uses the strongest of their three mental abilities.",
            ["Small · 25 ft. walking speed", "60 ft. darkvision", "Expertise die on Intelligence, Wisdom, and Charisma saves against magic", "Minor Illusion"], Guide),
        ["Halfling"] = new("Halflings fit through the spaces of larger creatures and can keep going through terrifying situations. Their luck gives them a second chance when an attack, check, or save rolls a natural 1.",
            ["Small · 25 ft. walking speed", "Immune to the effects of frightened", "Move through larger creatures’ spaces", "Reroll natural 1s on attacks, checks, and saves"], Guide),
        ["Human"] = new("Human characters can start with an extra skill and learn new proficiencies faster during downtime. Intrepid lets them call on an expertise die when a roll matters.",
            ["Medium, or Small with Narrator approval · 30 ft. walking speed", "Fast Learner: one skill of your choice and faster training", "Intrepid: an expertise die on a roll once per short or long rest"], Guide),
        ["Orc"] = new("Orcs can lift and carry loads normally handled by Large creatures. When an orc lands a critical hit with a melee weapon, Mighty Attacks adds one more roll of the weapon’s damage die.",
            ["Medium · 30 ft. walking speed", "60 ft. darkvision", "Count as Large for carrying, pushing, dragging, and lifting", "Extra weapon die on a melee weapon critical hit"], Guide),
        ["Planetouched"] = new("A planar influence runs through your family or touched you directly. Your gift determines what that influence looks like, from celestial protection to infernal magic. All planetouched can draw on Immortal Blessing to stay on their feet.",
            ["Medium, or Small with Narrator approval · 30 ft. walking speed", "60 ft. darkvision", "Immortal Blessing: drop to 1 HP instead of 0 once per long rest"], Guide)
    };

    private static readonly Dictionary<string, Profile> Legacy = new()
    {
        ["Dragonborn"] = new("Dragonborn clans often treat a person’s deeds as a reflection on the whole family. Your draconic ancestry determines both the damage you resist and the shape and damage type of your breath weapon.",
            ["Medium · 30 ft. walking speed", "Ancestry grants one damage resistance and a matching breath weapon", "Breath weapon recharges after a short or long rest"]),
        ["Dwarf (Hill)"] = new("Hill dwarves are known for practical judgment and endurance. Dwarven Toughness adds one hit point to your maximum at 1st level and another each time you level up.",
            ["Medium · 25 ft. walking speed, even in heavy armor", "60 ft. darkvision", "Poison resistance and advantage on poison saves", "+1 maximum HP per level"]),
        ["Dwarf (Mountain)"] = new("Mountain dwarves are associated with fortified halls and demanding terrain. Their armor training is especially useful if your class starts without proficiency in light or medium armor.",
            ["Medium · 25 ft. walking speed, even in heavy armor", "60 ft. darkvision", "Poison resistance and advantage on poison saves"]),
        ["Dwarf (Duergar)"] = new("Duergar are gray dwarves shaped by life in the Underdark. Inborn magic lets you grow to fight or disappear to escape. Direct sunlight makes it harder to fight and spot threats.",
            ["60 ft. beyond ordinary dwarven darkvision (120 ft. total)", "Advantage against illusions, charm, and paralysis", "Sunlight Sensitivity", "Level 3: Enlarge yourself; level 5: Invisibility on yourself"]),
        ["Elf (Drow)"] = new("Drow grew up in the darkness of the Underdark. Their magic can light a tunnel, reveal a hidden target, or cloak an escape. Sunlight is a real drawback for a drow adventuring on the surface.",
            ["120 ft. darkvision", "Fey Ancestry and Trance", "Sunlight Sensitivity", "Dancing Lights; Faerie Fire at level 3; Darkness at level 5"]),
        ["Elf (High)"] = new("High elf traditions include both scholarly magic and martial training. A Wizard cantrip and an extra language give you ways to use that training even if you choose a noncasting class.",
            ["60 ft. darkvision", "Fey Ancestry and Trance", "One Wizard cantrip using Intelligence"]),
        ["Elf (Wood)"] = new("Wood elves are at home in forests and other wild places. Their speed and ability to hide in light natural cover suit scouts who want to move ahead without being seen.",
            ["35 ft. walking speed · 60 ft. darkvision", "Fey Ancestry and Trance", "Mask of the Wild: hide in light natural obscurement"]),
        ["Elf (Eladrin)"] = new("Eladrin are elves of the Feywild whose appearance and magic reflect a season. Fey Step gives you a short teleport, and your season determines its extra benefit once you reach level 3.",
            ["60 ft. darkvision", "Fey Step: teleport up to 30 ft. as a bonus action, once per short or long rest", "Level 3 seasonal riders can charm, frighten, move an ally, or deal fire damage"], Tome),
        ["Elf (Sea)"] = new("Sea elves make their homes underwater and are equipped to adventure above and below the surface. They breathe in both environments and can convey simple ideas to beasts with a swimming speed.",
            ["30 ft. swimming speed", "Breathe air and water", "Friend of the Sea"], Tome),
        ["Elf (Shadar-kai)"] = new("Shadar-kai are elves tied to the Shadowfell and the Raven Queen. Their blessing gives them a short escape or repositioning move that becomes a powerful defensive tool at level 3.",
            ["60 ft. darkvision", "Necrotic resistance", "Teleport up to 30 ft. as a bonus action once per long rest; from level 3, resist all damage until your next turn"], Tome),
        ["Gnome (Forest)"] = new("Forest gnomes use small illusions and familiarity with woodland creatures to keep a low profile. You can make sounds or images with Minor Illusion and communicate simple ideas to Small or smaller beasts.",
            ["Small · 25 ft. walking speed", "60 ft. darkvision", "Advantage on Intelligence, Wisdom, and Charisma saves against magic", "Minor Illusion using Intelligence"]),
        ["Gnome (Rock)"] = new("Rock gnomes are curious about how things work. Their knowledge of devices and ability to build little clockwork objects give them practical tricks for exploration and downtime.",
            ["Small · 25 ft. walking speed", "60 ft. darkvision", "Advantage on mental saves against magic", "Tinker with clockwork devices; double proficiency on relevant History checks"]),
        ["Gnome (Deep)"] = new("Deep gnomes, or svirfneblin, survive the Underdark by going unnoticed. Their superior darkvision and knack for blending into rocky terrain make them natural underground scouts.",
            ["Small · 25 ft. walking speed", "120 ft. darkvision", "Advantage on Stealth checks to hide in rocky terrain", "Advantage on mental saves against magic"]),
        ["Half-Elf"] = new("Half-elves often navigate several communities and use what they learn in one to find their footing in another. Two skill proficiencies of your choice let you cover gaps in your party or deepen a specialty.",
            ["60 ft. darkvision", "Advantage on saves against charm; magic can’t put you to sleep", "Two skill proficiencies of your choice"]),
        ["Half-Elf (Variant)"] = new("This Sword Coast variant brings a particular elven parent’s traits to the foreground. The optional heritage rules can swap Skill Versatility for a permitted trait from your elven ancestry.",
            ["60 ft. darkvision and Fey Ancestry", "Examples of ancestry traits include a High Elf cantrip or Wood Elf Fleet of Foot; check the variant with your DM"], SwordCoast),
        ["Half-Orc"] = new("Half-orcs have two reliable tools for rough fights. Once per long rest you can stay at 1 HP when a blow would drop you to 0, and critical hits with melee weapons deal an additional weapon die.",
            ["60 ft. darkvision", "Relentless Endurance: stay at 1 HP unless killed outright", "Savage Attacks: extra weapon die on melee weapon critical hits"]),
        ["Halfling (Lightfoot)"] = new("Lightfoots can use larger creatures as cover to disappear in a crowded street or on a battlefield. Like other halflings, they are nimble around larger creatures and can reroll a natural 1.",
            ["Small · 25 ft. walking speed", "Lucky and advantage on saves against fright", "Naturally Stealthy: try to hide behind a creature at least one size larger"]),
        ["Halfling (Stout)"] = new("Stout halflings have extra protection against poison. That makes them appealing if your adventures take you into places where venoms, toxic fumes, or poisoned weapons are common.",
            ["Small · 25 ft. walking speed", "Lucky and advantage on saves against fright", "Poison resistance and advantage on poison saves"]),
        ["Halfling (Ghostwise)"] = new("Ghostwise halflings are associated with close-knit communities that keep to themselves. Silent Speech lets you coordinate with an ally without making a sound.",
            ["Small · 25 ft. walking speed", "Lucky and advantage on saves against fright", "Speak telepathically to one creature within 30 ft. that shares a language"], SwordCoast),
        ["Human"] = new("Humans establish themselves in many different climates and cultures. The standard human’s broad ability increases suit characters who rely on several scores or want to round out a spread of odd scores.",
            ["Medium · 30 ft. walking speed", "Broad ability increases under the 2014 rules"]),
        ["Human (Variant)"] = new("Variant humans trade the standard human’s broad ability increases for a specialty from the start. Choose a feat to define what your character already does well at level 1.",
            ["Medium · 30 ft. walking speed", "One skill and one feat of your choice"]),
        ["Tiefling"] = new("Tieflings have an infernal legacy that can show in their appearance and magic. Fire resistance and a few innate spells are part of that inheritance, whatever your character’s beliefs or allegiances.",
            ["60 ft. darkvision", "Fire resistance", "Thaumaturgy; Hellish Rebuke at level 3; Darkness at level 5"]),
        ["Tiefling (Feral)"] = new("The feral variant shifts the standard tiefling’s ability increases toward Dexterity and Intelligence. Its infernal traits still make sense for an agile character who wants a tiefling’s inborn magic.",
            ["60 ft. darkvision", "Fire resistance", "Standard Infernal Legacy unless another approved variant replaces it"], SwordCoast),
        ["Tiefling (Variant)"] = new("Sword Coast tieflings can express their infernal ancestry through a different set of spells or through wings. The variant you agree on with your DM determines which trait replaces Infernal Legacy.",
            ["60 ft. darkvision and fire resistance", "Sourcebook variants include Devil’s Tongue, Hellfire, and Winged"], SwordCoast),
        ["Custom Lineage"] = new("Custom Lineage lets you build an ancestry concept around a level 1 feat. Decide what you look like, whether you’re Small or Medium, and whether your lineage grants darkvision or a skill.",
            ["Small or Medium · 30 ft. walking speed", "One feat of your choice", "Choose 60 ft. darkvision or a skill proficiency"], "Tasha’s Cauldron of Everything"),
        ["Warforged"] = new("Warforged are living constructs originally created for Eberron’s Last War. They can stand watch while resting, need no food or air, and incorporate armor into their bodies.",
            ["+1 Armor Class", "Poison resistance and advantage on saves against being poisoned", "Immune to disease; no need to eat, drink, or breathe", "Sentry’s Rest and Specialized Design"], "Eberron: Rising from the Last War"),
        ["Githyanki"] = new("Githyanki traditions center on travel through the Astral Plane and training for battle. Their psionics offer a free hand at a distance, a longer jump, and eventually a short teleport.",
            ["Medium · 30 ft. walking speed", "Mage Hand; Jump at level 3; Misty Step at level 5", "Innate spells use Intelligence and require no components"], Tome),
        ["Githzerai"] = new("Githzerai use mental discipline to survive Limbo and shape the chaos around them. Their defensive psionics offer Shield early and Detect Thoughts later.",
            ["Medium · 30 ft. walking speed", "Advantage on saves against charm and fright", "Mage Hand; Shield at level 3; Detect Thoughts at level 5", "Innate spells use Wisdom and require no components"], Tome)
    };

    internal static Profile? Find(string origin, bool advanced)
    {
        if (advanced && Advanced.TryGetValue(origin, out var heritage))
            return heritage;
        if (Legacy.TryGetValue(origin, out var profile))
            return profile;
        return origin switch
        {
            "Tiefling (Baalzebul)" => Tiefling("Baalzebul’s legacy favors weakening enemies through curses and poison.", "Thaumaturgy", "Ray of Sickness", "Crown of Madness"),
            "Tiefling (Dispater)" => Tiefling("Dispater’s legacy favors deception and gathering secrets.", "Thaumaturgy", "Disguise Self", "Detect Thoughts"),
            "Tiefling (Fierna)" => Tiefling("Fierna’s legacy gives you ways to influence others through enchantment.", "Friends", "Charm Person", "Suggestion"),
            "Tiefling (Glasya)" => Tiefling("Glasya’s legacy offers illusions, disguises, and a quiet escape. Its magic suits an infiltrator or scout.", "Minor Illusion", "Disguise Self", "Invisibility"),
            "Tiefling (Levistus)" => Tiefling("Levistus’s legacy brings ice magic for slowing an enemy and shielding yourself in close combat.", "Ray of Frost", "Armor of Agathys", "Darkness"),
            "Tiefling (Mammon)" => Tiefling("Mammon’s legacy gives you magic for handling, moving, and securing objects and valuables.", "Mage Hand", "Tenser’s Floating Disk", "Arcane Lock"),
            "Tiefling (Mephistopheles)" => Tiefling("Mephistopheles’s legacy offers fiery magic for close-quarters fights.", "Mage Hand", "Burning Hands", "Flame Blade"),
            "Tiefling (Zariel)" => Tiefling("Zariel’s legacy favors weapon combat through fiery and radiant smite spells.", "Thaumaturgy", "Searing Smite", "Branding Smite"),
            _ => null
        };
    }

    private static Profile Tiefling(string description, string cantrip, string third, string fifth) =>
        new(description, ["60 ft. darkvision", "Fire resistance", $"{cantrip}; {third} at level 3; {fifth} at level 5"], Tome);
}
