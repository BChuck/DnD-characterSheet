using DndCharacterSheet;
using Controls = DndCharacterSheet.Pages.Play.PlayControls;

var empty = new CharacterReviewData("Test", false, "", 1, 1, 0, 0, "", "Human", "Sage", "", "", "", [],
    [], [14,14,14,14,14,14], [], [], [], [], [], [], [], [], [], [], [],
    new(null, null, null, "", [], [], [], [], [], [], [], [], 0), new([], 0, null), []);
var state = new PlayState(10, 0, 0, [], false, false, 0, false, false, false, 0, false, false, [], [], [], []);
var books = new[] { "tashas", "xanathars", "sword-coast" };
var titles = new[] { "Tasha’s Cauldron of Everything", "Xanathar’s Guide to Everything (Deluxe)", "Sword Coast Adventurer’s Guide" };
var paths = new HashSet<(bool, string, string)>();
var missing = new SortedSet<string>();
var failures = new SortedSet<string>();
// Initiative is party-scoped. Removing the active participant must not skip the next turn.
var firstPlayer = new Participant(Guid.NewGuid(), "First", 18);
var secondPlayer = new Participant(Guid.NewGuid(), "Second", 12);
var guestTurn = new Participant(Guid.NewGuid(), "Guest", 12, true);
var order = new InitiativeOrder([]).Put(secondPlayer).Put(firstPlayer).Put(guestTurn).Advance();
Verify(order.Current == firstPlayer.Id && order.Round == 1 && order.Next == secondPlayer, "Initiative order and ties");
Verify(order.Advance().Remove(secondPlayer.Id).Current == guestTurn.Id, "Current participant removed");
Verify(order.Advance().Advance().Advance() == order with { Round = 2 }, "Initiative round wraps");
Verify(order.Remove(secondPlayer.Id).Remove(firstPlayer.Id).Remove(guestTurn.Id).Round == 0, "Empty initiative resets");
var oldPlay = System.Text.Json.JsonSerializer.Deserialize("{}", SavedCharacterJsonContext.Default.PlayState)!;
Verify(oldPlay.PendingHealing.Length + oldPlay.HealingReceipts.Length + oldPlay.Checks.Length + oldPlay.Frequent.Length + oldPlay.HandledOffers.Length == 0, "Legacy play defaults");
// A summon can share its owner's reminders or take an independent place in the order.
var familiarEffect = SpellStatusRules.FromSpell("Find Familiar", new("Find Familiar", "", ["Duration: Instantaneous"]), false);
var beastEffect = SpellStatusRules.FromSpell("Summon Beast", new("Summon Beast", "", ["Duration: Concentration, up to 1 hour"]), false);
Verify(familiarEffect is { Rounds: 0 } && beastEffect is { Concentration: true, Rounds: 600 }, "Summon durations");
var summoner = state with { Effects = [familiarEffect!, beastEffect!, new("Conjure Barrage", 1),
    new("Wildfire Spirit", 5) { ControlledByOther = true }], Classes = [new("Artificer", 3, "Battle Smith")] };
var allies = CompanionTurns.For(summoner).ToArray();
Verify(allies.Length == 3 && allies.Any(c => c.Name == "Steel Defender"), "Only controlled companions get turns");
var summonOwner = new SavedCharacter(1, firstPlayer.Id, DateTimeOffset.UtcNow, empty, "", "", summoner);
var dmDefender = summonOwner with { Play = state with
{
    TemporaryHp = 3, ExtraResistances = ["Fire"],
    Effects = [new("Bless", 10, true, true), new(HitPointEffects.Feast, 100, AffectsSelf: true)]
} };
var breath = new AreaSave(Guid.NewGuid(), "Breath", Ability.Dexterity, 16, "Fire", 19, true, false);
SavedCharacter ResolveBreath(AreaSave request, int total) =>
    request.Resolve(dmDefender with { PendingSave = request }, total);
var savedBreath = ResolveBreath(breath, 16);
Verify(savedBreath.RecentActivity![0].AreaResult && savedBreath.PendingSave == null && savedBreath.Play!.HitPoints == 9 && savedBreath.Play.TemporaryHp == 0,
    "Meet DC, halve before fire resistance and temporary HP");
Verify(ResolveBreath(breath, 15).Play!.HitPoints == 4, "Failure takes full damage before resistance");
Verify(ResolveBreath(breath with { HalfOnSave = false }, 16).Play!.TemporaryHp == 3, "Save negates damage");
Verify(ResolveBreath(breath with { Evasion = true }, 15).Play!.HitPoints == 9, "Evasion on failed save");
try { breath.Resolve(savedBreath, 10); Verify(false, "Reject duplicate saves"); }
catch (InvalidOperationException) { }
var mixedHit = DmEffects.Damage(dmDefender, [new("Fire", 9), new("Poison", 7), new("Piercing", 2)], false);
Verify(mixedHit.Damage == 6 && mixedHit.Next.TemporaryHp == 0 && mixedHit.Next.HitPoints == 7 &&
    mixedHit.Next.Checks.Length == 1 && mixedHit.Next.Checks[0].Bless, "DM mixed damage, immunity, resistance, temporary HP and one concentration save");
Verify(DmEffects.Damage(dmDefender, [new("Poison", 15)], false).Next.Checks.Length == 0, "No concentration check on immune hit");
var queuedDefender = dmDefender with { Play = mixedHit.Next };
var stunnedRecord = DmEffects.Record(queuedDefender, DmEffects.Condition(queuedDefender, "Stunned", 1, false), "Test");
Verify(stunnedRecord.Play!.Checks.Length == 0 && !stunnedRecord.Play.Effects.Any(e => e.Concentration),
    "DM stun clears checks for spells that ended");
var protectedState = state with { Effects = [new("Protective Bond transfer", 1, AffectsSelf: true)] };
Verify(HitRules.Apply(protectedState, 0, out var blockedHp) == protectedState && blockedHp == 0,
    "A negated hit does not consume protective effects");
