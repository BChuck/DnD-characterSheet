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
            var disadvantage = ConditionsNow.Level("Strife") >= 2 || ConditionsNow.Save(Ability.Constitution);
            return $"CON {CharacterStats.Signed(ConstitutionSave + song)}" +
                (song > 0 ? $" (includes +{song} Bladesong)" : "") +
                Conditions.Roll(Sheet.Feats.Contains("War Caster"), disadvantage);
        }
    }

    // Preview and application share defenses, including Song of Defense and damage riders.
    private (int Damage, bool Immune, bool Resisted, bool Dampened, bool Intercepted,
        (int Level, int Count, string Key) Defense) ResolveHit(int amount, string damageType)
    {
        var dampened = dampenDamage && CanDampenDamage && PhbDomainRules.Elements.Contains(damageType);
        var pendingTransfer = PlayRules.HasSelfEffect(State, "Protective Bond transfer");
        var intercepted = pendingTransfer || (interceptDamage && CanInterceptDamage);
        var form = CurrentForm?.Form;
        var keepNormalDefenses = CurrentForm is not { } transformation || !TransformationRules.ReplacesFeatures(transformation);
        var itemEffects = keepNormalDefenses && TransformationRules.CanUseEquipment(State)
            ? EquipmentItems.ActiveEffects(Character).ToArray() : [];
        var immune = ConditionsNow.Has("Petrified") && damageType == "Poison" || form?.Immunities.Contains(damageType) == true ||
            ItemEffectRules.HasDamageType(itemEffects, ItemEffectKind.Immunity, damageType) ||
            State.Effects.Any(effect => effect.AffectsSelf && effect.AlterSelfMode == "Mask of the Grave" && damageType == "Poison") ||
            keepNormalDefenses && ((damageType == "Fire" && SupplementalDomain is (SupplementalClericDomains.Forge, >= 17)) ||
            (damageType is "Lightning" or "Thunder" && ArtificerSorcererRules.Sorcerer(Sheet, State) is { Archetype: "Storm Sorcery", Level: >= 18 }));
        var resisted = ConditionsNow.Has("Petrified") || form?.Resistances.Contains(damageType) == true ||
            ((keepNormalDefenses ? Resistances : State.ExtraResistances).Contains(damageType)) || dampened ||
            (nonmagicalWeaponDamage && (PlayRules.HasSelfEffect(State, TransformationRules.GaseousForm) || (HasNonmagicalResistance(damageType) || CurrentPreset?.ResistsNonmagical == true) && PhbDomainRules.WeaponDamage.Contains(damageType))) ||
            (intercepted && SupplementalDomain.Level >= 17);
        var defense = keepNormalDefenses && CanUseSongOfDefense && !immune && !dampened && !intercepted
            ? DefenseSlots.FirstOrDefault(slot => slot.Key == songDefenseSlot) : default;
        var afterDefense = Math.Max(0, amount - 5 * defense.Level);
        var adjustedDamage = resisted ? afterDefense / 2 : afterDefense;
        var vulnerable = form?.Vulnerabilities.Contains(damageType) == true ||
            ItemCurseRules.IsVulnerable(State, damageType) ||
            ItemEffectRules.HasDamageType(itemEffects, ItemEffectKind.Vulnerability, damageType);
        var damage = immune ? 0 : vulnerable ? (int)Math.Min(int.MaxValue, 2L * adjustedDamage) : adjustedDamage;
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
        var absorbed = CurrentForm?.Name == TransformationRules.MassPolymorph ? 0 : Math.Min(State.TemporaryHp, damage);
        var damaged = TransformationRules.ApplyDamage(State, damage - absorbed);
        var concentration = damage > 0 && State.Effects.Any(effect => effect.Concentration)
            ? damaged.HitPoints <= 0 ? " Concentration ended." : $" Concentration save DC {ConcentrationRules.SaveDc(Stats, State, damage)} · {ConcentrationRoll}."
            : "";
        var reverted = form is not null && TransformationRules.Active(damaged) is null;
        var next = damaged with { TemporaryHp = State.TemporaryHp - absorbed,
            Uses = uses,
            ReactionUsed = State.ReactionUsed || ((dampened || intercepted || defense.Level > 0) && State.InCombat),
            Effects = damaged.Effects.Where(effect => effect.Name != "Protective Bond transfer" &&
                (damaged.HitPoints > 0 || !effect.Concentration) &&
                !(effect.AffectsSelf && effect.Name == "Sleep" && damage > 0) &&
                (damaged.HitPoints > 0 || effect.Name is not (SubclassFeatureRules.Bladesong or TwilightDomainRules.Sanctuary))).ToArray() };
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
        return Commit(next,
            $"{damage} {damageType.ToLowerInvariant()} damage{(immune ? " after immunity" : resisted ? " after resistance" : "")}. {absorbed} absorbed by temporary HP.{(reverted ? " Returned to normal form." : "")}{(defense.Level > 0 ? $" Song of Defense absorbed {Math.Min(amount, 5 * defense.Level)} damage." : "")}{concentration}{reductionMessage}");
    }

    private Task<bool> Heal(int amount)
    {
        if (PlayRules.CanRegainHp(State))
            return Commit(TransformationRules.Heal(State, amount, MaxHp), "Healing applied.");
        status = "Chill Touch prevents this character from regaining HP.";
        return Task.FromResult(false);
    }
    private Task<bool> TemporaryHp(int amount)
    {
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
