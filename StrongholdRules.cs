namespace DndCharacterSheet;

public enum StrongholdType { Keep, Tower, Temple, Establishment }
public enum StrongholdAcquisition { Build, Renovate, Awarded }

public sealed record StrongholdPart(StrongholdType Type, int Level);

public sealed record StrongholdWork(string Name, StrongholdPart[] Targets, int Cost, int Days, int DaysWorked, bool PersonalPayment)
{
    internal int Remaining => Days - DaysWorked;
}

public sealed record Stronghold(Guid Id, string Name, string Location, StrongholdPart[] Parts, StrongholdWork[] Projects)
{
    internal StrongholdWork? Active => Projects.LastOrDefault(project => project.Remaining > 0);
}

internal static class StrongholdRules
{
    internal const int MaxLevel = 5;

    internal sealed record Profile(string Purpose, int[] Costs, int[] Days, int MoralePerLevel, int[] Sizes, int[] Toughness);

    internal static string Benefit(StrongholdType type, int level) => type switch
    {
        StrongholdType.Keep => $"On completion, a level {level} keep raises {2 + level} military units. It reduces the cost to buy and maintain units by {10 * level}%. A keep is the choice for players who want troops and territorial defense.",
        StrongholdType.Tower => $"Research modifications to up to {level} spell{(level == 1 ? "" : "s")}. The GM and spell research rules determine the result. A wizard with Spellmaster can maintain two concentration spells at once {level} time{(level == 1 ? "" : "s")} per extended rest.",
        StrongholdType.Temple => "Gain +15 percentage points on concordance checks for owning a temple. Petition your higher power for battle magic or the temporary aid of a servitor. Your conduct and previous petitions affect the result.",
        StrongholdType.Establishment => $"Earn {1000 * level:N0} gp per season. Spend {100 * level:N0} gp to gather rumors about an upcoming adventure, then make a Gather Intel check to learn about likely opposition.",
        _ => ""
    };

    internal static Profile For(StrongholdType type) => type switch
    {
        StrongholdType.Keep => new("Raise troops and defend the surrounding land.",
            [10000, 5000, 10000, 15000, 20000], [150, 50, 100, 150, 200], 2, [6, 8, 10, 12, 20], [22, 24, 26, 28, 30]),
        StrongholdType.Tower => new("Research spells and study battle magic.",
            [8000, 3000, 6000, 12000, 18000], [120, 40, 80, 120, 160], 1, [4, 6, 8, 10, 12], [18, 20, 22, 24, 26]),
        StrongholdType.Temple => new("Seek extraplanar allies and study divine battle magic.",
            [8000, 3000, 6000, 12000, 18000], [120, 40, 80, 120, 160], 1, [4, 6, 8, 10, 12], [18, 20, 22, 24, 26]),
        StrongholdType.Establishment => new("Generate revenue and gather intelligence.",
            [6000, 2000, 4000, 6000, 8000], [90, 30, 60, 90, 120], 0, [], []),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    internal static (int Cost, int Days) Acquisition(StrongholdPart[] parts, StrongholdAcquisition method)
    {
        if (method == StrongholdAcquisition.Awarded)
            return (0, 0);

        var cost = parts.Sum(part => For(part.Type).Costs.Take(part.Level).Sum());
        var days = parts.Sum(part => For(part.Type).Days.Take(part.Level).Sum());
        var multiplier = parts.Length > 1 ? 1 + parts.Length / 10m : 1;
        if (method == StrongholdAcquisition.Renovate)
            multiplier /= 2;
        return ((int)(cost * multiplier), (int)Math.Ceiling(days * multiplier));
    }

    internal static (int Cost, int Days) Upgrade(StrongholdPart part) =>
        (For(part.Type).Costs[part.Level], For(part.Type).Days[part.Level]);

    internal static Stronghold Advance(Stronghold stronghold, int days)
    {
        if (stronghold.Active is not { } active || days < 1 || days > active.Remaining)
            return stronghold;

        var progress = active with { DaysWorked = active.DaysWorked + days };
        return stronghold with
        {
            Parts = progress.Remaining == 0 ? Complete(stronghold.Parts, progress.Targets) : stronghold.Parts,
            Projects = [.. stronghold.Projects.SkipLast(1), progress]
        };
    }

    internal static StrongholdPart[] Complete(StrongholdPart[] parts, StrongholdPart[] targets) =>
        parts.Select(part => targets.FirstOrDefault(target => target.Type == part.Type) ?? part).ToArray();
}
