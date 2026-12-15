namespace DndCharacterSheet;

internal static class ClassMechanicsInfo
{
    private const string A5e = "Level Up: Adventurer’s Guide · Sorcerer, pp. 252–265";
    private const string Phb = "Player’s Handbook (2014) · Sorcerer, pp. 99–104";
    private const string Tasha = "Tasha’s Cauldron of Everything · Artificer, pp. 9–23";

    private static readonly Dictionary<string, string> Sorcery = new()
    {
        ["Blizzard"] = "When a creature you can see takes cold damage from your spell, spend 1 sorcery point to reduce its movement speeds by 10 feet for a number of rounds equal to the spell level (minimum 1).",
        ["Corrosion"] = "Spend 1 sorcery point when you cast an acid spell. One visible creature damaged by it takes a −2 penalty to AC until the end of your next turn.",
        ["Hurricane"] = "Lightning and thunder both qualify. Spend 1 point when casting either type to force Large or smaller creatures within 5 feet to make a Strength save or be pushed 10 feet and knocked prone.",
        ["Inferno"] = "Spend 1 point when casting fire magic to set one visible creature damaged by the spell ablaze. It takes 2d4 ongoing fire damage for rounds equal to the spell level or until it takes an action to extinguish the flames.",
        ["Venom"] = "Spend 1 point when casting a poison spell to deal half damage through immunity and full damage through resistance.",
        ["Evolving Blizzard"] = "Spend 1 point when casting a leveled cold spell to gain 1d6 temporary HP per spell level for 1 hour. While those points last, a creature hitting you with a melee weapon attack takes 1d10 cold damage.",
        ["Evolving Corrosion"] = "Spend 1 point when casting a leveled acid spell to create a 10-foot-radius acid pool centered on its target or origin. It is difficult terrain and deals 2d8 acid damage to creatures ending their turn there. It lasts 1 minute or until dismissed as a bonus action.",
        ["Evolving Hurricane"] = "Spend 1 point when casting a leveled thunder or lightning spell to create a moving 15-foot-radius storm around you. It heavily obscures the area and creates difficult terrain, which you ignore. Spend another point at the end of each subsequent turn to maintain it.",
        ["Evolving Inferno"] = "Spend 1 point when casting a leveled fire spell to hold a flame for up to 1 minute. As an action, throw it at a visible target within 30 feet with a ranged spell attack. It deals 1d8 fire damage per original spell level on a hit.",
        ["Evolving Venom"] = "Spend 1 point when casting a poison spell to give one visible creature it damages 2d6 ongoing poison damage for 1 minute. A creature can end it with an action and a Medicine check against your spell save DC.",
        ["All Eyes"] = "Gain an expertise die on Performance and Persuasion. As a bonus action, spend 1 point to draw notice within 60 feet and be heard over the commotion. In combat you may make a Charisma check as part of that bonus action.",
        ["Daunting Energy"] = "Gain an expertise die on Intimidation checks. Spend 1 point to immediately reroll a failed check or save against intimidation or an effect that would frighten you.",
        ["Unsuspecting"] = "Gain an expertise die on Deception. Spend 1 point to reroll a failed Deception check against a humanoid. On success it remembers your revised story. On failure, spellcasters who saw the exchange recognize the attempt.",
        ["Deep Font"] = "Once per long rest, finish a short rest and expend Hit Dice up to your Charisma modifier. Regain 2 sorcery points for each die spent this way.",
        ["Patient Aptitude"] = "Learn rituals from any spell list up to your Charisma modifier, at levels for which you have slots. You cast them as rituals only. They do not count against spells known. Replace one when you gain a Sorcerer level.",
        ["Prodigious Innovator"] = "Learn three cantrips from any spell list. They do not count against your normal cantrips known.",
        ["Larger Than Life"] = "Gain advantage on Intimidation checks that threaten someone with your magic. After failure, the benefit requires an unmistakable display of power to return. Features that size you up overestimate your danger.",
        ["Nobody’s Fool"] = "Add Charisma to Insight. As an action, spend 1 point to create a 10-foot aura for 10 minutes. Creatures have disadvantage on Deception checks to lie or conceal the truth, and blurt out something unintended when they fail.",
        ["Otherworldly"] = "Choose three from aberration, celestial, dragon, elemental, fey, fiend, and undead. Gain advantage on first-impression Charisma checks and communicate simple concepts with those types. Spend 2 points and meditate for 1 minute to become one of those types for 1 hour.",
        ["Draw Nourishment"] = "Spend 3 points before eating a pound of organic matter to gain 1 Supply. Poisonous material is still poisonous.",
        ["Hot Air"] = "While you have sorcery points, halve your weight and falling damage. You float on water when carrying less than a quarter of your maximum equipment load.",
        ["Lingering Touch"] = "Touch a shed part of a creature to instantly attune to it like a magic item. If you later see the creature while carrying the part and attuned to it, recognize its origin and end that attunement.",
        ["Retrace"] = "Meditate for 1 minute to perfectly retrace your steps from the past 4 hours.",
        ["Mage Hunter"] = "Use Charisma for checks to track creatures that can cast at least one spell.",
        ["Magnetic Step"] = "Move along vertical surfaces at half Speed without a check. You fall if you end your turn unsupported.",
        ["Strange Traces"] = "Spend 1 point while traveling to obscure your group’s trail for 1 hour. Pursuers have disadvantage on Survival checks to follow it and become lost on failure.",
        ["Ominous Insight"] = "Reroll a failed Arcana, History, Nature, or Religion check. If the reroll fails, suffer disadvantage on Intelligence checks and lose access to this feature until a short rest.",
        ["Wode Sense"] = "While traveling, notice illusory terrain or magic that causes you to become lost within 1 minute.",
        ["Ignore difficult terrain"] = "Ignore difficult terrain while this boon is active.",
        ["Ignore extreme conditions"] = "Ignore extreme heat, extreme cold, and high altitude while this boon is active.",
        ["Swim speed"] = "Gain a swim speed equal to your Speed.",
        ["Climb without checks"] = "Climb difficult surfaces, including ceilings, without an ability check.",
        ["Flight for 1 sorcery point"] = "Spend 1 sorcery point for a fly speed equal to your Speed for 1 hour."
    };