var dmStun = DmEffects.Condition(dmDefender, "Stunned", 2, false);
Verify(new Conditions(dmStun.Next).NoActions && !dmStun.Next.Effects.Any(e => e.Concentration), "DM stun ends concentration");
Verify(!new Conditions(DmEffects.Condition(dmDefender with { Play = dmStun.Next }, "Stunned", 0, true).Next).NoActions, "DM ends stun");
try { DmEffects.Condition(dmDefender, "Frightened", 0, false); Verify(false, "Feast blocks fear"); }
catch (InvalidOperationException ex) { Verify(ex.Message.Contains("Immune"), "DM respects condition immunity"); }
var dmWounded = dmDefender with { Play = state with { HitPoints = 1 } };
Verify(DmEffects.Heal(dmWounded, 999).Next.HitPoints == PlayRules.MaxHp(EquipmentItems.EffectiveSheet(dmWounded), dmWounded.Play!), "DM healing cap");
var rolledDamage = new List<RolledPart>();
SheetRoll.CreatureDice("1d6 + 2 piercing + 1d4 fire").Resolve("Normal", false, _ => 3, rolledDamage);
Verify(rolledDamage.SequenceEqual(new RolledPart[] { new("piercing", 5), new("fire", 3) }), "Enemy attack carries typed roll components");
var appraised = EncounterRewards.Transfer(GroupInventoryState.Empty with
{
    PendingLoot = [new("Moon ruby", 3) { RewardUnitValue = 25.5m }, new("Shield +2", 1)]
});
var (holder, remainder) = InventoryTransfer.Move(summonOwner, appraised, "Moon ruby", 2, false);
var holderJson = System.Text.Json.JsonSerializer.Serialize(holder, SavedCharacterJsonContext.Default.SavedCharacter);
var reloadedHolder = System.Text.Json.JsonSerializer.Deserialize(holderJson, SavedCharacterJsonContext.Default.SavedCharacter)!;
Verify(reloadedHolder.Sheet.Equipment.Appraisals?["Moon ruby"] == new ItemAppraisal(25.5m, true)
    && remainder.Items[0].RewardUnitValue == 25.5m, "DM appraisal survives split and character reload");
Verify(EncounterRewards.UnitValue("Moon ruby", false, reloadedHolder.Sheet.Equipment.Appraisals?["Moon ruby"]) == 25.5m &&
    EncounterRewards.UnitValue("Shield +2", false, null) == 7000m &&
    EncounterRewards.UnitValue("Shield +2", false, new(0m, true)) == 0m &&
    EncounterRewards.UnitValue("Custom moon key", false, null) == null, "Sale defaults to unit appraisal, then catalog");
var negotiatedSale = GearRules.RemoveOne(reloadedHolder, "Moon ruby", 12.34m)!;
Verify(negotiatedSale.Sheet.Equipment.Wallet.TotalGold == reloadedHolder.Sheet.Equipment.Wallet.TotalGold + 12.34m &&
    negotiatedSale.Sheet.Equipment.Items.Count(i => i == "Moon ruby") == 1 &&
    negotiatedSale.Sheet.Equipment.Appraisals?["Moon ruby"].UnitValue == 25.5m, "Sale price leaves remaining item appraisal intact");
var (returned, reunited) = InventoryTransfer.Move(reloadedHolder, remainder, "Moon ruby", 2, true);
Verify(returned.Sheet.Equipment.Appraisals?.ContainsKey("Moon ruby") != true &&
    reunited.Items.Any(i => i.Name == "Moon ruby" && i.Quantity == 3 && i.RewardUnitValue == 25.5m),
    "DM appraisal follows final copy back to group");
var saleGroup = reunited with { Coins = new(1, 2, 3, 4) };
var rubyStack = saleGroup.Items.Single(i => i.Name == "Moon ruby");
var partialSale = InventoryTransfer.Sell(saleGroup, rubyStack, 2, 12.34m);
var lastRuby = partialSale.Items.Single(i => i.Name == rubyStack.Name);
Verify(partialSale.Coins == new CoinPurse(9, 8, 27, 4) && lastRuby.Quantity == 1 &&
    lastRuby.RewardUnitValue == 25.5m && rubyStack.Quantity == 3, "Negotiated group sale credits party and retains appraisal");
var finalSale = InventoryTransfer.Sell(partialSale, lastRuby, 1, lastRuby.RewardUnitValue!.Value);
Verify(finalSale.Items.All(i => i.Name != rubyStack.Name) && finalSale.Items.Length == saleGroup.Items.Length - 1 &&
    finalSale.Coins.TotalGold == saleGroup.Coins.TotalGold + 50.18m, "Final group sale removes only sold stack");
var (shieldHolder, _) = InventoryTransfer.Move(returned, reunited, "Shield +2", 1, false);
Verify(shieldHolder.Sheet.Equipment.Appraisals?["Shield +2"] == new ItemAppraisal(7000m, false),
    "Default value follows item to personal inventory");
try
{
    EncounterRewards.Transfer(reunited with { PendingLoot = [new("Moon ruby", 1) { RewardUnitValue = 1 }] });
    Verify(false, "Reject conflicting appraisals");
}
catch (InvalidOperationException) { Verify(reunited.Items.Any(i => i.RewardUnitValue == 25.5m), "Preserve existing appraisal"); }
var lobbyOrder = new InitiativeOrder([firstPlayer]) { LobbyId = Guid.NewGuid() };
Guid[] lobbyMembers = [firstPlayer.Id, secondPlayer.Id];
Verify(!lobbyOrder.CanBegin(lobbyMembers), "All party members must respond");
var withSkip = lobbyOrder.SetSkipped(secondPlayer.Id, true);
Verify(withSkip.CanBegin(lobbyMembers) && !withSkip.SetSkipped(secondPlayer.Id, false).CanBegin(lobbyMembers),
    "Skip and undo before party combat");
Verify(!withSkip.Advance().CanBegin(lobbyMembers) && withSkip.Advance().Current == firstPlayer.Id,
    "Only one shared start and skipped participants excluded");
Verify(!lobbyOrder.Remove(firstPlayer.Id).SetSkipped(firstPlayer.Id, true).SetSkipped(secondPlayer.Id, true).CanBegin(lobbyMembers),
    "At least one roll required");
var inFight = state with { InCombat = true };
var playerTurn = lobbyOrder.Advance();
var alreadyStarted = inFight with { SharedTurn = playerTurn.TurnKey };
Verify(playerTurn.ShouldStart(firstPlayer.Id, inFight) && !playerTurn.ShouldStart(secondPlayer.Id, inFight),
    "Only current participant starts");
Verify(!playerTurn.ShouldStart(firstPlayer.Id, alreadyStarted) &&
    playerTurn.Advance().ShouldStart(firstPlayer.Id, alreadyStarted), "Turn refresh once per round");
