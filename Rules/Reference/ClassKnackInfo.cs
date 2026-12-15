namespace DndCharacterSheet;

internal static class ClassKnackInfo
{
    private sealed record Feature(string Name, int Page, string Benefit);
    private sealed record FeatureGroup(string Label, string Help, Feature[] Features);
    private const string Guide = "Level Up: Advanced 5e Adventurer’s Guide";

    private static readonly FeatureGroup Soldiering = new(
        "Soldiering Knack", "Choose a Fighter knack for travel, fieldcraft, or difficult environments.",
        [
            new("Amphibious Combatant", 190, "Gain a swim speed equal to your Speed. Spend 1 exertion to reroll a failed aquatic Strength, Dexterity, or Constitution check and keep either result. Add your proficiency bonus in minutes to your breath-holding time, and spend 1 exertion to add that many more minutes."),
            new("Burst of Strength", 190, "Spend 1 exertion to add your proficiency bonus to a Strength check, even if the check already includes it."),
            new("Campaigner", 190, "Double your Strength score when determining carrying capacity and how much you can lift, push, or drag."),
            new("Clearsight Sentinel", 191, "Gain 60-foot darkvision and ignore disadvantage on Wisdom (Perception) checks from light obscurity."),
            new("Extreme Leap", 191, "Dashing doubles your jump distance for the turn. Spend 1 exertion to triple it instead and move the full jump distance even if it exceeds your Speed."),
            new("Mountaineer", 191, "Gain a climb speed equal to your Speed and ignore the extra movement cost of nonmagical difficult terrain. Spend 1 exertion to reroll a failed Athletics check to climb and keep either roll."),
            new("Nightwatch", 191, "Add your proficiency bonus in hours to the light activity allowed on a long rest. You may spend one of those hours doing strenuous activity near the campsite without interrupting the rest."),
            new("Stable Footing", 191, "Gain advantage on checks and saves to avoid falling prone or navigate difficult ground. You don’t land prone after taking fall damage. Treat falls as 10 × your proficiency bonus feet shorter when calculating damage."),
            new("Weather Beaten", 191, "Gain advantage on saves against hot or cold weather and adverse effects from wind or precipitation.")
        ]);

    private static readonly FeatureGroup Exploration = new(
        "Exploration Knack", "Choose a Ranger knack for journeys, wilderness survival, or gathering information.",
        [
            new("Beast Friend", 232, "Spend 10 minutes feeding and befriending a Medium or smaller beast of CR 1/8 or less. It follows you, acts independently on its own initiative, and makes death saves. It only attacks in reaction to being attacked. You can have one such beast at a time."),
            new("Build Shelter", 232, "Spend eight hours building a haven for up to eight people. It protects against weather and reduces the chance of attacks. It collapses after a month unattended. Use once per week."),
            new("Calls of the Wild", 232, "Communicate with beasts using sounds and gestures to get basic information or make a simple request, such as carrying a small object or short message."),
            new("Ear to the Ground", 232, "Spend one minute motionless to sense what’s within 30 feet through sound and vibration, as with blindsight or tremorsense. The effect ends when you move or take an action."),
            new("Expert Foraging", 232, "Spend one minute collecting edible plants or grubs equal to your proficiency bonus. As an action a creature can eat up to five, each restoring 1 hit point and providing 1 Supply. Eating more has no effect until a short or long rest. Grubs spoil after 24 hours."),
            new("Forced Marcher", 232, "Travel extra hours equal to your proficiency bonus before making a Constitution save for a forced march."),
            new("Guide", 232, "While traveling, turn a failed or critically failed Scout activity into a success. You can Scout while performing another journey activity."),
            new("Healing Salves", 232, "Once per long rest, spend an hour making a salve that lasts 24 hours and has 1 + your Wisdom modifier uses. As an action, use a dose to restore 1d4 hit points to a creature within reach."),
            new("Herbal Bitters", 233, "Spend an hour preparing two servings that last 24 hours. Drinking a serving takes an action and reduces fatigue by one level for four hours."),
            new("Huntsman", 233, "Gain advantage on Survival checks during the Hunt and Gather journey activity."),
            new("Longwalker", 233, "Once per week, ignore a level of fatigue caused by insufficient Supply on a journey, or take the fatigue yourself so up to two traveling companions can avoid theirs."),
            new("Monster Mimic", 233, "Imitate a beast or studied adversary. Gain advantage on Deception and Intimidation checks to convince someone they can see or hear it."),
            new("Poisons and Antidotes", 233, "Forage for an hour with a DC 10 Survival check. Once per long rest, use those ingredients to prepare three in-game poison doses in 10 minutes (DC 10 Constitution save or poisoned for one hour when ingested), or make one antitoxin dose in an hour."),
            new("Read the Room", 233, "Observe for 10 minutes. For the next minute, read the surface thoughts of one visible creature within 30 feet if it speaks a language and has Intelligence above 3. Use an action to switch targets."),
            new("Relentless Pursuit", 233, "Once you pick up a creature’s tracks, follow them for up to seven days without further checks.")
        ]);

