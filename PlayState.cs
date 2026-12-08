namespace DndCharacterSheet;

public sealed record PlayedClass(string Name, int Level, string Archetype);
public sealed record ActiveEffect(string Name, int Rounds, bool Concentration = false, bool AffectsSelf = false, string? Summary = null, bool? AdvancedVersion = null, string? GrantedProficiency = null, CreatureForm? Form = null, string? AlterSelfMode = null, int CastSlot = 0, int? ConcentrationSpellLevel = null, string? ConcentrationMethod = null);
public sealed record DivineInterventionState(int ConsecutiveFailures = 0, bool NeedsLongRest = false, int DaysRemaining = 0);
public sealed record PinnedAction(string Timing, string Key, string Label);
public sealed record PlayState(int HitPoints, int TemporaryHp, int HitPointsFromLevels,
    PlayedClass[] Classes, bool InCombat, bool TurnActive, int Round, bool ActionUsed,
    bool BonusUsed, bool ReactionUsed, int AttacksRemaining, bool BonusSpellCast, bool OtherLeveledSpellCast,
    Dictionary<string, int> Uses, ActiveEffect[] Effects, string[] ExtraResistances, string[] LevelHistory,
    bool AttackCantripUsed = false, TrackedResource[]? Resources = null, bool HasteActionUsed = false, int AttacksMade = 0, Dictionary<int, int>? SpentHitDice = null,
    DivineInterventionState? Intervention = null, string? ClericResistance = null, int? ClericPremonition = null, bool DivineStrikeUsed = false, string? ForgeBlessedItem = null, string? HarnessFlameType = null,
    string? WarpriestResistance = null, int? OraclePremonition = null, string? BlessedWeapon = null, bool ClericalPrecision = false, PinnedAction[]? QuickActions = null, Dictionary<int, int>? CreatedSlots = null, Dictionary<string, string>? ActiveInfusions = null, string? ArmorModel = null, string? EladrinSeason = null, int? ElfPrescientRoll = null, bool OverclockedConcentrationKnown = false)
{
    internal static PlayState Start(CharacterReviewData sheet) => new(
        PlayRules.MaxHp(sheet, 0), 0, 0, [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)],
        false, false, 0, false, false, false, 0, false, false, [], [], [], []);
}

internal static class PlayRules
{
    internal static int MaxHp(CharacterReviewData sheet, int gained) => Math.Max(1,
        ReviewRules.HitDie(sheet) + ReviewRules.Modifier(sheet, Ability.Constitution) * sheet.CharacterLevel + gained +
        (sheet.Feats.Contains("Tough") || sheet.Feats.Contains("Hardy Adventurer") ? 2 * sheet.CharacterLevel : 0) +
        (sheet.Origin == "Dwarf (Hill)" ? sheet.CharacterLevel : 0) +
        (sheet.Archetype is "Draconic Bloodline" or "Draconist" ? sheet.ClassLevel : 0));

    internal static readonly string[] DamageTypes = ["Acid", "Bludgeoning", "Cold", "Fire", "Force", "Lightning",
        "Necrotic", "Piercing", "Poison", "Psychic", "Radiant", "Slashing", "Thunder"];