Verify(!playerTurn.ShouldStart(firstPlayer.Id, state), "Initiative cannot reopen ended combat");
var paperOrder = new InitiativeOrder([firstPlayer with { Paper = true }, secondPlayer]).Advance();
Verify(paperOrder.TableTurn?.Id == firstPlayer.Id && paperOrder.Advance().TableTurn == null &&
    paperOrder.Advance().Advance().TurnKey != paperOrder.TurnKey, "Paper handoff is scoped to one turn");
Verify((firstPlayer with { RollDetail = "Paper total · confirmed by another player" }).IsPaper &&
    !guestTurn.IsPaper, "Recognize earlier paper rolls without marking NPCs");
var enemyOrder = new InitiativeOrder([guestTurn, firstPlayer]).Advance();
Verify(enemyOrder.TableTurn == guestTurn && enemyOrder.Advance().TableTurn == null &&
    !(guestTurn with { OwnerId = firstPlayer.Id }).IsNpc, "NPCs share turn controls, companions retain their own");
var reinforcement = guestTurn with { Id = Guid.NewGuid(), Score = int.MinValue };
var midRound = playerTurn.Put(reinforcement);
Verify(midRound.TurnKey == playerTurn.TurnKey && midRound.Remove(reinforcement.Id).TurnKey == playerTurn.TurnKey,
    "Adding or defeating another NPC preserves the current turn");
var lastEnemy = midRound with { Current = reinforcement.Id };
Verify(lastEnemy.Remove(reinforcement.Id).Round == midRound.Round + 1 &&
    lastEnemy.Remove(reinforcement.Id).Current == midRound.Entries[0].Id, "Last NPC defeat wraps once");
Verify(DndCharacterSheet.Pages.Play.PlayControls.PartyTargetLimit(new("Aid", 0), 6) == 3 &&
    DndCharacterSheet.Pages.Play.PlayControls.PartyTargetLimit(new("Bless", 0), 3) == 5 &&
    DndCharacterSheet.Pages.Play.PlayControls.PartyTargetLimit(new("Vigilant Blessing", 0), 0) == 1,
    "Aid scales HP, Bless scales recipients, and Vigilant Blessing is single-target");
foreach (var race in new[] { "Dragonborn", "Gnome", "Elf (Drow)", "Tiefling", "Human" })
{
    var parts = CharacterNameSuggestions.SuggestParts(race, "", false, []);
    foreach (var part in parts)
    {
        var locked = part with { Locked = true };
        var reroll = CharacterNameSuggestions.SuggestParts(race, "", false, [locked]);
        Verify(reroll.Contains(locked), $"Keep {race} {part.Label} when rolling names");
    }
}
var healingCast = new PartyHealing(Guid.NewGuid(), firstPlayer.Id, "Healing Word", 7);
var temporaryGrant = healingCast with { Temporary = true, Spell = "Twilight Sanctuary" };
var grantedHp = Controls.ReceiveHealing(state with { TemporaryHp = 3 }, temporaryGrant, 30, out _);
Verify(grantedHp.HitPoints == state.HitPoints && grantedHp.TemporaryHp == 7 &&
    Controls.ReceiveHealing(grantedHp, temporaryGrant with { Id = Guid.NewGuid(), Amount = 4 }, 30, out _).TemporaryHp == 7,
    "Temporary HP keeps the higher amount without healing");
Verify(Controls.ReceiveHealing(grantedHp with { TemporaryHp = 1 }, temporaryGrant, 30, out _).TemporaryHp == 1,
    "Repeated sync cannot replenish spent temporary HP");
Verify(playerTurn.Advance(true).FinishedPlayer == playerTurn.Current && playerTurn.Advance().FinishedPlayer == null,
    "Only completed turns trigger Sanctuary");
var afflicted = state with { TemporaryHp = 8, Effects = [
    new("Charmed", 0, AffectsSelf: true), new(Conditions.HiddenFear, 3, AffectsSelf: true),
    new("Fear", 4, AffectsSelf: false), new("Bless", 5, AffectsSelf: true)] };
var relief = new PartyHealing(Guid.NewGuid(), firstPlayer.Id, TwilightDomainRules.Sanctuary, 0, EndEffect: Conditions.HiddenFear);
var relieved = Controls.ReceiveHealing(afflicted, relief, 30, out _);
Verify(relieved.TemporaryHp == 8 && relieved.HitPoints == state.HitPoints &&
    relieved.Effects.Select(e => e.Name).SequenceEqual(["Charmed", "Fear", "Bless"]), "Sanctuary removes one fear source only");
Verify(Controls.ReceiveHealing(afflicted, relief with { EndEffect = "Charmed" }, 30, out _).Effects.Length == 3 &&
    Controls.ReceiveHealing(afflicted, relief with { EndEffect = "Bless" }, 30, out _).Effects.Length == 4 &&
    Controls.ReceiveHealing(afflicted, relief with { EndEffect = "Fear" }, 30, out _).Effects.Length == 4,
    "Only charm and fear effects on the recipient are eligible");
var healedOnce = Controls.ReceiveHealing(state, healingCast, 30, out _);
Verify(healedOnce.HitPoints == 17 && Controls.ReceiveHealing(healedOnce, healingCast, 30, out _).HitPoints == 17,
    "Party healing is delivered once per cast");
Verify(Controls.ReceiveHealing(state, healingCast, 12, out _).HitPoints == 12, "Healing caps at maximum HP");
Verify(Controls.HealingDice("Healing Word", 3, 4) is { Dice: 3, Sides: 4, Maximum: 16 } &&
    Controls.HealingDice("Cure Wounds", 2, 4) is { Dice: 2, Sides: 8, Maximum: 20 } &&
    Controls.HealingDice("Mass Cure Wounds", 5, 4) is { Dice: 3, Targets: 6 }, "Healing dice scale with slots");
var blessedInitiative = new InitiativeRoll(3, true, false, false);
Verify(blessedInitiative.TwoDice && blessedInitiative.Resolve(summonOwner, 2, 17, true).Score == 20 &&
    blessedInitiative.Resolve(summonOwner, 17, 2, false).Score == 20, "Vigilant Blessing keeps higher d20");
