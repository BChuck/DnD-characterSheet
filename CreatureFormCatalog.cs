using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record CreaturePreset(string Name, string Size, string Type, string Challenge, int ArmorClass,
    int HitPoints, int Speed, string OtherMovement, int[] Scores, string? Senses, string? Skills, string? Saves,
    string? Languages, string? Conditions, string[] Resistances, string[] Immunities, string[] Vulnerabilities,
    bool ResistsNonmagical, CreaturePresetAttack[] Attacks, string? Multiattack, string Notes, int Page)
{
    internal decimal ChallengeRating => Challenge switch { "1/4" => .25m, "1/2" => .5m, _ => int.Parse(Challenge, System.Globalization.CultureInfo.InvariantCulture) };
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
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CreatureForms.json");
        return stream is null ? [] : JsonSerializer.Deserialize(stream, CreaturePresetContext.Default.Forms) ?? [];
    });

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

[JsonSerializable(typeof(CreaturePreset[]), TypeInfoPropertyName = "Forms")]
internal partial class CreaturePresetContext : JsonSerializerContext;

