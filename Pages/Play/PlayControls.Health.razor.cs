using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private enum HpAction { Damage, Heal, Temporary }
    private string damageHpRider = "";
    private bool IsHarmDamage => damageHpRider is "LegacyHarm" or "LegacyHarmSaved" or "AdvancedHarm";
    private static readonly int[] HpIncrements = [1, 5, 10, 25];
    private static readonly string[] HpDamageTypes =
        ["Slashing", "Bludgeoning", "Piercing", "Cold", "Fire", "Lightning", "Acid",
         "Necrotic", "Poison", "Psychic", "Radiant", "Thunder", "Force"];
    private HpAction? hpAction;
    private Guid healingRecipient;
    private string hpAmount = "0";
    private int HpAmount => int.TryParse(hpAmount, out var amount) && amount is >= 0 and <= 9999 ? amount : 0;
    private bool CanApplyHp => !Busy && HpAmount > 0;

    private static string HpActionLabel(HpAction action) => action switch
    {
        HpAction.Damage => "Take Damage",
        HpAction.Heal => "Heal",
        _ => "Set temporary HP"
    };

    private static string HpButtonStyle(HpAction action) => action switch
    {
        HpAction.Damage => "btn-danger",
        HpAction.Heal => "btn-outline-success",
        _ => "btn-outline-secondary"
    };

    private void ToggleHpAction(HpAction action)
    {
        if (Focused) openMenu = null;
        var wasOpen = hpAction == action;
        CloseHpAction();
        if (!Busy && !wasOpen)
            hpAction = action;
    }

    private void CloseHpAction()
    {
        if (Busy) return;
        hpAction = null;
        healingRecipient = Guid.Empty;
        hpAmount = "0";
        dampenDamage = nonmagicalWeaponDamage = interceptDamage = false;
        songDefenseSlot = "";
        damageHpRider = "";
    }

    private void HandleHpKey(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
            CloseHpAction();
    }

    private void AddHpAmount(int increment) => hpAmount = Math.Min(9999, HpAmount + increment).ToString();

    private async Task ApplyHpAction(string? type = null)
    {
        if (!CanApplyHp) return;
        var amount = HpAmount;
        var applied = hpAction switch
        {
            HpAction.Damage when type is not null => await Damage(amount, type),
            HpAction.Heal => await Heal(amount),
            HpAction.Temporary => await TemporaryHp(amount),
            _ => false
        };
        if (applied)
            CloseHpAction();
    }

    [Parameter] public int ConstitutionSave { get; set; }

    private string ConcentrationRoll
    {
        get
        {
            var song = SubclassFeatureRules.BladesongBonus(Stats, State);
            return $"CON {CharacterStats.Signed(ConcentrationBonus)}" +
                (song > 0 ? $" (includes +{song} Bladesong)" : "") + ConcentrationMode;
        }
    }

    // Preview and application share defenses, including Song of Defense and damage riders.
    private (int Damage, bool Immune, bool Resisted, bool Dampened, bool Intercepted,
        (int Level, int Count, string Key) Defense) ResolveHit(int amount, string damageType)
    {
        var dampened = dampenDamage && CanDampenDamage && PhbDomainRules.Elements.Contains(damageType);
        var pendingTransfer = PlayRules.HasSelfEffect(State, "Protective Bond transfer");
        var intercepted = pendingTransfer || (interceptDamage && CanInterceptDamage);
        var selected = CanUseSongOfDefense ? DefenseSlots.FirstOrDefault(slot => slot.Key == songDefenseSlot) : default;
        var (damage, immune, resisted, _, defense) = new HitRules(Character, State)
            .Resolve(amount, damageType, nonmagicalWeaponDamage, dampened, intercepted, selected);
        if (IsHarmDamage && TransformationRules.CurrentHp(State) > 0)
            damage = Math.Min(damage, TransformationRules.CurrentHp(State) - 1 +
                (CurrentForm?.Name == TransformationRules.MassPolymorph ? 0 : State.TemporaryHp));
        return (damage, immune, resisted, dampened, intercepted, defense);
    }

    private Task<bool> Damage(int amount, string damageType)
    {
        if (IsHarmDamage && damageType != "Necrotic")
            return Task.FromResult(false);
        var (damage, immune, resisted, dampened, intercepted, defense) = ResolveHit(amount, damageType);
        var form = CurrentForm?.Form;
        var uses = defense.Level > 0 ? new Dictionary<string,int>(State.Uses) { [defense.Key] = Uses(defense.Key) + 1 } : State.Uses;
        var damaged = HitRules.Apply(State, damage, out var absorbed);
        var concentration = damage > 0 && State.Effects.Any(effect => effect.Concentration)
            ? damaged.HitPoints <= 0 ? " Concentration ended." : $" Concentration save DC {ConcentrationRules.SaveDc(Stats, State, damage)} · {ConcentrationRoll}."
            : "";
        var reverted = form is not null && TransformationRules.Active(damaged) is null;
        var next = damaged with {
            Uses = uses,
            ReactionUsed = State.ReactionUsed || ((dampened || intercepted || defense.Level > 0) && State.InCombat) };
        var reductionMessage = "";
        if (damage > 0 && damageHpRider is "LegacyHarm" or "AdvancedHarm" or "LifeDrain")
        {
            var drain = damageHpRider == "LifeDrain";
            var reduction = drain ? damage : Math.Min(damage, Math.Max(0, MaxHp - 1));
            if (HitPointEffects.ReductionProtection(State) is { } protection)
                reductionMessage = $" {protection} prevented maximum HP loss.";
            else if (CurrentForm is { } active && TransformationRules.ReplacesHp(active))
                reductionMessage = " Resolve maximum HP loss on the creature form at the table.";
            else if (reduction > 0)
            {
                next = TrackCombatEffect(next, new(drain ? HitPointEffects.LifeDrain : HitPointEffects.Harm, drain ? 0 : 600, AffectsSelf: true)
                {
                    MaxHpBonus = -reduction, EndsOnLongRest = drain
                });
                reductionMessage = $" Recorded {reduction} maximum HP reduction.";
            }
        }
        return Commit(QueueSave(next, damage),
            $"{damage} {damageType.ToLowerInvariant()} damage{(immune ? " after immunity" : resisted ? " after resistance" : "")}. {absorbed} absorbed by temporary HP.{(reverted ? " Returned to normal form." : "")}{(defense.Level > 0 ? $" Song of Defense absorbed {Math.Min(amount, 5 * defense.Level)} damage." : "")}{concentration}{reductionMessage}",
            trigger: damage > 0 ? ReminderTrigger.Damage : null, detail: damageType);
    }

    private Task<bool> Heal(int amount)
    {
        if (healingRecipient != Guid.Empty) return SendHp(healingRecipient, amount, false);
        if (PlayRules.CanRegainHp(State))
            return Commit(TransformationRules.Heal(State, amount, MaxHp), "Healing applied.");
        status = "Chill Touch prevents this character from regaining HP.";
        return Task.FromResult(false);
    }

    private Guid? dismissedSanctuary;
    private SavedCharacter? SanctuaryRecipient =>
        State.InCombat && InTwilightSanctuary && sharedOrder.FinishedTurnId is Guid turn &&
        turn != State.SanctuaryGrantTurn && turn != dismissedSanctuary
            ? Allies.FirstOrDefault(a => a.Id == sharedOrder.FinishedPlayer) : null;

    private Task<bool> EndSanctuaryEffect(Guid recipient, Guid turn, ActiveEffect effect)
    {
        if (Busy || sharedOrder.FinishedTurnId != turn || SanctuaryRecipient is not { } ally ||
            ally.Id != recipient || Conditions.SanctuaryCondition(effect) == null ||
            ally.Play?.Effects.Contains(effect) != true) return Task.FromResult(false);

        var grant = new PartyHealing(Guid.NewGuid(), recipient, TwilightDomainRules.Sanctuary, 0,
            EndEffect: effect.Name, EffectOffer: effect.ReceivedOffer);
        var message = "Twilight Sanctuary ·";
        var next = ApplyHealing(State, [grant], ref message);
        return Commit(next with { SanctuaryGrantTurn = turn }, message);
    }

    private Task<bool> SendHp(Guid recipient, int amount, bool temporary, Guid? sanctuaryTurn = null)
    {
        if (Busy || amount <= 0) return Task.FromResult(false);
        if (sanctuaryTurn.HasValue && (sharedOrder.FinishedTurnId != sanctuaryTurn || SanctuaryRecipient?.Id != recipient))
            return Task.FromResult(false);
        if (!Allies.Any(a => a.Id == recipient))
        {
            status = "That character is no longer in your party. Choose another recipient.";
            return Task.FromResult(false);
        }
        var source = sanctuaryTurn.HasValue ? TwilightDomainRules.Sanctuary : temporary ? "Temporary HP" : "Healing";
        var message = sanctuaryTurn.HasValue ? "Twilight Sanctuary ·" : "";
        var grant = new PartyHealing(Guid.NewGuid(), recipient, source, amount, Temporary: temporary);
        var next = ApplyHealing(State, [grant], ref message);
        if (sanctuaryTurn.HasValue) next = next with { SanctuaryGrantTurn = sanctuaryTurn };
        return Commit(next, message.Trim());
    }

    private Task<bool> TemporaryHp(int amount)
    {
        if (healingRecipient != Guid.Empty)
            return SendHp(healingRecipient, amount, true, SanctuaryRecipient?.Id == healingRecipient ? sharedOrder.FinishedTurnId : null);
        if (CurrentForm?.Name != TransformationRules.MassPolymorph)
            return Commit(State with { TemporaryHp = amount }, "Temporary HP set.");
        status = "Mass Polymorph’s temporary HP cannot be replaced.";
        return Task.FromResult(false);
    }
    private Task SetResistance(string type, bool enabled) => Commit(State with
    {
        ExtraResistances = enabled ? [.. State.ExtraResistances.Append(type).Distinct()] : State.ExtraResistances.Where(item => item != type).ToArray()
    }, "Resistances updated.");
}
