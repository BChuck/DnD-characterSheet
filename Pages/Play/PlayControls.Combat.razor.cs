using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private Task ToggleCombat()
    {
        openMenu = null;
        return Commit(State with { InCombat = !State.InCombat, TurnActive = !State.InCombat, Round = State.InCombat ? 0 : 1,
            ActionUsed = false, BonusUsed = false, AttacksRemaining = 0, BonusSpellCast = false, OtherLeveledSpellCast = false,
            AttackCantripUsed = false, HasteActionUsed = false, AttacksMade = 0, DivineStrikeUsed = false,
            Uses = State.InCombat ? State.Uses : State.Uses.Where(entry => entry.Key != SupplementalClericDomains.Keeper).ToDictionary(),
            Effects = State.Effects.Where(effect => effect.Name is not ("Order's Wrath" or "Protective Bond transfer" or "Flash Fight" or RaceSpellRules.RavenQueen)).ToArray() }, State.InCombat ? "Combat ended." : "Combat started. Your first turn is active.");
    }

    private Task StartTurn()
    {
        openMenu = null;
        return Commit(State with
        {
            TurnActive = true, Round = State.Round + 1,
            Uses = State.Uses.Where(entry => entry.Key != SupplementalClericDomains.Keeper).ToDictionary(),
            Effects = State.Effects.Where(effect => effect.Name is not ("Order's Wrath" or "Flash Fight" or RaceSpellRules.RavenQueen)).ToArray(),
            ActionUsed = false, BonusUsed = false, AttacksRemaining = 0, BonusSpellCast = false, OtherLeveledSpellCast = false,
            AttackCantripUsed = false, HasteActionUsed = false, AttacksMade = 0, DivineStrikeUsed = false
        }, "Your turn started.");
    }

    private Task EndTurn(bool rollSanctuary = false)
    {
        openMenu = null;
        var expired = State.Effects.Where(effect => effect.Rounds == 1 && effect.Name != TransformationRules.TruePolymorph).Select(effect => effect.Name).ToArray();
        var effects = State.Effects.Where(effect => effect.Rounds != 1 || effect.Name == TransformationRules.TruePolymorph)
            .Select(effect => effect.Rounds == 0 ? effect : effect with
            {
                Rounds = effect.Rounds - 1,
                Concentration = effect.Concentration && !(effect.Rounds == 1 && effect.Name == TransformationRules.TruePolymorph)
            }).ToList();
        if (PlayRules.IsHasted(State) && State.Effects.Any(effect => effect.AffectsSelf && effect.Name == PlayRules.Haste && effect.Rounds == 1))
            effects.Add(new(PlayRules.HasteLethargy, 1, AffectsSelf: true));
        var temporaryHp = State.TemporaryHp;
        var message = expired.Length == 0 ? "Turn ended. Reaction refreshed." : $"Turn ended. Expired: {string.Join(", ", expired)}.";
        if (rollSanctuary && State.TurnActive && InTwilightSanctuary)
        {
            var rolled = TwilightLevel + Random.Shared.Next(1, 7);
            temporaryHp = Math.Max(temporaryHp, rolled);
            message += $" Twilight Sanctuary rolled {rolled} temporary HP. You have {temporaryHp}.";
        }
        return Commit(State with { TurnActive = false, ReactionUsed = false, AttacksRemaining = 0, BonusSpellCast = false, OtherLeveledSpellCast = false,
            Effects = effects.ToArray(), TemporaryHp = temporaryHp }, message);
    }

    private IEnumerable<string> HasteActions() => CharacterStats.EquippedAttacks(Character)
        .Select(attack => $"Attack · {attack.Name} ({attack.AttackRoll}, {attack.Damage})")
        .Concat([EquipmentBlocksCasting ? "Attack · Unarmed strike (Disadvantage)" : "Attack · Unarmed strike",
            "Dash", "Disengage", "Hide", "Use an Object"]);

    private bool CanUseHasteAction(string move) =>
        (!move.StartsWith("Attack", StringComparison.Ordinal) || CurrentForm is null && !PlayRules.HasSelfEffect(State, TransformationRules.GaseousForm)) &&
        (move != "Use an Object" || TransformationRules.CanUseEquipment(State)) &&
        !ConditionsNow.NoActions && !(ConditionsNow.OneAction && State.BonusUsed) && State.TurnActive && PlayRules.IsHasted(State) && !State.HasteActionUsed && !PlayRules.IsLethargic(State) &&
        (!PlayRules.IsSlowed(State) || (!State.BonusUsed &&
            (!move.StartsWith("Attack", StringComparison.Ordinal) || State.AttacksMade == 0)));

    private Task<bool> UseHasteAction(string move)
    {
        if (!CanUseHasteAction(move))
            return Task.FromResult(false);
        var isAttack = move.StartsWith("Attack", StringComparison.Ordinal);
        var state = isAttack ? EndAttackInvisibility(State) : State;
        var gear = GearState.From(Character);
        if (isAttack && gear.TwoHanded && move.StartsWith($"Attack · {gear.Right} (", StringComparison.Ordinal))
            state = state with { Effects = state.Effects.Where(effect => effect.Name != SubclassFeatureRules.Bladesong).ToArray() };
        return Commit(state with { HasteActionUsed = true, AttacksMade = State.AttacksMade + (isAttack ? 1 : 0) },
            $"Haste action used · {move}.");
    }
}
