namespace DndCharacterSheet;

internal static partial class ManeuverRules
{
    internal record Maneuver(string Name, string Tradition, int Degree, int Exertion);
    internal record Profile(string[] Traditions, int Known, int Degree, int ExertionPool);
    private record Progression(string Traditions, int[] Known, int[] Degrees);
    private static readonly int[] AdeptBonus = [0, 0, 0, 1, 1, 2, 3, 3, 4, 4, 5, 5, 6, 7, 7, 8, 8, 9, 9, 10];
    internal static int AdeptBonusExertion(int level) => AdeptBonus[Math.Clamp(level, 1, 20) - 1];

    private static readonly Dictionary<string, Progression> Progressions = new()
    {
        ["Adept"] = new("Mirror's Glint|Rapid Current|Razor's Edge|Unending Wheel", [0, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10], [0, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5]),
        ["Berserker"] = new("Adamant Mountain|Mirror's Glint|Rapid Current|Tempered Iron|Tooth and Claw", [0, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11], [0, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 4, 4, 4, 4, 4, 5, 5, 5, 5]),
        ["Fighter"] = new("", [3, 4, 4, 5, 6, 7, 7, 8, 9, 10, 10, 11, 12, 13, 13, 14, 15, 16, 16, 17], [1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 5]),
        ["Herald"] = new("Sanguine Knot|Spirited Steed|Tempered Iron", [0, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 7, 8, 8], [0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 4, 4]),
        ["Marshal"] = new("Biting Zephyr|Mirror's Glint|Mist and Shade|Rapid Current|Razor's Edge|Sanguine Knot|Spirited Steed|Unending Wheel", [0, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11], [0, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 5]),
        ["Ranger"] = new("Biting Zephyr|Mirror's Glint|Rapid Current|Razor's Edge|Spirited Steed|Unending Wheel", [0, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11], [0, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5]),
        ["Rogue"] = new("Biting Zephyr|Mist and Shade|Rapid Current", [0, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 7, 8, 8], [0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 4, 4]),
    };

    internal static Profile For(bool advanced, string className, string archetype, int level, string[] feats, bool superiorTechnique)
    {
        if (advanced && Progressions.TryGetValue(className, out var progression))
        {
            var traditions = progression.Traditions.Length == 0
                ? AdvancedManeuvers.Select(option => option.Tradition).Distinct().Order().ToArray()
                : progression.Traditions.Split('|');
            return new(traditions, progression.Known[level - 1], progression.Degrees[level - 1],
                className == "Herald" || className == "Adept" && level < 2 ? 0 :
                    2 * (2 + (level - 1) / 4) + (className == "Adept" ? AdeptBonusExertion(level) : 0));
        }

        if (advanced)
            return new([], 0, 0, 0);

        var known = archetype == "Battle Master" ? 3 + (level >= 7 ? 2 : 0)
            + (level >= 10 ? 2 : 0) + (level >= 15 ? 2 : 0) : 0;
        return new([], known + (feats.Contains("Martial Adept") ? 2 : 0) + (superiorTechnique ? 1 : 0), 0, 0);
    }

    internal static IEnumerable<Maneuver> Options(bool advanced, HashSet<string> books) => advanced
        ? AdvancedManeuvers
        : ("Commander's Strike|Disarming Attack|Distracting Strike|Evasive Footwork|Feinting Attack|Goading Attack|Lunging Attack|Maneuvering Attack|Menacing Attack|Parry|Precision Attack|Pushing Attack|Rally|Riposte|Sweeping Attack|Trip Attack"
            + (books.Contains("tashas") ? "|Ambush|Bait and Switch|Brace|Commanding Presence|Grappling Strike|Quick Toss|Tactical Assessment" : ""))
            .Split('|').Order().Select(name => new Maneuver(name, "", 0, 0));
}