var slowedRoll = new InitiativeRoll(-1, false, false, true);
Verify(slowedRoll.Resolve(summonOwner, 10, 2, false).Score == 1, "Initiative disadvantage keeps lower d20");
var cancelledRoll = blessedInitiative with { Disadvantage = true };
Verify(!cancelledRoll.TwoDice && cancelledRoll.Resolve(summonOwner, 4, null, true).Score == 7, "Initiative modifiers cancel");
foreach (var invalid in new int?[] { null, 0, 21 })
{
    try { blessedInitiative.Resolve(summonOwner, 5, invalid, true); Verify(false, "Invalid physical die accepted"); }
    catch (ArgumentOutOfRangeException) { }
}
var independent = new Participant(Guid.NewGuid(), "Familiar", 20, true, summonOwner.Id, allies.First().Key);
var linkedOrder = new InitiativeOrder([]).Put(firstPlayer).Put(independent).Advance();
Verify(CompanionTurns.AvailableOrder(linkedOrder, [summonOwner]).Current == independent.Id, "Independent companion turn");
Verify(CompanionTurns.AvailableOrder(linkedOrder, [summonOwner with { Play = state }]).Current == firstPlayer.Id, "Expired companion leaves initiative");
var trackedWolf = new CompanionCreature(Guid.NewGuid(), allies[0].Key, "Wolf", "Wolf", 11, 11);
Verify(trackedWolf.Adjust(-99).Hp == 0 && trackedWolf.Adjust(-2).Adjust(int.MaxValue).Hp == 11, "Companion HP limits");
var woundedGroup = summoner with { Creatures = [trackedWolf.Adjust(-11)] };
Verify(!CompanionCreature.CanAct(woundedGroup, trackedWolf.TurnKey) &&
    CompanionCreature.CanAct(woundedGroup with { Creatures = [trackedWolf.Adjust(-11), trackedWolf] }, trackedWolf.TurnKey), "Group acts while one creature remains");
var spiritForms = CompanionPresets.For(allies.Single(c => c.Name == "Summon Beast"),
    summoner with { Effects = [beastEffect! with { CastSlot = 4 }] }, empty).ToArray();
Verify(spiritForms.Length == 3 && spiritForms.All(c => c.ArmorClass == 15) &&
    spiritForms.Single(c => c.HasFlight).HitPoints == 30 && spiritForms.Single(c => c.HasSwim).HitPoints == 40, "Bestial Spirit scales");
Verify(EncounterRewards.ListedValue("Shield +2", false) == 7000 &&
    EncounterRewards.ListedValue("Shield +2 (Medium shield)", true) == 7000 &&
    EncounterRewards.ListedValue("Diamond (300 gp value)", false) == 300 &&
    EncounterRewards.ListedValue("Spell Scroll: Fireball", false) == 175 &&
    EncounterRewards.ListedValue("Custom moon key", false) == null, "Encounter loot prices");
var stagedLoot = GroupInventoryState.Empty with
{
    Initiative = new InitiativeOrder([]) { LobbyId = Guid.NewGuid() },
    Items = [new("Torch", 2)],
    PendingLoot = [new("torch", 3), new("Moon key", 1, new(ItemKind.Gear), "Hidden door") { RewardUnitValue = 15.5m }],
    PendingCoins = new(1, 2, 3, 4),
    Coins = new(9, 8, 12, 6)
};
var lootSnapshot = System.Text.Json.JsonSerializer.Serialize(stagedLoot, GroupInventoryJsonContext.Default.GroupInventoryState);
var lootAfterReload = System.Text.Json.JsonSerializer.Deserialize(lootSnapshot, GroupInventoryJsonContext.Default.GroupInventoryState)!;
var deliveredLoot = EncounterRewards.Transfer(lootAfterReload);
Verify(lootAfterReload.Items.Length == 1 && deliveredLoot.Items.Length == 2 &&
    deliveredLoot.Items[0].Quantity == 5 && deliveredLoot.Items[1].Notes == "Hidden door" &&
    lootAfterReload.PendingLoot![1].RewardUnitValue == 15.5m && deliveredLoot.Items[1].RewardUnitValue == 15.5m &&
    deliveredLoot.Items[1].Definition != null && deliveredLoot.PendingLoot == null &&
    deliveredLoot.Coins == new CoinPurse(10, 10, 15, 10) && deliveredLoot.PendingCoins == null && deliveredLoot.Initiative == lootAfterReload.Initiative &&
    EncounterRewards.Transfer(deliveredLoot).Items[0].Quantity == 5, "Transfer staged loot once after reload");
try
{
    EncounterRewards.Transfer(stagedLoot with { PendingLoot = [new("Bow", 1), new("Torch", 1, new(ItemKind.Weapon))] });
    Verify(false, "Prevent merging different loot definitions");
}
catch (InvalidOperationException) { Verify(stagedLoot.Items.Length == 1, "No partial loot transfer"); }
var onlyCoins = EncounterRewards.Transfer(GroupInventoryState.Empty with { PendingCoins = new(7, 8, 9, 10) });
Verify(onlyCoins.Items.Length == 0 && EncounterRewards.Transfer(onlyCoins).Coins == new CoinPurse(7, 8, 9, 10),
    "Coin-only rewards transfer once");
try
{
    EncounterRewards.Transfer(stagedLoot with { PendingCoins = new(Copper: long.MaxValue) });
    Verify(false, "Reject overflow in encounter coins");
}
catch (OverflowException) { Verify(stagedLoot.Items.Length == 1 && stagedLoot.Coins.Copper == 9, "No partial coin transfer"); }
var dragonBlock = CreatureFormCatalog.Find("Adult Gold Dragon")!;
Verify(dragonBlock.SaveBonus(1) == 8 && dragonBlock.SaveBonus(0) == 8, "Enemy listed and default saves");
var enemyPair = Enumerable.Range(1, 2).Select(n =>
{
    var id = Guid.NewGuid();
    return new Participant(id, $"Dragon {n}", 12, Guest: true)
    {
        Enemy = new(id, "npc", dragonBlock.Name, dragonBlock.Name, 256, 256)
    };
}).ToArray();
enemyPair[0] = enemyPair[0] with { Enemy = enemyPair[0].Enemy!.Adjust(-23), EnemyConditions = ["Prone"] };
var dmGroup = GroupInventoryState.Empty with { Initiative = new(enemyPair) };
var dmJson = System.Text.Json.JsonSerializer.Serialize(dmGroup, GroupInventoryJsonContext.Default.GroupInventoryState);
var restoredEnemies = System.Text.Json.JsonSerializer.Deserialize(dmJson, GroupInventoryJsonContext.Default.GroupInventoryState)!.Initiative!.Entries;
Verify(restoredEnemies[0].Enemy?.Hp == 233 && restoredEnemies[0].EnemyConditions is ["Prone"] &&
    restoredEnemies[1].Enemy?.Hp == 256 && restoredEnemies[1].EnemyConditions == null, "Independent enemy states after reload");