    private static readonly FeatureGroup SkillTricks = new(
        "Skill Trick", "Choose a Rogue trick that improves checks or gives you a special way to use a skill.",
        [
            new("Agile Athlete", 243, "Gain an expertise die on Athletics checks and a climb speed equal to your Speed."),
            new("Analysis", 243, "Gain an expertise die on poisoner’s kit checks. Spend 10 minutes analyzing a dose to identify it and learn its recipe. Use the kit and spend a day to craft it for half price. The Narrator decides whether unusual recipes can be learned."),
            new("Boobytrapper", 243, "Gain an expertise die on Sleight of Hand. Your Sleight of Hand result sets the DC to spot a Tiny trap or alarm you conceal. An unobscured trap can be spotted without a check."),
            new("Cat’s Eyes", 243, "Gain an expertise die on Perception checks and 30-foot darkvision. If you already have darkvision, extend it by 30 feet."),
            new("Delay Trap", 243, "Gain an expertise die on thieves’ tools checks. If you would trigger a mechanical trap on your turn, you can immediately end your turn to delay its effects until your next turn starts."),
            new("Expertise Training", 243, "Choose Acrobatics, Athletics, Investigation, Perception, Stealth, or a tool. Gain an expertise die on checks using your choice. You may learn this trick more than once."),
            new("Hide in the Shadows", 244, "Gain an expertise die on Stealth checks. In dim light you can try to hide from creatures without darkvision. A creature trying to enter your space reveals you."),
            new("Kip Up", 244, "Gain an expertise die on Acrobatics checks. Standing costs no movement, and you can stand as a reaction when knocked prone."),
            new("Locksmith", 244, "Gain an expertise die on thieves’ tools checks. Spend one minute working on an unlocked lock and beat its DC with thieves’ tools to make a key or raise its DC by 10. You can improve a lock only once, and improving it requires a Dexterity check."),
            new("Loot Runner", 244, "Gain an expertise die on Athletics checks, add 5 feet to your Speed, and carry two extra bulky items."),
            new("Observer", 245, "Gain an expertise die on Perception checks and add +3 to passive Perception."),
            new("Quick Scan", 245, "Gain an expertise die on Investigation checks and take the Search action as a bonus action.")
        ]);

    internal static string[] Options(string id) =>
        Group(id).Features.Select(feature => feature.Name).ToArray();

    internal static ChoiceInfo Describe(string id, string value)
    {
        var group = Group(id);
        var feature = group.Features.FirstOrDefault(feature => feature.Name == value);
        return feature is null ? new(group.Label, group.Help, [], Guide)
            : new(feature.Name, "", [feature.Benefit], $"{Guide} · p. {feature.Page}");
    }

    internal static ChoiceInfo DescribeExpertiseTraining(string value) =>
        value.Length == 0 ? Describe("skill-trick", "Expertise Training")
            : new(value, "", [$"Gain an expertise die on checks using {value}."], Guide + " · p. 243");

    private static FeatureGroup Group(string id) => id switch
    {
        "soldiering-knack" => Soldiering,
        "exploration-knack-1" or "exploration-knack-2" => Exploration,
        "skill-trick" => SkillTricks,
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
}
