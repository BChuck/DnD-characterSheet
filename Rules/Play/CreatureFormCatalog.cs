namespace DndCharacterSheet;

public sealed record CreaturePreset(string Name, string Size, string Type, string Challenge, int ArmorClass,
    int HitPoints, int Speed, string OtherMovement, int[] Scores, string? Senses, string? Skills, string? Saves,
    string? Languages, string? Conditions, string[] Resistances, string[] Immunities, string[] Vulnerabilities,
    bool ResistsNonmagical, CreaturePresetAttack[] Attacks, string? Multiattack, string Notes, int Page)
{
    internal int SaveBonus(int index)
    {
        // Stat blocks list only exceptional saves. Others use the ability modifier.
        string[] abilities = ["Str", "Dex", "Con", "Int", "Wis", "Cha"];
        foreach (var save in Saves?.Split(',', StringSplitOptions.TrimEntries) ?? [])
            if (save.StartsWith(abilities[index] + " ", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(save.AsSpan(4), out var bonus)) return bonus;
        return (int)Math.Floor((Scores[index] - 10) / 2.0);
    }

    internal int OwnerProficiency { get; init; }
    internal string? ReactionDice { get; init; }
    internal int SummonLevel { get; init; }
    internal int SpiritAttacks { get; init; }
    internal decimal ChallengeRating => Challenge switch { "1/8" => .125m, "1/4" => .25m, "1/2" => .5m, _ => int.Parse(Challenge, System.Globalization.CultureInfo.InvariantCulture) };
    internal bool Elemental => Type == "Elemental";
    internal bool HasFlight => OtherMovement.Contains("fly ", StringComparison.Ordinal);
    internal bool HasSwim => OtherMovement.Contains("swim ", StringComparison.Ordinal);
}

public sealed record CreaturePresetAttack(string Name, int Bonus, string Damage, string Reach);

internal static class CreatureFormCatalog
{
    internal const string SourceUrl = "https://media.wizards.com/2023/downloads/dnd/SRD_CC_v5.1.pdf";

    internal static IReadOnlyList<CreaturePreset> All => Catalog.Value;

    private static readonly Lazy<CreaturePreset[]> Catalog = new(() =>
        CatalogJson.Read("CreatureForms.json", CatalogContext.Default.CreatureForms));

    internal static CreaturePreset? Find(string? name) => name is null ? null : All.FirstOrDefault(form => form.Name == name);

    internal static bool Eligible(CreaturePreset form, ActiveEffect effect, int characterLevel, int druidLevel, string druidArchetype)
    {
        var beast = form.Type == "Beast";
        var cr = form.ChallengeRating;
        return effect.Name switch
        {
            TransformationRules.WildShape => WildShapeEligible(form, effect.AdvancedVersion == true, druidLevel, druidArchetype),
            "Polymorph" => beast && cr <= characterLevel,
            TransformationRules.MassPolymorph => beast && cr <= characterLevel / 2m,
            "Animal Shapes" => beast && cr <= 4 && form.Size is not ("Huge" or "Gargantuan"),
            TransformationRules.Shapechange or TransformationRules.TruePolymorph => cr <= characterLevel,
            _ => false
        };
    }

    private static bool WildShapeEligible(CreaturePreset form, bool advanced, int level, string archetype)
    {
        if (level < 2)
            return false;
        if (advanced)
        {
            var cap = archetype == "Skinchanger" ? Math.Max(1, level / 3m) : level < 4 ? .5m : level / 4;
            return form.Type is "Beast" or "Plant" && form.ChallengeRating <= cap;
        }
        var moon = archetype == "Circle of the Moon";
        if (moon && level >= 10 && form.Elemental)
            return true;
        var legacyCap = moon ? Math.Max(1, level / 3) : level >= 8 ? 1m : level >= 4 ? .5m : .25m;
        return form.Type == "Beast" && form.ChallengeRating <= legacyCap &&
            (level >= 8 || !form.HasFlight) && (level >= 4 || !form.HasSwim);
    }
}