    internal static IEnumerable<string> Resistances(CharacterReviewData sheet, PlayState play)
    {
        var gift = ReviewRules.Feature(sheet, "Heritage Gift");
        if (sheet.Origin.StartsWith("Dwarf", StringComparison.Ordinal) ||
            sheet.Origin.StartsWith("Halfling (Stout", StringComparison.Ordinal))
            yield return "Poison";
        if (sheet.Origin.StartsWith("Tiefling", StringComparison.Ordinal) || gift == "Tiefling")
            yield return "Fire";
        if (sheet.Origin == RaceSpellRules.Warforged)
            yield return "Poison";
        if (sheet.Origin == RaceSpellRules.ShadarKai)
        {
            yield return "Necrotic";
            if (sheet.CharacterLevel >= 3 && HasSelfEffect(play, RaceSpellRules.RavenQueen))
                foreach (var type in DamageTypes) yield return type;
        }
        if (gift is "Aasimar" or "Ancestral Blessing")
            yield return "Radiant";
        if (sheet.Feats.Contains("Infernal Constitution"))
        {
            yield return "Cold";
            yield return "Poison";
        }
        if (gift == "Acclimatized")
        {
            var resistance = ReviewRules.Feature(sheet, "Acclimatized terrain") switch
            {
                "Arctic" => "Cold", "Desert" => "Fire", "Mountain" => "Lightning", "Swamp" => "Poison", _ => null
            };
            if (resistance is not null)
                yield return resistance;
        }
        if (!sheet.Advanced && sheet.Origin == "Dragonborn")
        {
            var ancestry = ReviewRules.Feature(sheet, "Draconic Ancestry")?.Split(' ')[0];
            var resistance = ancestry switch
            {
                "Black" or "Copper" => "Acid", "Blue" or "Bronze" => "Lightning",
                "Brass" or "Gold" or "Red" => "Fire", "Green" => "Poison", "Silver" or "White" => "Cold", _ => null
            };
            if (resistance is not null)
                yield return resistance;
        }
        if (gift == "Draconic Armor" && ReviewRules.Feature(sheet, "Dragon Breath damage") is { } breath)
            yield return breath;
        if (play.Effects.Any(effect => effect.Name == "Rage"))
            foreach (var type in new[] { "Bludgeoning", "Piercing", "Slashing" })
                yield return type;
        if (ArtificerSorcererRules.Artificer(sheet, play) is { Archetype: "Alchemist", Level: >= 15 })
        {
            yield return "Acid";
            yield return "Poison";
        }
        if (ArtificerSorcererRules.Sorcerer(sheet, play) is { } sorcerer)
        {
            if (sorcerer is { Archetype: "Aberrant Mind", Level: >= 6 }) yield return "Psychic";
            if (sorcerer is { Archetype: "Storm Sorcery", Level: >= 6 and < 18 }) { yield return "Lightning"; yield return "Thunder"; }
        }
        if (play.ClericResistance is { } protection && ClericRules.Has(sheet, ClericRules.Prayer))
            yield return protection;
        if (SupplementalClericDomains.DomainOf(sheet, play) is (SupplementalClericDomains.Forge, >= 6 and < 17))
            yield return "Fire";
        foreach (var resistance in play.ExtraResistances)
            yield return resistance;
    }

    internal const string Haste = "Haste";
    internal const string HasteLethargy = "Haste lethargy";

    internal static bool IsHasted(PlayState? play) =>
        play?.Effects.Any(effect => effect.AffectsSelf && effect.Name.Equals(Haste, StringComparison.OrdinalIgnoreCase)) == true;

    internal static bool IsLethargic(PlayState? play) =>
        play?.Effects.Any(effect => effect.Name == HasteLethargy) == true;

    internal static bool HasSelfEffect(PlayState? play, string name) =>
        play?.Effects.Any(effect => effect.AffectsSelf && effect.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) == true;

    internal static bool IsSlowed(PlayState? play) =>
        play?.Effects.Any(effect => effect.AffectsSelf && (effect.Name is "Slow" or "Slowed")) == true;

    internal static bool CanRegainHp(PlayState? play) => !HasSelfEffect(play, "Chill Touch");

    internal static int BuffArmorClass(PlayState? play) =>
        (IsHasted(play) ? 2 : 0) + (HasSelfEffect(play, "Shield of Faith") ? 2 : 0) - (IsSlowed(play) ? 2 : 0);

    internal static int StatusSpeed(int baseSpeed, PlayState? play)
    {
        if (IsLethargic(play))
            return 0;
        if (HasSelfEffect(play, SubclassFeatureRules.Bladesong))
            baseSpeed += 10;
        var speed = baseSpeed * (IsHasted(play) ? 2 : 1);
        if (IsSlowed(play))
            speed /= 2;
        return Math.Max(0, speed - (HasSelfEffect(play, "Ray of Frost") ? 10 : 0));
    }

    internal static string EffectBenefits(ActiveEffect effect)
    {
        if (effect.Name == HasteLethargy)
            return "Cannot move or take actions until after your next turn.";
        if (effect.Name.Equals(Haste, StringComparison.OrdinalIgnoreCase) && effect.AffectsSelf)
            return "+2 AC, double Speed, advantage on Dexterity saves, and one restricted extra action each turn.";
        if (effect.Name == "Rage")
            return "Resist bludgeoning, piercing, and slashing damage while raging.";
        return "";
    }

    internal static int AttackCount(PlayState play, bool advanced) => play.Classes.Select(entry => entry switch
    {
        { Name: "Fighter", Level: >= 20 } when !advanced => 4,
        { Name: "Fighter" or "Marshal", Level: >= 11 } => 3,
        { Name: "Fighter" or "Barbarian" or "Berserker" or "Adept" or "Monk" or "Paladin" or "Herald" or "Ranger" or "Marshal", Level: >= 5 } => 2,
        { Name: "Artificer", Archetype: "Armorer" or "Battle Smith", Level: >= 5 } => 2,
        { Name: "Wizard", Archetype: "Bladesinging", Level: >= 6 } => 2,
        { Name: "Bard", Archetype: "College of Valor" or "College of Swords", Level: >= 6 } => 2,
        _ => 1
    }).DefaultIfEmpty(1).Max();

