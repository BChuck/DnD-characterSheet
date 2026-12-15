namespace DndCharacterSheet;

internal static class WandActions
{
    internal sealed record Action(string Item, string Label, int Cost, string Instructions,
        ItemActivationTiming Timing = ItemActivationTiming.Action, bool BreakItem = false);

    private static readonly Action[] Actions =
    [
        new("Bubble Wand", "Blow colorful bubbles", 1, "Create a harmless spray of colorful bubbles."),
        new("Bubble Wand", "Snap the Bubble Wand", 0, "When targeted by an attack, gain +5 AC and a 10-foot fly speed for up to 1 minute. The bubble pops when you take a hit.", ItemActivationTiming.Reaction, BreakItem: true),
        new("Wand of Binding", "Resist restraint", 1, "Gain advantage when escaping a grapple or saving against paralysis or restraint.", ItemActivationTiming.Reaction),
        new("Wand of Cobwebs", "Conjure dusty cobwebs", 1, "Cover a 1-foot cube within 30 feet with anchored, dusty cobwebs."),
        new("Wand of Elocution", "Bestow eloquence", 1, "A willing humanoid gains an expertise die on eligible social checks for 1 hour. A willing beast can speak one language you know for that time."),
        new("Wand of Enemy Detection", "Detect enemies", 1, "For 1 minute, sense the direction of the nearest hostile creature within 60 feet while holding the wand."),
        new("Wand of Erudition", "Impart knowledge", 1, "Choose a willing humanoid within 30 feet. For 1 hour, share a language, a skill or tool proficiency, or a brief piece of knowledge."),
        new("Wand of Fear", "Project cone of fear", 2, "Creatures in a 60-foot cone make a DC 15 Wisdom save or become frightened for 1 minute. Apply the wand’s movement and action restrictions at the table."),
        new("Wand of Paralysis", "Paralyze a creature", 1, "One creature within 60 feet makes a DC 15 Constitution save or is paralyzed for 1 minute. It repeats the save at the end of each turn."),
        new("Wand of the Scribe", "Copy a document", 1, "Copy a mundane document. Use Arcana in place of any check to make the copy."),
        new("Wand of the Scribe", "Transcribe conversation", 2, "Transcribe 1 minute of audible conversation in a language you know."),
        new("Wand of Wonder", "Roll on the Wand of Wonder table", 1, "Choose a target or point within 120 feet, then resolve the d100 result from the wand’s table.")
    ];

    internal static IEnumerable<Action> For(string item) =>
        Actions.Where(action => action.Item == ItemSpellRules.CatalogName(item));

    internal static bool IsWand(string item) => StoreCatalog.FindMagicItem(item)?.Category == "Wand";

    internal static int DestructionThreshold(string item) => ItemSpellRules.CatalogName(item) switch
    {
        "Wand of Cobwebs" or "Wand of the Scribe" => 5,
        "Wand of Elocution" => 1,
        "Bubble Wand" or "Wand of Binding" or "Wand of Enemy Detection" or "Wand of Erudition" or "Wand of Fear" or
        "Wand of Fireballs" or "Wand of Lightning Bolts" or "Wand of Magic Detection" or "Wand of Magic Missile" or
        "Wand of Paralysis" or "Wand of Polymorph" or "Wand of Web" or "Wand of Wonder" => 1,
        _ => 0
    };

    internal static string WonderResult(int roll) => roll switch
    {
        <= 5 => "Cast Slow.",
        <= 10 => "Cast Faerie Fire.",
        <= 15 => "You are stunned until the start of your next turn.",
        <= 20 => "Cast Gust of Wind.",
        <= 25 => "Cast Detect Thoughts, or take 1d6 psychic damage if there is no creature target.",
        <= 30 => "Cast Stinking Cloud.",
        <= 33 => "Rain lightly obscures a 60-foot radius until your next turn.",
        <= 36 => "A random beast appears beside the target. Roll 1d4 for rhinoceros (1), elephant (2), or rat (3–4).",
        <= 46 => "Cast Lightning Bolt.",
        <= 49 => "Butterflies heavily obscure a 30-foot radius for 10 minutes.",
        <= 53 => "Enlarge the target, or yourself if the target is an attended object.",
        <= 58 => "Cast Darkness.",
        <= 62 => "Grass grows in a 60-foot radius. Existing grass becomes difficult terrain for 1 minute.",
        <= 65 => "The DM chooses an unattended object that disappears into the Ethereal Plane.",
        <= 69 => "Reduce yourself to half size.",
        <= 79 => "Cast Fireball.",
        <= 84 => "Cast Invisibility on yourself.",
        <= 87 => "Leaves sprout from the target or nearest creature and fall off after 24 hours.",
        <= 90 => "Fire 1d4 × 10 gems worth 1 gp each. Divide 1 bludgeoning damage per gem among creatures in the 30-foot by 5-foot line.",
        <= 95 => "Creatures within 30 feet that can see make a DC 15 Constitution save or are blinded for up to 1 minute, repeating the save each turn.",
        <= 97 => "The target or nearest creature turns blue and can breathe underwater for 1d10 days.",
        _ => "The target, or you if there is no creature target, makes a DC 15 Constitution save. Failure by 5 or more petrifies immediately. Otherwise, a failure restrains and requires a second save after the next turn."
    };
}
