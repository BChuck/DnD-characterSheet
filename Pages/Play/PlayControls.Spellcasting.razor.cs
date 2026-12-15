using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private static readonly int[] PactCosts = [0, 2, 3, 5, 6, 7];
    private bool inDirectSunlight;
    private RaceSpellRules.Grant[] RaceSpells => RaceSpellRules.For(Sheet.Origin, Sheet.CharacterLevel);

    private IEnumerable<(int Level, int Count, string Key)> Slots() => PlayRules.AvailableSpellSlots(Sheet, State);

    private IEnumerable<Move> ItemSpellMoves(string timing)
    {
        foreach (var source in ItemSpellRules.Sources(Character).Where(source => source.Available))
        {
            var spell = source.Spell;
            var info = customSpells.FirstOrDefault(custom => custom.Name.Equals(spell.Name, StringComparison.OrdinalIgnoreCase))?.ToInfo()
                ?? SpellDetails.For(spell.Name, null, Sheet.Advanced, PlayRules.Books(Sheet));
            var castTime = spell.OriginalTiming ? info.Benefits.FirstOrDefault(fact => fact.StartsWith("Casting Time:", StringComparison.OrdinalIgnoreCase)) : null;
            var castTiming = castTime is null ? spell.Timing switch
                {
                    ItemActivationTiming.BonusAction => Bonus,
                    ItemActivationTiming.Reaction => Reaction,
                    _ => Action
                } : castTime.Contains("bonus action", StringComparison.OrdinalIgnoreCase) ? Bonus :
                castTime?.Contains("reaction", StringComparison.OrdinalIgnoreCase) == true ? Reaction :
                castTime is not null && !castTime.StartsWith("Casting Time: 1 action", StringComparison.OrdinalIgnoreCase) ? "" : Action;
            if (timing != ExplorationCasting && timing != castTiming)
                continue;
            var effect = SpellStatusRules.FromSpell(spell.Name, info, Sheet.Advanced);
            if (effect is not null && spell.NoConcentration)
                effect = effect with { Concentration = false };
            for (var level = spell.Level; level <= Math.Max(spell.Level, spell.MaxLevel); level++)
            {
                var cost = spell.Cost + level - spell.Level;
                yield return new($"{spell.Name} · {source.Item} · {(level == 0 ? "Cantrip" : $"Level {level}")}",
                    "item-spell", source.Key, source.Capacity, level, cost,
                    Effect: effect,
                    FeatureActivation: true, Instruction: spell.Note, ActivationItem: source.Item,
                    CastingTime: castTime?["Casting Time:".Length..].Trim() ??
                        (castTiming == Reaction ? "Reaction" : castTiming == Bonus ? "1 bonus action" : "1 action"),
                    ItemSpell: source);
            }
        }
    }

    private IEnumerable<Move> SpellMoves(string timing)
    {
        var outside = timing == ExplorationCasting;
        if (outside || timing == Action)
            foreach (var grant in ElfBladesingerRules.DrowSpells(Sheet.Origin, Sheet.CharacterLevel))
            {
                var info = SpellDetails.For(grant.Name, null, Sheet.Advanced, PlayRules.Books(Sheet));
                yield return new($"{grant.Name} · Drow Magic", "spell", grant.Level == 0 ? "" : $"Drow Magic: {grant.Name}", 1, grant.Level,
                    Effect: SpellStatusRules.FromSpell(grant.Name, info, Sheet.Advanced),
                    CastingTime: $"1 action · Charisma DC {8 + CharacterStats.Proficiency(Sheet) + CharacterStats.Modifier(Stats, Ability.Charisma)} · no slot",
                    RacialSpell: true, Instruction: "Cast through Drow Magic without a spell slot.");
            }
        if (outside)
            foreach (var (castTiming, cast) in FeatureMoves().Where(entry => entry.Move.Kind == "spell"))
                yield return cast with { CastingTime = castTiming == Action ? "1 action · no slot" : castTiming };
        if (outside || timing == Action)
            foreach (var grant in RaceSpells)
                yield return new($"{grant.Label} · Duergar Magic", "spell", grant.Resource, 1, grant.SpellLevel,
                    Effect: grant.Effect, CastingTime: "1 action · no slot", RacialSpell: true);
        var domainSpells = RitualCastingRules.GrantedSpells(Sheet, State);
        var castable = Sheet.Magic.Cantrips.Concat(Sheet.Magic.Prepared).Concat(Sheet.Magic.Known)
            .Concat(domainSpells).Concat(FeatSpellRules.SlotSpells(Sheet, State))
            .Concat(Sheet.Magic.AlwaysPrepared.Concat(Sheet.Magic.GrantedSpells)
                .Except(domainSpells.Select(spell => spell.Name))
                .Select(name => new ReviewSpell(name, SpellDetails.LevelFor(name, Sheet.Advanced, PlayRules.Books(Sheet)) ?? -1)))
            .Where(spell => spell.Level >= 0).DistinctBy(spell => spell.Name).ToArray();
        var ritualOnly = outside ? RitualCastingRules.ExtraCandidates(Sheet, State, customSpells) : [];
        var featSpells = FeatSpellRules.FreeSpells(Sheet);
        var spells = castable.Concat(ritualOnly).Concat(featSpells.Select(grant => grant.Spell)).DistinctBy(spell => spell.Name).OrderBy(spell => spell.Level).ThenBy(spell => spell.Name);
        foreach (var spell in spells)
        {
            var info = customSpells.FirstOrDefault(custom => custom.Name == spell.Name)?.ToInfo()
                ?? SpellDetails.For(spell.Name, null, Sheet.Advanced, PlayRules.Books(Sheet));
            if (CurrentForm is { Name: TransformationRules.WildShape, AdvancedVersion: true } &&
                !info.Benefits.Any(fact => fact.StartsWith("Range:", StringComparison.OrdinalIgnoreCase) &&
                    (fact.Contains("Self", StringComparison.OrdinalIgnoreCase) || fact.Contains("Touch", StringComparison.OrdinalIgnoreCase))))
                continue;
            var castTime = info.Benefits.FirstOrDefault(fact => fact.StartsWith("Casting Time:", StringComparison.OrdinalIgnoreCase));
            if (castTime is null)
                continue;
            var spellTiming = castTime.Contains("bonus action", StringComparison.OrdinalIgnoreCase) ? Bonus
                : castTime.Contains("reaction", StringComparison.OrdinalIgnoreCase) ? Reaction
                : castTime.StartsWith("Casting Time: 1 action", StringComparison.OrdinalIgnoreCase) ? Action : "";
            var graveCantrip = SupplementalDomain.Name == SupplementalClericDomains.Grave && spell.Name == "Spare the Dying";
            var effect = SpellStatusRules.FromSpell(spell.Name, info, Sheet.Advanced);
            var meleeSpell = info.Description.Contains("melee spell attack", StringComparison.OrdinalIgnoreCase) ||
                info.Benefits.Any(fact => fact.Contains("melee spell attack", StringComparison.OrdinalIgnoreCase));
            if (graveCantrip && timing == Bonus && spellTiming != Bonus)
                yield return new("Spare the Dying · Circle of Mortality (30 ft.)", "spell", SpellLevel: 0, Effect: effect);
            if (SupplementalDomain is (SupplementalClericDomains.Order, >= 6) && timing == Bonus && spellTiming == Action &&
                spell.Level > 0 && SupplementalClericDomains.IsEnchantment(spell.Name))
                foreach (var (level, count, key) in Slots().Where(slot => slot.Level >= spell.Level))
                    yield return new($"{spell.Name} · Embodiment of the Law · slot {level}", "spell", key, count, spell.Level, Effect: effect,
                        SecondaryUse: SupplementalClericDomains.Embodiment, SecondaryLimit: Math.Max(1, CharacterStats.Modifier(Stats, Ability.Wisdom)));
            if (outside && spell.Level > 0 && castTime.Contains("(ritual)", StringComparison.OrdinalIgnoreCase) &&
                RitualCastingRules.CanCast(Sheet, State, spell, domainSpells, customSpells))
                yield return new($"{spell.Name} · ritual", "spell", SpellLevel: spell.Level, Effect: effect, IsRitual: true,
                    CastingTime: $"{castTime["Casting Time:".Length..].Trim()} + {(CharacterStats.Feature(Sheet, "Scholarly Excellence") == "Ritual Efficiency" ? 1 : 10)} minutes · no slot");
            if ((outside || timing == Bonus) && spell.Level == 0 &&
                CharacterStats.Feature(Sheet, "Scholarly Excellence") == "Rote Memorization" &&
                CharacterStats.Feature(Sheet, "Rote Memorization cantrip") == spell.Name)
                yield return new($"{spell.Name} · Rote Memorization", "spell", "Rote Memorization", CharacterStats.Proficiency(Sheet), 0,
                    Effect: effect, CastingTime: "1 bonus action");
            if (outside || spellTiming == timing)
                foreach (var grant in featSpells.Where(grant => grant.Spell.Name == spell.Name))
                    yield return new($"{spell.Name} · {grant.Feat}", "spell", $"feat-spell:{grant.Feat}:{spell.Name}", 1, spell.Level,
                        Effect: effect, MeleeAttack: meleeSpell, CastingTime: outside ? castTime["Casting Time:".Length..].Trim() : null);
            if (!castable.Any(candidate => candidate.Name == spell.Name))
                continue;
            var canIntensifySignature = !outside && timing == Bonus && spellTiming == Action && Sheet.Advanced && Wizard is { Level: >= 19 } a5eWizard &&
                ElfBladesingerRules.WizardChoices(true, a5eWizard.Level).Any(choice => CharacterStats.Feature(Sheet, choice) == spell.Name);
            if (canIntensifySignature)
                yield return new($"{spell.Name} · Signature Spell", "spell", $"Wizard signature:{spell.Name}", 1, spell.Level,
                    Effect: effect, MeleeAttack: meleeSpell);
            if (!outside && spellTiming != timing)
                continue;
            var casting = outside ? castTime["Casting Time:".Length..].Trim() : null;
            if (Wizard is { } wizard && spell.Level > 0)
            {
                var features = ElfBladesingerRules.WizardChoices(Sheet.Advanced, wizard.Level)
                    .Where(choice => CharacterStats.Feature(Sheet, choice) == spell.Name).ToArray();
                if (features.Any(choice => choice.StartsWith("Signature Spell", StringComparison.Ordinal)))
                    yield return new($"{spell.Name} · Signature Spell", "spell", $"Wizard signature:{spell.Name}", 1, spell.Level,
                        Effect: effect, MeleeAttack: meleeSpell, CastingTime: casting);
                if ((features.Any(choice => choice.StartsWith("Spell Mastery", StringComparison.Ordinal)) || Sheet.Advanced && wizard.Level >= 20 && spell.Level == 1) &&
                    (Sheet.Magic.Prepared.Any(prepared => prepared.Name == spell.Name) || Sheet.Magic.AlwaysPrepared.Contains(spell.Name)) && Sheet.Magic.Spellbook.Any(known => known.Name == spell.Name))
                    yield return new($"{spell.Name} · {(Sheet.Advanced ? "True Magician" : "Spell Mastery")}", "spell",
                        SpellLevel: spell.Level, Effect: effect, MeleeAttack: meleeSpell, CastingTime: casting);
            }
            if (spell.Level > 0 && ArtificerSorcererRules.Sorcerer(Sheet, State) is { Archetype: "Aberrant Mind", Level: >= 6 } psion &&
                ArtificerSorcererRules.GrantedSpells(psion.Archetype, psion.Level, Sheet.Advanced).Any(grant => grant.Name == spell.Name))
                yield return new($"{spell.Name} · Psionic Sorcery", "spell", SorceryKey, SorceryMaximum, spell.Level,
                    Cost: spell.Level, Effect: effect, MeleeAttack: meleeSpell, CastingTime: casting);
            if (spell.Level > 0 && spell.Name == "Darkness" &&
                ArtificerSorcererRules.Sorcerer(Sheet, State) is { Archetype: "Shadow Magic", Level: >= 3 })
                yield return new("Darkness · Eyes of the Dark", "spell", SorceryKey, SorceryMaximum, spell.Level, Cost: 2, Effect: effect,
                    Instruction: "You can see through this darkness.", CastingTime: casting);
            if (!Sheet.Advanced && spell.Level is >= 6 and <= 9 && ClassLevel("Warlock") >= spell.Level * 2 - 1 &&
                (CharacterStats.Feature(Sheet, $"Mystic Arcanum {spell.Level}") == spell.Name ||
                 CharacterStats.Feature(Sheet, $"Mystic Arcanum {spell.Level}") is null && State.Classes.Length == 1))
            {
                yield return new($"{spell.Name} · Mystic Arcanum", "spell", $"arcanum:{spell.Level}", 1, spell.Level,
                    Effect: effect, MeleeAttack: meleeSpell, CastingTime: casting);
                continue;
            }
            if (spell.Level == 0)
            {
                yield return new(spell.Name, "spell", SpellLevel: 0, Effect: effect, MeleeAttack: meleeSpell, CastingTime: casting);
                if (timing == Action && SubclassFeatureRules.For(Sheet, State)
                    .Any(grant => grant.Feature.Name == "Extra Attack" && !grant.SwordCoast))
                    yield return new($"{spell.Name} · replace one attack", "attack-cantrip", SpellLevel: 0, Effect: effect);
            }
            else
            {
                foreach (var (level, count, key) in Slots().Where(slot => slot.Level >= spell.Level))
                    yield return new($"{spell.Name} · {(key.StartsWith("pact:") ? "Pact" : "slot")} {level}",
                        "spell", key, count, spell.Level, Effect: effect, MeleeAttack: meleeSpell, CastingTime: casting);
                var warlock = ClassLevel("Warlock");
                if (Sheet.Advanced && warlock > 0)
                    for (var level = spell.Level; level <= Math.Min(5, (warlock + 1) / 2); level++)
                        yield return new($"{spell.Name} · level {level} ({PactCosts[level]} pact points)",
                            "spell", "pact-points", PlayRules.AdvancedPactPoints[warlock], spell.Level, PactCosts[level], effect, CastingTime: casting);
            }
        }
    }
}
