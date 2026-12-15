using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private int ArcanaLevel => ArcanaDomainRules.Level(Sheet, State);
    private readonly Dictionary<string, string> arcanaChoices = [];
    private string arcanaError = "";
    private void ClearArcanaError() => arcanaError = "";

    private async Task SaveArcanaChoices()
    {
        if (!ArcanaDomainRules.Complete(Sheet, ArcanaLevel, arcanaChoices))
        {
            arcanaError = "Choose two distinct cantrips and one Wizard spell for each unlocked Arcane Mastery level.";
            return;
        }
        var updated = ArcanaDomainRules.ApplyChoices(Sheet, ArcanaLevel, arcanaChoices);
        if (await Commit(State, "Arcana Domain choices saved.", ArcanaDomainRules.ApplyGrants(updated, State)))
            arcanaChoices.Clear();
    }

    private (string Name, int Level) NativeArchetype => AdvancedClericArchetypes.Of(Sheet, State);
    private string illumination = "", blessedWeapon = "";
    private int balanceSpellLevel;

    private Task SaveIllumination()
    {
        if (!AdvancedClericArchetypes.NeedsIllumination(Sheet, NativeArchetype.Name) ||
            !AdvancedClericArchetypes.Illumination.Contains(illumination)) return Task.CompletedTask;
        var updated = Sheet with { Features = [.. Sheet.Features.Where(feature => feature.Key != "Favored Illumination"), new("Favored Illumination", illumination)] };
        return Commit(State, $"{illumination} learned through Favored Illumination.", AdvancedClericArchetypes.ApplyGrants(updated, State));
    }

    private Task UseBalance()
    {
        const string key = AdvancedClericArchetypes.Balance;
        if (NativeArchetype is not (AdvancedClericArchetypes.Healer, >= 8) || Uses(key) > 0 ||
            balanceSpellLevel is < 0 or > 9 || !PlayRules.CanRegainHp(State)) return Task.CompletedTask;
        var healing = Math.Max(0, CharacterStats.Modifier(Stats, Ability.Wisdom) + balanceSpellLevel);
        var hp = Math.Min(MaxHp, State.HitPoints + healing);
        return Commit(State with { HitPoints = hp, Uses = new(State.Uses) { [key] = 1 } }, $"Balance in All Things restored {hp - State.HitPoints} HP.");
    }

    private Task RecordClericalPrecision() => Commit(State with { ClericalPrecision = true }, "Clerical Precision is ready for the next melee attack.");
    private Task UseOraclePremonition() => State.OraclePremonition is > 0 and var roll
        ? Commit(State with { OraclePremonition = 0 }, $"Potent Premonitions uses the stored result of {roll}.") : Task.CompletedTask;

    private Task SetNativeRestChoice(ChangeEventArgs args, string archetype)
    {
        var value = args.Value?.ToString();
        if (restBenefits is null || !longRestCompleted || NativeArchetype.Name != archetype) return Task.CompletedTask;
        return archetype switch
        {
            AdvancedClericArchetypes.SunPriest when AdvancedClericArchetypes.HarnessTypes.Contains(value) =>
                Commit(State with { HarnessFlameType = value }, $"Harness the Flame adds {value} damage."),
            AdvancedClericArchetypes.Warpriest when AdvancedClericArchetypes.ResistanceChoices.Contains(value) =>
                Commit(State with { WarpriestResistance = value }, $"Boon of Resistance set to {value}."),
            _ => Task.CompletedTask
        };
    }

    private int TwilightLevel => TwilightDomainRules.Level(Sheet, State);
    private (string Name, int Level) PhbDomain => PhbDomainRules.DomainOf(Sheet, State);
    private (string Name, int Level) SupplementalDomain => SupplementalClericDomains.DomainOf(Sheet, State);
    private string[] DivineStrikeTypes => TwilightLevel > 0 ? ["Radiant"] :
        SupplementalDomain.Level > 0 ? SupplementalClericDomains.StrikeTypes(SupplementalDomain.Name) : PhbDomainRules.StrikeTypes(PhbDomain.Name);
    private int DivineStrikeDice => DivineStrikeTypes.Length > 0
        ? TwilightDomainRules.DivineStrikeDice(Math.Max(TwilightLevel, Math.Max(PhbDomain.Level, SupplementalDomain.Level))) : 0;
    private bool HasNonmagicalResistance(string damageType) => (NativeArchetype is (AdvancedClericArchetypes.Warpriest, >= 17)
        && (State.WarpriestResistance is "All three" || State.WarpriestResistance == damageType)) || PhbDomain is (PhbDomainRules.War, >= 17) ||
        (SupplementalDomain is (SupplementalClericDomains.Forge, >= 17) && SupplementalClericDomains.HeavyArmor(Character));
    private bool interceptDamage, invokeOrdersWrath;
    private bool CanInterceptDamage => SupplementalDomain is (SupplementalClericDomains.Peace, >= 6) &&
        PlayRules.HasSelfEffect(State, SupplementalClericDomains.Bond) && State.HitPoints > 0 &&
        !PlayRules.IsLethargic(State) && !ConditionsNow.NoReaction && !PlayRules.HasSelfEffect(State, "Shocking Grasp") &&
        (!State.InCombat || !State.ReactionUsed);
    private int keeperDice = 1;
    private string forgeItem = "";
    private string[] ForgeItems => CharacterStats.OwnedArmor(Sheet).Select(armor => armor.Name)
        .Concat(Sheet.Equipment.Items.Where(item => CharacterStats.IsWeapon(Sheet, item))).Distinct().Order().ToArray();

    private Task BlessForgeItem()
    {
        if (restBenefits is null || !longRestCompleted || SupplementalDomain.Name != SupplementalClericDomains.Forge ||
            State.ForgeBlessedItem is not null || !ForgeItems.Contains(forgeItem))
            return Task.CompletedTask;
        return Commit(State with { ForgeBlessedItem = forgeItem }, $"{forgeItem} gains Blessing of the Forge.");
    }
    private int lifeSpellLevel = 1;
    private Task ApplyBlessedHealer() =>
        PhbDomain is (PhbDomainRules.Life, >= 6) && lifeSpellLevel is >= 1 and <= 9 && PlayRules.CanRegainHp(State)
            ? Commit(State with { HitPoints = Math.Min(MaxHp, State.HitPoints + 2 + lifeSpellLevel) },
                $"Blessed Healer restored {Math.Min(MaxHp - State.HitPoints, 2 + lifeSpellLevel)} HP.")
            : Task.CompletedTask;

    private string knowledgeProficiency = "";
    private bool nonmagicalWeaponDamage, dampenDamage;
    private bool CanDampenDamage => PhbDomain is (PhbDomainRules.Nature, >= 6) &&
        State.HitPoints > 0 && !PlayRules.IsLethargic(State) && !ConditionsNow.NoReaction &&
        !PlayRules.HasSelfEffect(State, "Shocking Grasp") && (!State.InCombat || !State.ReactionUsed);
    private bool InTwilightSanctuary => TwilightLevel >= 2 && PlayRules.HasSelfEffect(State, TwilightDomainRules.Sanctuary);
    private bool CanUseDivineStrike => State.TurnActive && State.HitPoints > 0 && !State.DivineStrikeUsed;

    private Task UseDivineStrike(string type)
    {
        if (DivineStrikeDice == 0 || !CanUseDivineStrike || !DivineStrikeTypes.Contains(type))
            return Task.CompletedTask;
        var damage = Enumerable.Range(0, DivineStrikeDice).Sum(_ => Random.Shared.Next(1, 9));
        var state = State with { DivineStrikeUsed = true };
        if (invokeOrdersWrath && SupplementalDomain is (SupplementalClericDomains.Order, >= 17))
            state = TrackCombatEffect(state, new("Order's Wrath", 0, Summary: "The next ally's hit deals an extra 2d8 psychic damage. End this effect after that hit. Otherwise it ends at the start of your next turn."));
        invokeOrdersWrath = false;
        return Commit(state, $"Divine Strike rolled {damage} damage ({type.ToLowerInvariant()}) ({DivineStrikeDice}d8). Add it to the triggering hit.");
    }

    private int ClericLevel => ClericRules.Level(Sheet, State);
    private readonly Dictionary<string, string> clericChoices = [];
    private string clericError = "";
    private void ClearClericError() => clericError = "";

    private async Task SaveClericChoices()
    {
        clericError = ClericRules.Validate(Sheet, ClericLevel, clericChoices) ?? "";
        if (clericError.Length > 0) return;
        if (await Commit(State, "Cleric choices saved.", ClericRules.ApplyChoices(Sheet, ClericLevel, clericChoices)))
            clericChoices.Clear();
    }

    private Task AdvanceClericDay()
    {
        var uses = new Dictionary<string, int>(State.Uses);
        uses.Remove(ClericRules.RighteousPath);
        var intervention = State.Intervention;
        if (intervention is { DaysRemaining: > 0 })
            intervention = intervention with { DaysRemaining = intervention.DaysRemaining - 1 };
        return Commit(State with { Uses = uses, Intervention = intervention }, "One in-game day recorded.");
    }

    private Task RollPremonition() =>
        restBenefits is not null && longRestCompleted && State.ClericPremonition is null && ClericRules.Has(Sheet, "Premonition")
            ? Commit(State with { ClericPremonition = Random.Shared.Next(1, 21) }, "Premonition roll stored.")
            : Task.CompletedTask;

    private Task UsePremonition() =>
        State.ClericPremonition is > 0 and var result
            ? Commit(State with { ClericPremonition = 0 }, $"Premonition replaced the roll with {result}.")
            : Task.CompletedTask;

    private Task SetClericProtection(ChangeEventArgs args)
    {
        var resistance = args.Value?.ToString();
        if (restBenefits is null || !longRestCompleted || !ClericRules.Has(Sheet, ClericRules.Prayer) ||
            (!string.IsNullOrEmpty(resistance) && !ClericRules.ProtectionTypes.Contains(resistance)))
            return Task.CompletedTask;
        return Commit(State with { ClericResistance = string.IsNullOrEmpty(resistance) ? null : resistance },
            string.IsNullOrEmpty(resistance) ? "Prayer of Protection cleared." : $"Prayer of Protection grants {resistance.ToLowerInvariant()} resistance.");
    }

    private string eyesRecipients = "";
    private string[] EyesRecipientNames => eyesRecipients.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    private int EyesRecipientLimit => Math.Max(1, CharacterStats.Modifier(Stats, Ability.Wisdom));
}
