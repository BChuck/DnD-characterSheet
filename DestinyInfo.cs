namespace DndCharacterSheet;

internal static class DestinyInfo
{
    private sealed record Destiny(string Name, string Motivation, string Earn, string Spend, string Fulfill, string Reward, string Pages);

    private static readonly Destiny[] Entries =
    [
        new("Chaos", "Challenge authority and tradition as a prankster, rebel, or liberator. Decide whose rules you want to break and why.",
            "Successfully subvert law or order in a way that helps your allies or moves the story forward.",
            "Ingenious Doubletalk: When you or a friendly creature you can hear fails a Deception or Persuasion check, spend Inspiration as a reaction to undo the consequences.",
            "Overturn an established order on a national, organizational, or cosmic scale.",
            "Agent of Chaos: You may reroll dice for attack or spell damage or for a spell or feature’s random effects. Use the new results. You gain the Chaotic alignment and emit a strong chaotic aura.", "96–97"),
        new("Coming of Age", "Set out to discover who you are. You might want to see the world, prove yourself, or follow in a hero’s footsteps.",
            "Reach a personal milestone, such as joining a guild, accepting a major quest, or changing your worldview.",
            "Ready to Learn: As a bonus action, spend Inspiration to gain proficiency with a weapon, armor, skill, or tool for one hour. Finding Yourself also lets you exchange this Destiny for another at any time.",
            "Complete your hero’s journey, such as by returning home after defeating a great threat.",
            "Returned: Choose the fulfillment feature of another Destiny and gain it in place of Returned.", "97"),
        new("Devotion", "Give yourself to a person, oath, cause, or community you consider worth sacrificing for.",
            "Complete a quest, keep a difficult promise, or make a self-sacrifice that causes you grievous injury.",
            "Selfless Aid: When you Help an ally attack a creature, spend Inspiration to also give that creature disadvantage on attacks against anyone other than you until the start of your next turn.",
            "Perform an act of selfless devotion, such as saving others at the cost of your own life or completing the cause you pledged yourself to.",
            "Miraculous Revival: Unless you died of old age, revive after 24 hours with full hit points. The first revival also grants a permanent +1 to attack rolls, ability checks, and saving throws.", "97–98"),
        new("Dominion", "Seek or reclaim power. Work with your Narrator to decide what you want to rule and what you would do with that authority.",
            "Lead by example or convince a group of NPCs to act against their own interests to complete a difficult task.",
            "Studied Deliberation: Spend Inspiration and one minute to assess a planned course of action as with the Augury spell.",
            "Gain a significant domain of your own, such as ruling a city or taking charge of a major organization.",
            "Absolute Power: Your subjects generally follow simple orders and you have advantage on checks to influence them. You gain the Lawful alignment and emit a strong lawful aura.", "98–99"),
        new("Excellence", "Aim to become exceptional in a craft, discipline, or art. A rival, a masterpiece, or a legacy can give your pursuit direction.",
            "Roll a final natural 1 on an attack roll, ability check, or saving throw called for by the Narrator.",
            "Practiced Edge: After rolling an attack, ability check, or save and before learning the outcome, spend Inspiration to add +5.",
            "Achieve a defining success in your field, such as creating a masterpiece or surpassing your mentor.",
            "A Technique Perfected: Choose an ability for an expertise die on proficient checks using it, a combat tradition for +2 to maneuver attack and damage rolls, or a school of magic for +2 to spell attack rolls and save DCs.", "99"),
        new("Knowledge", "Pursue a discovery others have missed. You might seek a cure, unravel a mystery, or try to prove a theory.",
            "Make an arcane, divine, scholarly, or scientific discovery.",
            "Critical Evaluation: As a bonus action, spend Inspiration to learn one fact about a creature or item you can see, such as its Armor Class, resistances, languages, curse, or approximate value.",
            "Reach a genuine epiphany, such as discovering a fundamental truth or figuring out how to do something thought impossible.",
            "Converging Theories: Increase Intelligence, Wisdom, and Charisma by 2 each and raise their maximums to 22.", "100"),
        new("Metamorphosis", "Seek to become something beyond your current self. Tell your Narrator what form or state you hope to attain.",
            "Make sacrifices to gain knowledge, contacts, or items that further your transformation.",
            "Unearthly Diplomacy: As an action, spend Inspiration to communicate with a visible non-humanoid of CR no higher than your level, even without a shared language. Gain an expertise die to influence it. The connection lasts up to one hour and you can end it as an action.",
            "Fully attain your intended form. You may defer this fulfillment feature past level 16.",
            "Forever Changed: With the Narrator, either remain an adventurer in an appropriate permanent, undispellable form of CR up to your class level minus 2, or use Wish before ascending and leaving adventuring.", "100–101"),
        new("Revenge", "A wrong drives you to adventure. Decide what was taken from you, whom you hold responsible, and what would finally satisfy your need for vengeance.",
            "Outwit a foe without a Deception or Persuasion check, such as by springing a trap or landing an attack on a surprised opponent.",
            "Cloak and Dagger: When you or an ally you can see fails a Sleight of Hand or Stealth check, spend Inspiration as a reaction to undo the consequences.",
            "Achieve vengeance or find a meaningful resolution that satisfies your desire for it.",
            "Retaliatory Reputation: While you aren’t incapacitated, use a bonus action to threaten a hostile creature within 20 feet. It makes a Wisdom save against your passive Intimidation score or is frightened until the end of its next turn. On a success, it is immune to this feature for 24 hours.", "101–102"),
        new("Underdog", "Survive long odds and grow into a hero through adversity. You might be an unwilling recruit, a survivor, or someone who refuses to back down.",
            "Critically hit a larger creature, roll a natural 20 on a death save, openly defy a powerful being, or succeed at a long-odds risk.",
            "A Nose for Trouble: When you or an ally you can see fails an Insight check, spend Inspiration as a reaction to learn what a successful check would have revealed.",
            "Overcome seemingly impossible odds on a major quest, against a formidable foe, or in another grand undertaking.",
            "Expendable and Invulnerable: When you would make a saving throw, you can spend Inspiration to succeed automatically.", "102–103"),
        new("Wealth", "Pursue fortune for security, influence, luxury, or the thrill of finding treasure.",
            "Acquire substantial wealth, such as currency or property worth at least 100 gp × your character level or an uncommon or rarer magic item you didn’t buy.",
            "Everyone Has a Price: As a bonus action, spend Inspiration to learn whether a creature you see will take a bribe and what it would accept.",
            "Become extraordinarily wealthy, such as amassing 100,000 gp, acquiring a priceless treasure, or running a major business.",
            "Wise Investments: Gain a rich lifestyle. At the start of a long rest, spend 100 gp per creature to cure disease and poison and grant 24 hours of poison and frightened immunity, advantage on Wisdom saves, and +2d10 to maximum and current hit points.", "103")
    ];

    internal static string[] Names { get; } = Entries.Select(entry => entry.Name).ToArray();

    internal static ChoiceInfo Describe(string name)
    {
        const string source = "Level Up: Advanced 5e Adventurer’s Guide";
        var entry = Entries.FirstOrDefault(entry => entry.Name == name);
        if (entry is null)
            return new("Destiny", "Choose what motivates your character to adventure. The Narrator can award Inspiration when you act on your Destiny. Each Destiny gives you a way to spend Inspiration and a reward for fulfilling it.",
                ["Fulfillment features usually unlock when you complete your Destiny or reach level 16."], source + " · pp. 95–96");

        return new(entry.Name, entry.Motivation,
            [$"Earn Inspiration: {entry.Earn}", $"Spend Inspiration: {entry.Spend}",
             $"Fulfill it: {entry.Fulfill}", $"Fulfillment reward: {entry.Reward}"],
            $"{source} · pp. {entry.Pages}");
    }
}
