using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private Dictionary<string, string> Infusions => State.ActiveInfusions ?? [];
    private string[] KnownInfusions => Sheet.Features.Where(feature => feature.Key.StartsWith("Artificer infusion ", StringComparison.Ordinal))
        .Select(feature => feature.Value).Distinct().Order().ToArray();
    private string infusionName = "", infusionItem = "";
    private IEnumerable<string> InfusionItems => Sheet.Equipment.Items.Distinct().Order().Where(item => infusionName switch
    {
        "Enhanced Defense" or "Resistant Armor" => CharacterStats.IsShield(Sheet, item) || CharacterStats.OwnedArmor(Sheet).Any(armor => armor.Name == item),
        "Enhanced Weapon" or "Radiant Weapon" or "Repeating Shot" or "Returning Weapon" => CharacterStats.IsWeapon(Sheet, item),
        _ => true
    });
    private bool CanApplyInfusion() => restBenefits is not null && longRestCompleted &&
        ArtificerSorcererRules.Artificer(Sheet, State) is { } artificer && KnownInfusions.Contains(infusionName) &&
        InfusionItems.Contains(infusionItem) && State.ForgeBlessedItem != infusionItem &&
        !GearState.From(Character).Attuned.Contains(infusionItem) &&
        !Infusions.Any(entry => entry.Key != infusionName && entry.Value == infusionItem) &&
        (Infusions.ContainsKey(infusionName) || Infusions.Count < ArtificerSorcererRules.ActiveInfusionLimit(artificer.Level, ""));
    private Task ApplyInfusion() => CanApplyInfusion()
        ? Commit(State with { ActiveInfusions = new(Infusions) { [infusionName] = infusionItem } }, $"{infusionName} applied to {infusionItem}.")
        : Task.CompletedTask;

    private Task EndInfusion(string name) => restBenefits is not null && longRestCompleted && Infusions.ContainsKey(name)
        ? Commit(State with { ActiveInfusions = Infusions.Where(entry => entry.Key != name).ToDictionary() }, $"{name} ended.")
        : Task.CompletedTask;

    private Task ChangeArmorModel(ChangeEventArgs args)
    {
        var model = args.Value?.ToString();
        return restBenefits is not null && model is "Guardian" or "Infiltrator" &&
            ArtificerSorcererRules.Artificer(Sheet, State) is { Level: >= 3, Archetype: "Armorer" }
            ? Commit(State with { ArmorModel = model }, $"Arcane Armor now uses the {model} model.")
            : Task.CompletedTask;
    }

    private const string SorceryKey = "Sorcery points";
    private int SorceryMaximum => ClassLevel("Sorcerer") >= 2 ? ClassLevel("Sorcerer") : 0;
    private int SorceryRemaining => Math.Max(0, SorceryMaximum - Uses(SorceryKey));
    private int pointsToSpend = 1, conversionLevel = 1;
    private static readonly int[] ConversionCosts = [0, 2, 3, 5, 6, 7];
    private string metamagicName = "";
    private int metamagicRank = 1;
    private string[] KnownMetamagic => Sheet.Features
        .Where(entry => entry.Key.Contains("Metamagic", StringComparison.OrdinalIgnoreCase) &&
                        MetamagicInfo.For(entry.Value, Sheet.Advanced) is not null)
        .Select(entry => entry.Value).Distinct().Order().ToArray();
    private int MetamagicCost => MetamagicInfo.PointCost(metamagicName, metamagicRank);
    private int ConvertedPoints => Sheet.Advanced ? ConversionCosts[conversionLevel] : conversionLevel;
    private void ResetMetamagicRank() => metamagicRank = 1;
    private bool CanRecordMetamagic => KnownMetamagic.Contains(metamagicName) && MetamagicCost > 0 &&
        MetamagicCost <= SorceryRemaining && State.HitPoints > 0 && !ConditionsNow.NoActions && !PlayRules.IsLethargic(State) &&
        (metamagicName != "Subdual Spell" || (!State.InCombat || !State.ReactionUsed && !ConditionsNow.NoReaction) &&
            !PlayRules.HasSelfEffect(State, "Shocking Grasp"));

    private Task RecordMetamagic() => CanRecordMetamagic
        ? SpendSorceryPoints(MetamagicCost, metamagicName, metamagicName == "Subdual Spell")
        : Task.CompletedTask;

    private Task SpendSorceryPoints() => SpendSorceryPoints(pointsToSpend);
    private Task SpendSorceryPoints(int points, string? feature = null, bool reaction = false) => points >= 1 && points <= SorceryRemaining
        ? Commit(State with
        {
            Uses = new(State.Uses) { [SorceryKey] = Uses(SorceryKey) + points },
            ReactionUsed = State.ReactionUsed || State.InCombat && reaction
        }, $"Spent {points} sorcery {(points == 1 ? "point" : "points")}{(feature is null ? "" : $" on {feature}")}.")
        : Task.CompletedTask;

    private bool CanConvertSlot(bool create)
    {
        if (SorceryMaximum == 0 || conversionLevel is < 1 or > 9 || (Sheet.Advanced && conversionLevel > 5) ||
            State.HitPoints <= 0 || ConditionsNow.NoActions || PlayRules.IsLethargic(State) ||
            State.InCombat && (!State.TurnActive || State.BonusUsed || ConditionsNow.OneAction && (State.ActionUsed || State.HasteActionUsed)))
            return false;
        return create ? conversionLevel <= 5 && SorceryRemaining >= ConversionCosts[conversionLevel] :
            SorceryRemaining < SorceryMaximum && Slots().Any(slot => slot.Key == $"slot:{conversionLevel}" && Uses(slot.Key) < slot.Count);
    }

    private Task ConvertSlot(bool create)
    {
        if (!CanConvertSlot(create)) return Task.CompletedTask;
        var level = conversionLevel;
        var uses = new Dictionary<string, int>(State.Uses);
        var created = new Dictionary<int, int>(State.CreatedSlots ?? []);
        if (create)
        {
            uses[SorceryKey] = Uses(SorceryKey) + ConversionCosts[level];
            created[level] = created.GetValueOrDefault(level) + 1;
        }
        else
        {
            uses[SorceryKey] = Math.Max(0, Uses(SorceryKey) - ConvertedPoints);
            uses[$"slot:{level}"] = Uses($"slot:{level}") + 1;
        }
        return Commit(State with { Uses = uses, CreatedSlots = created, BonusUsed = State.InCombat || State.BonusUsed },
            create ? $"Created a level {level} spell slot." : $"Converted a level {level} spell slot to sorcery points.");
    }

    private PlayedClass? Wizard => ElfBladesingerRules.Wizard(Sheet, State);
    private readonly Dictionary<string, string> wizardValues = [];
    private CasterProgressChoices.Choice[] MissingWizardChoices => Wizard is { } wizard
        ? CasterProgressChoices.Pending(CasterProgressChoices.WithCurrentChoices(Sheet, wizardValues), "Wizard", wizard.Level, wizard.Archetype)
            .Concat(CasterProgressChoices.Pending(Sheet, "Wizard", wizard.Level, wizard.Archetype)
                .Where(choice => choice.Key == "Scholarly Excellence"))
            .DistinctBy(choice => choice.Key).OrderBy(choice => choice.Key == "Scholarly Excellence" ? 0 : 1).ToArray()
        : [];
    private bool WizardChoicesValid(CasterProgressChoices.Choice[] choices) =>
        choices.All(choice => CasterProgressChoices.Options(Sheet, choice, wizardValues).Contains(wizardValues.GetValueOrDefault(choice.Key)));
    private Task SaveWizardChoices(CasterProgressChoices.Choice[] choices) => WizardChoicesValid(choices)
        ? Commit(State, "Wizard choices saved.", ElfBladesingerRules.ApplyGrants(CasterProgressChoices.Apply(Sheet, choices, wizardValues), State))
        : Task.CompletedTask;

    private Task SetEladrinSeason(string season) =>
        Sheet.Origin == "Elf (Eladrin)" && !State.InCombat && ElfBladesingerRules.Seasons.Contains(season) &&
        (State.EladrinSeason is null || restBenefits is not null && longRestCompleted)
            ? Commit(State with { EladrinSeason = season }, $"Eladrin season set to {season}.") : Task.CompletedTask;

    private const string RecoveryKey = "Arcane Recovery";
    private int arcaneRecoveryBudget;
    private int WizardRecoveryLimit => ((Wizard?.Level ?? 0) + 1) / 2;
    private IEnumerable<(int Level, int Count, string Key)> RecoverableWizardSlots => Slots().Where(slot =>
        slot.Key.StartsWith("slot:", StringComparison.Ordinal) &&
        slot.Level <= Math.Min(5, arcaneRecoveryBudget) && Uses(slot.Key) > 0 &&
        slot.Count > (State.CreatedSlots?.GetValueOrDefault(slot.Level) ?? 0));

    private async Task RecoverWizardSlot(int rank)
    {
        if (restBenefits is null || longRestCompleted || !RecoverableWizardSlots.Any(slot => slot.Level == rank))
            return;
        var key = $"slot:{rank}";
        var uses = new Dictionary<string,int>(State.Uses) { [key] = Uses(key) - 1, [RecoveryKey] = 1 };
        if (await Commit(State with { Uses = uses }, $"Arcane Recovery restored a level {rank} slot."))
            arcaneRecoveryBudget -= rank;
    }

    private string songDefenseSlot = "";
    private (int Level, int Count, string Key)[] DefenseSlots => Slots().Where(slot => Uses(slot.Key) < slot.Count).ToArray();
    private bool CanUseSongOfDefense => ElfBladesingerRules.BladesingerLevel(Sheet, State) >= 10 &&
        PlayRules.HasSelfEffect(State, SubclassFeatureRules.Bladesong) && State.HitPoints > 0 &&
        (!State.InCombat || !State.ReactionUsed) && !ConditionsNow.NoActions && !PlayRules.IsLethargic(State) && !ConditionsNow.NoReaction &&
        !PlayRules.HasSelfEffect(State, "Shocking Grasp") && DefenseSlots.Length > 0;

    private int BardLevel => ClassLevel("Bard");
    private const string InspirationKey = "Bardic Inspiration";
    private int InspirationLimit => Math.Max(1, CharacterStats.Modifier(Stats, Ability.Charisma));
    private int InspirationDie => BardLevel >= 15 ? 12 : BardLevel >= 10 ? 10 : BardLevel >= 5 ? 8 : 6;
    private string inspirationRecipient = "";
    private string InspirationEffect => $"{InspirationKey} · {inspirationRecipient.Trim()}";
    private const string LayOnHandsKey = "Lay on Hands";
    private int LayOnHandsLimit => 5 * ClassLevel(Sheet.Advanced ? "Herald" : "Paladin");
    private int layOnHandsAmount = 1;
    private int FocusLevel => ClassLevel(Sheet.Advanced ? "Adept" : "Monk");
    private string FocusKey => Sheet.Advanced ? "Exertion" : "Ki";
    private int FocusLimit => FocusLevel < 2 ? 0 : Sheet.Advanced
        ? 2 * CharacterStats.Proficiency(Sheet) + ManeuverRules.AdeptBonusExertion(FocusLevel) : FocusLevel;
    private string PoolCount(string key, int limit) => limit == int.MaxValue ? "Unlimited" : $"{Math.Max(0, limit - Uses(key))} / {limit} remaining";

    private IEnumerable<(string Timing, Move Move)> CannonMoves(int level)
    {
        const string cannon = "Eldritch Cannon";
        var active = State.Effects.Where(e => e.Name.StartsWith(cannon + " · ")).ToArray();
        if (active.Length < (level >= 15 ? 2 : 1))
        {
            var number = active.Any(e => e.Name.EndsWith("#1")) ? 2 : 1;
            var costs = Uses(cannon) == 0 ? new[] { (Level: 0, Count: 1, Key: cannon) }.AsEnumerable() : Slots();
            foreach (var style in new[] { "Force Ballista", "Flamethrower", "Protector" })
            foreach (var cost in costs)
            {
                var payment = cost.Level == 0 ? "Free" : $"{(cost.Key.StartsWith("pact:") ? "Pact" : "Slot")} {cost.Level}";
                yield return (Action, new($"Create {cannon} · {style} · {payment}", "resource", cost.Key, cost.Count,
                    Effect:new($"{cannon} · {style} #{number}", 600, AffectsSelf:true), FeatureActivation:true,
                    Instruction:"Requires smith’s or woodcarver’s tools. Activate within 60 ft. as a bonus action."));
            }
        }
        if (active.Length == 0) yield break;
        var dice = level >= 9 ? 3 : 2;
        var descriptions = active.Select(e => e.Name.Contains("Protector") ?
            $"Protector · 1d8{CharacterStats.Signed(CharacterStats.Modifier(Stats, Ability.Intelligence))} temporary HP within 10 ft." :
            e.Name.Contains("Flamethrower") ? $"Flamethrower · DC {Stats.Magic.SaveDc} DEX save for half · {dice}d8 fire" :
            $"Force Ballista · {CharacterStats.Signed(Stats.Magic.AttackBonus ?? 0)} to hit · {dice}d8 force and push 5 ft.");
        var fire = new EffectAction(Bonus, "Activate", string.Join(" · ", descriptions), active.Any(e => e.Name.Contains("Ballista")));
        yield return (Bonus, new("Activate Eldritch Cannon", "effect-use", FeatureActivation:true, Instruction:fire.Detail,
            Source:active[0], FollowUp:fire));
        foreach (var current in active)
        {
            var remove = new EffectAction(Action, "Dismiss", "Remove the cannon.", Ends:true);
            yield return (Action, new($"Dismiss {current.Name}", "effect-use", FeatureActivation:true,
                EndEffect:current.Name, Source:current, FollowUp:remove));
            if (level >= 9)
                yield return (Action, new($"Detonate {current.Name}", "effect-use", FeatureActivation:true,
                    Instruction:$"DC {Stats.Magic.SaveDc} DEX save for half · 3d8 force within 20 ft.",
                    EndEffect:current.Name, Source:current, FollowUp:remove));
        }
    }

    private IEnumerable<EffectAction> ContinuingActions(ActiveEffect effect)
    {
        var ability = Enum.TryParse<Ability>(Stats.Magic.Ability, true, out var casting) ? casting : Ability.Wisdom;
        return EffectActions.For(effect, Sheet.Advanced, Stats.Magic.AttackBonus, Stats.Magic.SaveDc,
            CharacterStats.Modifier(Stats, ability), DruidLevel, ClassLevel("Warlock"));
    }

    private IEnumerable<(string Timing, Move Move)> FeatureMoves()
    {
        foreach (var effect in State.Effects)
        {
            foreach (var option in ContinuingActions(effect))
            {
                if (option.Spend > 0 && effect.EffectUses + option.Spend > option.Capacity) continue;
                var remaining = option.Spend > 0 ? $" · {option.Capacity - effect.EffectUses} remaining" : "";
                yield return (option.Timing, new($"{effect.Name} · {option.Name}", "effect-use",
                    FeatureActivation: true, Instruction: option.Detail + remaining, MeleeAttack: option.Melee,
                    EndEffect: option.Ends ? effect.Name : null, Source: effect, FollowUp: option));
            }
        }
        if (State.Classes.FirstOrDefault(c => c.Name == "Warlock" && c.Archetype == "The Fathomless") is { } patron)
        {
            const string tentacle = "Tentacle of the Deeps";
            yield return (Bonus, new("Summon Tentacle of the Deeps", "resource", tentacle, CharacterStats.Proficiency(Sheet),
                Effect: new(tentacle, 10, AffectsSelf:true), FeatureActivation:true,
                Instruction: $"Make a melee spell attack now for {(patron.Level >= 10 ? 2 : 1)}d8 cold. Move and attack again on later turns."));
            if (patron.Level >= 6 && PlayRules.HasSelfEffect(State, tentacle))
                yield return (Reaction, new("Guardian Coil", FeatureActivation:true,
                    Instruction: $"Reduce damage to a visible creature within 10 ft. of your tentacle by {(patron.Level >= 10 ? 2 : 1)}d8."));
        }
        if (!Sheet.Advanced && ClassLevel("Fighter") > 0)
            yield return (Bonus, new("Second Wind", "resource", "Second Wind", 1, FeatureActivation: true,
                Instruction: $"Regain 1d10 + {ClassLevel("Fighter")} HP."));
        if (DruidLevel >= 2)
        {
            var rounds = Sheet.Advanced ? DruidLevel >= 20 ? 0 : DruidLevel * 600 : DruidLevel / 2 * 600;
            yield return (Skinchanger || DruidArchetype == "Circle of the Moon" ? Bonus : Action,
                new("Wild Shape", "resource", Key: TransformationRules.WildShape, Limit: WildShapeLimit,
                    Effect: new(TransformationRules.WildShape, rounds, AffectsSelf: true, AdvancedVersion: Sheet.Advanced),
                    FeatureActivation: true, Instruction: "Choose a creature preset or enter a form under Current Status Effects."));
            if (DruidArchetype == "Circle of Stars" && !PlayRules.HasSelfEffect(State, "Starry Form (Archer)"))
                yield return (Bonus, new("Starry Form (Archer)", "resource", TransformationRules.WildShape, WildShapeLimit,
                    Effect: new("Starry Form (Archer)", 100, AffectsSelf: true), FeatureActivation: true,
                    Instruction: "Make the initial archer attack now. Repeat as a bonus action on later turns."));
            if (DruidArchetype == "Circle of Wildfire" && !PlayRules.HasSelfEffect(State, "Wildfire Spirit"))
                yield return (Action, new("Summon Wildfire Spirit", "resource", TransformationRules.WildShape, WildShapeLimit,
                    Effect: new("Wildfire Spirit", 600, AffectsSelf: true), FeatureActivation: true,
                    Instruction: "Resolve the summoning burst. Command the spirit with a bonus action."));
            if (PlayRules.HasSelfEffect(State, TransformationRules.WildShape))
                yield return (Bonus, new("Revert Wild Shape", FeatureActivation: true, EndEffect: TransformationRules.WildShape));
            if (Sheet.Advanced || PlayRules.Books(Sheet).Contains("tashas"))
            {
                var familiar = Sheet.Advanced ? "Nature’s Bond" : "Wild Companion";
                yield return (Action, new($"{familiar} · Find Familiar", "resource", TransformationRules.WildShape, WildShapeLimit,
                    Effect: new(familiar, DruidLevel * 300, Summary: "A fey familiar. Use the Find Familiar rules to choose and run it."),
                    FeatureActivation: true, Instruction: "Spend one Wild Shape use to summon a fey familiar without material components."));
            }
        }
        if (BardLevel > 0)
            yield return (Bonus, new("Grant Bardic Inspiration", "inspiration", InspirationKey, InspirationLimit, FeatureActivation: true,
                Instruction: $"Give an eligible creature within 60 feet a d{InspirationDie} for a check, attack roll, or saving throw."));
        if (LayOnHandsLimit > 0)
        {
            yield return (Action, new("Lay on Hands · Heal self", "lay-self", LayOnHandsKey, LayOnHandsLimit,
                Cost: layOnHandsAmount, FeatureActivation: true));
            yield return (Action, new("Lay on Hands · Heal another creature", "lay-ally", LayOnHandsKey, LayOnHandsLimit,
                Cost: layOnHandsAmount, FeatureActivation: true));
            yield return (Action, new("Lay on Hands · Cure disease or neutralize poison", "lay-cure", LayOnHandsKey, LayOnHandsLimit,
                Cost: 5, FeatureActivation: true, Instruction: "Touch the target and resolve the cure at the table."));
        }
        if (FocusLimit > 0)
        {
            foreach (var movement in new[] { "Dash", "Disengage" })
                yield return (Bonus, new($"{(Sheet.Advanced ? "Long Step" : "Step of the Wind")} · {movement}", "movement", FocusKey, FocusLimit,
                    FeatureActivation: true, Instruction: "Double your jump distance for this turn."));
            yield return (Bonus, new("Patient Defense", "resource", FocusKey, FocusLimit, FeatureActivation: true,
                Instruction: "Take the Dodge action."));
            if (State.InCombat)
                yield return (Bonus, new("Flurry of Blows", "flurry", FocusKey, FocusLimit, FeatureActivation: true,
                    Instruction: "Make two unarmed strikes after your Attack action."));
            if (!Sheet.Advanced && FocusLevel >= 5 && State.InCombat)
                yield return (PhbDomainRules.Trigger, new("Stunning Strike", "resource", FocusKey, FocusLimit, FeatureActivation: true,
                    Instruction: $"After a melee weapon hit, the target makes a DC {8 + CharacterStats.Proficiency(Sheet) + CharacterStats.Modifier(Stats, Ability.Wisdom)} Constitution save."));
            if (Sheet.Advanced)
                foreach (var maneuver in ManeuverRules.Options(true, PlayRules.Books(Sheet))
                    .Where(maneuver => maneuver.Exertion > 0 && Sheet.Magic.Maneuvers.Contains(maneuver.Name)))
                {
                    var instruction = ManeuverRules.Summaries.TryGetValue(maneuver.Name, out var details) ? details.Summary : "";
                    yield return (PhbDomainRules.Trigger, new($"Record maneuver · {maneuver.Name}", "resource", FocusKey, FocusLimit,
                        Cost: maneuver.Exertion, FeatureActivation: true, Instruction: $"{instruction} Resolve the maneuver and its timing at the table.".Trim()));
                }
        }
        foreach (var name in EquipmentItems.EquippedNames(Character))
        {
            if (Uses(ItemSpellRules.IndependentItemPrefix(name) + "manual:Magic lost") > 0)
                continue;
            if (EquipmentItems.IsAttuned(Character, name) && (GearState.From(Character).Right == name || GearState.From(Character).Left == name))
                foreach (var action in WandActions.For(name))
                    yield return (action.Timing == ItemActivationTiming.Reaction ? Reaction : Action,
                        new($"{action.Label} · {name}", "item-activation", action.Cost > 0 ? EquipmentItems.ChargeKey(name) : "",
                            MagicItemCharges.CastingCapacity(Character, name, EquipmentItems.Find(Sheet, name)), Cost: action.Cost,
                            FeatureActivation: true, Instruction: action.Instructions, ActivationItem: name, BreakItem: action.BreakItem));
            if (ItemSpellRules.HasSpells(name))
                continue;
            if (EquipmentItems.Find(Sheet, name)?.Activation is not { } activation || !EquipmentItems.IsAttuned(Character, name))
                continue;
            var timing = activation.Timing switch
            {
                ItemActivationTiming.BonusAction => Bonus,
                ItemActivationTiming.Reaction => Reaction,
                _ => Action
            };
            yield return (timing, new($"Activate {name}", "item-activation",
                activation.Charges > 0 ? EquipmentItems.ChargeKey(name) : "", activation.Charges,
                Effect: activation.Rounds > 0 ? new(name, activation.Rounds, AffectsSelf: false, Summary: activation.Effect) : null,
                FeatureActivation: true, Instruction: activation.Effect, ActivationItem: name));
        }

        if (ArtificerSorcererRules.Artificer(Sheet, State) is { } specialist)
        {
            if (specialist is { Level: >= 3, Archetype: "Artillerist" })
            {
                foreach (var option in CannonMoves(specialist.Level)) yield return option;
            }
            if (Infusions.ContainsKey("Homunculus Servant"))
                yield return (Bonus, new("Command Homunculus Servant", FeatureActivation: true,
                    Instruction: "Resolve the servant’s commanded action immediately after your turn."));
            if (specialist is { Level: >= 3, Archetype: "Battle Smith" })
                yield return (Bonus, new("Command Steel Defender", FeatureActivation: true,
                    Instruction: "Your defender takes the commanded action on its turn, immediately after yours."));
            if (specialist is { Level: >= 9, Archetype: "Battle Smith" })
                yield return (PhbDomainRules.Trigger, new("Arcane Jolt", "resource", "Arcane Jolt",
                    Math.Max(1, CharacterStats.Modifier(Stats, Ability.Intelligence)), FeatureActivation: true,
                    Instruction: $"On an eligible hit, roll {(specialist.Level >= 15 ? 4 : 2)}d6 force damage or healing. Once per turn."));
            if (specialist is { Level: >= 9, Archetype: "Alchemist" })
                yield return (Action, new("Lesser Restoration · Restorative Reagents", "spell", "Restorative Reagents",
                    Math.Max(1, CharacterStats.Modifier(Stats, Ability.Intelligence)), 2, FeatureActivation: true,
                    Instruction: "Use alchemist’s supplies. No spell slot required."));
            if (specialist is { Level: >= 15, Archetype: "Alchemist" })
            {
                yield return (Action, new("Heal · Chemical Mastery", "spell", "Chemical Mastery: Heal", 1, 6, FeatureActivation: true,
                    Instruction: "Cast through alchemist’s supplies without a slot or material components."));
                yield return (Action, new("Greater Restoration · Chemical Mastery", "spell", "Chemical Mastery: Greater Restoration", 1, 5, FeatureActivation: true,
                    Instruction: "Cast through alchemist’s supplies without a slot or material components."));
            }
        }
        if (ArtificerSorcererRules.Artificer(Sheet, State) is { Level: >= 7 })
        {
            var intelligence = Math.Max(1, CharacterStats.Modifier(Stats, Ability.Intelligence));
            yield return (Reaction, new("Flash of Genius", "resource", "Flash of Genius", intelligence, FeatureActivation: true,
                Instruction: $"Add {CharacterStats.Signed(CharacterStats.Modifier(Stats, Ability.Intelligence))} to your ability check or save, or to one made by a creature you can see within 30 feet."));
        }
        if (ArtificerSorcererRules.Sorcerer(Sheet, State) is { } sorcerer)
        {
            if (sorcerer.Archetype == "Divine Soul")
                yield return (PhbDomainRules.Trigger, new("Favored by the Gods", "resource", "Favored by the Gods", 1, FeatureActivation: true,
                    Instruction: "Add 2d4 to the failed save or missed attack."));
            if (sorcerer.Archetype == "Clockwork Soul")
                yield return (Reaction, new("Restore Balance", "resource", "Restore Balance", CharacterStats.Proficiency(Sheet), FeatureActivation: true,
                    Instruction: "Cancel advantage or disadvantage on the triggering roll."));
            if (sorcerer is { Archetype: "Wild Magic", Level: >= 6 })
                yield return (Reaction, new("Bend Luck", "resource", SorceryKey, SorceryMaximum, Cost: 2, FeatureActivation: true,
                    Instruction: "Add or subtract 1d4 from the triggering roll."));
        }
        if (Sheet.Advanced && Sheet.Origin == "Elf" && CharacterStats.Feature(Sheet, "Heritage Gift") == "Prescient Vision")
        {
            if (State.ElfPrescientRoll is { } future)
                yield return (Reaction, new($"Use Glance the Future · {future}", "elf-future-use", FeatureActivation: true,
                    Instruction: "Replace the eligible creature’s final d20 result."));
            else
                yield return (Bonus, new("Glance the Future", "elf-future-roll", "Glance the Future", 1, FeatureActivation: true));
        }
        if (Sheet.Advanced && Wizard is { Level: >= 15 } && CharacterStats.Feature(Sheet, "Arcane Defenses") == "Mental Discipline")
            yield return (PhbDomainRules.Trigger, new("Mental Discipline", "resource", "Mental Discipline", 1, FeatureActivation: true,
                Instruction: "Turn a failed Intelligence, Wisdom, or Charisma save into a success."));
        if (Sheet.Origin == "Elf (Eladrin)")
            yield return (Bonus, new(ElfBladesingerRules.FeyStep, "resource", ElfBladesingerRules.FeyStep, 1, FeatureActivation: true,
                Instruction: $"Teleport up to 30 feet to a visible unoccupied space. {(Sheet.CharacterLevel >= 3 ? ElfBladesingerRules.SeasonEffect(State.EladrinSeason) : "")}{(Sheet.CharacterLevel >= 3 && State.EladrinSeason is "Autumn" or "Winter" ? $" Save DC {8 + CharacterStats.Proficiency(Sheet) + CharacterStats.Modifier(Stats, Ability.Charisma)}." : "")}"));
        if (Sheet.Origin == RaceSpellRules.ShadarKai)
            yield return (Bonus, new(RaceSpellRules.RavenQueen, "resource", RaceSpellRules.RavenQueen, 1, FeatureActivation: true,
                Instruction: "Teleport up to 30 feet to a visible unoccupied space.",
                Effect: Sheet.CharacterLevel >= 3 ? new(RaceSpellRules.RavenQueen, 0, AffectsSelf: true,
                    Summary: "Resistance to all damage until the start of your next turn.") : null));
        const string channel = SubclassFeatureRules.ChannelDivinity;
        var limit = ClericRules.ChannelUses(ClericLevel);
        if (limit > 0)
        {
            yield return (Action, new("Channel Divinity: Turn Undead", "resource", channel, limit, Effect:
                new("Turn Undead", 10, Summary: ClericRules.TurnDescription(Sheet, ClericLevel)), FeatureActivation: true));
            if (ClericRules.Has(Sheet, ClericRules.Command))
            {
                yield return (Action, new("Channel Divinity: Command Undead", "resource", channel, limit, Effect:
                    new("Command Undead", 10, Summary: ClericRules.TurnDescription(Sheet, ClericLevel, command: true)), FeatureActivation: true));
                if (State.Effects.Any(effect => effect.Name == "Command Undead"))
                    yield return (Action, new("Issue a command to affected creatures", FeatureActivation: true));
            }
        }
        if (ClericRules.CanIntervene(Sheet, ClericLevel))
            yield return (Action, new(ClericRules.Intervention, "intervention", FeatureActivation: true));
        if (Sheet.Advanced && ClericLevel >= 20)
        {
            yield return (Action, new("Channel Positive Energy", "resource", channel, limit, FeatureActivation: true,
                SecondaryUse: "Channel Positive Energy"));
            yield return (Action, new("Channel Negative Energy", "resource", channel, limit, FeatureActivation: true,
                SecondaryUse: "Channel Negative Energy"));
        }
        if (ClericRules.Has(Sheet, "Ancestral Guidance"))
            yield return (Action, new("Speak with Dead (Ancestral Guidance)", "resource", "Ancestral Guidance", 1,
                Effect: new("Speak with Dead", 100, Summary: "Ask up to five questions of the deceased, or address its grave marker or likeness."), FeatureActivation: true));
        if (ClericRules.Has(Sheet, ClericRules.RighteousPath))
        {
            yield return (Action, new("Walk the Righteous Path", "resource", ClericRules.RighteousPath, 1,
                Effect: new(ClericRules.RighteousPath, 600, AffectsSelf: true,
                    Summary: "Sense enemies within 60 feet and whether you can avoid them by another route. Use an action to sense traps."), FeatureActivation: true));
            if (PlayRules.HasSelfEffect(State, ClericRules.RighteousPath))
                yield return (Action, new("Sense traps (Righteous Path)", FeatureActivation: true));
        }
        if (ClericRules.Has(Sheet, "Soothing Words"))
            yield return (Action, new("Soothing Words", "resource", "Soothing Words", 1, FeatureActivation: true));

        foreach (var grant in SubclassFeatureRules.For(Sheet, State))
        {
            var feature = grant.Feature;
            if (feature.Timing is not { } timing)
                continue;

            var label = feature.Name switch
            {
                SubclassFeatureRules.Bladesong => "Activate Bladesong",
                SubclassFeatureRules.VigilantBlessing => "Vigilant Blessing (self)",
                TwilightDomainRules.Sanctuary => "Channel Divinity: Twilight Sanctuary",
                "Eyes of Night" => "Eyes of Night (share darkvision)",
                _ => feature.Name
            };
            if (feature.Resource == channel && feature.Name != TwilightDomainRules.Sanctuary)
                label = $"Channel Divinity: {feature.Name}";

            var summary = grant.Summary;
            if (string.IsNullOrEmpty(summary)) summary = feature.Description;
            summary = feature.Name switch
            {
                "Read Thoughts" or "Charm Animals and Plants" => $"Wisdom save DC {ClericRules.SaveDc(Stats)}. {summary}",
                "Radiance of the Dawn" => $"Constitution save DC {ClericRules.SaveDc(Stats)}. Radiant damage: 2d10 + {ClericLevel}. {summary}",
                "Order's Demand" => $"Wisdom save DC {ClericRules.SaveDc(Stats)}. {summary}",
                SupplementalClericDomains.Bond => $"{CharacterStats.Proficiency(Sheet)} creatures. Bonded creatures must be within {(SupplementalDomain.Level >= 17 ? 60 : 30)} feet of another bonded creature. {summary}",
                "Protective Bond" => $"Range {(SupplementalDomain.Level >= 17 ? 60 : 30)} feet. {summary}",
                "Preserve Life" => $"Healing pool: {5 * ClericLevel} HP. {summary}",
                "Knowledge of the Ages" => $"Temporary proficiency: {knowledgeProficiency}. {summary}",
                PhbDomainRules.Duplicity when PhbDomain.Level >= 17 => $"Create up to four duplicates. {summary}",
                _ => summary
            };
            var isNative = grant.Source == AdvancedClericArchetypes.Source;
            if (isNative)
            {
                summary = feature.Name switch
                {
                    AdvancedClericArchetypes.Better => NativeArchetype.Level >= 8
                        ? "Negate all damage from the qualifying attack on your ally." : "Halve damage from the qualifying attack on your ally.",
                    "Aural Oracle" or "All Powerful Oracle" => $"Wisdom save DC {ClericRules.SaveDc(Stats)}. {feature.Description}",
                    AdvancedClericArchetypes.Stars => $"Constitution save DC {ClericRules.SaveDc(Stats)}. {feature.Description}",
                    _ => feature.Description
                };
            }
            var rounds = feature.Name switch
            {
                PhbDomainRules.Cloak or SupplementalClericDomains.Eyes or "Path to the Grave" or "Order's Demand" when !State.TurnActive => 1,
                "Visions of the Past" => Sheet.Scores[(int)Ability.Wisdom] * 10,
                "Protective Bond" => 1,
                "All Powerful Oracle" => Math.Max(0, CharacterStats.Modifier(Stats, Ability.Wisdom)) * 10,
                _ => feature.Rounds
            };
            var effect = new ActiveEffect(feature.Name == "Protective Bond" ? "Protective Bond transfer" : feature.Name, rounds, Concentration: feature.Name is PhbDomainRules.Duplicity or "Visions of the Past",
                AffectsSelf: feature.Self || feature.Name == "Protective Bond", Summary: summary,
                GrantedProficiency: feature.Name == "Knowledge of the Ages" ? knowledgeProficiency : null);

            if (feature.Name == AdvancedClericArchetypes.Fate)
            {
                yield return (timing, new("Unfickle Fate (self)", "resource", feature.Resource!, grant.Limit(Sheet),
                    Effect: effect, FeatureActivation: true));
                yield return (timing, new("Unfickle Fate (ally)", "resource", feature.Resource!, grant.Limit(Sheet),
                    Effect: effect with { AffectsSelf = false }, FeatureActivation: true));
                continue;
            }
            if (feature.Name == AdvancedClericArchetypes.Flash)
            {
                var range = NativeArchetype.Level >= 6 ? "within 30 feet" : "within reach";
                yield return (timing, new("Flash Fight (foe)", "resource", feature.Resource!, grant.Limit(Sheet), FeatureActivation: true,
                    Effect: effect with { AffectsSelf = false, Summary = $"Choose a foe {range}. Attacks against it have advantage until the start of your next turn." }));
                yield return (timing, new("Flash Fight (ally)", "resource", feature.Resource!, grant.Limit(Sheet), FeatureActivation: true,
                    Effect: effect with { AffectsSelf = false, Summary = $"Choose an ally {range}. Attacks against them have disadvantage until the start of your next turn." }));
                continue;
            }
            if (feature.Name == "Radiant Burst")
            {
                const string light = "Dispels magical darkness within 30 feet.";
                var save = $"Constitution save DC {ClericRules.SaveDc(Stats)}.";
                yield return (timing, new("Channel Divinity: Radiant Burst (blind)", "resource", feature.Resource!, grant.Limit(Sheet), FeatureActivation: true,
                    Effect: new("Radiant Burst", 10, Summary: $"{light} Enemies within 30 feet are blinded on a failed save and may repeat it at the end of each turn. {save}")));
                yield return (timing, new("Channel Divinity: Radiant Burst (damage)", "resource", feature.Resource!, grant.Limit(Sheet), FeatureActivation: true,
                    Instruction: $"{light} 2d10 + {ClericLevel} radiant damage, half on success. {save}"));
                continue;
            }
            if (feature.Name == AdvancedClericArchetypes.Stars)
            {
                const string flare = "Summon the Stars (radiant burst)";
                var first = Uses(flare) == 0;
                yield return (timing, new(label, "resource", feature.Resource!, grant.Limit(Sheet),
                    Effect: first ? effect : effect with { Summary = $"Constitution save DC {ClericRules.SaveDc(Stats)}. The light can blind creatures. The radiant burst already triggered this long rest." },
                    FeatureActivation: true, SecondaryUse: first ? flare : null));
                continue;
            }
            if (feature.Name == "Boon of the Protector")
            {
                foreach (var attack in CharacterStats.EquippedAttacks(Character).Where(attack => !CharacterStats.IsRangedWeapon(Sheet, attack.Name)))
                    yield return (timing, new($"Boon of the Protector · {attack.Name} ({attack.AttackRoll}, {attack.Damage})",
                        FeatureActivation: true, MeleeAttack: true, Instruction: summary));
                yield return (timing, new("Boon of the Protector · Unarmed strike", FeatureActivation: true, MeleeAttack: true, Instruction: summary));
                continue;
            }
            if (feature.Name == SupplementalClericDomains.Bond)
            {
                yield return (timing, new("Emboldening Bond (include self)", "resource", feature.Resource!,
                    grant.Limit(Sheet), Effect: effect, FeatureActivation: true));
                yield return (timing, new("Emboldening Bond (allies only)", "resource", feature.Resource!,
                    grant.Limit(Sheet), Effect: effect with { AffectsSelf = false }, FeatureActivation: true));
                continue;
            }
            if (feature.Name == SupplementalClericDomains.Keeper)
            {
                yield return (timing, new("Keeper of Souls (self)", "keeper-self", feature.Resource!, 1, FeatureActivation: true));
                yield return (timing, new("Keeper of Souls (ally)", "keeper-ally", feature.Resource!, 1, FeatureActivation: true));
                continue;
            }
            if (feature.Name == "Wrath of the Storm")
            {
                foreach (var type in new[] { "Lightning", "Thunder" })
                    yield return (timing, new($"{feature.Name} · {type}", "resource", feature.Resource!, grant.Limit(Sheet),
                        FeatureActivation: true, Instruction: $"Dexterity save DC {ClericRules.SaveDc(Stats)} against 2d8 {type.ToLowerInvariant()} damage (half on success)."));
                continue;
            }
            if (feature.Name == PhbDomainRules.WarPriest)
            {
                foreach (var attack in TransformationRules.CanUseEquipment(State) ? CharacterStats.EquippedAttacks(Character) : [])
                    yield return (timing, new($"{feature.Name} · {attack.Name} ({attack.AttackRoll}, {attack.Damage})",
                        "resource", feature.Resource!, grant.Limit(Sheet), FeatureActivation: true, Instruction: feature.Description));
                yield return (timing, new($"{feature.Name} · Unarmed strike", "resource", feature.Resource!, grant.Limit(Sheet),
                    FeatureActivation: true, Instruction: feature.Description));
                continue;
            }
            yield return (timing, new(label, feature.Resource is null ? "general" : "resource",
                feature.Resource ?? "", grant.Limit(Sheet),
                Effect: rounds > 0 || feature.Name == SubclassFeatureRules.VigilantBlessing ? effect : null,
                FeatureActivation: true, Instruction: feature.Name == "Eyes of Night" ||
                    grant.Source is PhbDomainRules.Source or ArcanaDomainRules.Source or SupplementalClericDomains.Xanathar or SupplementalClericDomains.Tasha or AdvancedClericArchetypes.Source ? summary : null));
            if (feature.Name == SubclassFeatureRules.VigilantBlessing)
                yield return (timing, new("Vigilant Blessing (ally)", Effect: effect with { AffectsSelf = false }, FeatureActivation: true));
            if (feature.Name == "Eyes of Night" && Uses(feature.Name) >= grant.Limit(Sheet))
                foreach (var (level, count, key) in Slots())
                    yield return (timing, new($"{label} · {(key.StartsWith("pact:") ? "pact" : "spell")} slot {level}", "resource",
                        Key: key, Limit: count, Effect: effect, FeatureActivation: true, Instruction: summary));
        }
        if (PhbDomain is (PhbDomainRules.Trickery, _) && PlayRules.HasSelfEffect(State, PhbDomainRules.Duplicity))
            yield return (Bonus, new("Move duplicate(s)", FeatureActivation: true,
                Instruction: "Move your duplicate up to 30 feet to a visible space within 120 feet. Improved Duplicity lets you move any number."));
        if (PhbDomain is (PhbDomainRules.Light, _) && PlayRules.HasSelfEffect(State, "Corona of Light"))
            yield return (Action, new("Dismiss Corona of Light", FeatureActivation: true, EndEffect: "Corona of Light"));
        if (PhbDomain is (PhbDomainRules.Knowledge, _) && State.Effects.Any(effect => effect.Name == "Read Thoughts"))
            yield return (Action, new("Suggest to the target of Read Thoughts", FeatureActivation: true, EndEffect: "Read Thoughts",
                Effect: new("Suggestion", 4800, Concentration: true, Summary: "The target of Read Thoughts automatically fails its saving throw.")));
        if (PhbDomain is (PhbDomainRules.Light, >= 6))
            yield return (Reaction, new("Warding Flare (protect another creature)", "resource", "Warding Flare",
                Math.Max(1, CharacterStats.Modifier(Stats, Ability.Wisdom)), FeatureActivation: true,
                Instruction: "Impose disadvantage on a visible attacker's roll within 30 feet before the result is announced."));
    }
}
