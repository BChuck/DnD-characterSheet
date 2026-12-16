using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private Task ToggleCombat() => initiative == null ? Task.CompletedTask :
        State.InCombat ? initiative.ConfirmEndCombat() : initiative.OpenRolls();

    private Task<bool> LeaveCombat() => State.InCombat ? ChangeCombat(false) : Task.FromResult(true);

    private Task<bool> ConsumeBlessing() => !PlayRules.HasSelfEffect(State, SubclassFeatureRules.VigilantBlessing)
        ? Task.FromResult(true)
        : Commit(State with { Effects = State.Effects.Where(e => e.Name != SubclassFeatureRules.VigilantBlessing || !e.AffectsSelf).ToArray() },
            "Initiative rolled · Vigilant Blessing ended.");

    private Task<bool> EnterSharedCombat(InitiativeOrder order) =>
        ChangeCombat(order.Current == Character.Id, order);

    private Task<bool> ChangeCombat(bool active, InitiativeOrder? order = null)
    {
        pendingEndTurn = null;
        openMenu = null;
        return Commit(State with
        {
            Creatures = State.Creatures?.Select(c => c.NewTurn()).ToArray(), CompletedCompanions = null,
            LastCombatEndId = State.InCombat ? null : initiative?.CombatEndId,
            InCombat = !State.InCombat, TurnActive = !State.InCombat && active,
            SharedTurn = active ? order?.TurnKey : null,
            Round = State.InCombat || !active ? 0 : order?.Round ?? 1,
            ActionUsed = false, BonusUsed = false, AttacksRemaining = 0, BonusSpellCast = false, OtherLeveledSpellCast = false,
            AttackCantripUsed = false, HasteActionUsed = false, AttacksMade = 0, OffHandOptions = null, SecondOffHand = null, DivineStrikeUsed = false,
            Uses = State.InCombat ? State.Uses : State.Uses.Where(entry => entry.Key != SupplementalClericDomains.Keeper).ToDictionary(),
            Effects = State.Effects.Where(effect => effect.Name is not ("Order's Wrath" or "Protective Bond transfer" or "Flash Fight" or RaceSpellRules.RavenQueen)).Select(e => e with { CastThisTurn = false }).ToArray() }, State.InCombat ? "Combat ended."  : active ? "Combat started. Your first turn is active." : "Combat started. Your turn will start automatically.");
    }

    private Task<bool> StartTurn(InitiativeOrder? order = null)
    {
        pendingEndTurn = null;
        openMenu = null;
        return Commit(State with
        {
            Creatures = State.Creatures?.Select(c => SeparateEntry(c.TurnKey) == null ? c.NewTurn() : c).ToArray(),
            CompletedCompanions = null, TurnActive = true, Round = order?.Round ?? State.Round + 1, SharedTurn = order?.TurnKey,
            Uses = State.Uses.Where(entry => entry.Key != SupplementalClericDomains.Keeper).ToDictionary(),
            Effects = State.Effects.Where(effect => effect.Name is not ("Order's Wrath" or "Flash Fight" or RaceSpellRules.RavenQueen)).ToArray(),
            ActionUsed = false, BonusUsed = false, AttacksRemaining = 0, BonusSpellCast = false, OtherLeveledSpellCast = false,
            AttackCantripUsed = false, HasteActionUsed = false, AttacksMade = 0, OffHandOptions = null, SecondOffHand = null, DivineStrikeUsed = false
        }, "Your turn started.");
    }

    private Task<bool> FollowTurn(InitiativeOrder order)
    {
        if (!State.InCombat || Busy) return Task.FromResult(false);
        if (order.ShouldStart(Character.Id, State)) return StartTurn(order);
        // A different device can skip this character without clicking End turn here.
        if (State.TurnActive && State.SharedTurn != null && order.Current != Character.Id)
        {
            openMenu = null;
            pendingEndTurn = null;
            return Commit(State with { TurnActive = false }, "Initiative advanced to the next participant.");
        }
        return Task.FromResult(false);
    }

    private PartyInitiativePanel? initiative;
    private async Task EndTurn(bool rollSanctuary = false, bool skip = false)
    {
        if (Busy || !State.TurnActive) return;
        var endingTurn = sharedOrder.TurnKey;
        if (!skip && Pending.Any())
        {
            pendingEndTurn = rollSanctuary;
            return;
        }
        pendingEndTurn = null;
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
        if (await Commit(State with { TurnActive = false, OffHandOptions = null, SecondOffHand = null, ReactionUsed = false, AttacksRemaining = 0, BonusSpellCast = false, OtherLeveledSpellCast = false,
            Effects = effects.Select(e => e with { CastThisTurn = false }).ToArray(), TemporaryHp = temporaryHp }, message) && initiative is not null)
            await initiative.AdvancePlayer(endingTurn);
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
        if (isAttack)
        {
            var lead = CharacterStats.EquippedAttacks(Character).FirstOrDefault(a => move.StartsWith($"Attack · {a.Name} (", StringComparison.Ordinal));
            state = RecordLeadWeapon(state, lead?.Name);
        }
        return Commit(CountAction(state, PinFor(HasteAction, new(move, "haste"))) with { HasteActionUsed = true, AttacksMade = State.AttacksMade + (isAttack ? 1 : 0) },
            $"Haste action used · {move}.", trigger: isAttack ? ReminderTrigger.Attack : null, detail: move);
    }
}