Verify(CreatureFormCatalog.All.All(c => c.ChallengeRating >= 0 && c.Scores.Length == 6 && c.HitPoints > 0), "Creature stat blocks");
foreach (var (summon, minimumLevel, forms) in new (string, int, int)[]
{
    ("Summon Aberration", 4, 3), ("Summon Beast", 2, 3), ("Summon Celestial", 5, 2),
    ("Summon Construct", 4, 3), ("Summon Elemental", 4, 4), ("Summon Fey", 3, 3),
    ("Summon Fiend", 6, 3), ("Summon Shadowspawn", 3, 3), ("Summon Undead", 3, 3)
})
{
    for (int slotLevel = minimumLevel; slotLevel <= 9; slotLevel++)
    {
        var cast = new ActiveEffect(summon, 600, true, CastSlot: slotLevel) { SourceAttack = 11, SourceDc = 19 };
        var activeSummon = state with { Effects = [cast] };
        var choices = CompanionPresets.For(CompanionTurns.For(activeSummon).Single(), activeSummon, empty).ToArray();
        Verify(choices.Select(c => c.Name).Distinct().Count() == forms &&
            choices.All(c => c.HitPoints > 0 && c.ArmorClass >= 11 + slotLevel && c.Scores.Length == 6 &&
                c.Attacks.Single().Bonus == 11 && c.Notes.Contains($"Multiattack: {slotLevel / 2} ")), $"{summon} slot {slotLevel}");
        foreach (var form in choices)
        {
            var actions = CompanionActions.List(form, false).ToArray();
            Verify(actions.Where(a => a.Attack != null && a.Timing != "Reaction").Sum(a => a.Limit) == slotLevel / 2,
                $"{form.Name} slot {slotLevel} attacks");
            Verify(actions.All(a => a.Dice == null || SheetRoll.CreatureDice(a.Dice).Terms.Count > 0),
                $"{form.Name} slot {slotLevel} dice");
        }
        if (summon == "Summon Celestial")
        {
            var avenger = choices.Single(c => c.Name.Contains("Avenger"));
            var defender = choices.Single(c => c.Name.Contains("Defender"));
            Verify(defender.HitPoints == 40 + 10 * (slotLevel - 5) && defender.ArmorClass == 13 + slotLevel &&
                avenger.ArmorClass == 11 + slotLevel && avenger.Attacks.Single().Damage == $"2d6 + {slotLevel+2} radiant" &&
                defender.Attacks.Single().Damage == $"1d10 + {slotLevel+3} radiant", $"Celestial variants {slotLevel}");
        }
    }
}
foreach (var preset in CreatureFormCatalog.All)
{
    var moves = CompanionActions.List(preset, false).ToArray();
    Verify(moves.All(m => m.Dice == null || SheetRoll.CreatureDice(m.Dice).Terms.Count > 0), $"{preset.Name} rollable dice");
    Verify(!CompanionActions.List(preset, true).Any(m => m.Attack != null), $"{preset.Name} familiar attack restriction");
}
var mixedDamage = SheetRoll.CreatureDice("1d6 + 6 piercing + 1d6 force");
Verify(mixedDamage.Resolve("Normal", true, _ => 3).Total == 18, "Critical doubles dice but not bonuses");
var scorpionMoves = CompanionActions.List(CreatureFormCatalog.Find("Giant Scorpion")!, false).ToArray();
var clawMove = scorpionMoves.Single(m => m.Name == "Claw");
var afterClaws = clawMove.Spend(clawMove.Spend(trackedWolf));
Verify(clawMove.Remaining(afterClaws) == 0 && scorpionMoves.Single(m => m.Name == "Sting").Remaining(afterClaws) == 1
    && scorpionMoves.Single(m => m.Name == "Dodge").Remaining(afterClaws) == 0, "Mixed Multiattack limits");
var apeMoves = CompanionActions.List(CreatureFormCatalog.Find("Ape")!, false).ToArray();
var rockMove = apeMoves.Single(m => m.Name == "Rock");
Verify(apeMoves.Single(m => m.Name == "Fist").Remaining(rockMove.Spend(trackedWolf)) == 0, "Rock replaces Multiattack");
var webMove = CompanionActions.List(CreatureFormCatalog.Find("Giant Spider")!, false).Single(m => m.Name == "Web");
var spentWeb = webMove.Spend(trackedWolf).NewTurn();
var failedRecharge = webMove.RechargeRoll(spentWeb, 4);
Verify(webMove.Remaining(webMove.RechargeRoll(failedRecharge, 6)) == 0 &&
    webMove.Remaining(webMove.RechargeRoll(failedRecharge.NewTurn(), 5)) == 1, "Web recharge once per turn");
