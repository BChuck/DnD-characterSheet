namespace DndCharacterSheet;

public sealed record ReviewSpell(string Name, int Level);

public sealed record ReviewMagic(string? Ability, int? SaveDc, int? AttackBonus, string Slots,
    ReviewSpell[] Cantrips, ReviewSpell[] Spellbook, ReviewSpell[] Prepared, ReviewSpell[] Known,
    string[] AlwaysPrepared, string[] GrantedSpells, string[] Traditions, string[] Maneuvers, int Exertion);

public sealed record ItemAppraisal(decimal UnitValue, bool FromDm);

public sealed record ReviewEquipment(string[] Items, decimal Gold, string? Issue, CoinPurse? Coins = null, Dictionary<string, ItemDefinition>? Definitions = null, Guid? TransferRevision = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, ItemAppraisal>? Appraisals { get; init; }

    internal CoinPurse Wallet => Coins ?? CoinPurse.FromGold(Gold);

    internal ReviewEquipment WithWallet(CoinPurse wallet) =>
        this with { Coins = wallet, Gold = wallet.TotalGold };
}

public sealed record ReviewIssue(int Step, string Message);

public sealed record CharacterReviewData(
    string Name, bool Advanced, string ClassName, int CharacterLevel, int ClassLevel, int CasterLevel, int PactMagicLevel,
    string Archetype, string Origin, string Background, string Culture, string CultureTrait, string Alignment, string[] Books,
    BaseAbilityScore[] BaseScores, int[] Scores, string[] Skills, string[] Expertise, string[] Specialties,
    string[] Saves, string[] Armor, string[] Weapons, string[] Tools, string[] Languages,
    string[] Feats, string[] AutomaticFeatures, KeyValuePair<string, string>[] Features,
    ReviewMagic Magic, ReviewEquipment Equipment, ReviewIssue[] Issues, AbilityBoon[]? AbilityBoons = null, Stronghold[]? Strongholds = null, string[]? FavoriteSpells = null, bool RefreshOnLevelUp = false, CustomBackground? CustomBackground = null, string? Party = null)
{
    internal AbilityBoon[] Boons => AbilityBoons ?? [];
    internal int BoonBonus(Ability ability) => Boons.Where(boon => boon.Ability == ability).Sum(boon => boon.Increase);
    internal int NormalScore(Ability ability) => Scores[(int)ability] - BoonBonus(ability);
}
