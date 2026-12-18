namespace DndCharacterSheet;

public sealed record PartyHealing(Guid Id, Guid Target, string Spell, int Amount, int? AtZero = null, bool Temporary = false, string? EndEffect = null, Guid? EffectOffer = null);
public sealed record PlayedClass(string Name, int Level, string Archetype);
public sealed record ActiveEffect(string Name, int Rounds, bool Concentration = false, bool AffectsSelf = false, string? Summary = null, bool? AdvancedVersion = null, string? GrantedProficiency = null, CreatureForm? Form = null, string? AlterSelfMode = null, int CastSlot = 0, int? ConcentrationSpellLevel = null, string? ConcentrationMethod = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MaxHpBonus { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool EndsOnLongRest { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int CompanionHpBonus { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? DamageResistance { get; init; }
    public bool CastThisTurn { get; init; }
    public int EffectUses { get; init; }
    public int? SourceAttack { get; init; }
    public int? SourceDc { get; init; }
    public Dictionary<Guid, Guid>? Offers { get; init; }
    public bool DirectTargets { get; init; }
    public Guid? ReceivedOffer { get; init; }
    public Guid? CompanionId { get; init; }
    public Guid? ConcentrationId { get; init; }
    public bool ControlledByOther { get; init; }
}
public sealed record DivineInterventionState(int ConsecutiveFailures = 0, bool NeedsLongRest = false, int DaysRemaining = 0);
public sealed record PinnedAction(string Timing, string Key, string Label);
public sealed record ActionCount(PinnedAction Action, int Count);
public sealed record ConcentrationCheck(int Dc, Guid[] Spells, int Bonus, string Mode, bool Bless, bool Bane);
public sealed record PlayState(int HitPoints, int TemporaryHp, int HitPointsFromLevels,
    PlayedClass[] Classes, bool InCombat, bool TurnActive, int Round, bool ActionUsed,
    bool BonusUsed, bool ReactionUsed, int AttacksRemaining, bool BonusSpellCast, bool OtherLeveledSpellCast,
    Dictionary<string, int> Uses, ActiveEffect[] Effects, string[] ExtraResistances, string[] LevelHistory,
    bool AttackCantripUsed = false, TrackedResource[]? Resources = null, bool HasteActionUsed = false, int AttacksMade = 0, Dictionary<int, int>? SpentHitDice = null,
    DivineInterventionState? Intervention = null, string? ClericResistance = null, int? ClericPremonition = null, bool DivineStrikeUsed = false, string? ForgeBlessedItem = null, string? HarnessFlameType = null,
    string? WarpriestResistance = null, int? OraclePremonition = null, string? BlessedWeapon = null, bool ClericalPrecision = false, PinnedAction[]? QuickActions = null, Dictionary<int, int>? CreatedSlots = null, Dictionary<string, string>? ActiveInfusions = null, string? ArmorModel = null, string? EladrinSeason = null, int? ElfPrescientRoll = null, bool OverclockedConcentrationKnown = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string[]? OffHandOptions { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? SecondOffHand { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ActiveItemCurse[]? ItemCurses { get; init; }

    public Guid? SanctuaryGrantTurn { get; init; }
    public Guid? LastCombatEndId { get; init; }
    public string? SharedTurn { get; init; }
    public CompanionCreature[]? Creatures { get; init; }
    public CompanionTurn[]? Companions { get; init; }
    public string[]? CompletedCompanions { get; init; }
    private PartyHealing[]? pendingHealing;
    public PartyHealing[] PendingHealing { get => pendingHealing ?? []; init => pendingHealing = value; }
    private Guid[]? healingReceipts;
    public Guid[] HealingReceipts { get => healingReceipts ?? []; init => healingReceipts = value; }
    private Guid[]? handledOffers;
    public Guid[] HandledOffers { get => handledOffers ?? []; init => handledOffers = value; }
    private ActionCount[]? frequent;
    public ActionCount[] Frequent { get => frequent ?? []; init => frequent = value; }
    private ConcentrationCheck[]? checks;
    public ConcentrationCheck[] Checks { get => checks ?? []; init => checks = value; }

    internal static PlayState Start(CharacterReviewData sheet) => new(
        PlayRules.MaxHp(sheet, 0), 0, 0, [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)],
        false, false, 0, false, false, false, 0, false, false, [], [], [], []);
}