    private static readonly Dictionary<string, string> Infusions = new()
    {
        ["Armor of Magical Strength"] = "Armor, attunement. Six charges. Spend one to add Intelligence to a Strength check or save, or use your reaction and one charge to avoid being knocked prone. Regains 1d6 at dawn.",
        ["Enhanced Arcane Focus"] = "Rod, staff, or wand, attunement. While holding it, gain +1 on spell attacks and ignore half cover on spell attacks. The bonus becomes +2 at Artificer 10.",
        ["Enhanced Defense"] = "Armor or shield. Gives +1 AC while worn or wielded, rising to +2 at Artificer 10.",
        ["Enhanced Weapon"] = "Simple or martial weapon. Gain +1 to attack and damage with it, rising to +2 at Artificer 10.",
        ["Homunculus Servant"] = "Use a gem or crystal worth at least 100 gp as its heart. It acts after you, Dodges unless commanded with your bonus action, and can use its reaction to deliver your touch spell within 120 feet. Mending restores 2d6 HP.",
        ["Mind Sharpener"] = "Armor or robes. Four charges. When you fail a concentration save, use a reaction and a charge to succeed. Regains 1d4 charges at dawn.",
        ["Repeating Shot"] = "Ammunition weapon, attunement. Gain +1 to ranged attack and damage, ignore loading, and create temporary magical ammunition if the weapon is unloaded.",
        ["Returning Weapon"] = "Simple or martial thrown weapon. Gain +1 to attack and damage. It returns to your hand immediately after a ranged attack.",
        ["Boots of the Winding Path"] = "Boots, attunement, Artificer 6. As a bonus action, teleport up to 15 feet to an unoccupied space you can see that you occupied earlier this turn.",
        ["Radiant Weapon"] = "Weapon, attunement, Artificer 6. Gain +1 to attack and damage. Toggle bright light in a 30-foot radius as a bonus action. After a hit against you, react and spend one of four charges to blind the attacker until the end of its next turn on a failed Constitution save. Regains 1d4 at dawn.",
        ["Repulsion Shield"] = "Shield, attunement, Artificer 6. Gain an additional +1 AC. After a melee hit against you, react and spend one of four charges to push the attacker up to 15 feet away. Regains 1d4 at dawn.",
        ["Resistant Armor"] = "Armor, attunement, Artificer 6. Choose acid, cold, fire, force, lightning, necrotic, poison, psychic, radiant, or thunder when infusing it. The wearer resists that type.",
        ["Helm of Awareness"] = "Helmet, attunement, Artificer 10. Gain advantage on initiative and cannot be surprised while conscious.",
        ["Arcane Propulsion Armor"] = "Armor, attunement, Artificer 14. Gain 5 feet of walking speed and gauntlets dealing 1d8 force with thrown range 20/60. Thrown gauntlets return. The armor replaces missing limbs and can’t be removed against your will."
    };

