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
    private static readonly string[] MenuCategories = ["Active effects", "Attack", "Movement", "Spells", "Rituals", "Items", "Features", "Other", "Item spells"];
    private string openCategory = "", actionSearch = "";
    private PinnedAction[] Pins => State.QuickActions ?? [];

    private static string? ReactionTrigger(Move move) => SpellRowName(move) switch
    {
        "Shield" or "Uncanny Dodge" or "Defensive Duelist" => "Hit",
        "Absorb Elements" or "Hellish Rebuke" or "Song of Defense" => "Damage",
        "Counterspell" => "Nearby spell",
        "Feather Fall" => "Falling",
        "Silvery Barbs" => "Successful roll",
        "Opportunity attack" => "Leaving reach",
        _ => null
    };

    private void ReviewReaction(Move move)
    {
        openMenu = Reaction;
        SelectCategory(Category(move));
        actionSearch = SpellRowName(move);
        readyOnly = true;
    }

    private void ToggleMenu(string timing)
    {
        if (Focused) CloseHpAction();
        readyOnly = false;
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
        { Kind: "movement" } => "Movement",
        { Kind: "off-hand" } => "Attack",
        { FollowUp: not null } => "Active effects",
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
        category == "Movement" && (move.FollowUp?.Name == "Dash" || move.Label is "Dash" or "Disengage" or "Hide") ||
        category == "Features" && move.Kind == "movement" ||
        move.FollowUp is not null && (category == "Features" || category == "Spells" && move.Source?.CastSlot > 0 ||
            category == "Attack" && move.FollowUp.Attack) ||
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

    private bool readyOnly;
    private string? MenuBlock(string timing, Move move) => move.Kind == "haste"
        ? CanUseHasteAction(move.Label) ? null : State.HasteActionUsed ? "Haste action spent" :
            !State.TurnActive ? "Wait for your turn" : "Haste action restricted"
        : BlockReason(move.OriginalTiming ?? timing, move);

    private async Task UseMenu(string timing, Move move, bool closePicker = false, bool confirmed = false)
    {
        if (!confirmed && ChooseTargets(timing, move, closePicker)) return;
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
    private sealed record Move(string Label, string Kind = "general", string Key = "", int Limit = 0, int SpellLevel = -1, int Cost = 1, ActiveEffect? Effect = null, string? Item = null, bool TwoHandedAttack = false, bool FeatureActivation = false, string? SecondaryUse = null, string? Instruction = null, string? EndEffect = null, int SecondaryLimit = 1, bool MeleeAttack = false, string? CastingTime = null, bool RacialSpell = false, string? OriginalTiming = null, bool IsRitual = false, string? ActivationItem = null, ItemSpellRules.Source? ItemSpell = null, bool BreakItem = false, ActiveEffect? Source = null, EffectAction? FollowUp = null, string? WeaponName = null, CharacterStats.Attack? OffHand = null, PartyHealing[]? Healing = null);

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
                yield return new($"Attack · {attack.Name} ({attack.AttackRoll}, {attack.Damage})", "attack", WeaponName: attack.Name, TwoHandedAttack: gear.TwoHanded && attack.Name == gear.Right,
                    MeleeAttack: !CharacterStats.IsRangedWeapon(Sheet, attack.Name),
                    Instruction: attack.Parts.Length > 1 ? $"Weapon damage on a critical hit: {attack.CriticalDamage}." : null);
            if (CurrentForm is null)
                yield return new("Attack · Unarmed strike", "attack", MeleeAttack: true,
                    Instruction: EquipmentBlocksCasting ? "Disadvantage from untrained armor or shield." : null);
            yield return new("Dash");
            yield return new("Disengage");
            yield return new("Hide");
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
            foreach (var attack in OffHandMoves()) yield return attack;
            foreach (var movement in BonusMovement()) yield return movement;
            yield return new("Other bonus action");
        }
        else
        {
            if ((!Sheet.Advanced && ClassLevel("Rogue") >= 5) ||
                Sheet.Features.Any(choice => choice.Value == "Uncanny Dodge"))
                yield return new("Uncanny Dodge", FeatureActivation: true,
                    Instruction: "When an attacker you can see hits you, enter half the attack damage, rounded down.");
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

    private string? BlockReason(string timing, Move move)
    {
        if (move.Source is { } source && !State.Effects.Contains(source)) return "Effect ended";
        if (ConditionsNow.NoActions) return "Condition prevents actions";
        if (timing == Reaction && ConditionsNow.NoReaction) return "Condition prevents reactions";
        if (ConditionsNow.Level("Strife") >= 6 && (move.SpellLevel > 0 || move.ItemSpell?.Spell.Level > 0))
            return "Strife blocks leveled spells";
        if (State.InCombat && ConditionsNow.OneAction &&
            (timing == Action && State.BonusUsed || timing == Bonus && (State.ActionUsed || State.HasteActionUsed)))
            return "Only one action or bonus action";
        if (EquipmentBlocksCasting && (move.SpellLevel >= 0 || CastsSpell(move)))
            return "Untrained armor or shield";
        if (move.ItemSpell is { Consumed: true } expendable &&
            (!Sheet.Equipment.Items.Contains(expendable.Item) || ItemCurseRules.BlocksRemoval(Character, expendable.Item)))
            return "Item missing or cursed";
        if (move.Kind == "inspiration" && (string.IsNullOrWhiteSpace(inspirationRecipient) ||
            inspirationRecipient.Trim().Equals(Sheet.Name, StringComparison.OrdinalIgnoreCase) ||
            State.Effects.Any(effect => effect.Name.Equals(InspirationEffect, StringComparison.OrdinalIgnoreCase))))
            return "Choose another ally without inspiration";
        if (move.Kind is "lay-self" or "lay-ally" && move.Cost < 1)
            return "Choose a healing amount";
        if (move.Kind == "lay-self" && (!PlayRules.CanRegainHp(State) ||
            TransformationRules.CurrentHp(State) >= TransformationRules.MaximumHp(State, MaxHp)))
            return "Full HP or healing blocked";
        if (move.Kind == "flurry" && State.AttacksMade == 0 && !State.AttackCantripUsed)
            return "Attack first";
        if (move.Effect?.Name == "Eyes of Night" && EyesRecipientNames.Length > EyesRecipientLimit)
            return "Too many recipients";
        if (move.RacialSpell && (inDirectSunlight && Sheet.Origin == RaceSpellRules.Duergar || State.HitPoints <= 0))
            return "Direct sunlight or no HP";
        if (CurrentForm is { } form)
        {
            if (!TransformationRules.CanUseEquipment(State) && (move.Item is not null || move.Kind == "item-activation" || move.Label == "Use a non-consumable item"))
                return "Form blocks equipment";
            if (TransformationRules.ReplacesFeatures(form) && (move.FeatureActivation || move.SpellLevel >= 0))
                return "Form replaces features";
            if (form.Name == TransformationRules.WildShape && form.AdvancedVersion != true && DruidLevel < 18 && move.SpellLevel >= 0)
                return "Wild Shape blocks casting";
        }
        if (PlayRules.HasSelfEffect(State, TransformationRules.GaseousForm) &&
            (move.SpellLevel >= 0 || move.MeleeAttack || Category(move) is "Attack" or "Items" || move.FeatureActivation))
            return "Gaseous Form";
        if (PlayRules.IsLethargic(State)) return "Haste lethargy";
        if (timing == ExplorationCasting)
        {
            if (State.InCombat) return "Use the combat menu";
            if (State.HitPoints <= 0) return "No HP remaining";
            if (State.Effects.Any(effect => effect.Name == "Rage")) return "Raging";
            return ResourceBlock(move);
        }
        if (timing is not (Reaction or PhbDomainRules.Trigger) && !State.TurnActive && (State.InCombat || !move.FeatureActivation))
            return "Wait for your turn";
        if (move.FeatureActivation && State.HitPoints <= 0) return "No HP remaining";
        if (timing == Reaction && PlayRules.HasSelfEffect(State, "Shocking Grasp"))
            return "Shocking Grasp";
        if (State.InCombat && PlayRules.IsSlowed(State) &&
            (timing == Reaction || timing == Action && State.BonusUsed || timing == Bonus && (State.ActionUsed || State.HasteActionUsed) ||
            move.Kind is "attack" or "form-attack" or "attack-cantrip" && State.AttacksMade > 0))
            return "Slowed";
        if (move.Effect?.Name == SubclassFeatureRules.Bladesong &&
            (!SubclassFeatureRules.AllowsBladesong(Character) || PlayRules.HasSelfEffect(State, SubclassFeatureRules.Bladesong)))
            return "Bladesong active or gear incompatible";
        if (move.SpellLevel >= 0 && State.Effects.Any(effect => effect.Name == "Rage"))
            return "Raging";
        if (move.Kind == "intervention" && State.Intervention is { } intervention &&
            (intervention.NeedsLongRest || intervention.DaysRemaining > 0))
            return "Divine Intervention recharging";
        if (move.SecondaryUse is { } secondary && Uses(secondary) >= move.SecondaryLimit)
            return "Secondary resource spent";
        if (ResourceBlock(move) is { } reason) return reason;
        if (move.Key == "Action Surge")
            return State.ActionUsed && State.AttacksRemaining == 0 && Uses($"surge-turn:{State.Round}") == 0 ? null : "Finish your action first or surge already used";
        if (move.Kind == "form-attack")
            return !State.ActionUsed ? null : "Action spent";
        if (move.Kind == "attack")
            return !State.ActionUsed || State.AttacksRemaining > 0 ? null : "Action spent";
        if (move.Kind == "attack-cantrip")
            return (!State.ActionUsed || State.AttacksRemaining > 0) && !State.AttackCantripUsed ? null : "No cantrip attack left";
        if (move.Label == "Channel Divinity: Blessed Proficiency" && !AdvancedClericArchetypes.BlessedWeapons.Contains(blessedWeapon))
            return "Choose a weapon";
        if (move.Key == SupplementalClericDomains.Keeper && keeperDice < 1)
            return "Choose hit dice";
        if (move.Label == "Protective Bond" && (!CanInterceptDamage || PlayRules.HasSelfEffect(State, "Protective Bond transfer")))
            return "Protective Bond unavailable";
        if (move.Key == PhbDomainRules.WarPriest && !(State.AttacksMade > 0 || State.AttackCantripUsed))
            return "Attack first";
        if (move.Effect?.Name == "Knowledge of the Ages" && string.IsNullOrEmpty(knowledgeProficiency))
            return "Choose a proficiency";
        if (move.Label == "Master of Nature" && !State.Effects.Any(effect => effect.Name == "Charm Animals and Plants"))
            return "Charm animals or plants first";
        if (move.Effect?.Name == "Corona of Light" && PlayRules.HasSelfEffect(State, "Corona of Light"))
            return "Already active";
        if (move.Kind == "off-hand")
        {
            if (State.SecondOffHand == move.WeaponName) return null;
            if (State.OffHandOptions?.Contains(move.WeaponName!) != true) return "Attack with the other weapon first";
        }
        if (timing != PhbDomainRules.Trigger && (State.InCombat || !move.FeatureActivation) && Used(timing))
            return $"{timing} spent";
        if (!CastsSpell(move) || !State.TurnActive)
            return null;
        if (timing == Bonus) return State.OtherLeveledSpellCast ? "Leveled spell already cast" : null;
        return !State.BonusSpellCast || (timing == Action && move.SpellLevel == 0) ? null : "Bonus spell already cast";
    }

    private string? ResourceBlock(Move move)
    {
        if (move.Key.Length == 0 || Uses(move.Key) + move.Cost <= move.Limit) return null;
        if (move.Key.StartsWith("slot:") || move.Key.StartsWith("pact:")) return "No slots left";
        if (move.ItemSpell is not null || move.ActivationItem is not null) return "Insufficient charges";
        if (move.Key == SorceryKey) return "Insufficient sorcery points";
        return "No uses left";
    }

    private static bool CastsSpell(Move move) => move.Kind == "spell" ||
        (move.ActivationItem is not null && move.SpellLevel >= 0);

    private Task<bool> Use(string timing, Move move)
    {
        if (BlockReason(timing, move) is not null)
            return Task.FromResult(false);
        Task<bool> SaveMove(PlayState result, string message, CharacterReviewData? sheet = null, SavedCharacter? owner = null) =>
            Commit(CountAction(ApplyHealing(result, move.Healing, ref message), PinFor(timing, move)), message, sheet, owner, trigger: CastsSpell(move) || move.SpellLevel >= 0 ? ReminderTrigger.Spell :
                move.FollowUp?.Attack == true || move.Kind is "attack" or "off-hand" or "form-attack" || move.Label == "Opportunity attack" ? ReminderTrigger.Attack : null,
                detail: move.Label);

        if (move.Item is { } item)
        {
            var (updated, message) = GearRules.Consume(Character, item);
            if (updated?.Play is { } play)
                return SaveMove(play, message, updated.Sheet, updated);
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
                SourceAttack = move.ItemSpell?.Spell.AttackBonus,
                SourceDc = move.ItemSpell?.Spell.Dc,
                AffectsSelf = castEffect.AffectsSelf || castEffect.Name is TransformationRules.Shapechange or TransformationRules.AlterSelf,
                MaxHpBonus = HitPointEffects.Source(castEffect.Name) == HitPointEffects.Feast
                    ? HitPointEffects.RollFeast() : castEffect.MaxHpBonus
            };
            if (move.ItemSpell is { StoredIndex: >= 0 } ring &&
                ItemSpellRules.StoredSpells(Character, ring.Item).ElementAtOrDefault(ring.StoredIndex) is { } storedCastingStats)
                appliedEffect = appliedEffect with { SourceAttack = storedCastingStats.AttackBonus, SourceDc = storedCastingStats.SaveDc };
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
            return SaveMove(state with { ActionUsed = false, AttackCantripUsed = false }, "Action Surge granted another action.");
        }

        if (State.InCombat && timing != PhbDomainRules.Trigger)
            state = timing switch
            {
                Action => state with { ActionUsed = true },
                Bonus => state with { BonusUsed = true },
                _ => state with { ReactionUsed = true }
            };
        if (move.Kind == "lay-self")
            return SaveMove(TransformationRules.Heal(state, cost, MaxHp), $"Lay on Hands restored {cost} HP.");
        if (move.Kind == "lay-ally")
            return SaveMove(state, $"Lay on Hands spent {cost} {(cost == 1 ? "point" : "points")}." +
                (move.Healing == null ? " Record the healing on the recipient’s sheet." : ""));
        if (move.Kind == "elf-future-roll")
        {
            var future = Random.Shared.Next(1, 21);
            return SaveMove(state with { ElfPrescientRoll = future }, $"Glance the Future recorded {future}.");
        }
        if (move.Kind == "elf-future-use" && state.ElfPrescientRoll is { } stored)
            return SaveMove(state with { ElfPrescientRoll = null }, $"Replace the eligible roll with {stored}.");
        if (move.Kind == "intervention")
        {
            var previous = State.Intervention ?? new();
            var threshold = Math.Min(100, ClericLevel + (Sheet.Advanced ? previous.ConsecutiveFailures : 0));
            var roll = ClericLevel >= 20 ? 0 : Random.Shared.Next(1, 101);
            var succeeded = roll <= threshold;
            var next = succeeded ? new DivineInterventionState(DaysRemaining: 7) :
                new DivineInterventionState(Sheet.Advanced ? previous.ConsecutiveFailures + 1 : 0, NeedsLongRest: true);
            var summary = roll == 0 ? "Divine Intervention succeeded automatically." : $"Divine Intervention rolled {roll} against {threshold}.";
            return SaveMove(state with { Intervention = next }, succeeded
                ? $"{summary} The GM determines the effect. Recharge in seven in-game days."
                : $"{summary} The appeal failed. Try again after a long rest.");
        }
        if (move.Kind == "form-attack")
            state = state with { AttacksRemaining = 0, AttacksMade = State.AttacksMade + 1 };
        if (move.Kind == "off-hand")
        {
            state = state with
            {
                AttacksMade = state.AttacksMade + 1,
                SecondOffHand = State.SecondOffHand is null && Sheet.Advanced && PlayRules.AttackCount(State, true) > 1
                    ? move.WeaponName : null
            };
        }
        if (move.Kind == "attack") state = RecordLeadWeapon(state, move.WeaponName);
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
            return SaveMove(afterFan, "The Wind Fan tore apart and Gust of Wind failed.", ruinedFan.Sheet, ruinedFan);
        if (move.Kind == "keeper-self")
        {
            var hp = PlayRules.CanRegainHp(state) ? Math.Min(MaxHp, state.HitPoints + keeperDice) : state.HitPoints;
            return SaveMove(state with { HitPoints = hp }, $"Keeper of Souls restored {hp - state.HitPoints} HP.");
        }
        if (move.Kind == "keeper-ally")
            return SaveMove(state, $"Keeper of Souls restores {keeperDice} HP to an eligible creature.");
        var precision = move.MeleeAttack && state.ClericalPrecision;
        if (precision)
            state = state with { ClericalPrecision = false };
        // Combat already ticks durations at turn end. Outside combat each
        // pulse represents one round of the aura's remaining duration.
        if (!State.InCombat && move.Source is { Name: "Aura of Vitality", Rounds: > 0 } aura && move.FollowUp != null)
            state = state with { Effects = state.Effects.Where(e => e != aura || e.Rounds > 1)
                .Select(e => e == aura ? e with { Rounds = e.Rounds - 1 } : e).ToArray() };
        if (move.FollowUp is { Spend: > 0 } use && move.Source is { } origin)
        {
            var spent = origin.EffectUses + use.Spend;
            state = state with { Effects = state.Effects.Where(e => e != origin || spent < use.Capacity)
                .Select(e => e == origin ? e with { EffectUses = spent } : e).ToArray() };
        }
        if (move.EndEffect is { } ended)
            state = state with { Effects = state.Effects.Where(effect => effect.Name != ended).ToArray() };
        if (move.FollowUp?.Attack == true || move.Kind is "attack" or "off-hand" or "form-attack" or "attack-cantrip" || CastsSpell(move) || move.Key == PhbDomainRules.WarPriest || move.EndEffect == "Read Thoughts")
            state = EndAttackInvisibility(state);
        if (appliedEffect is { } effect)
        {
            if (pair is not null)
            {
                effect = effect with { ConcentrationMethod = pair.Method };
                if (pair.Uses > 0)
                    state = state with { Uses = new(state.Uses) { [pair.Key] = state.Uses.GetValueOrDefault(pair.Key) + 1 } };
            }
            if (State.InCombat && State.TurnActive)
                effect = effect with { CastThisTurn = true };
            state = TrackCombatEffect(state, effect, pair is not null);
            if (effect.Concentration)
                concentrationMethod = "";
        }
        if (move.Key == "Rage")
            state = TrackCombatEffect(state, new("Rage", 10, AffectsSelf: true));
        if (move.Key == "Second Wind")
        {
            if (!PlayRules.CanRegainHp(state))
                return SaveMove(state, "Second Wind was used. Chill Touch prevented healing.");
            var healing = Random.Shared.Next(1, 11) + ClassLevel("Fighter");
            return SaveMove(TransformationRules.Heal(state, healing, MaxHp), $"Second Wind restored up to {healing} HP.");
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
        if (move.OffHand is { } rolled) featureMessage += $" {rolled.AttackRoll} to hit · {rolled.Damage}.";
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
                ? SaveMove(afterBreak, featureMessage, broken.Sheet, broken) : Task.FromResult(false);
        }
        if (move.ItemSpell is { Consumed: true } expendable)
        {
            if (GearRules.RemoveOne(Character with { Play = state }, expendable.Item) is not { Play: { } after } removed)
                return Task.FromResult(false);
            if (EquipmentItems.Find(Sheet, expendable.Item)?.Curse is { Trigger: CurseTrigger.Consumed } curse)
                removed = ItemCurseRules.Apply(removed, expendable.Item, curse);
            return SaveMove(removed.Play ?? after, featureMessage, removed.Sheet, removed);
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
            return SaveMove(state, $"{featureMessage} The stored spell was expended.", changed.Sheet, changed);
        }
        if (move.ActivationItem is { } wand && move.Cost > 0 && ItemSpellRules.DestructionThreshold(wand) is > 0 and var breakThreshold &&
            state.Uses.GetValueOrDefault(move.Key) >= move.Limit)
        {
            var roll = Random.Shared.Next(1, 21);
            if (roll <= breakThreshold && wand == "Wand of Elocution")
            {
                state.Uses[ItemSpellRules.IndependentItemPrefix(wand) + "manual:Magic lost"] = 1;
                return SaveMove(state, $"{featureMessage} Last-charge roll: {roll}. The wand lost its magic.");
            }
            if (roll <= breakThreshold && GearRules.RemoveOne(Character with { Play = state }, wand) is { Play: { } after } removed)
                return SaveMove(after, $"{featureMessage} Last-charge roll: {roll}. The item was destroyed.", removed.Sheet, removed);
            featureMessage += $" Last-charge roll: {roll}. The item survived.";
        }
        return SaveMove(state, featureMessage);
    }

    private static PlayState EndAttackInvisibility(PlayState state) =>
        PlayRules.HasSelfEffect(state, PhbDomainRules.Cloak) || PlayRules.HasSelfEffect(state, RaceSpellRules.InvisibilityEffect)
            ? state with { Effects = state.Effects.Where(effect => !effect.AffectsSelf ||
                effect.Name is not (PhbDomainRules.Cloak or RaceSpellRules.InvisibilityEffect)).ToArray() } : state;
}
