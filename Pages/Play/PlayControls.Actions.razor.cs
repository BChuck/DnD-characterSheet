using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private const string ExplorationCasting = "Cast spell";
    private string? openMenu;
    private const string ExplorationFeatures = "Use features";
    private const string ExplorationItems = "Use items";
    private static readonly string[] MenuCategories = ["Attack", "Spells", "Rituals", "Items", "Features", "Other", "Item spells"];
    private string openCategory = "", actionSearch = "";
    private PinnedAction[] Pins => State.QuickActions ?? [];

    private void ToggleMenu(string timing)
    {
        if (Focused) CloseHpAction();
        openMenu = openMenu == timing ? null : timing;
        SelectCategory("");
    }

    private void SelectCategory(string category)
    {
        openCategory = category;
        actionSearch = "";
    }

    private void ClosePickerOnEscape(KeyboardEventArgs args)
    {
        if (args.Key == "Escape") openMenu = null;
    }

    private static string Category(Move move) => move switch
    {
        { Kind: "item-activation" } => "Items",
        { Kind: "item-spell" } => "Item spells",
        { IsRitual: true } => "Rituals",
        { SpellLevel: >= 0 } => "Spells",
        { Kind: "attack" or "form-attack" } or { Label: "Opportunity attack" } => "Attack",
        { Kind: "haste" } when move.Label.StartsWith("Attack", StringComparison.Ordinal) => "Attack",
        { Item: not null } or { Label: "Use a non-consumable item" or "Use an Object" } => "Items",
        { FeatureActivation: true } or { Kind: "resource" or "tracked" } => "Features",
        _ when move.Label.StartsWith("Cunning Action", StringComparison.Ordinal) => "Features",
        _ => "Other"
    };

    private static bool InCategory(Move move, string category) => Category(move) == category ||
        category == "Attack" && (move.ItemSpell is { Held: true } ||
            move.ActivationItem is { } item && WandActions.IsWand(item));

    private IEnumerable<Move> MenuMoves(string timing) => timing switch
    {
        ExplorationCasting when !State.InCombat => SpellMoves(ExplorationCasting).Concat(ItemSpellMoves(ExplorationCasting)),
        ExplorationItems when !State.InCombat => FeatureMoves().Where(entry => entry.Move.Kind == "item-activation")
            .Select(entry => entry.Move with { OriginalTiming = entry.Timing })
            .Concat(ItemSpellMoves(ExplorationCasting).Select(move => move with { OriginalTiming = ExplorationCasting })),
        ExplorationFeatures when !State.InCombat => FeatureMoves()
            .Where(entry => entry.Move.Kind != "spell")
            .Concat(TrackedResources.Select(resource => (resource.Timing, TrackedMove(resource))))
            .Select(entry => entry.Item2 with { OriginalTiming = entry.Item1 }),
        HasteAction when State.InCombat && PlayRules.IsHasted(State) => HasteActions().Select(label => new Move(label, "haste")),
        ExplorationCasting or ExplorationFeatures or ExplorationItems or HasteAction => [],
        _ when State.InCombat => Actions(timing),
        _ => []
    };

    private bool CanUseMenu(string timing, Move move) => move.Kind == "haste" ? CanUseHasteAction(move.Label) :
        CanUse(move.OriginalTiming ?? timing, move);
    private async Task UseMenu(string timing, Move move, bool closePicker = false)
    {
        var used = await (move.Kind == "haste" ? UseHasteAction(move.Label) : Use(move.OriginalTiming ?? timing, move));
        if (used && move.Effect?.Name == "Eyes of Night")
            eyesRecipients = "";
        if (used && move.Kind == "inspiration")
            inspirationRecipient = "";
        if (used && move.Kind is "lay-self" or "lay-ally")
            layOnHandsAmount = 1;
        if (used && move.Effect?.Name == TransformationRules.WildShape &&
            State.Effects.FirstOrDefault(effect => effect.Name == TransformationRules.WildShape) is { } shape)
            EditForm(shape);
        if (used && closePicker && openMenu == timing)
            openMenu = null;
    }
    private static string SpellRowName(Move move) => move.ItemSpell is { } source ? $"{source.Spell.Name} · {source.Item}" :
        move.Label.Split(" · ", 2, StringSplitOptions.None)[0];

    private string UpcastText(string name)
    {
        var description = customSpells.FirstOrDefault(spell => spell.Name == name)?.Description
            ?? SpellDetails.For(name, null, Sheet.Advanced, PlayRules.Books(Sheet)).Description;
        var match = System.Text.RegularExpressions.Regex.Match(description,
            @"(?:At Higher Levels|Cast at Higher Levels)[.:]?\s*(.+?)(?=\n\s*\n(?:Rare:|\z)|\z)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
        return match.Success ? match.Groups[1].Value.Trim() : "";
    }

    private static int CastRank(Move move) =>
        (move.Key.StartsWith("slot:", StringComparison.Ordinal) || move.Key.StartsWith("pact:", StringComparison.Ordinal)) &&
            int.TryParse(move.Key.Split(':').Last(), out var rank) ? rank
            : move.Key == "pact-points" ? Math.Max(move.SpellLevel, Array.IndexOf(PactCosts, move.Cost)) : move.SpellLevel;

    private static string SlotImprovement(Move move, string upcast)
    {
        var additional = CastRank(move) - move.SpellLevel;
        if (additional < 1 || upcast.Length == 0)
            return "";
        var dice = System.Text.RegularExpressions.Regex.Match(upcast,
            @"\b(?:damage|healing) (?:increases|increased) by (\d+)d(\d+) for each slot level",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (dice.Success && int.TryParse(dice.Groups[1].Value, out var count))
            return $"+{count * additional}d{dice.Groups[2].Value}";
        var projectile = System.Text.RegularExpressions.Regex.Match(upcast,
            @"\b(?:one|1) (?:more|additional) (dart|ray|beam)s? for each slot level",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return projectile.Success ? $"+{additional} {projectile.Groups[1].Value}{(additional == 1 ? "" : "s")}" : "";
    }

    private string MoveDetail(Move move)
    {
        var remaining = move.Key.Length > 0 && (move.SpellLevel >= 1 || move.Kind is "resource" or "item-activation")
            ? $"{Math.Max(0, move.Limit - Uses(move.Key))}/{move.Limit} left" : "";
        var cost = move.ItemSpell is { StoredIndex: >= 0 } ? "1 stored casting" :
            move.ItemSpell is { Consumed: true } ? "Consumes one item" :
            move.ItemSpell is { Spell.Cost: 0 } ? "No charges" :
            move.Key == SorceryKey ? $"{move.Cost} sorcery {(move.Cost == 1 ? "point" : "points")}" :
            move.Key is "Ki" or "Exertion" ? $"{move.Cost} {move.Key.ToLowerInvariant()}" :
            move.ActivationItem is not null && move.Limit > 0 ? $"{move.Cost} {(move.Cost == 1 ? "charge" : "charges")}" : "";
        return string.Join(" · ", new[] { move.CastingTime ?? "", cost, remaining }.Where(value => value.Length > 0));
    }

    private static PinnedAction PinFor(string timing, Move move)
    {
        var label = move.Item is { } item ? $"Use {item}" :
            move.Kind is "attack" or "haste" || move.Key == PhbDomainRules.WarPriest
                ? move.Label.Split(" (", 2)[0] : move.Label;
        var key = move.Kind == "tracked" ? move.Key : label;
        if (move.Kind == "tracked") label = move.Key["tracked:".Length..];
        return new(move.Kind == "spell" ? "Spell" : move.OriginalTiming ?? timing, key, label);
    }

    private Task TogglePin(PinnedAction pin)
    {
        var existing = Pins.FirstOrDefault(entry => entry.Timing == pin.Timing && entry.Key == pin.Key);
        var pins = existing is null ? Pins.Append(pin).ToArray() : Pins.Where(entry => entry != existing).ToArray();
        return Commit(State with { QuickActions = pins }, existing is null ? $"Pinned {pin.Label}." : $"Unpinned {pin.Label}.");
    }

    private const string Action = "Action";
    private const string Bonus = "Bonus action";
    private const string Reaction = "Reaction";
    private const string HasteAction = "Haste action";
    private static readonly string[] Timings = [Action, Bonus, Reaction];
    private sealed record Move(string Label, string Kind = "general", string Key = "", int Limit = 0, int SpellLevel = -1, int Cost = 1, ActiveEffect? Effect = null, string? Item = null, bool TwoHandedAttack = false, bool FeatureActivation = false, string? SecondaryUse = null, string? Instruction = null, string? EndEffect = null, int SecondaryLimit = 1, bool MeleeAttack = false, string? CastingTime = null, bool RacialSpell = false, string? OriginalTiming = null, bool IsRitual = false, string? ActivationItem = null, ItemSpellRules.Source? ItemSpell = null, bool BreakItem = false);

    private IEnumerable<Move> Actions(string timing)
    {
        foreach (var (featureTiming, move) in FeatureMoves())
            if (featureTiming == timing)
                yield return move;
        if (timing == Action)
        {
            var gear = GearState.From(Character);
            if (CurrentPreset is { } preset)
            {
                foreach (var attack in preset.Attacks)
                    yield return new($"Attack · {attack.Name} ({CharacterStats.Signed(attack.Bonus)}{ConditionsNow.Attack(Ability.Strength, attack.Reach.StartsWith("reach ", StringComparison.Ordinal), Sheet.Advanced)}, {attack.Damage})",
                        "form-attack", Instruction: attack.Reach, MeleeAttack: attack.Reach.StartsWith("reach ", StringComparison.Ordinal));
                if (preset.Multiattack is { } multiattack)
                    yield return new("Multiattack", "form-attack", Instruction: multiattack);
            }
            else if (CurrentForm?.Form is { Attack.Length: > 0 } form)
                yield return new($"Attack · {form.Attack} ({CharacterStats.Signed(form.AttackBonus)}{ConditionsNow.Attack(Ability.Strength, true, Sheet.Advanced)}, {form.Damage})", "form-attack");
            if (CurrentForm is null && AlterSelfAttack() is { } natural)
                yield return new($"Attack · {natural}", "attack", MeleeAttack: true);
            foreach (var attack in TransformationRules.CanUseEquipment(State) ? CharacterStats.EquippedAttacks(Character) : [])
                yield return new($"Attack · {attack.Name} ({attack.AttackRoll}, {attack.Damage})", "attack", TwoHandedAttack: gear.TwoHanded && attack.Name == gear.Right,
                    MeleeAttack: !CharacterStats.IsRangedWeapon(Sheet, attack.Name),
                    Instruction: attack.Parts.Length > 1 ? $"Weapon damage on a critical hit: {attack.CriticalDamage}." : null);
            if (CurrentForm is null)
                yield return new("Attack · Unarmed strike", "attack", MeleeAttack: true,
                    Instruction: EquipmentBlocksCasting ? "Disadvantage from untrained armor or shield." : null);
            yield return new("Dash");
            yield return new("Disengage");
            yield return new("Dodge");
            yield return new("Help");
            foreach (var item in Sheet.Equipment.Items.Where(name => GearRules.IsConsumable(Character, name) && !ItemSpellRules.HasSpells(name)).GroupBy(name => name))
                yield return new($"Use {item.Key} · {item.Count()} left", Item: item.Key);
            yield return new("Use a non-consumable item");
        }
        else if (timing == Bonus)
        {
            if (RageLimit is > 0 and var rageLimit)
                yield return new("Rage", "resource", "Rage", rageLimit);
            if (ClassLevel("Rogue") >= 2)
                foreach (var name in new[] { "Cunning Action · Dash", "Cunning Action · Disengage", "Cunning Action · Hide" })
                    yield return new(name);
            yield return new("Other bonus action");
        }
        else
        {
            yield return new("Opportunity attack");
            yield return new("Other reaction");
        }

        foreach (var resource in TrackedResources.Where(resource => resource.Timing == timing))
            yield return TrackedMove(resource);

        foreach (var spell in SpellMoves(timing))
            yield return spell;
        foreach (var spell in ItemSpellMoves(timing))
            yield return spell;
        if (timing == Action && ActionSurgeLimit is > 0 and var surgeLimit)
            yield return new("Action Surge", "resource", "Action Surge", surgeLimit);
    }

    private Move TrackedMove(TrackedResource resource) =>
        new($"{resource.Name} · {Remaining(resource)}/{Limit(resource)}", "tracked", ResourceKey(resource), Limit(resource), FeatureActivation: true);

    private bool CanUse(string timing, Move move)
    {
        if (ConditionsNow.NoActions || timing == Reaction && ConditionsNow.NoReaction ||
            ConditionsNow.Level("Strife") >= 6 && (move.SpellLevel > 0 || move.ItemSpell?.Spell.Level > 0) ||
            State.InCombat && ConditionsNow.OneAction &&
                (timing == Action && State.BonusUsed || timing == Bonus && (State.ActionUsed || State.HasteActionUsed)))
            return false;
        if (EquipmentBlocksCasting && (move.SpellLevel >= 0 || CastsSpell(move)))
            return false;
        if (move.ItemSpell is { Consumed: true } expendable &&
            (!Sheet.Equipment.Items.Contains(expendable.Item) || ItemCurseRules.BlocksRemoval(Character, expendable.Item)))
            return false;
        if (move.Kind == "inspiration" && (string.IsNullOrWhiteSpace(inspirationRecipient) ||
            inspirationRecipient.Trim().Equals(Sheet.Name, StringComparison.OrdinalIgnoreCase) ||
            State.Effects.Any(effect => effect.Name.Equals(InspirationEffect, StringComparison.OrdinalIgnoreCase))))
            return false;
        if (move.Kind is "lay-self" or "lay-ally" && move.Cost < 1)
            return false;
        if (move.Kind == "lay-self" && (!PlayRules.CanRegainHp(State) ||
            TransformationRules.CurrentHp(State) >= TransformationRules.MaximumHp(State, MaxHp)))
            return false;
        if (move.Kind == "flurry" && State.AttacksMade == 0 && !State.AttackCantripUsed)
            return false;
        if (move.Effect?.Name == "Eyes of Night" && EyesRecipientNames.Length > EyesRecipientLimit)
            return false;
        if (move.RacialSpell && (inDirectSunlight && Sheet.Origin == RaceSpellRules.Duergar || State.HitPoints <= 0))
            return false;
        if (CurrentForm is { } form)
        {
            if (!TransformationRules.CanUseEquipment(State) && (move.Item is not null || move.Kind == "item-activation" || move.Label == "Use a non-consumable item"))
                return false;
            if (TransformationRules.ReplacesFeatures(form) && (move.FeatureActivation || move.SpellLevel >= 0))
                return false;
            if (form.Name == TransformationRules.WildShape && form.AdvancedVersion != true && DruidLevel < 18 && move.SpellLevel >= 0)
                return false;
        }
        if (PlayRules.HasSelfEffect(State, TransformationRules.GaseousForm) &&
            (move.SpellLevel >= 0 || move.MeleeAttack || Category(move) is "Attack" or "Items" || move.FeatureActivation))
            return false;
        var outsideCast = timing == ExplorationCasting;
        if (outsideCast)
            return !State.InCombat && State.HitPoints > 0 && !PlayRules.IsLethargic(State) &&
                !State.Effects.Any(effect => effect.Name == "Rage") &&
                (move.Key.Length == 0 || Uses(move.Key) + move.Cost <= move.Limit);

        if (PlayRules.IsLethargic(State) || (timing is not (Reaction or PhbDomainRules.Trigger) && !State.TurnActive && (State.InCombat || !move.FeatureActivation)) ||
            (move.FeatureActivation && State.HitPoints <= 0))
            return false;
        if (timing == Reaction && PlayRules.HasSelfEffect(State, "Shocking Grasp"))
            return false;
        if (State.InCombat && PlayRules.IsSlowed(State) &&
            (timing == Reaction || timing == Action && State.BonusUsed || timing == Bonus && (State.ActionUsed || State.HasteActionUsed) ||
            move.Kind is "attack" or "form-attack" or "attack-cantrip" && State.AttacksMade > 0))
            return false;
        if (move.Effect?.Name == SubclassFeatureRules.Bladesong &&
            (!SubclassFeatureRules.AllowsBladesong(Character) || PlayRules.HasSelfEffect(State, SubclassFeatureRules.Bladesong)))
            return false;
        if (move.SpellLevel >= 0 && State.Effects.Any(effect => effect.Name == "Rage"))
            return false;
        if (move.Kind == "intervention" && State.Intervention is { } intervention &&
            (intervention.NeedsLongRest || intervention.DaysRemaining > 0))
            return false;
        if (move.SecondaryUse is { } secondary && Uses(secondary) >= move.SecondaryLimit)
            return false;
        if (move.Key.Length > 0 && Uses(move.Key) + move.Cost > move.Limit)
            return false;
        if (move.Key == "Action Surge")
            return State.ActionUsed && State.AttacksRemaining == 0 && Uses($"surge-turn:{State.Round}") == 0;
        if (move.Kind == "form-attack")
            return !State.ActionUsed;
        if (move.Kind == "attack")
            return !State.ActionUsed || State.AttacksRemaining > 0;
        if (move.Kind == "attack-cantrip")
            return (!State.ActionUsed || State.AttacksRemaining > 0) && !State.AttackCantripUsed;
        if (move.Label == "Channel Divinity: Blessed Proficiency" && !AdvancedClericArchetypes.BlessedWeapons.Contains(blessedWeapon))
            return false;
        if (move.Key == SupplementalClericDomains.Keeper && keeperDice < 1)
            return false;
        if (move.Label == "Protective Bond" && (!CanInterceptDamage || PlayRules.HasSelfEffect(State, "Protective Bond transfer")))
            return false;
        if (move.Key == PhbDomainRules.WarPriest && !(State.AttacksMade > 0 || State.AttackCantripUsed))
            return false;
        if (move.Effect?.Name == "Knowledge of the Ages" && string.IsNullOrEmpty(knowledgeProficiency))
            return false;
        if (move.Label == "Master of Nature" && !State.Effects.Any(effect => effect.Name == "Charm Animals and Plants"))
            return false;
        if (move.Effect?.Name == "Corona of Light" && PlayRules.HasSelfEffect(State, "Corona of Light"))
            return false;
        if (timing != PhbDomainRules.Trigger && (State.InCombat || !move.FeatureActivation) && Used(timing))
            return false;
        if (!CastsSpell(move) || !State.TurnActive)
            return true;
        return timing == Bonus ? !State.OtherLeveledSpellCast : !State.BonusSpellCast || (timing == Action && move.SpellLevel == 0);
    }

    private static bool CastsSpell(Move move) => move.Kind == "spell" ||
        (move.ActivationItem is not null && move.SpellLevel >= 0);

    private Task<bool> Use(string timing, Move move)
    {
        if (!CanUse(timing, move))
            return Task.FromResult(false);
        if (move.Item is { } item)
        {
            var (updated, message) = GearRules.Consume(Character, item);
            if (updated?.Play is { } play)
                return Commit(play, message, updated.Sheet, updated);
            status = message;
            return Task.FromResult(false);
        }
        var state = State;
        var appliedEffect = move.Effect;
        if (move.Kind == "inspiration")
            appliedEffect = new(InspirationEffect, 100,
                Summary: $"Add this d{InspirationDie} to an eligible check, attack roll, or saving throw within 10 minutes.");
        if (appliedEffect?.Name == "Eyes of Night" && EyesRecipientNames is { Length: > 0 } recipients)
            appliedEffect = appliedEffect with { Summary = $"{appliedEffect.Summary} Recipients: {string.Join(", ", recipients)}." };
        ConcentrationRules.Option? pair = null;
        if (appliedEffect is { } castEffect && move.SpellLevel >= 0)
        {
            var slot = CastRank(move);
            appliedEffect = castEffect with
            {
                ConcentrationSpellLevel = castEffect.Concentration ? slot : null,
                CastSlot = slot,
                AffectsSelf = castEffect.AffectsSelf || castEffect.Name is TransformationRules.Shapechange or TransformationRules.AlterSelf,
                MaxHpBonus = HitPointEffects.Source(castEffect.Name) == HitPointEffects.Feast
                    ? HitPointEffects.RollFeast() : castEffect.MaxHpBonus
            };
            if (castEffect.Concentration && concentrationMethod.Length > 0 && ConcentrationRules.Active(State).Length == 1)
            {
                pair = ConcentrationRules.Options(Sheet, State).FirstOrDefault(option => option.Key == concentrationMethod);
                var issue = pair is null ? "That concentration benefit is no longer available." :
                    ConcentrationRules.CheckPair(Sheet, State, appliedEffect, pair);
                if (issue is not null)
                {
                    status = issue;
                    return Task.FromResult(false);
                }
            }
        }
        if (move.TwoHandedAttack && PlayRules.HasSelfEffect(state, SubclassFeatureRules.Bladesong))
            state = state with { Effects = state.Effects.Where(effect => effect.Name != SubclassFeatureRules.Bladesong).ToArray() };
        var cost = move.Kind == "lay-self"
            ? Math.Min(move.Cost, TransformationRules.MaximumHp(State, MaxHp) - TransformationRules.CurrentHp(State))
            : move.Cost;
        if (move.Key.Length > 0)
            state = state with { Uses = new(state.Uses) { [move.Key] = Uses(move.Key) + cost } };
        if (move.SecondaryUse is { } secondary)
            state.Uses[secondary] = Uses(secondary) + 1;
        if (move.Label == "Channel Divinity: Blessed Proficiency")
            state = state with { BlessedWeapon = blessedWeapon };
        if (move.Key == "Action Surge")
        {
            state.Uses[$"surge-turn:{state.Round}"] = 1;
            return Commit(state with { ActionUsed = false, AttackCantripUsed = false }, "Action Surge granted another action.");
        }

        if (State.InCombat && timing != PhbDomainRules.Trigger)
            state = timing switch
            {
                Action => state with { ActionUsed = true },
                Bonus => state with { BonusUsed = true },
                _ => state with { ReactionUsed = true }
            };
        if (move.Kind == "lay-self")
            return Commit(TransformationRules.Heal(state, cost, MaxHp), $"Lay on Hands restored {cost} HP.");
        if (move.Kind == "lay-ally")
            return Commit(state, $"Lay on Hands spent {cost} points. Record the healing on the recipient’s sheet.");
        if (move.Kind == "elf-future-roll")
        {
            var future = Random.Shared.Next(1, 21);
            return Commit(state with { ElfPrescientRoll = future }, $"Glance the Future recorded {future}.");
        }
        if (move.Kind == "elf-future-use" && state.ElfPrescientRoll is { } stored)
            return Commit(state with { ElfPrescientRoll = null }, $"Replace the eligible roll with {stored}.");
        if (move.Kind == "intervention")
        {
            var previous = State.Intervention ?? new();
            var threshold = Math.Min(100, ClericLevel + (Sheet.Advanced ? previous.ConsecutiveFailures : 0));
            var roll = ClericLevel >= 20 ? 0 : Random.Shared.Next(1, 101);
            var succeeded = roll <= threshold;
            var next = succeeded ? new DivineInterventionState(DaysRemaining: 7) :
                new DivineInterventionState(Sheet.Advanced ? previous.ConsecutiveFailures + 1 : 0, NeedsLongRest: true);
            var summary = roll == 0 ? "Divine Intervention succeeded automatically." : $"Divine Intervention rolled {roll} against {threshold}.";
            return Commit(state with { Intervention = next }, succeeded
                ? $"{summary} The GM determines the effect. Recharge in seven in-game days."
                : $"{summary} The appeal failed. Try again after a long rest.");
        }
        if (move.Kind == "form-attack")
            state = state with { AttacksRemaining = 0, AttacksMade = State.AttacksMade + 1 };
        if (move.Kind is "attack" or "attack-cantrip")
        {
            var remaining = PlayRules.IsSlowed(State) ? 1 : State.ActionUsed ? State.AttacksRemaining : PlayRules.AttackCount(State, Sheet.Advanced);
            state = state with { AttacksRemaining = remaining - 1, AttacksMade = State.AttacksMade + (move.Kind == "attack" ? 1 : 0),
                AttackCantripUsed = State.AttackCantripUsed || move.Kind == "attack-cantrip" };
        }
        if (CastsSpell(move) && state.InCombat && state.TurnActive)
            state = state with { BonusSpellCast = state.BonusSpellCast || timing == Bonus,
                OtherLeveledSpellCast = state.OtherLeveledSpellCast || timing != Bonus && move.SpellLevel > 0 };
        if (move.ActivationItem == "Wind Fan" && Random.Shared.Next(1, 101) <= 20 * Uses(move.Key) &&
            GearRules.RemoveOne(Character with { Play = state }, "Wind Fan") is { Play: { } afterFan } ruinedFan)
            return Commit(afterFan, "The Wind Fan tore apart and Gust of Wind failed.", ruinedFan.Sheet, ruinedFan);
        if (move.Kind == "keeper-self")
        {
            var hp = PlayRules.CanRegainHp(state) ? Math.Min(MaxHp, state.HitPoints + keeperDice) : state.HitPoints;
            return Commit(state with { HitPoints = hp }, $"Keeper of Souls restored {hp - state.HitPoints} HP.");
        }
        if (move.Kind == "keeper-ally")
            return Commit(state, $"Keeper of Souls restores {keeperDice} HP to an eligible creature.");
        var precision = move.MeleeAttack && state.ClericalPrecision;
        if (precision)
            state = state with { ClericalPrecision = false };
        if (move.EndEffect is { } ended)
            state = state with { Effects = state.Effects.Where(effect => effect.Name != ended).ToArray() };
        if (move.Kind is "attack" or "form-attack" or "attack-cantrip" || CastsSpell(move) || move.Key == PhbDomainRules.WarPriest || move.EndEffect == "Read Thoughts")
            state = EndAttackInvisibility(state);
        if (appliedEffect is { } effect)
        {
            if (pair is not null)
            {
                effect = effect with { ConcentrationMethod = pair.Method };
                if (pair.Uses > 0)
                    state = state with { Uses = new(state.Uses) { [pair.Key] = state.Uses.GetValueOrDefault(pair.Key) + 1 } };
            }
            state = TrackCombatEffect(state, effect, pair is not null);
            if (effect.Concentration)
                concentrationMethod = "";
        }
        if (move.Key == "Rage")
            state = TrackCombatEffect(state, new("Rage", 10, AffectsSelf: true));
        if (move.Key == "Second Wind")
        {
            if (!PlayRules.CanRegainHp(state))
                return Commit(state, "Second Wind was used. Chill Touch prevented healing.");
            var healing = Random.Shared.Next(1, 11) + ClassLevel("Fighter");
            return Commit(TransformationRules.Heal(state, healing, MaxHp), $"Second Wind restored up to {healing} HP.");
        }
        var featureMessage = move.Label switch
        {
            "Channel Positive Energy" => "Divide 200 points of healing among visible creatures. Apply the listed condition and fatigue relief to those healed.",
            "Channel Negative Energy" => $"Chosen visible creatures make a DC {ClericRules.SaveDc(Stats)} Charisma save against 5d10 force and 5d10 necrotic damage. Select a condition for failures and choose visible Evil creatures to regain 5d10 HP.",
            "Soothing Words" => "Reduce one ally’s strife by one level.",
            "Sense traps (Righteous Path)" => "The Narrator tells you whether there are nearby traps. You learn neither their location nor their nature.",
            _ => move.Instruction is { } instruction ? $"{move.Label} used. {instruction}" : $"{move.Label} used."
        };
        if (SupplementalDomain.Name == SupplementalClericDomains.Order && move.Kind == "spell" && move.SpellLevel > 0 && !move.RacialSpell && move.Key != "pact-points")
            featureMessage += " If you targeted an ally, Voice of Authority can grant one targeted ally a reaction weapon attack.";
        if (NativeArchetype is (AdvancedClericArchetypes.SunPriest, >= 8) && move.SpellLevel == 0 && State.HarnessFlameType is { } flame &&
            (move.Label == CharacterStats.Feature(Sheet, "Favored Illumination") ||
                SpellCatalog.For("Cleric", Sheet.Advanced, PlayRules.Books(Sheet)).Any(spell => spell.Level == 0 && spell.Name == move.Label)))
            featureMessage += $" If the cantrip dealt damage, apply Harness the Flame: {CharacterStats.Signed(CharacterStats.Modifier(Stats, Ability.Wisdom))} {flame.ToLowerInvariant()}.";
        if (precision) featureMessage += " Clerical Precision granted advantage on the attack.";
        if (RollReminder(move) is { Length: > 0 } reminder) featureMessage += $" {reminder}.";
        if (move.Key == AdvancedClericArchetypes.Fury) featureMessage += $" Add {Random.Shared.Next(1, 9)} radiant damage.";
        if (move.Label == "Channel Divinity: Blessed Proficiency") featureMessage += $" Proficiency gained: {blessedWeapon}.";
        if (move.ActivationItem == "Wand of Wonder")
        {
            var roll = Random.Shared.Next(1, 101);
            featureMessage = $"Wand of Wonder rolled {roll} on the d100 table. {WandActions.WonderResult(roll)}";
        }
        if (move.BreakItem && move.ActivationItem is { } breaking)
        {
            return GearRules.RemoveOne(Character with { Play = state }, breaking) is { Play: { } afterBreak } broken
                ? Commit(afterBreak, featureMessage, broken.Sheet, broken) : Task.FromResult(false);
        }
        if (move.ItemSpell is { Consumed: true } expendable)
        {
            if (GearRules.RemoveOne(Character with { Play = state }, expendable.Item) is not { Play: { } after } removed)
                return Task.FromResult(false);
            if (EquipmentItems.Find(Sheet, expendable.Item)?.Curse is { Trigger: CurseTrigger.Consumed } curse)
                removed = ItemCurseRules.Apply(removed, expendable.Item, curse);
            return Commit(removed.Play ?? after, featureMessage, removed.Sheet, removed);
        }
        if (move.ItemSpell is { StoredIndex: >= 0 } ringSpell)
        {
            var contents = ItemSpellRules.StoredSpells(Character, ringSpell.Item);
            if (ringSpell.StoredIndex >= contents.Length)
                return Task.FromResult(false);
            var entry = contents[ringSpell.StoredIndex];
            if (entry.Name != ringSpell.Spell.Name || entry.Level != ringSpell.Spell.Level)
                return Task.FromResult(false);
            var changed = ItemSpellRules.UpdateStored(Character, ringSpell.Item,
                contents.Where((_, index) => index != ringSpell.StoredIndex).ToArray());
            return Commit(state, $"{featureMessage} The stored spell was expended.", changed.Sheet, changed);
        }
        if (move.ActivationItem is { } wand && move.Cost > 0 && ItemSpellRules.DestructionThreshold(wand) is > 0 and var breakThreshold &&
            state.Uses.GetValueOrDefault(move.Key) >= move.Limit)
        {
            var roll = Random.Shared.Next(1, 21);
            if (roll <= breakThreshold && wand == "Wand of Elocution")
            {
                state.Uses[ItemSpellRules.IndependentItemPrefix(wand) + "manual:Magic lost"] = 1;
                return Commit(state, $"{featureMessage} Last-charge roll: {roll}. The wand lost its magic.");
            }
            if (roll <= breakThreshold && GearRules.RemoveOne(Character with { Play = state }, wand) is { Play: { } after } removed)
                return Commit(after, $"{featureMessage} Last-charge roll: {roll}. The item was destroyed.", removed.Sheet, removed);
            featureMessage += $" Last-charge roll: {roll}. The item survived.";
        }
        return Commit(state, featureMessage);
    }

    private static PlayState EndAttackInvisibility(PlayState state) =>
        PlayRules.HasSelfEffect(state, PhbDomainRules.Cloak) || PlayRules.HasSelfEffect(state, RaceSpellRules.InvisibilityEffect)
            ? state with { Effects = state.Effects.Where(effect => !effect.AffectsSelf ||
                effect.Name is not (PhbDomainRules.Cloak or RaceSpellRules.InvisibilityEffect)).ToArray() } : state;
}
