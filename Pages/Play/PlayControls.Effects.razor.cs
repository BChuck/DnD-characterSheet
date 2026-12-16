using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private string effectName = "";
    private int rounds = 1;
    private string effectRules = "", effectSummary = "";
    private bool newEffectAppliesToSelf = true;
    private readonly Dictionary<bool, string[]> statusSpellNames = [];
    private bool EffectRulesAdvanced => effectRules switch { "advanced" => true, "legacy" => false, _ => Sheet.Advanced };
    private string[] StatusSpellNames
    {
        get
        {
            var advanced = EffectRulesAdvanced;
            if (!statusSpellNames.TryGetValue(advanced, out var names))
            {
                var books = PlayRules.Books(Sheet);
                names = SpellDetails.NamesFor(advanced, books).Concat(customSpells.Select(spell => spell.Name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Where(name => StatusFor(name, advanced) is not null).Order().ToArray();
                statusSpellNames[advanced] = names;
            }
            return names;
        }
    }

    private ActiveEffect? StatusFor(string name, bool advanced)
    {
        var custom = customSpells.FirstOrDefault(spell => spell.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return SpellStatusRules.FromSpell(custom?.Name ?? name, custom?.ToInfo()
            ?? SpellDetails.For(name, null, advanced, PlayRules.Books(Sheet)), advanced);
    }

    private void PickEffect()
    {
        var guessed = StatusFor(effectName.Trim(), EffectRulesAdvanced);
        rounds = guessed?.Rounds ?? 1;
        effectSummary = guessed?.Summary ?? "";
        manualActions = guessed is not null && ContinuingActions(guessed with { AffectsSelf = true }).Any();
        controlEffect = true;
        manualBaseLevel = manualActions ? SpellDetails.LevelFor(guessed!.Name, EffectRulesAdvanced, PlayRules.Books(Sheet)) ?? 0 : 0;
        effectSlot = manualActions ? manualBaseLevel : 2;
        effectHpBonus = 0;
        hpEffectEndsOnLongRest = guessed?.EndsOnLongRest == true;
    }
    private bool manualActions, controlEffect;
    private int manualBaseLevel;
    private int effectSlot = 2, effectHpBonus;
    private bool hpEffectEndsOnLongRest;
    private string EffectHpSource => HitPointEffects.Source(effectName);
    private bool RollsStatusHp => EffectHpSource is HitPointEffects.Feast or HitPointEffects.Investments;
    private bool CanTrackEffect => !string.IsNullOrWhiteSpace(effectName) && rounds >= 0 &&
        (RollsStatusHp ? effectHpBonus is >= 2 and <= 20 :
            EffectHpSource is HitPointEffects.Harm or HitPointEffects.LifeDrain ? effectHpBonus is < 0 and >= -9999 :
            effectHpBonus is >= -9999 and <= 9999);
    private void RollFeastBonus() => effectHpBonus = HitPointEffects.RollFeast();

    private string concentrationMethod = "";

    private Task RecordOverclockedConcentration(ChangeEventArgs args) =>
        Commit(State with { OverclockedConcentrationKnown = args.Value is true }, "Invocation selection updated.");

    private Task LoseConcentration() =>
        Commit(RemoveEffects(ConcentrationRules.Active(State)), "Concentration ended.");

    private Task RefreshSpellmaster() => Commit(State with
    {
        Uses = State.Uses.Where(entry => !ConcentrationRules.IsSpellmasterKey(entry.Key)).ToDictionary()
    }, "Extended rest recorded. Spellmaster uses restored.");

    private string DescribeEffect(ActiveEffect effect)
    {
        var benefits = PlayRules.EffectBenefits(effect);
        if (benefits.Length > 0)
            return benefits;
        if (effect.Summary is not null)
            return effect.Summary;
        if (!SpellDetails.HasName(effect.Name))
            return "";
        return SpellDetails.For(effect.Name, null, Sheet.Advanced, PlayRules.Books(Sheet)).Benefits
            .FirstOrDefault(fact => fact.StartsWith("Effect:", StringComparison.Ordinal)) ?? "";
    }

    private Task AddEffect()
    {
        var name = effectName.Trim();
        if (!CanTrackEffect || name.Equals(PlayRules.HasteLethargy, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;

        var knownName = StatusSpellNames.FirstOrDefault(option => option.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? name;
        var effect = StatusFor(knownName, EffectRulesAdvanced);
        var added = (effect ?? new ActiveEffect(knownName, rounds)) with
        {
            Rounds = rounds,
            Concentration = false,
            AffectsSelf = newEffectAppliesToSelf,
            CastSlot = manualActions || EffectHpSource == HitPointEffects.Aid ? effectSlot : effect?.CastSlot ?? 0,
            ControlledByOther = manualActions && !controlEffect,
            MaxHpBonus = EffectHpSource == HitPointEffects.Aid ? 0 : effectHpBonus,
            EndsOnLongRest = hpEffectEndsOnLongRest
        };
        if (added.AffectsSelf && added.MaxHpBonus < 0 && HitPointEffects.ReductionProtection(State) is { } protection)
        {
            status = $"{protection} prevented maximum HP loss.";
            return Task.CompletedTask;
        }
        return Commit(TrackCombatEffect(State, added), $"{added.Name} tracked.");
    }

    private Task ApplyTrackedEffect(ActiveEffect effect)
    {
        if (effect.MaxHpBonus < 0 && HitPointEffects.ReductionProtection(State) is { } protection)
        {
            status = $"{protection} prevented maximum HP loss.";
            return Task.CompletedTask;
        }
        return Commit(State with
    {
        Effects = State.Effects.Select(existing => ReferenceEquals(existing, effect) ? existing with
        {
            AffectsSelf = true,
            MaxHpBonus = HitPointEffects.Source(effect.Name) == HitPointEffects.Feast && effect.MaxHpBonus == 0
                ? HitPointEffects.RollFeast() : effect.MaxHpBonus
        } : existing).ToArray()
        }, $"{effect.Name} applied to this character.");
    }

    private Task RestoreMaximumHp(ActiveEffect effect)
    {
        var restoration = State.Effects.FirstOrDefault(entry => entry.Name == HitPointEffects.Restoration);
        return restoration is null || !effect.AffectsSelf || HitPointEffects.Bonus(effect) >= 0 || effect.Name == HitPointEffects.HomunculusTransfer
            ? Task.CompletedTask
            : Commit(State with { Effects = State.Effects.Where(entry => !ReferenceEquals(entry, effect) && !ReferenceEquals(entry, restoration)).ToArray() },
                $"Greater Restoration ended {effect.Name}.");
    }

    private Task CompleteTruePolymorph(ActiveEffect effect) =>
        Commit(TransformationRules.SetEffect(State, effect with { Rounds = 0, Concentration = false }),
            "True Polymorph now lasts until ended.");

    private Task ToggleFear(ActiveEffect effect)
    {
        var name = effect.Name == "Frightened" ? Conditions.HiddenFear : "Frightened";
        return Commit(State with { Effects = State.Effects.Select(e => ReferenceEquals(e, effect)
            ? e with { Name = name, Summary = Conditions.Summary(name, Sheet.Advanced) } : e).ToArray() }, $"{name} updated.");
    }

    private Task RemoveEffect(ActiveEffect selected)
    {
        var effects = State.Effects.Where(effect => !ReferenceEquals(effect, selected) &&
            !(selected.Name == HitPointEffects.Homunculus && effect.Name == HitPointEffects.HomunculusTransfer)).ToList();
        if (selected.Name == PlayRules.Haste && selected.AffectsSelf && PlayRules.IsHasted(State) && State.InCombat)
            effects.Add(new(PlayRules.HasteLethargy, State.TurnActive ? 2 : 1, AffectsSelf: true));
        return Commit(State with { Effects = effects.ToArray() }, $"{selected.Name} ended.");
    }

    private static PlayState TrackCombatEffect(PlayState state, ActiveEffect added, bool keepConcentration = false)
    {
        // Recasting a summon must not inherit the previous creature’s initiative or completed turn.
        if (!added.ControlledByOther && added.CompanionId == null &&
            CompanionTurns.Reminder(added.Name, added.AdvancedVersion == true) != null)
            added = added with { CompanionId = Guid.NewGuid() };
        var dropsConcentration = added.Name == "Rage" || (added.Concentration && !keepConcentration);
        var effects = state.Effects.Where(existing =>
            (!existing.Name.Equals(added.Name, StringComparison.OrdinalIgnoreCase) || added.Name == HitPointEffects.LifeDrain ||
                // Keep outbound casts independent from incoming effects. Aid can cover
                // several groups at once. HP reconciliation only applies the strongest.
                (existing.DirectTargets && added.ReceivedOffer.HasValue) ||
                (existing.ReceivedOffer.HasValue && added.DirectTargets) ||
                (added.Name == HitPointEffects.Aid && (added.DirectTargets || added.ReceivedOffer.HasValue)) ||
                HitPointEffects.ChangesMaximum(added) && (existing.AffectsSelf != added.AffectsSelf ||
                    existing.AffectsSelf && HitPointEffects.Bonus(existing) != HitPointEffects.Bonus(added))) &&
            !(dropsConcentration && existing.Concentration)).ToList();
        effects.Add(added);
        if (PlayRules.IsHasted(state) && !PlayRules.IsHasted(state with { Effects = effects.ToArray() }))
            effects.Add(new(PlayRules.HasteLethargy, state.TurnActive ? 2 : 1, AffectsSelf: true));
        return state with { Effects = effects.ToArray() };
    }
}