var pantherMoves = CompanionActions.List(CreatureFormCatalog.Find("Panther")!, false).ToArray();
var pounce = pantherMoves.Single(m => m.Timing == "Bonus");
var clawed = pantherMoves.Single(m => m.Name == "Claw").Spend(trackedWolf.ForTurn("test:1"));
Verify(pounce.Remaining(trackedWolf) == 0 && pounce.Remaining(clawed) == 1, "Pounce follows Claw");
Verify(clawed.ForTurn("test:1").Moves?.Length == 1 && clawed.ForTurn("test:2").Moves == null, "Independent companion turn reset");
// Off-hand damage omits only a positive ability bonus unless the character has the style.
var pairedGear = new GearState("Scimitar", "Dagger", false, [], [], [], []);
var pairedSheet = empty with { Equipment = new(["Scimitar", "Dagger"], 0, null) };
var pairedCharacter = new SavedCharacter(1, Guid.Empty, DateTimeOffset.MinValue, pairedSheet, "", "", state, pairedGear);
Verify(CharacterStats.CanPair(pairedCharacter, "Scimitar", "Dagger"), "Light weapon pair");
Verify(!CharacterStats.CanPair(pairedCharacter, "Rapier", "Dagger"), "PHB requires light weapons");
Verify(CharacterStats.CanPair(pairedCharacter with { Sheet = pairedSheet with { Feats = ["Dual Wielder"] } }, "Rapier", "Dagger"), "Dual Wielder");
var advancedPair = pairedCharacter with { Sheet = pairedSheet with { Advanced = true } };
Verify(CharacterStats.CanPair(advancedPair, "Longsword", "Dagger") && !CharacterStats.CanPair(advancedPair, "Dagger", "Longsword"), "A5E off-hand property");
var enchantedDagger = new CharacterStats.Attack("Dagger", 7, [new("1d4", "piercing", 4), new("1d6", "fire")], true) { AttackAbility = Ability.Dexterity };
Verify(CharacterStats.OffHandDamage(pairedSheet, enchantedDagger).Damage == "1d4+2 piercing + 1d6 fire", "Off-hand enhancement and extra damage");
Verify(CharacterStats.OffHandDamage(pairedSheet with { Features = [new("Fighting Style", "Two-Weapon Fighting")] }, enchantedDagger) == enchantedDagger, "Two-Weapon Fighting damage");
Verify(CharacterStats.OffHandDamage(pairedSheet with { Scores = [8,8,8,8,8,8] }, enchantedDagger) == enchantedDagger, "Negative modifiers remain");

// Active spell actions use the original cast rank and the correct action economy.
foreach (var advancedRules in new[] { false, true })
{
    var weaponEffect = new ActiveEffect("Spiritual Weapon", 9, AdvancedVersion: advancedRules, CastSlot: 4);
    EffectAction[] Options(ActiveEffect active) => EffectActions.For(active, advancedRules, 9, 17, 4, 0).ToArray();
    Verify(Options(weaponEffect) is [{ Timing: "Bonus action", Attack: true, Ends: false, Spend: 0 } repeatAttack]
        && repeatAttack.Detail.Contains("2d8+4") && repeatAttack.Detail.Contains("+9"), "Spiritual Weapon repeated attack");
    Verify(Options(weaponEffect with { ControlledByOther = true }).Length == 0, "Another caster controls the effect");
    Verify(Options(weaponEffect with { CastThisTurn = true }).Length == 0, "No immediate repeat attack");
    Verify(Options(new("Call Lightning", 99, true, CastSlot: 5)) is [{ Timing: "Action" } bolt] &&
        bolt.Detail.Contains("5d10"), "Upcast Call Lightning");
    Verify(Options(new("Heat Metal", 9, true)) is [{ Timing: "Bonus action" }], "Repeat Heat Metal");
    Verify(Options(new("Crown of Stars", 599, CastSlot: 8)) is [{ Capacity: 9, Spend: 1 }], "Star count");
    Verify(Options(new("Primordial Ward", 9, true)) is [{ Timing: "Reaction", Ends: true }], "Ward reaction");
    Verify(Options(new("Bless", 9, true)).Length == 0, "Passive effects have no action");
}

// Reminders fire on transitions, never on a passive reload or an unrelated save.
var noticeTime = DateTimeOffset.UtcNow;
var firstTurn = state with { InCombat = true, Round = 1, TurnActive = true };
CustomReminder Prompt(ReminderTrigger when, bool repeat = true, int number = 0, string filter = "") =>
    new(Guid.NewGuid(), "Test", when, repeat, number, filter);
bool Fires(CustomReminder rule, PlayState from, PlayState to, ReminderTrigger? action = null, string detail = "") =>
    ReminderRules.Evaluate([rule], from, to, noticeTime, action, detail)![0].Pending.HasValue;
var single = ReminderRules.Evaluate([Prompt(ReminderTrigger.CombatStart, false)], state, firstTurn, noticeTime)![0];
Verify(!single.Enabled && single.Pending == noticeTime && !Fires(single with { Pending = null }, state, firstTurn), "Single reminder");
Verify(Fires(Prompt(ReminderTrigger.TurnStart), state, firstTurn) && !Fires(Prompt(ReminderTrigger.TurnStart), firstTurn, firstTurn), "Turn start");
Verify(Fires(Prompt(ReminderTrigger.TurnEnd), firstTurn, firstTurn with { TurnActive = false }) &&
    !Fires(Prompt(ReminderTrigger.TurnEnd), firstTurn, state), "Turn end distinct from combat end");
Verify(Fires(Prompt(ReminderTrigger.Round, number: 2), firstTurn, firstTurn with { Round = 2 }), "Numbered round");
var lowRule = Prompt(ReminderTrigger.LowHp, number: 5);
Verify(Fires(lowRule, state, state with { HitPoints = 5 }) &&
    !Fires(lowRule, state with { HitPoints = 5 }, state with { HitPoints = 4 }), "HP threshold crossing");
Verify(Fires(Prompt(ReminderTrigger.EffectEnded, filter: "bles"), With("Bless"), state) &&
    !Fires(Prompt(ReminderTrigger.EffectEnded, filter: "Haste"), With("Bless"), state), "Named effect filter");
Verify(Fires(Prompt(ReminderTrigger.Spell, filter: "fireball"), state, state, ReminderTrigger.Spell, "Fireball") &&
    !Fires(Prompt(ReminderTrigger.ShortRest), state, state, ReminderTrigger.LongRest), "Distinct action triggers");

// Fixed dice isolate rule changes from randomness in the sheet dialog.
var blessedRoll = SheetRoll.Check(5, Conditions.Roll(true, false), effects: With("Bless"));
var testFaces = new Queue<int>([3, 17, 2]);
Verify(blessedRoll.Resolve(blessedRoll.Mode, false, _ => testFaces.Dequeue()).Total == 24, "Advantage and Bless");
Verify(SheetRoll.Check(-1, effects: With("Bane")).Resolve("Normal", false, sides => sides).Total == 15, "Bane penalty");
Verify(SheetRoll.Check(4, expertise: 6).Resolve("Normal", false, sides => sides).Total == 30, "Expertise die");
var testDamage = SheetRoll.Weapon(new("Test", 7, [new("1d8", "slashing", 4), new("2d6", "fire")], true));
Verify(testDamage.Resolve("Normal", true, sides => sides).Total == 44, "Critical doubles damage dice only");
PlayState With(params string[] names) => state with { Effects = names.Select(name => new ActiveEffect(name, 0, AffectsSelf: true)).ToArray() };
void Verify(bool ok, string label)
{
    if (!ok) failures.Add(label);
}
foreach (var lower in new[] { CoinDenomination.CP, CoinDenomination.SP, CoinDenomination.GP })
{
    var higher = lower + 1;
    var start = new CoinPurse().Adjust(lower, 10);
    var converted = start.Exchange(lower, higher);
    Verify(converted == new CoinPurse().Adjust(higher, 1) && converted.TotalGold == start.TotalGold &&
        converted.Exchange(higher, lower) == start, $"Exchange {lower} and {higher}");
    Verify(start.Adjust(lower, -1).Exchange(lower, higher) is null &&
        start.Exchange(higher, lower) is null, $"Insufficient {lower} or {higher}");
}
Verify(new CoinPurse(Gold: 1.25m).Exchange(CoinDenomination.GP, CoinDenomination.SP) ==
    new CoinPurse(Silver: 10, Gold: .25m), "Preserve legacy fractional gold");
