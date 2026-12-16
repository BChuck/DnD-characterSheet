using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private string[]? restBenefits;
    private bool longRestCompleted, gentleHealer, rolledHitDie;
    private int selectedHitDie, physicalHitDie;
    private string hitDieMessage = "";
    private bool CanPrepareAfterRest => longRestCompleted && OnPrepareAfterRest.HasDelegate &&
        SpellcastingRules.PreparationClass(Sheet, State) is not null;

    private (string Title, string ConfirmLabel, string Description, Func<Task> Apply)? pendingRestAction;

    private void ConfirmRest(bool longRest) => pendingRestAction = longRest
        ? ("Take a long rest?", "Take long rest", "This applies long-rest recovery and updates your active effects.", () => Rest(true))
        : ("Take a short rest?", "Take short rest", "This refreshes short-rest resources and updates your active effects. You can spend Hit Dice afterward.", () => Rest(false));

    private void ConfirmRecharge(MagicItemCharges.Recharge moment) => pendingRestAction =
        ($"Record {moment.ToString().ToLowerInvariant()}?", $"Record {moment.ToString().ToLowerInvariant()}",
            "This recharges items that recover at this in-game event.", () => RechargeItems(moment));

    private void CancelRestAction(bool _) => pendingRestAction = null;

    private async Task ApplyRestAction()
    {
        if (pendingRestAction is not { } pending || Busy || State.InCombat)
            return;
        pendingRestAction = null;
        await pending.Apply();
    }

    private async Task Rest(bool longRest)
    {
        if (State.InCombat)
            return;
        var reset = TrackedResources.Where(resource => resource.Recharge == "Short rest" ||
            (longRest && resource.Recharge == "Long rest")).Select(ResourceKey).ToHashSet();
        foreach (var name in Sheet.Equipment.Items.Distinct())
        {
            if (EquipmentItems.Find(Sheet, name)?.Activation is { ShortRest: true, DawnDie: 0 })
                reset.Add(EquipmentItems.ChargeKey(name));
            if (MagicItemCharges.For(name)?.Event == MagicItemCharges.Recharge.ShortRest ||
                longRest && MagicItemCharges.For(name)?.Event == MagicItemCharges.Recharge.LongRest)
                reset.Add(EquipmentItems.ChargeKey(name));
        }
        reset.Add(SubclassFeatureRules.ChannelDivinity);
        reset.Add(ElfBladesingerRules.FeyStep);
        reset.Add("Glance the Future");
        reset.Add("Mental Discipline");
        reset.Add("Quickling Sprint");
        reset.Add("Ki");
        reset.Add("Exertion");
        if (BardLevel >= 5)
            reset.Add(InspirationKey);
        foreach (var key in State.Uses.Keys.Where(key => key.StartsWith("Wizard signature:", StringComparison.Ordinal)))
            reset.Add(key);
        if (!Sheet.Advanced)
            reset.Add(TransformationRules.WildShape);
        var books = PlayRules.Books(Sheet);
        if (books.Contains("sword-coast") && !books.Contains("tashas"))
            reset.Add(SubclassFeatureRules.Bladesong);
        var itemPools = ChargedItems.Where(item => item.CatalogManaged)
            .SelectMany(item => new[] { EquipmentItems.ChargeKey(item.Name), MagicItemCharges.CustomPoolKey(item.Name) }).ToHashSet();
        var uses = State.Uses.Where(entry => !reset.Contains(entry.Key) &&
            (entry.Key == ClericRules.RighteousPath || ConcentrationRules.IsSpellmasterKey(entry.Key) || entry.Key.StartsWith("tracked:", StringComparison.Ordinal) ||
            itemPools.Contains(entry.Key) || ItemSpellRules.IsIndependentKey(entry.Key) || (!longRest &&
            entry.Key is not (AdvancedClericArchetypes.Balance or "Second Wind" or "Action Surge" or "pact-points" or "Visions of the Past" or "Favored by the Gods" or SupplementalClericDomains.Keeper) &&
            !entry.Key.StartsWith("pact:", StringComparison.Ordinal) &&
            !entry.Key.StartsWith("surge-turn:", StringComparison.Ordinal))))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        var before = State;
        var after = before with
        {
            Uses = uses,
            Intervention = longRest && before.Intervention is { } intervention
                ? intervention with { NeedsLongRest = false } : before.Intervention,
            ClericResistance = longRest ? null : before.ClericResistance,
            ForgeBlessedItem = longRest ? null : before.ForgeBlessedItem,
            ElfPrescientRoll = null,
            CreatedSlots = longRest ? null : before.CreatedSlots,
            BlessedWeapon = longRest ? null : before.BlessedWeapon,
            OraclePremonition = longRest && NativeArchetype is (AdvancedClericArchetypes.Oracle, >= 8) ? Random.Shared.Next(1, 21) : before.OraclePremonition,
            ClericPremonition = longRest ? null : before.ClericPremonition,
            HitPoints = longRest ? MaxHp : before.HitPoints,
            SpentHitDice = longRest ? RestRules.RecoverHitDice(Sheet, before) : before.SpentHitDice,
            TemporaryHp = longRest ? 0 : before.TemporaryHp,
            Effects = before.Effects
                .Where(effect => !(longRest && effect.EndsOnLongRest) &&
                    (Conditions.Persistent(effect) || effect.Name is HitPointEffects.Homunculus or HitPointEffects.HomunculusTransfer ||
                    effect.Name == TransformationRules.TruePolymorph && effect.Rounds == 0 ||
                    (effect.Name == TransformationRules.WildShape || HitPointEffects.ChangesMaximum(effect)) &&
                    (effect.Rounds == 0 || effect.Rounds > (longRest ? 4800 : 600))))
                .Select(effect => effect.Rounds == 0 ? effect : effect with { Rounds = effect.Rounds - (longRest ? 4800 : 600) })
                .ToArray(),
            InCombat = false,
            TurnActive = false,
            ActionUsed = false,
            BonusUsed = false,
            ReactionUsed = false,
            AttacksRemaining = 0,
            BonusSpellCast = false,
            OtherLeveledSpellCast = false,
            AttackCantripUsed = false,
            HasteActionUsed = false,
            AttacksMade = 0,
            DivineStrikeUsed = false,
            Round = 0
        };
        var benefits = RestBenefits(before, longRest ? after with { HitPoints = PlayRules.MaxHp(Stats, after) } :
            HitPointEffects.Reconcile(before, after, Stats), longRest);
        after = after with { Creatures = after.Creatures?.Select(c => c.NewTurn() with
        {
            Spent = longRest ? null : c.Spent, Waiting = null
        }).ToArray() };
        if (!await Commit(after, longRest ? "Long rest completed." : "Short rest completed.", refillHp: longRest,
            trigger: longRest ? ReminderTrigger.LongRest : ReminderTrigger.ShortRest))
            return;

        openMenu = null;
        longRestCompleted = longRest;
        arcaneRecoveryBudget = !longRest && before.Uses.GetValueOrDefault(RecoveryKey) == 0 ? WizardRecoveryLimit : 0;
        infusionName = infusionItem = "";
        forgeItem = "";
        gentleHealer = rolledHitDie = false;
        selectedHitDie = NextAvailableHitDie(after);
        homunculusDie = selectedHitDie;
        homunculusRoll = 0;
        homunculusDiceRemaining = RestRules.HitDice(Sheet, after).Sum(pool => pool.Maximum) / 2;
        physicalHitDie = 0;
        hitDieMessage = "";
        restBenefits = benefits;
    }

    private string[] RestBenefits(PlayState before, PlayState after, bool longRest)
    {
        var benefits = new List<string>();
        if (longRest)
        {
            benefits.Add(after.HitPoints > before.HitPoints
                ? $"Recovered {after.HitPoints - before.HitPoints} HP. You’re at {after.HitPoints}/{PlayRules.MaxHp(Stats, after)} HP."
                : $"HP is full ({PlayRules.MaxHp(Stats, after)}).");
            var remainingDice = RestRules.HitDice(Sheet, after).ToDictionary(pool => pool.Sides);
            var recovered = RestRules.HitDice(Sheet, before)
                .Select(pool => (pool.Sides, Count: pool.Spent - remainingDice[pool.Sides].Spent))
                .Where(pool => pool.Count > 0).Select(pool => $"{pool.Count}d{pool.Sides}").ToArray();
            if (recovered.Length > 0)
                benefits.Add($"Recovered Hit Dice · {string.Join(", ", recovered)}.");
            if (before.TemporaryHp > 0)
                benefits.Add("Temporary HP cleared.");
        }
        else
        {
            benefits.Add("You can spend available Hit Dice to recover HP.");
        }

        foreach (var (key, spent) in before.Uses)
        {
            if (spent <= 0 || after.Uses.ContainsKey(key) || key.StartsWith("surge-turn:", StringComparison.Ordinal))
                continue;
            var name = key.Split(':', 2) switch
            {
                ["slot", var level] => $"Level {level} spell slots",
                ["pact", var level] => $"Level {level} Pact Magic slots",
                ["tracked", var resource] => resource,
                ["pact-points"] => "Pact points",
                _ => key
            };
            benefits.Add($"{name} · {spent} restored.");
        }
        if (longRest && before.Intervention is { NeedsLongRest: true })
            benefits.Add("Divine Intervention is available again.");
        if (before.Effects.Length > 0)
            benefits.Add($"Effects ended · {string.Join(", ", before.Effects.Select(effect => effect.Name))}.");
        return benefits.ToArray();
    }

    private int NextAvailableHitDie(PlayState play) =>
        RestRules.HitDice(Sheet, play).FirstOrDefault(pool => pool.Available > 0)?.Sides ?? 0;

    private int homunculusDie, homunculusRoll, homunculusDiceRemaining;

    private Task RollHomunculusDie() => homunculusDie > 0
        ? TransferHomunculusDie(Random.Shared.Next(1, homunculusDie + 1)) : Task.CompletedTask;

    private async Task TransferHomunculusDie(int roll)
    {
        if (Busy || restBenefits is null || longRestCompleted || homunculusDiceRemaining <= 0 ||
            !State.Effects.Any(effect => effect.Name == HitPointEffects.Homunculus) ||
            roll < 1 || roll > homunculusDie ||
            !RestRules.HitDice(Sheet, State).Any(pool => pool.Sides == homunculusDie && pool.Available > 0))
            return;

        var spentDice = new Dictionary<int, int>(State.SpentHitDice ?? []);
        spentDice[homunculusDie] = spentDice.GetValueOrDefault(homunculusDie) + 1;
        var previous = State.Effects.FirstOrDefault(effect => effect.Name == HitPointEffects.HomunculusTransfer);
        var amount = Math.Max(0, roll + CharacterStats.Modifier(Stats, Ability.Constitution));
        var protection = HitPointEffects.ReductionProtection(State);
        if (protection is null)
            amount = Math.Min(amount, Math.Max(0, MaxHp - 1));
        var transfer = new ActiveEffect(HitPointEffects.HomunculusTransfer, 0, AffectsSelf: true)
        {
            CompanionHpBonus = (previous?.CompanionHpBonus ?? 0) + amount,
            MaxHpBonus = (previous?.MaxHpBonus ?? 0) - (protection is null ? amount : 0),
            EndsOnLongRest = true
        };
        var next = State with
        {
            SpentHitDice = spentDice,
            Effects = [.. State.Effects.Where(effect => effect.Name != HitPointEffects.HomunculusTransfer), transfer]
        };
        if (await Commit(next, $"Homunculus gained {amount} HP.{(protection is null ? "" : $" {protection} prevented your maximum HP reduction.")}"))
        {
            homunculusDiceRemaining--;
            homunculusRoll = 0;
            if (!RestRules.HitDice(Sheet, State).Any(pool => pool.Sides == homunculusDie && pool.Available > 0))
                homunculusDie = NextAvailableHitDie(State);
        }
    }

    private void ResetPhysicalHitDie() => physicalHitDie = 0;

    private Task RollHitDie() => selectedHitDie > 0
        ? SpendHitDie(Random.Shared.Next(1, selectedHitDie + 1)) : Task.CompletedTask;

    private async Task SpendHitDie(int roll)
    {
        if (Busy || restBenefits is null || longRestCompleted || gentleHealer)
            return;
        var before = State;
        var sides = selectedHitDie;
        if (RestRules.SpendHitDie(Stats, before, sides, roll) is not { } after)
            return;
        var message = $"Rolled {roll} on a d{sides}. Recovered {after.HitPoints - before.HitPoints} HP.";
        if (!await Commit(after, message))
        {
            hitDieMessage = status;
            return;
        }

        rolledHitDie = true;
        hitDieMessage = message;
        if (!RestRules.HitDice(Sheet, after).Any(pool => pool.Sides == sides && pool.Available > 0))
            selectedHitDie = NextAvailableHitDie(after);
        physicalHitDie = 0;
    }

    private async Task FinishRest(bool prepare)
    {
        restBenefits = null;
        if (prepare && CanPrepareAfterRest)
            await OnPrepareAfterRest.InvokeAsync();
    }
}