    internal static ChoiceInfo? Selection(bool advanced, string label, string value)
    {
        if (advanced && ClericRules.SelectionInfo(label, value) is { } cleric)
            return cleric;
        if (advanced && (label is "Manifestation" or "Evolving Manifestation" or "Latent Power" or "Arcane Refinement" or
            "Rapturous Presence" or "All Terrains" || label.StartsWith("Arcane Innovation ", StringComparison.Ordinal)) &&
            Sorcery.TryGetValue(value, out var rule))
        {
            if (label is "Manifestation" or "Evolving Manifestation" && !value.StartsWith("Evolving ", StringComparison.Ordinal))
                rule = "When casting an acid, cold, fire, lightning, poison, or thunder spell, you may change its damage to this manifestation’s type. " + rule;
            if (label == "All Terrains")
                rule += " You may switch boons when you finish a long rest.";
            return new(value, rule, [], A5e);
        }
        if (label == "Dragon Ancestor")
        {
            var type = value switch
            {
                "Black" or "Copper" => "acid", "Blue" or "Bronze" => "lightning",
                "Brass" or "Gold" or "Red" => "fire", "Green" => "poison", "Silver" or "White" => "cold", _ => ""
            };
            if (type.Length > 0)
                return new(value, $"Your ancestry is associated with {type} damage for Elemental Affinity at Sorcerer level 6. Learn Draconic and double your proficiency bonus on eligible Charisma checks when interacting with dragons.", [], Phb);
        }
        if (label == "Divine Magic affinity" && ArtificerSorcererRules.DivineAffinitySpell(value) is { } spell)
            return new(value, $"Learn {spell} as an extra Sorcerer spell. If you replace it later, choose a Cleric spell. You may also choose Cleric spells when learning or replacing Sorcerer spells.", [], "Xanathar’s Guide to Everything · Divine Soul");
        if (label == "Armor Model")
            return ArmorModel(value);
        if (label.StartsWith("Artificer infusion ", StringComparison.Ordinal))
        {
            if (Infusions.TryGetValue(value, out rule))
                return new(value, rule, [], Tasha);
            const string replicate = "Replicate Magic Item: ";
            if (value.StartsWith(replicate, StringComparison.Ordinal))
                return ReplicatedItem(value, value[replicate.Length..]);
        }
        return null;
    }

    private static ChoiceInfo? ArmorModel(string value) => value switch
    {
        "Guardian" => new(value, "Your thunder gauntlets deal 1d8 thunder. A creature you hit has disadvantage attacking anyone but you until your next turn. As a bonus action, gain temporary HP equal to Artificer level, proficiency bonus uses per long rest.", ["Use Intelligence for the armor weapon’s attack and damage rolls."], Tasha),
        "Infiltrator" => new(value, "Your Lightning Launcher has range 90/300 and deals 1d6 lightning, plus 1d6 once per turn when you hit. Gain 5 feet of walking speed and advantage on Stealth.", ["Use Intelligence for the armor weapon’s attack and damage rolls."], Tasha),
        _ => null
    };

    private static ChoiceInfo ReplicatedItem(string title, string item)
    {
        var description = item switch
        {
            "Alchemy Jug" => "Name one supported liquid as an action. The jug can then dispense up to that liquid’s daily limit until the next dawn.",
            "Cap of Water Breathing" => "While wearing it underwater, use its command word as an action to create an air bubble around your head. It lasts until you remove the cap, leave the water, or dismiss it.",
            "Sending Stones" => "Touch one of the paired stones and use an action to cast Sending to the other bearer. The pair regains this use at dawn.",
            "Cloak of the Manta Ray" => "Pull the hood up to breathe underwater and gain a 60-foot swim speed. Raising or lowering the hood takes an action.",
            "Gloves of Thievery" => "Gain +5 to Sleight of Hand and Dexterity checks to pick locks while wearing the gloves.",
            "Quiver of Ehlonna" => "The compartments hold up to 60 arrows or similar objects, 18 javelins or similar objects, and six long objects such as bows or staves. The quiver weighs 2 pounds regardless of contents.",
            _ => StoreCatalog.MagicItemDescription(item)
        };
        return new(title, description ?? $"Create a magical {item} by infusing an eligible object at the end of a long rest.",
            ["Uses one active infusion. Follow the item’s attunement requirements."], Tasha);
    }

