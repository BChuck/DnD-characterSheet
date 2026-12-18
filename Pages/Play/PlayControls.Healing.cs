namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    internal sealed record HealingFormula(string Name, int Targets, int Dice, int Sides, int Bonus)
    {
        internal int Maximum => Math.Max(0, Dice * Sides + Bonus);
        public override string ToString() => $"{Dice}d{Sides}" + (Bonus == 0 ? "" : $" {CharacterStats.Signed(Bonus)}");
    }

    private HealingFormula? healingSpell;
    private int? healingTotal;
    private string? healingRoll;

    private HealingFormula? HealingFor(Move move)
    {
        if (move.Kind == "lay-ally" && Allies.Any()) return new("Lay on Hands", 1, 0, 0, move.Cost);
        if (move.Source is { Name: "Aura of Vitality" } aura && move.FollowUp != null)
            return new(aura.Name, 1, 2, 6, PhbDomain.Name == PhbDomainRules.Life ? 2 + Math.Max(3, aura.CastSlot) : 0);
        if (!CastsSpell(move) || move.SpellLevel < 1) return null;
        var name = move.ItemSpell?.Spell.Name ?? SpellRowName(move);
        var slot = CastRank(move);
        var modifier = Enum.TryParse<Ability>(Stats.Magic.Ability, true, out var ability)
            ? CharacterStats.Modifier(Stats, ability) : 0;
        if (PhbDomain.Name == PhbDomainRules.Life) modifier += 2 + slot;
        return HealingDice(name, slot, modifier);
    }

    internal static HealingFormula? HealingDice(string name, int slot, int modifier) => name switch
    {
        "Cure Wounds" => new(name, 1, slot, 8, modifier),
        "Healing Word" => new(name, 1, slot, 4, modifier),
        "Mass Cure Wounds" => new(name, 6, slot - 2, 8, modifier),
        "Mass Healing Word" => new(name, 6, slot - 2, 4, modifier),
        "Prayer of Healing" => new(name, 6, slot, 8, modifier),
        _ => null
    };

    private void RollHealing()
    {
        if (healingSpell is not { } spell) return;
        var maximum = PhbDomain is (PhbDomainRules.Life, >= 17);
        var rolls = Enumerable.Range(0, spell.Dice)
            .Select(_ => maximum ? spell.Sides : Random.Shared.Next(1, spell.Sides + 1)).ToArray();
        healingTotal = Math.Max(0, rolls.Sum() + spell.Bonus);
        healingRoll = $"{string.Join(" + ", rolls)} {CharacterStats.Signed(spell.Bonus)} = {healingTotal} HP";
    }

    // Save the outgoing heals with the slot and action. Each recipient saves the
    // receipt with its HP change, so polling and reopening cannot replay a cast.
    private PlayState ApplyHealing(PlayState state, PartyHealing[]? deliveries, ref string message)
    {
        if (deliveries == null) return state;
        var pending = state.PendingHealing.Where(h =>
            !Allies.Any(a => a.Id == h.Target && a.Play?.HealingReceipts.Contains(h.Id) == true)).ToList();
        foreach (var heal in deliveries)
        {
            if (heal.Target == Character.Id)
            {
                state = ReceiveHealing(state, heal, MaxHp, out var detail);
                message += $" {detail}.";
            }
            else
            {
                pending.Add(heal);
                var recipient = Allies.First(a => a.Id == heal.Target).Sheet.Name;
                message += heal.EndEffect != null ? $" Sent relief from {heal.EndEffect} to {recipient}."
                    : $" Sent {heal.Amount} {(heal.Temporary ? "temporary HP" : "healing")} to {recipient}.";
            }
        }
        return state with { PendingHealing = pending.ToArray() };
    }

    internal static PlayState ReceiveHealing(PlayState state, PartyHealing heal, int maximum, out string detail)
    {
        detail = "";
        if (state.HealingReceipts.Contains(heal.Id)) return state;
        if (heal.EndEffect != null)
        {
            // Resolve one specific source. A stale delivery must not clear a
            // different fear or charm, or apply the temporary HP alternative.
            var index = Array.FindIndex(state.Effects, e => heal.Spell == TwilightDomainRules.Sanctuary &&
                e.Name == heal.EndEffect && e.ReceivedOffer == heal.EffectOffer && Conditions.SanctuaryCondition(e) != null);
            detail = index < 0 ? $"{heal.EndEffect} already ended" : $"Twilight Sanctuary ended {heal.EndEffect}";
            return state with
            {
                Effects = index < 0 ? state.Effects : state.Effects.Where((_, i) => i != index).ToArray(),
                HealingReceipts = [heal.Id, .. state.HealingReceipts]
            };
        }
        if (heal.Temporary)
        {
            // Temporary HP is a separate pool, even when normal healing is blocked.
            var protectedForm = TransformationRules.Active(state)?.Name == TransformationRules.MassPolymorph;
            var replace = !protectedForm && heal.Amount > state.TemporaryHp;
            detail = replace ? $"{heal.Spell} granted {heal.Amount} temporary HP" :
                $"{heal.Spell} · kept {TransformationRules.TemporaryHp(state)} temporary HP";
            return state with
            {
                TemporaryHp = replace ? heal.Amount : state.TemporaryHp,
                HealingReceipts = [heal.Id, .. state.HealingReceipts]
            };
        }
        var before = TransformationRules.CurrentHp(state);
        var amount = before == 0 ? heal.AtZero ?? heal.Amount : heal.Amount;
        if (PlayRules.CanRegainHp(state))
        {
            state = TransformationRules.Heal(state, Math.Max(0, amount), maximum);
            detail = $"{heal.Spell} restored {TransformationRules.CurrentHp(state) - before} HP";
        }
        else detail = $"Chill Touch prevented healing from {heal.Spell}";
        return state with { HealingReceipts = [heal.Id, .. state.HealingReceipts] };
    }
}