Verify(new CoinPurse(Silver: long.MaxValue, Gold: 1).Exchange(CoinDenomination.GP, CoinDenomination.SP)
    is null, "Prevent exchange overflow");
var bulkWallet = new CoinPurse(Gold: 507);
Verify(bulkWallet.ExchangeMaximum(CoinDenomination.GP, CoinDenomination.PP) == 500 &&
    bulkWallet.Exchange(CoinDenomination.GP, CoinDenomination.PP, 500) == new CoinPurse(Gold: 7, Platinum: 50),
    "Bulk exchange retains leftover coins");
Verify(new CoinPurse(Platinum: 50).Exchange(CoinDenomination.PP, CoinDenomination.GP, 50) == new CoinPurse(Gold: 500),
    "Bulk exchange breaks platinum");
foreach (var invalid in new long[] { -10, 0, 501, 510, long.MaxValue })
    Verify(bulkWallet.Exchange(CoinDenomination.GP, CoinDenomination.PP, invalid) is null, $"Reject invalid exchange {invalid}");
var prone = new Conditions(With("Prone"));
Verify(prone.Attack(Ability.Dexterity, false, false).Contains("Disadvantage") &&
    prone.Attack(Ability.Dexterity, false, true) == "" && prone.Attack(Ability.Strength, true, true).Contains("Disadvantage"), "prone rulesets");
var held = new Conditions(With("Hold Person"));
Verify(held.NoActions && held.NoReaction && held.AutoFail(Ability.Strength) &&
    held.AutoFail(Ability.Dexterity) && !held.AutoFail(Ability.Constitution), "paralysis");
Verify(!new Conditions(state with { Effects = [new("Hold Person", 10, true)] }).NoActions, "other target");
Verify(PlayRules.StatusSpeed(30, With("Haste", "Grappled")) == 0, "immobilized with haste");
Verify(PlayRules.StatusSpeed(30, With("Fatigue 3")) == 15 && PlayRules.StatusSpeed(30, With("Fatigue 6")) == 5, "fatigue");
Verify(new Conditions(With("Poisoned", "Invisible")).Attack(Ability.Strength, true, false).Contains("Straight"), "cancellation");
Verify(new Conditions(With("Restrained")).Save(Ability.Dexterity) && !new Conditions(With("Restrained")).Save(Ability.Strength), "restrained");
Verify(new Conditions(With("Rattled")).NoExpertise && new Conditions(With("Rattled")).NoReaction, "rattled");
var strife = new Conditions(With("Strife 4"));
Verify(strife.Check(Ability.Intelligence) && strife.Save(Ability.Charisma) && !strife.Save(Ability.Strength) &&
    strife.OneAction && !strife.NoReaction, "strife");
var fighter = empty with { ClassName = "Fighter", ClassLevel = 6, CharacterLevel = 6 };
Verify(PlayRules.MaxHp(fighter, With("Exhaustion 4")) == PlayRules.MaxHp(fighter, state) / 2, "exhaustion");
Verify(RestRules.HitDice(fighter, With("Fatigue 5") with { Classes = [new("Fighter", 6, "")] }).Single().Maximum == 3, "hit dice");
var math = new List<string>();
var testCharacter = new SavedCharacter(1, Guid.Empty, DateTimeOffset.MinValue, fighter, "", "", With("Haste", "Shield of Faith"));
foreach (var coin in Enum.GetValues<CoinDenomination>())
{
    var purse = new CoinPurse(5, 10, 20.25m, 3);
    var owner = testCharacter with { Sheet = fighter with { Equipment = fighter.Equipment.WithWallet(purse) } };
    var party = new GroupInventoryState([], new CoinPurse(1, 2, 3, 4), "Round trip");
    var deposit = InventoryTransfer.MoveCoins(owner, party, coin, 3, true);
    Verify(deposit.Character.Sheet.Equipment.Wallet == purse.Adjust(coin, -3) &&
        deposit.Group.Coins == party.Coins.Adjust(coin, 3), $"Deposit {coin}");
    var back = InventoryTransfer.MoveCoins(deposit.Character, deposit.Group, coin, 3, false);
    Verify(back.Character == owner && back.Group == party, $"Return {coin}");
    foreach (var invalid in new long[] { -1, 0, 100 })
    {
        try
        {
            InventoryTransfer.MoveCoins(owner, party, coin, invalid, false);
            Verify(false, $"Reject invalid withdrawal {invalid} {coin}");
        }
        catch (InvalidOperationException) { }
    }
}
Verify(CharacterStats.DisplayedArmorClass(fighter, new("Plate", "Heavy", 18), "Plate", "Shield", testCharacter, math) == 24 &&
    math.Contains("Shield +2") && math.Contains("Haste +2"), "armor math");