    internal static ChoiceInfo? Gain(bool advanced, string className, string name)
    {
        if (ClassFeatureDetails.Find(advanced, className, name) is { } detail)
            return detail;

        var text = className switch
        {
            "Cleric" => name switch
            {
                "Spellcasting" => "Wisdom determines your spell save DC and spell attack bonus. After a long rest, prepare Cleric level + Wisdom modifier spells, minimum one. You can use a holy symbol as a focus and cast prepared Cleric rituals without a slot." +
                    (advanced ? " You know Thaumaturgy and can cast Ceremony as a ritual without preparing it." : ""),
                "Channel Divinity (2/rest)" => "You now have two Channel Divinity uses per short or long rest, shared across all your options.",
                "Channel Divinity (3/rest)" => "You now have three Channel Divinity uses per short or long rest, shared across all your options.",
                "Destroy Undead improvement" => "When an undead fails its Turn Undead save, it is destroyed at CR 1 or lower at Cleric 8, CR 2 at 11, CR 3 at 14, and CR 4 at 17.",
                "Divine Intervention improvement" => "At Cleric 20, intervention succeeds automatically. After it succeeds, wait seven days before using it again.",
                "Defensive Blessing" => "Choose how you defend yourself. Armor of Conviction offers unarmored AC and Shield of Faith. Sacred Archery trains ranged martial weapons. Spirit Soldier grants armor and shield proficiency.",
                "Sacred Call" => "Choose Clerical Charisma, Ordination, or Zeal of the Convert for benefits when preaching, dealing with your faith’s followers, or persuading the devout.",
                "Principle of Devotion" => "Choose a restriction that expresses your faith and grants a corresponding benefit. The options modify checks, saves, resting, or magic.",
                "Sign of Faith" => "Choose a spiritual gift such as an expertise die, a limited spell or healing benefit, or a supernatural sense. Gain another sign at Cleric levels 7, 11, 15, and 20.",
                "Sacred Office" => "Choose a role that grants a social benefit and may grant one or more skill specialties.",
                "Empowered Turning" => "Choose to command or destroy turned creatures, or extend Turn Undead to another creature type or alignment trait. You gain more choices at Cleric levels 8, 11, 14, and 17.",
                "Sacred Presence" => "Choose a planar affinity, insight into lies and omissions, or the ability to help allies reroll Constitution checks and saves.",
                "Providence" => "Choose Divine Intervention, 60-foot turning, ritual casting from the unprepared Cleric list, or a damage resistance chosen after each long rest.",
                "Manifest Faith" => "Avatar of Faith provides positive and negative energy options. Each takes an action and spends Channel Divinity. Use each option once per long rest.",
                _ => null
            },
            "Sorcerer" => name switch
            {
                "Sorcerous Archetype" or "Sorcerous Origin" => "Choose the source of your magic. It grants features at Sorcerer levels 1, 6, 14, and 18.",
                "Spellcasting" => "Charisma powers your Sorcerer spells. Your save DC is 8 + proficiency + Charisma modifier, and spell attacks add proficiency and Charisma. An arcane focus can cover eligible material components.",
                "Font of Magic" => "Regain sorcery points on a long rest and use a bonus action to exchange slots and points. Creating slots of levels 1–5 costs 2, 3, 5, 6, or 7 points. Created slots vanish after a long rest. " +
                    (advanced ? "Sacrificing a slot grants the points shown in the conversion table." : "Sacrificing a slot grants points equal to its level."),
                "Metamagic" or "Metamagics" or "Additional Metamagic" or "Additional Metamagics" or "Major Metamagic" => "Spend sorcery points to modify spells using the chosen options. Each option specifies its cost, eligible spells, and any exception to applying only one Metamagic to a spell.",
                "Manifestation" => "Choose an elemental manifestation. Convert acid, cold, fire, lightning, poison, or thunder spell damage to your manifestation’s type and spend sorcery points for its special effect.",
                "Latent Power" => "Choose an expertise benefit in social skills and a way to spend sorcery points to draw attention, withstand intimidation or fear, or reroll deception.",
                "Arcane Innovations" => "Choose a talent that applies your magic to exploration, travel, tracking, lore, or sustaining yourself.",
                "Arcane Refinement" => "Choose to recover sorcery points using Hit Dice, learn rituals, or gain three extra cantrips.",
                "Rapturous Presence" => "Choose an aura or influence that improves threatening behavior, detecting lies, or dealing with otherworldly creatures.",
                "Evolving Manifestation" => "Choose a second elemental manifestation or strengthen the one you chose at level 2.",
                "Arcane Clutch" => "When you cast a spell of level 3 or higher, regain sorcery points equal to one-third of the slot level expended.",
                "Explosive Magics" => "When you cast a damaging spell of level 4 or lower, spend half its level in points (minimum 1) to reroll maximum damage dice and add the results. Repeat for any new maximums.",
                "Sorcerous Restoration" => "Regain 4 spent sorcery points whenever you finish a short rest.",
                _ => null
            },
            "Artificer" when name == "Artificer Specialist" => "Choose Alchemist, Armorer, Artillerist, or Battle Smith. Your specialist grants features at Artificer levels 3, 5, 9, and 15.",
            _ => null
        };
        return text is null ? null : new(name, text, [], className == "Cleric" ? (advanced ? ClericRules.Source : "Player’s Handbook (2014) · Cleric, pp. 56–63") : className == "Artificer" ? Tasha : advanced ? A5e : Phb);
    }
}