    internal static HashSet<string> Books(CharacterReviewData sheet) => sheet.Books.Select(title => title switch
    {
        var book when book.StartsWith("Tasha", StringComparison.Ordinal) => "tashas",
        var book when book.StartsWith("Xanathar", StringComparison.Ordinal) => "xanathars",
        var book when book.StartsWith("Sword Coast", StringComparison.Ordinal) => "sword-coast",
        var book when book.StartsWith("Eberron", StringComparison.Ordinal) => "eberron",
        var book when book.StartsWith("Mordenkainen", StringComparison.Ordinal) => "mordenkainens",
        _ => ""
    }).ToHashSet();

    internal static readonly int[] AdvancedPactPoints = [0, 2, 4, 6, 8, 10, 11, 12, 13, 14, 17, 21, 22, 24, 25, 26, 27, 28, 29, 30, 31];

    internal static (int Level, int Count) LegacyPactSlots(int level) =>
        (Math.Min(5, (level + 1) / 2), level >= 17 ? 4 : level >= 11 ? 3 : level >= 2 ? 2 : level > 0 ? 1 : 0);

    internal static IReadOnlyDictionary<int, int> SpellSlots(bool advanced, PlayedClass[] classes, int casterLevel)
    {
        var casters = classes.Where(entry => entry.Name != "Warlock" &&
            SpellcastingRules.For(advanced, entry.Name, entry.Archetype, entry.Level) is not null).ToArray();
        if (casters is [{ } caster])
        {
            if (caster.Name is "Herald" or "Artificer" || (!advanced && caster.Name is "Paladin" or "Ranger"))
                return StandardSlots(Math.Max(1, (caster.Level + 1) / 2));
            if ((advanced && caster is { Name: "Ranger", Archetype: "Wildborn" }) ||
                (!advanced && caster.Archetype is "Eldritch Knight" or "Arcane Trickster"))
                return StandardSlots((caster.Level + 2) / 3);
        }
        return StandardSlots(casterLevel);
    }

    internal static IEnumerable<(int Level, int Count, string Key)> AvailableSpellSlots(CharacterReviewData sheet, PlayState state)
    {
        var slots = SpellSlots(sheet.Advanced, state.Classes, sheet.CasterLevel);
        var created = state.CreatedSlots ?? [];
        foreach (var level in slots.Keys.Concat(created.Keys).Distinct().Order())
            yield return (level, slots.GetValueOrDefault(level) + created.GetValueOrDefault(level), $"slot:{level}");

        var warlock = state.Classes.FirstOrDefault(entry => entry.Name == "Warlock")?.Level ?? 0;
        if (warlock > 0 && !sheet.Advanced)
        {
            var (level, count) = LegacyPactSlots(warlock);
            yield return (level, count, $"pact:{level}");
        }
    }

    internal static string SpellSlotSummary(bool advanced, PlayedClass[] classes, int casterLevel)
    {
        var slots = SpellSlots(advanced, classes, casterLevel).Select(slot => $"Level {slot.Key}: {slot.Value} slots").ToList();
        var warlock = classes.FirstOrDefault(entry => entry.Name == "Warlock")?.Level ?? 0;
        if (warlock > 0)
        {
            var pact = LegacyPactSlots(warlock);
            slots.Add(advanced ? $"{AdvancedPactPoints[warlock]} Pact Magic points (up to level {pact.Level})"
                : $"Pact Magic: {pact.Count} level {pact.Level} slot(s)");
        }
        return slots.Count > 0 ? string.Join(" · ", slots) : "No spell slots.";
    }

    internal static IReadOnlyDictionary<int, int> StandardSlots(int casterLevel)
    {
        string[] slots = ["", "2", "3", "42", "43", "432", "433", "4331", "4332", "43331",
            "43332", "433321", "433321", "4333211", "4333211", "43332111", "43332111",
            "433321111", "433331111", "433332111", "433332211"];
        return slots[Math.Clamp(casterLevel, 0, 20)].Select((count, index) => (count, index))
            .ToDictionary(slot => slot.index + 1, slot => slot.count - '0');
    }
}