Verify(CharacterStats.DisplayedArmorClass(fighter with { Advanced = true }, null, "", "Medium shield") == 12, "A5E untrained shield");
var checks = 0;
foreach (var advanced in new[] { false, true })
{
    var core = new RuleIndex(advanced, []);
    Verify(core.Search("Graceful Fall", "Cleric choice").Any() == advanced, "A5E Sign of Faith");
    Verify(core.Search("Transmuted Spell", "Metamagic").Length == 0, "Metamagic book restriction");
    Verify(core.Search("Haunted One", "Background").Length == 0, "Curse of Strahd disabled");
    Verify(core.Search("Tower", "Stronghold").Length == 0, "Strongholds disabled");
    Verify(core.Search("Twilight Sanctuary", "Subclass feature").Length == 0, "Disabled Tasha's");
    Verify(core.Search("Prone", "Condition").First().Info.Title == "Prone", "Condition lookup");
    Verify(core.Search("Fireball", "Spell").First().Info.Source!.Contains(advanced ? "Advanced" : "Handbook"), "Base spell source");
    var all = new RuleIndex(advanced, ReferenceScope.Sourcebooks.Select(b => b.Id).ToHashSet());
    Verify(all.Search("Tower", "Stronghold").Any(), "Strongholds enabled");
    Verify(all.Search("Haunted One", "Background").Any() == !advanced, "Haunted One ruleset");
    Verify(all.Search("Twilight Sanctuary", "Subclass feature").Any(x => x.Info.Title == "Twilight Sanctuary"), "Enabled Tasha's");
    Verify(all.Search("Warforged", advanced ? "Heritage" : "Race").Length > 0, "Eberron origin");
}
// Load each bundled file with the same generated metadata as the portable app.
var json = CatalogContext.Default;
Verify(CatalogJson.Read("CharacterNames.json", json.CharacterNames).Count > 0, "Name pools");
Verify(CatalogJson.Read("ClassFeatureDetails.json", json.ClassFeatures).Count > 0, "Class descriptions");
Verify(CatalogJson.Read("CreatureForms.json", json.CreatureForms).Length > 0, "Creature forms");
Verify(CatalogJson.Read("FeatDetails.json", json.Feats).Length > 0, "Feats");
Verify(CatalogJson.Read("SpellDetails.json", json.Spells).Length > 0, "Spells");
Verify(CatalogJson.Read("StoreItems.json", json.StoreItems).Length > 0, "Store items");
foreach (var file in new[] { "AdvancedLevelFeatures.json", "LegacyLevelFeatures.json" })
{
    var levels = CatalogJson.Read(file, json.LevelFeatures);
    Verify(levels.Count > 0 && levels.Values.All(rows => rows.Length == 20), file);
}
var catalog = CatalogJson.Read("SubclassProgression.json", json.Subclasses).ToDictionary(x => x.Archetype);
Verify(catalog.Count > 0, "Subclass descriptions");

foreach (var advanced in new[] { false, true })
for (int mask = 0; mask < 8; mask++)
{
    bool Enabled(int index) => (mask & (1 << index)) != 0;
    var enabled = books.Where((_, index) => Enabled(index)).ToHashSet();
    var sources = titles.Where((_, index) => Enabled(index)).ToArray();
    foreach (var option in CharacterOptions.AvailableClasses(advanced, enabled))
    {
        var name = option.DisplayName(advanced);
        var first = option.RequiredLevel(advanced);
        var choices = CharacterOptions.Archetypes(option, advanced, 20, enabled).ToArray();
        if (choices.Length == 0) failures.Add($"No paths for {name} ({advanced}, {mask})");
        foreach (var path in choices)
        {
            paths.Add((advanced, name, path));
            for (int level = 1; level <= 20; level++)
            {
                checks++;
                var picked = level >= first ? path : "";
                var sheet = empty with { Advanced = advanced, ClassName = name, ClassLevel = level,
                    CharacterLevel = level, Archetype = picked, Books = sources };
                var play = state with { Classes = [new(name, level, picked)] };
                var key = $"{(advanced ? "A5E" : "2014")} {name}/{path} {level}";
                if (CharacterOptions.Archetypes(option, advanced, level, enabled).Contains(path) != (level >= first))
                    failures.Add($"{key} unlock");
                var grants = SubclassFeatureRules.For(sheet, play).ToArray();
                if (level >= first && grants.Length == 0) failures.Add($"{key} no grants");
                foreach (var grant in grants)
                {
                    if (grant.Feature.Level > level) failures.Add($"{key} early grant {grant.Feature.Name}");
                    if (string.IsNullOrWhiteSpace(grant.Info.Description) || grant.Info.Description.Contains("See the subclass rules"))
                        failures.Add($"{path} missing text for {grant.Feature.Name}");
                }
                if (catalog.TryGetValue(picked, out var entry))
                    foreach (var feature in entry.Features.Where(f => f.Level <= level))
                        if (!grants.Any(g => g.Feature.Name == feature.Name && g.Feature.Level == feature.Level))
                            failures.Add($"{key} missing {feature.Name} from {feature.Level}");
                foreach (var feature in LevelFeatureCatalog.For(advanced, name, level))
                    if (!SubclassProgression.IsPlaceholder(feature) &&
                        CharacterFeatureInfo.Automatic(sheet, feature).Description.Contains("comes from your class progression"))
                        missing.Add(feature);
                if (SpellcastingRules.For(advanced, name, picked, level)?.MaxSpellLevel > 9 ||
                    PlayRules.AttackCount(play, advanced) is < 1 or > 4) failures.Add($"{key} spell or attack range");
            }
        }
    }
}
var splits = 0;
foreach (var advanced in new[] { false, true })
{
    var entries = paths.Where(p => p.Item1 == advanced)
        .Select(p => (Name: p.Item2, Archetype: p.Item3, First: CharacterOptions.Classes
            .Single(c => c.DisplayName(advanced) == p.Item2).RequiredLevel(advanced))).ToArray();
    foreach (var a in entries)
    foreach (var b in entries.Where(b => string.CompareOrdinal(a.Name, b.Name) < 0))
    for (int i = a.First; i + b.First <= 20; i++)
    for (int j = b.First; i + j <= 20; j++)
    {
        splits++;
        var pair = new CharacterProgression(advanced, new(a.Name, i, a.Archetype), new(b.Name, j, b.Archetype));
        var pact = a.Name == "Warlock" ? i : b.Name == "Warlock" ? j : 0;
        if (pair.CharacterLevel != i + j || pair.PactMagicLevel != pact ||
            pair.CasterLevel < 0 || pair.CasterLevel > i + j - pact)
            failures.Add($"Invalid progression for {a} {i} + {b} {j}");
    }
}
Console.WriteLine($"{paths.Count} paths, {checks} level/book checks, {splits} two-class splits, {failures.Count} failures.");
foreach (var error in failures) Console.Error.WriteLine(error);
Console.WriteLine($"Unresolved base feature labels ({missing.Count}): {string.Join(" | ", missing)}");
return failures.Count == 0 && missing.Count == 0 ? 0 : 1;
