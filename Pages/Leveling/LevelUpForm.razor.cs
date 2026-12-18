using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Leveling;

public partial class LevelUpForm
{
    [Parameter, EditorRequired] public SavedCharacter Character { get; set; } = default!;
    [Parameter] public EventCallback<(CharacterReviewData Sheet, PlayState State)> OnSave { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    [Parameter] public bool CreatingCharacter { get; set; }

    private enum LevelStage { Class, Multiclass, Gains, Choices }
    private LevelStage stage;
    private string DialogTitle => stage switch
    {
        LevelStage.Class => $"Congratulations! You reached level {Sheet.CharacterLevel + 1}",
        LevelStage.Multiclass => "Choose a new multiclass",
        _ => "What you gain"
    };
    private CharacterOptions.ClassOptions[] NewMulticlassOptions => Classes
        .Where(option => State.Classes.All(entry => entry.Name != option.DisplayName(Sheet.Advanced))).ToArray();

    private void ChooseClass(string name)
    {
        if (chosenClass != name)
            SetClass(new ChangeEventArgs { Value = name });
        ReviewGains();
    }

    private void ReviewGains()
    {
        CloseSpellInfo();
        stage = LevelStage.Gains;
    }

    private void ShowClassPicker()
    {
        CloseSpellInfo();
        stage = LevelStage.Class;
    }

    private void ContinueToChoices()
    {
        CloseSpellInfo();
        stage = LevelStage.Choices;
    }

    private ChoiceInfo DescribeGain(string gain)
    {
        var previewState = State with { Classes = NextClasses() };
        var previewSheet = Sheet with { CharacterLevel = Sheet.CharacterLevel + 1 };
        var feature = SubclassFeatureRules.For(previewSheet, previewState).FirstOrDefault(grant => grant.Feature.Name == gain)?.Info
            ?? ClericRules.Features(previewSheet, previewState).FirstOrDefault(info => info.Title == gain);
        if (feature is not null)
            return feature;
        if (gain != "Extra Attack" && CharacterFeatureInfo.ForClass(Sheet.Advanced, ClassName, gain) is { } mechanics)
            return mechanics;

        if (gain.Contains(": ", StringComparison.Ordinal))
            return new(gain[..gain.IndexOf(": ", StringComparison.Ordinal)], gain[(gain.IndexOf(": ", StringComparison.Ordinal) + 2)..], []);
        var description = gain switch
        {
            "Ability Score Improvement or feat" => "Increase one normal ability score by 2 or two normal scores by 1, up to 20, or select an eligible feat.",
            "Archetype" => "Your specialization grants its own features and may add new choices.",
            "Extra Attack" => $"You can make {PlayRules.AttackCount(previewState, Sheet.Advanced)} attacks with the Attack action.",
            "Action Surge" => "Take an additional action on your turn. At Fighter level 2, this recharges after a short or long rest.",
            "Cunning Action" => "You can Dash, Disengage, or Hide as a bonus action.",
            _ => LevelOneRules.Description(gain)
        };
        return new(gain, description.Length > 0 ? description : "See this class’s level progression for the full rules. Any choices supported by the sheet appear on the next step.", [],
            Sheet.Advanced ? "Level Up: Adventurer’s Guide" : "D&D 5e (2014)");
    }

    private const string ArchetypeInfoId = "level-archetype";
    private ChoiceInfo DescribeArchetype() => CharacterDetailInfo.For("Archetype", archetype, Sheet.Advanced, ClassOption, Sheet.Culture, Books);

    private const string SpellPanelId = "level-up-spell-info";
    private ChoiceInfo? openSpell;
    private string? openSpellId;

    private ChoiceInfo DescribeSpell(string name) => SpellDetails.For(
        name, Catalog.FirstOrDefault(spell => spell.Name == name), Sheet.Advanced, Books);

    private Task ToggleSpellInfo(string id, Func<ChoiceInfo> describe)
    {
        if (id == openSpellId)
            CloseSpellInfo();
        else
        {
            openSpell = describe();
            openSpellId = id;
        }
        return InvokeAsync(StateHasChanged);
    }

    private void CloseSpellInfo()
    {
        openSpell = null;
        openSpellId = null;
    }

    private readonly Dictionary<string, string> clericChoices = [];
    private void ClearClericError() => error = "";

    private string chosenClass = "", archetype = "", improvement = "", feat = "", firstAbility = "",
        secondAbility = "", notes = "", newSkill = "", error = "";
    private bool rolled, multiclassApproved;
    private int roll;
    private readonly HashSet<string> cantrips = [], spells = [], prepared = [];
    private CharacterReviewData Sheet => Character.Sheet;
    private PlayState State => Character.Play ?? PlayState.Start(Sheet);
    private bool refreshOnLevelUp;

    protected override void OnInitialized() => refreshOnLevelUp = Sheet.RefreshOnLevelUp;
    private HashSet<string> Books => PlayRules.Books(Sheet);
    private IEnumerable<CharacterOptions.ClassOptions> Classes => CharacterOptions.AvailableClasses(Sheet.Advanced, Books);
    private string ClassName => chosenClass.Length == 0 ? Sheet.ClassName : chosenClass;
    private CharacterOptions.ClassOptions? ClassOption => Classes.FirstOrDefault(option => option.DisplayName(Sheet.Advanced) == ClassName);
    private PlayedClass? Existing => State.Classes.FirstOrDefault(entry => entry.Name == ClassName);
    private bool IsNewClass => Existing is null;
    private bool MeetsMulticlassScores => MulticlassRules.MeetsScores(ClassName, Sheet.Advanced, Sheet.Scores) &&
        State.Classes.All(entry => MulticlassRules.MeetsScores(entry.Name, Sheet.Advanced, Sheet.Scores));
    private int NextLevel => (Existing?.Level ?? 0) + 1;
    private int HitDie => CharacterStats.HitDie(Sheet with { ClassName = ClassName });
    private int FixedHp => HitDie / 2 + 1;
    private bool NeedsArchetype => string.IsNullOrEmpty(Existing?.Archetype) &&
        ClassOption is { } option && NextLevel >= option.RequiredLevel(Sheet.Advanced) && ArchetypeOptions.Any();
    private IEnumerable<string> ArchetypeOptions => CharacterOptions.Archetypes(ClassOption, Sheet.Advanced, NextLevel, Books)
        .Where(name => name != ElfBladesingerRules.Bladesinging || !ElfBladesingerRules.SwordCoastOnly(Books) ||
            ElfBladesingerRules.EligibleForSwordCoast(Sheet.Origin));
    private string NextArchetype => NeedsArchetype ? archetype : Existing?.Archetype ?? "";
    private int ArcanaNextLevel => ClassName == "Cleric" && NextArchetype == ArcanaDomainRules.Name ? NextLevel : 0;
    private readonly Dictionary<string, string> arcanaChoices = [];
    private CasterProgressChoices.Choice[] CasterChoices => CasterProgressChoices.Pending(CasterProgressChoices.WithCurrentChoices(Sheet with
    {
        Magic = Sheet.Magic with
        {
            Spellbook = [.. Sheet.Magic.Spellbook, .. Catalog.Where(entry => spells.Contains(entry.Name)).Select(entry => new ReviewSpell(entry.Name, entry.Level))],
            Cantrips = [.. Sheet.Magic.Cantrips, .. Catalog.Where(entry => cantrips.Contains(entry.Name)).Select(entry => new ReviewSpell(entry.Name, entry.Level))]
        }
    }, casterValues), ClassName, NextLevel, NextArchetype).Concat(
        CasterProgressChoices.Pending(Sheet, ClassName, NextLevel, NextArchetype).Where(choice => choice.Key is "Scholarly Excellence" or "Fighting Style"))
        .DistinctBy(choice => choice.Key).OrderBy(choice => choice.Key is "Scholarly Excellence" or "Fighting Style" ? 0 : 1).ToArray();
    private readonly Dictionary<string, string> casterValues = [];
    private string signatureReplacement = "";
    private IEnumerable<ReviewSpell> WizardBookAfterLevel => Sheet.Magic.Spellbook
        .Concat(SpellOptions.Where(option => spells.Contains(option.Name)).Select(option => new ReviewSpell(option.Name, option.SpellLevel ?? 0)));
    private (string Key, string Spell, int Rank)[] ExistingSignatures => Sheet.Advanced && ClassName == "Wizard"
        ? ElfBladesingerRules.WizardChoices(true, NextLevel)
            .Select(key => (Key: key, Spell: CharacterStats.Feature(Sheet, key) ?? "", Rank: ElfBladesingerRules.SpellRank(key)))
            .Where(choice => choice.Spell.Length > 0).ToArray()
        : [];
    private ReviewSpell[] SignatureReplacements => WizardBookAfterLevel
        .Where(spell => ExistingSignatures.Any(choice => choice.Rank == spell.Level && choice.Spell != spell.Name))
        .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();
    private (string Key, string Spell, int Rank) ReplacedSignature =>
        SignatureReplacements.FirstOrDefault(spell => spell.Name == signatureReplacement) is { } replacement
            ? ExistingSignatures.First(choice => choice.Rank == replacement.Level)
            : default;

    private string supplementalDomainSkill = "", favoredIllumination = "";
    private bool NeedsIllumination => ClassName == "Cleric" && AdvancedClericArchetypes.NeedsIllumination(Sheet, NextArchetype);
    private string[] SupplementalDomainSkills => NeedsArchetype && ClassName == "Cleric" ? SupplementalClericDomains.Skills(NextArchetype) : [];
    private bool TakingPhbDomain => NeedsArchetype && !Sheet.Advanced && ClassName == "Cleric" && PhbDomainRules.IsDomain(NextArchetype);
    private readonly Dictionary<string, string> domainChoices = [];
    private IEnumerable<(string Label, string[] Options)> DomainChoices
    {
        get
        {
            if (NextArchetype == PhbDomainRules.Knowledge)
            {
                yield return ("Knowledge skill 1", PhbDomainRules.KnowledgeSkills.Except([domainChoices.GetValueOrDefault("Knowledge skill 2", "")]).ToArray());
                yield return ("Knowledge skill 2", PhbDomainRules.KnowledgeSkills.Except([domainChoices.GetValueOrDefault("Knowledge skill 1", "")]).ToArray());
                yield return ("Knowledge language 1", ProficiencyRules.Languages(false).Except(Sheet.Languages).Except([domainChoices.GetValueOrDefault("Knowledge language 2", "")]).ToArray());
                yield return ("Knowledge language 2", ProficiencyRules.Languages(false).Except(Sheet.Languages).Except([domainChoices.GetValueOrDefault("Knowledge language 1", "")]).ToArray());
            }
            if (NextArchetype == PhbDomainRules.Nature)
            {
                yield return ("Acolyte of Nature skill", PhbDomainRules.NatureSkills);
                yield return ("Acolyte of Nature cantrip", SpellCatalog.For("Druid", false, Books)
                    .Where(spell => spell.Level == 0).Select(spell => spell.Name).ToArray());
            }
        }
    }
    private bool GrantsImprovement => FeatRules.ImprovementLevels(Sheet.Advanced, ClassName, NextLevel).Contains(NextLevel);
    private string SaveFeat => Sheet.Advanced ? "Tenacious" : "Resilient";
    private static string FeatLabel(string name) => name == "Tenacious" ? "Resilient (Tenacious in A5E)" : name;
    private bool allowRepeatSaveFeat;
    private Ability[] NewSaveAbilities => LevelBenefits.NewSaveFeatAbilities(Sheet.Saves.Concat(AutomaticSaves));
    private bool RepeatingSaveFeat => feat == SaveFeat && Sheet.Feats.Contains(SaveFeat);
    private IEnumerable<string> AvailableFeats => FeatRules.Available(Sheet.Advanced, Sheet.Origin, Sheet.CharacterLevel + 1, Sheet.Scores,
        Sheet.Skills, Books, ClassName, NextArchetype, [.. Sheet.Armor, .. Sheet.Weapons, .. Sheet.Tools])
        .Where(name => !Sheet.Feats.Contains(name) || (name == SaveFeat && allowRepeatSaveFeat && NewSaveAbilities.Length > 0))
        .OrderBy(FeatLabel);
    private string featAbility = "", featSkill = "", featExpertise = "";
    private readonly HashSet<string> expertisePicks = [], classPicks = [];
    private string training = "";
    private (string Id, string Label, int Count)? ClassChoice => LevelBenefits.ClassChoice(Sheet.Advanced, ClassName, NextLevel);
    private PickerOption[] ClassChoiceOptions => ClassChoice is { } choice
        ? ClassKnackInfo.Options(choice.Id).Where(name => name == "Expertise Training" || !Sheet.Features.Any(feature => feature.Value == name))
            .Select(name => new PickerOption(name)).ToArray() : [];
    private IEnumerable<string> TrainingOptions =>
        new[] { "Acrobatics", "Athletics", "Investigation", "Perception", "Stealth" }.Concat(ProficiencyRules.AllTools).Distinct().Order();
    private bool TakingFeat => GrantsImprovement && improvement == "feat";
    private Ability[] FeatAbilityOptions => TakingFeat
        ? RepeatingSaveFeat ? NewSaveAbilities : LevelBenefits.FeatAbilities(feat)
        : [];
    private bool GrantsFeatSkill => TakingFeat && feat is "Skill Expert" or "Prodigy";
    private string[] FeatSkillOptions => SkillRules.All(Sheet.Advanced).Except(Sheet.Skills).Except(AddedClassSkills()).ToArray();
    private string[] FeatExpertiseOptions => Sheet.Skills.Concat(AddedSkills()).Except(Sheet.Expertise)
        .Except(expertisePicks).Order().ToArray();
    private int ExpertisePickCount => LevelBenefits.ExpertisePicks(Sheet.Advanced, ClassName, NextLevel);
    private PickerOption[] ExpertiseOptions => Sheet.Skills.Concat(AddedSkills())
        .Concat(ClassName == "Rogue" ? new[] { "Thieves’ tools" } : [])
        .Except(Sheet.Expertise).Where(skill => !TakingFeat || skill != featExpertise)
        .Order().Select(skill => new PickerOption(skill)).ToArray();
    private string[] AutomaticSaves => LevelBenefits.AutomaticSaves(Sheet.Advanced, ClassName, NextLevel)
        .Except(Sheet.Saves).ToArray();

    private string FeatAbilityLabel(string ability)
    {
        var capped = Enum.TryParse<Ability>(ability, out var score) && Sheet.NormalScore(score) >= 20;
        var label = capped ? $"{ability} (at maximum)" : $"+1 {ability}";
        if (!LevelBenefits.GrantsSave(feat))
            return label;
        var save = Sheet.Saves.Contains(ability) || AutomaticSaves.Contains(ability)
            ? "save already proficient" : "gain save proficiency";
        return $"{label} · {save}";
    }

    private void ValidateSelectedFeat()
    {
        if (RepeatingSaveFeat && !allowRepeatSaveFeat)
        {
            feat = "";
            ResetFeatChoices();
        }
        error = "";
    }

    private string sniperClass = "", sniperCantrip = "";
    private readonly Dictionary<string, string> featSpellChoices = new();
    private LevelOneRules.Choice[] FeatSpellChoices => FeatSpellRules.Choices(feat, Sheet.Advanced, Books, featSpellChoices);

    private ChoiceInfo DescribeFeatSpellChoice(LevelOneRules.Choice choice) =>
        FeatSpellRules.IsSpellChoice(choice) && featSpellChoices.GetValueOrDefault(choice.Id) is { Length: > 0 } value
            ? DescribeSpell(value)
            : FeatCatalog.For(Sheet.Advanced, Books).FirstOrDefault(entry => entry.Name == feat) is { } entry
                ? FeatCatalog.Describe(entry)
                : new(choice.Label, "Choose an option granted by this feat.", []);

    private void SetFeatSpellChoice(string id, string value)
    {
        featSpellChoices[id] = value;
        foreach (var choice in FeatSpellChoices)
            if (!choice.Options.Contains(featSpellChoices.GetValueOrDefault(choice.Id)))
                featSpellChoices.Remove(choice.Id);
    }

    private void ResetFeatChoices()
    {
        featAbility = featSkill = featExpertise = sniperClass = sniperCantrip = "";
        featSpellChoices.Clear();
    }
    private SpellcastingRules.Profile? Profile => SpellcastingRules.For(Sheet.Advanced, ClassName, NextArchetype, NextLevel);
    private SpellcastingRules.Profile? Prior => Existing is { } existing
        ? SpellcastingRules.For(Sheet.Advanced, existing.Name, existing.Archetype, existing.Level) : null;
    private int CantripGain => Math.Max(0, (Profile?.Cantrips ?? 0) - (Prior?.Cantrips ?? 0));
    private int SpellGain => Math.Max(0, (Profile?.SpellCount ?? 0) - (Prior?.SpellCount ?? 0) -
        (!Sheet.Advanced && ClassName == "Bard" && NextLevel is (10 or 14 or 18) ? 2 : 0));
    private SpellCatalog.Spell[] Catalog => Profile is not { } profile ? [] :
        NextArchetype == "Divine Soul" ? SpellCatalog.For(profile.SpellList, Sheet.Advanced, Books)
            .Concat(SpellCatalog.For("Cleric", Sheet.Advanced, Books)).DistinctBy(spell => spell.Name)
            .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray()
            : ClassName == "Warlock" ? SpellCatalog.For(profile.SpellList, Sheet.Advanced, Books)
                .Concat(PatronSpellRules.For(NextArchetype, Sheet.Advanced, Books,
                    casterValues.GetValueOrDefault("Patron spell list") ?? CharacterStats.Feature(Sheet, "Patron spell list"),
                    casterValues.GetValueOrDefault("Genie kind") ?? CharacterStats.Feature(Sheet, "Genie kind")))
                .DistinctBy(spell => spell.Name, StringComparer.OrdinalIgnoreCase).OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray()
            : SpellCatalog.For(profile.SpellList, Sheet.Advanced, Books);

    private string dropSorcererSpell = "", replacementSorcererSpell = "";
    private bool CanSwapSorcererSpell => ClassName == "Sorcerer" && !IsNewClass && State.Classes.Length == 1 && Sheet.Magic.Known.Length > 0;
    private IEnumerable<string> SorcererReplacementSpells => SpellOptions.Select(option => option.Name).Where(name => !spells.Contains(name));
    private void ClearSorcererReplacement() => replacementSorcererSpell = "";
    private PickerOption[] CantripOptions => Catalog.Where(entry => entry.Level == 0 && !Sheet.Magic.Cantrips.Any(old => old.Name == entry.Name) && entry.Name != Profile?.BonusCantrip && (NextArchetype != "Aberrant Mind" || entry.Name != "Mind Sliver") &&
        ((NextArchetype is not (SupplementalClericDomains.Grave or AdvancedClericArchetypes.Healer)) || entry.Name != "Spare the Dying") &&
        (!NeedsIllumination || entry.Name != favoredIllumination) &&
        !arcanaChoices.Any(choice => choice.Key.StartsWith("Arcane Initiate cantrip", StringComparison.Ordinal) && choice.Value == entry.Name) &&
        (!TakingPhbDomain || (NextArchetype != PhbDomainRules.Light || entry.Name != "Light") &&
            entry.Name != domainChoices.GetValueOrDefault("Acolyte of Nature cantrip")))
        .Select(entry => new PickerOption(entry.Name)).ToArray();
    private PickerOption[] SpellOptions => Catalog.Where(entry => entry.Level > 0 && entry.Level <= Profile?.MaxSpellLevel &&
        !(Profile?.Selection == SpellcastingRules.SpellSelection.Spellbook ? Sheet.Magic.Spellbook : Sheet.Magic.Known).Any(old => old.Name == entry.Name) &&
        !Sheet.Magic.GrantedSpells.Contains(entry.Name) && !SubclassSpellRules.RangerGranted(NextArchetype, NextLevel).Contains(entry.Name) &&
        !ArtificerSorcererRules.GrantedSpells(NextArchetype, NextLevel, Sheet.Advanced).Any(grant => grant.Name == entry.Name) &&
        !casterValues.Any(choice => (choice.Key.StartsWith("Sorcerer archetype spell", StringComparison.Ordinal) ||
            choice.Key.StartsWith("Magical Secrets ", StringComparison.Ordinal)) && choice.Value == entry.Name))
        .Select(entry => new PickerOption(entry.Name, $"· level {entry.Level}", entry.Level)).ToArray();
    private PickerOption[] PrepareOptions => Catalog.Where(entry => entry.Level > 0 && entry.Level <= Profile?.MaxSpellLevel &&
        !Sheet.Magic.Prepared.Any(old => old.Name == entry.Name) && !AlwaysPrepared().Contains(entry.Name) &&
        (Profile?.Selection != SpellcastingRules.SpellSelection.Spellbook || spells.Contains(entry.Name) || Sheet.Magic.Spellbook.Any(old => old.Name == entry.Name)))
        .Select(entry => new PickerOption(entry.Name, $"· level {entry.Level}", entry.Level)).ToArray();
    private int PrepareGain => Profile is { } profile ? Math.Max(0,
        Math.Max(1, profile.PreparationLevel + SpellcastingRules.Modifier(NewScores()[(int)profile.Ability])) -
        (IsNewClass ? 0 : Sheet.Magic.Prepared.Count(spell => !AlwaysPrepared().Contains(spell.Name)))) : 0;
    // Always derive the preview from the selected classes, never from a saved caster total.
    private CharacterProgression NextProgression() => new(Sheet.Advanced, NextClasses());

    private string SlotSummary
    {
        get
        {
            var classes = NextClasses();
            var progression = new CharacterProgression(Sheet.Advanced, classes);
            return PlayRules.SpellSlotSummary(Sheet.Advanced, classes, progression.CasterLevel);
        }
    }

    private int HpRoll => rolled ? roll : FixedHp;
    private int HpFromThisLevel => Math.Max(HpRoll, 1 - SpellcastingRules.Modifier(NewScores()[(int)Ability.Constitution]));
    private int NextMaxHp => PlayRules.MaxHp(EquipmentItems.EffectiveSheet(Character with { Sheet = NextSheet() }), State with
    {
        HitPointsFromLevels = State.HitPointsFromLevels + HpFromThisLevel
    });

    private string[] MulticlassSkills => !IsNewClass ? [] : ClassName switch
    {
        "Bard" => SkillRules.All(Sheet.Advanced).Except(Sheet.Skills).ToArray(),
        "Ranger" or "Rogue" => SkillRules.Grants(Sheet.Advanced, ClassName, "", "", "", 1, false, "", "")
            .Where(grant => grant.Source.StartsWith("Class", StringComparison.Ordinal)).SelectMany(grant => grant.Options)
            .Except(Sheet.Skills).ToArray(),
        _ => []
    };

    private IEnumerable<string> NewSpellSlotGains()
    {
        var classes = NextClasses();
        var before = PlayRules.SpellSlots(Sheet.Advanced, State.Classes, Sheet.CasterLevel);
        var after = PlayRules.SpellSlots(Sheet.Advanced, classes, new CharacterProgression(Sheet.Advanced, classes).CasterLevel);
        foreach (var (level, total) in after.OrderBy(slot => slot.Key))
        {
            var gained = total - before.GetValueOrDefault(level);
            if (gained > 0)
                yield return $"Spell slots: +{gained} level {level} {(gained == 1 ? "slot" : "slots")}";
        }

        if (!Sheet.Advanced && ClassName == "Warlock")
        {
            var oldPact = PlayRules.LegacyPactSlots(Existing?.Level ?? 0);
            var newPact = PlayRules.LegacyPactSlots(NextLevel);
            var gained = newPact.Count - oldPact.Count;
            if (gained > 0)
                yield return $"Pact Magic: +{gained} level {newPact.Level} {(gained == 1 ? "slot" : "slots")}";
            if (oldPact.Count > 0 && oldPact.Level != newPact.Level)
                yield return $"Pact Magic slot level: {oldPact.Level} → {newPact.Level}";
        }
    }

    private string[] KnownGains
    {
        get
        {
            var gains = LevelFeatureCatalog.For(Sheet.Advanced, ClassName, NextLevel).ToList();
            if (IsNewClass) gains.AddRange(LevelOneRules.Automatic(Sheet.Advanced, ClassName));
            if (GrantsImprovement)
            {
                var improvementIndex = gains.IndexOf("Ability Score Improvement");
                if (improvementIndex >= 0)
                    gains[improvementIndex] = "Ability Score Improvement or feat";
                else
                    gains.Add("Ability Score Improvement or feat");
            }
            if (NeedsArchetype) gains.Add("Archetype");
            var newFeatures = SubclassFeatureRules.For(Sheet, State with { Classes = NextClasses() })
                .Select(grant => grant.Feature.Name)
                .Except(SubclassFeatureRules.For(Sheet, State).Select(grant => grant.Feature.Name)).ToArray();
            if (newFeatures.Length > 0)
                gains.RemoveAll(SubclassProgression.IsPlaceholder);
            gains.AddRange(newFeatures);
            if (ClassName == "Cleric" && NextArchetype == TwilightDomainRules.Name)
            {
                var domainSpells = TwilightDomainRules.Spells(NextLevel, Sheet.Advanced);
                var earlierCount = TwilightDomainRules.Spells(NextLevel - 1, Sheet.Advanced).Length;
                var learned = domainSpells.Skip(earlierCount).Select(spell => spell.Name).ToArray();
                if (learned.Length > 0) gains.Add($"Twilight domain spells: {string.Join(" and ", learned)}");
                if (NextLevel == 14) gains.Add("Divine Strike increases to 2d8 radiant");
            }
            if (!Sheet.Advanced && ClassName == "Cleric" && PhbDomainRules.IsDomain(NextArchetype))
            {
                var learned = PhbDomainRules.Spells(NextArchetype, NextLevel).Except(PhbDomainRules.Spells(NextArchetype, NextLevel - 1))
                    .Select(spell => spell.Name).ToArray();
                if (learned.Length > 0) gains.Add($"Domain spells: {string.Join(" and ", learned)}");
                if (NextLevel == 14 && PhbDomainRules.StrikeTypes(NextArchetype).Length > 0) gains.Add("Divine Strike increases to 2d8");
            }
            if (ClassName == "Cleric" && SupplementalClericDomains.Includes(NextArchetype))
            {
                var learned = SupplementalClericDomains.Spells(NextArchetype, NextLevel, Sheet.Advanced)
                    .Except(SupplementalClericDomains.Spells(NextArchetype, NextLevel - 1, Sheet.Advanced)).Select(spell => spell.Name).ToArray();
                if (learned.Length > 0) gains.Add($"Domain spells: {string.Join(" and ", learned)}");
                if (NextLevel == 14 && SupplementalClericDomains.StrikeTypes(NextArchetype).Length > 0)
                    gains.Add("Divine Strike increases to 2d8");
            }
            if (Sheet.Advanced && ClassName == "Cleric" && AdvancedClericArchetypes.Includes(NextArchetype))
            {
                var learned = AdvancedClericArchetypes.Spells(NextArchetype, NextLevel).Except(AdvancedClericArchetypes.Spells(NextArchetype, NextLevel - 1))
                    .Select(spell => spell.Name).ToArray();
                if (learned.Length > 0) gains.Add($"Archetype spells: {string.Join(" and ", learned)}");
                if (NextArchetype == AdvancedClericArchetypes.Oracle && NextLevel == 8) gains.Add("Unfickle Fate lasts up to eight hours");
                if (NextArchetype == AdvancedClericArchetypes.Healer && NextLevel == 8) gains.Add("Better Than Cure can negate the damage");
            }
            if (ArcanaNextLevel > 0)
            {
                var ranks = ArcanaDomainRules.BaseSpells(ArcanaNextLevel, Sheet.Advanced).Except(ArcanaDomainRules.BaseSpells(ArcanaNextLevel - 1, Sheet.Advanced))
                    .Select(spell => spell.Name).ToArray();
                if (ranks.Length > 0) gains.Add($"Arcana domain spells: {string.Join(" and ", ranks)}");
                if (ArcanaNextLevel is 8 or 11 or 14 or 17) gains.Add($"Arcane Banishment threshold increases to CR {ArcanaDomainRules.Threshold(ArcanaNextLevel)}");
            }
            foreach (var grant in RaceSpellRules.For(Sheet.Origin, Sheet.CharacterLevel + 1).Where(spell => spell.UnlockLevel == Sheet.CharacterLevel + 1))
                gains.Add($"Duergar Magic: {grant.Label}");
            if (AutomaticSaves.Length > 0) gains.Add($"Saving throw proficiencies: {string.Join(", ", AutomaticSaves)}");
            gains.AddRange(NewSpellSlotGains());
            if (CantripGain > 0) gains.Add($"{CantripGain} new cantrip(s)");
            if (SpellGain > 0) gains.Add($"{SpellGain} new spell choice(s)");
            if (PlayRules.AttackCount(State with { Classes = NextClasses() }, Sheet.Advanced) > PlayRules.AttackCount(State, Sheet.Advanced)) gains.Add("Extra Attack");
            if (!Sheet.Advanced && ClassName == "Fighter" && NextLevel == 2) gains.Add("Action Surge");
            if (ClassName == "Rogue" && NextLevel == 2) gains.Add("Cunning Action");
            return gains.Distinct().ToArray();
        }
    }

    private static void Toggle(HashSet<string> choices, (string Name, bool Checked) choice)
    {
        if (choice.Checked) choices.Add(choice.Name);
        else choices.Remove(choice.Name);
    }

    private void SetClass(ChangeEventArgs args)
    {
        if (openSpellId == ArchetypeInfoId)
            CloseSpellInfo();
        chosenClass = args.Value?.ToString() ?? "";
        archetype = improvement = feat = firstAbility = secondAbility = newSkill = error = "";
        ResetFeatChoices();
        allowRepeatSaveFeat = false;
        expertisePicks.Clear();
        classPicks.Clear();
        clericChoices.Clear();
        domainChoices.Clear();
        arcanaChoices.Clear();
        casterValues.Clear();
        signatureReplacement = "";
        supplementalDomainSkill = favoredIllumination = "";
        training = "";
        multiclassApproved = false;
        roll = 0;
        ClearMagic();
    }

    private void SetArchetype(string value)
    {
        var showArchetype = openSpellId == ArchetypeInfoId;
        archetype = value;
        domainChoices.Clear();
        arcanaChoices.Clear();
        casterValues.Clear();
        signatureReplacement = "";
        supplementalDomainSkill = favoredIllumination = "";
        ClearMagic();
        if (showArchetype)
        {
            openSpellId = ArchetypeInfoId;
            openSpell = DescribeArchetype();
        }
    }

    private void ClearMagic()
    {
        CloseSpellInfo();
        dropSorcererSpell = replacementSorcererSpell = "";
        cantrips.Clear();
        spells.Clear();
        prepared.Clear();
    }

    private bool HasRoomForAsi => Enum.GetValues<Ability>().Sum(a => Math.Max(0, 20 - Sheet.NormalScore(a))) >= 2;

    private void ClearImprovementError() => error = "";

    private bool ValidAsi =>
        Enum.TryParse<Ability>(firstAbility, out var first) && Enum.IsDefined(first) &&
        Enum.TryParse<Ability>(secondAbility, out var second) && Enum.IsDefined(second) &&
        Sheet.NormalScore(first) + (first == second ? 2 : 1) <= 20 &&
        Sheet.NormalScore(second) + 1 <= 20;

    private int[] NewScores()
    {
        var scores = Sheet.Scores.ToArray();
        string[] increases = GrantsImprovement && improvement == "asi" ? [firstAbility, secondAbility]
            : FeatAbilityOptions.Length > 0 ? [featAbility] : [];
        foreach (var value in increases)
            if (Enum.TryParse<Ability>(value, out var ability))
                scores[(int)ability] += TakingFeat && Sheet.NormalScore(ability) >= 20 ? 0 : 1;
        return scores;
    }

    private PlayedClass[] NextClasses()
    {
        var updated = new PlayedClass(ClassName, NextLevel, NextArchetype);
        return IsNewClass ? [.. State.Classes, updated]
            : State.Classes.Select(entry => entry.Name == ClassName ? updated : entry).ToArray();
    }

    private string[] AlwaysPrepared() => Sheet.Magic.AlwaysPrepared
        .Concat(ClassName == "Wizard" ? casterValues.Where(choice => choice.Key.StartsWith("Signature Spell ", StringComparison.Ordinal) && choice.Value.Length > 0)
            .Select(choice => choice.Value) : [])
        .Concat(
        SpellcastingRules.AlwaysPrepared(NextArchetype, NextLevel, Profile?.MaxSpellLevel ?? 0, Sheet.Advanced))
        .Concat(SubclassSpellRules.Prepared(NextArchetype, NextLevel,
            casterValues.GetValueOrDefault("Land terrain") ?? CharacterStats.Feature(Sheet, "Land terrain")))
        .Concat(arcanaChoices.Where(choice => choice.Key.StartsWith("Arcane Mastery level ", StringComparison.Ordinal) && choice.Value.Length > 0)
            .Select(choice => choice.Value)).Distinct().ToArray();

    private IEnumerable<string> AddedClassSkills()
    {
        if (IsNewClass && newSkill.Length > 0)
            yield return newSkill;
        if (IsNewClass && Sheet.Advanced && ClassName is "Wizard" or "Sorcerer")
            yield return "Arcana";
    }

    private IEnumerable<string> AddedSkills() => GrantsFeatSkill && FeatSkillOptions.Contains(featSkill)
        ? AddedClassSkills().Append(featSkill) : AddedClassSkills();

    private CharacterReviewData NextSheet()
    {
        var progression = NextProgression();
        var primary = progression.Classes[0];
        var scores = NewScores();
        var proficiency = 2 + (progression.CharacterLevel - 1) / 4;
        var ability = Sheet.Magic.Ability ?? Profile?.Ability.ToString();
        int? spellMod = Enum.TryParse<Ability>(ability, out var attribute) ? SpellcastingRules.Modifier(scores[(int)attribute]) : null;
        ReviewSpell[] Append(ReviewSpell[] existing, HashSet<string> names) => existing
            .Concat(Catalog.Where(entry => names.Contains(entry.Name)).Select(entry => new ReviewSpell(entry.Name, entry.Level)))
            .DistinctBy(entry => entry.Name).OrderBy(entry => entry.Level).ThenBy(entry => entry.Name).ToArray();
        var known = Sheet.Magic.Known;
        if (CanSwapSorcererSpell && dropSorcererSpell.Length > 0 && SorcererReplacementSpells.Contains(replacementSorcererSpell))
            known = Append(known.Where(spell => spell.Name != dropSorcererSpell).ToArray(), [replacementSorcererSpell]);
        var magic = Sheet.Magic with
        {
            Ability = ability, SaveDc = 8 + proficiency + spellMod, AttackBonus = proficiency + spellMod,
            Slots = SlotSummary,
            Cantrips = Append(Profile?.BonusCantrip is { } bonus ? [.. Sheet.Magic.Cantrips, new(bonus, 0)] : Sheet.Magic.Cantrips, cantrips),
            Known = Profile?.Selection == SpellcastingRules.SpellSelection.Known ? Append(known, spells) : known,
            Spellbook = Profile?.Selection == SpellcastingRules.SpellSelection.Spellbook ? Append(Sheet.Magic.Spellbook, spells) : Sheet.Magic.Spellbook,
            Prepared = Append(Sheet.Magic.Prepared, prepared), AlwaysPrepared = AlwaysPrepared()
        };
        var updated = Sheet with
        {
            CharacterLevel = progression.CharacterLevel, ClassLevel = primary.Level, Archetype = primary.Archetype,
            CasterLevel = progression.CasterLevel, PactMagicLevel = progression.PactMagicLevel, Scores = scores,
            Skills = Sheet.Skills.Concat(AddedSkills()).Distinct().Order().ToArray(),
            Expertise = Sheet.Expertise.Concat(expertisePicks).Concat(classPicks.SelectMany(LevelBenefits.TrickExpertise))
                .Concat(classPicks.Contains("Expertise Training") && training.Length > 0 ? [training] : [])
                .Concat(GrantsFeatSkill && featExpertise.Length > 0 ? [featExpertise] : [])
                .Distinct().Order().ToArray(),
            Saves = Sheet.Saves.Concat(AutomaticSaves).Concat(TakingFeat && LevelBenefits.GrantsSave(feat) && featAbility.Length > 0
                ? [featAbility] : []).Distinct().ToArray(),
            Armor = IsNewClass ? Sheet.Armor.Concat(MulticlassRules.Armor(ClassName, Sheet.Advanced)).Distinct().Order().ToArray() : Sheet.Armor,
            Weapons = IsNewClass ? Sheet.Weapons.Concat(MulticlassRules.Weapons(ClassName, Sheet.Advanced)).Distinct().Order().ToArray() : Sheet.Weapons,
            Tools = IsNewClass ? Sheet.Tools.Concat(MulticlassRules.Tools(ClassName)).Distinct().Order().ToArray() : Sheet.Tools,
            Feats = TakingFeat && feat.Length > 0 ? Sheet.Feats.Append(feat).Distinct().ToArray() : Sheet.Feats,
            AutomaticFeatures = Sheet.AutomaticFeatures.Concat(LevelFeatureCatalog.For(Sheet.Advanced, ClassName, NextLevel)).Distinct().ToArray(),
            Features = ClassChoice is { } classChoice ? [.. Sheet.Features,
                .. classPicks.Order().Select(choice => new KeyValuePair<string, string>(classChoice.Label, choice)),
                .. (classPicks.Contains("Expertise Training") && training.Length > 0
                    ? new[] { new KeyValuePair<string, string>("Expertise Training skill or tool", training) } : [])] : Sheet.Features,
            Magic = magic
        };
        if (TakingFeat && LevelBenefits.GrantsSave(feat) && featAbility.Length > 0)
            updated = updated with { Features = [.. updated.Features, new($"{feat} ability", featAbility)] };
        if (ClassName == "Cleric")
            updated = ClericRules.ApplyChoices(updated, NextLevel, clericChoices);
        if (TakingPhbDomain)
        {
            var skills = domainChoices.Where(entry => entry.Key.Contains("skill")).Select(entry => entry.Value).Where(value => value.Length > 0).ToArray();
            var languages = domainChoices.Where(entry => entry.Key.Contains("language")).Select(entry => entry.Value).Where(value => value.Length > 0);
            updated = updated with
            {
                Skills = updated.Skills.Concat(skills).Distinct().Order().ToArray(),
                Expertise = NextArchetype == PhbDomainRules.Knowledge ? updated.Expertise.Concat(skills).Distinct().Order().ToArray() : updated.Expertise,
                Languages = updated.Languages.Concat(languages).Distinct().Order().ToArray()
            };
            if (domainChoices.GetValueOrDefault("Acolyte of Nature cantrip") is { Length: > 0 } cantrip)
                updated = updated with { Magic = updated.Magic with
                {
                    Cantrips = updated.Magic.Cantrips.Append(new(cantrip, 0)).DistinctBy(spell => spell.Name).ToArray()
                } };
        }
        var nextState = State with { Classes = NextClasses() };
        if (ArcanaNextLevel > 0)
            updated = ArcanaDomainRules.ApplyChoices(updated, ArcanaNextLevel, arcanaChoices);
        if (SupplementalDomainSkills.Contains(supplementalDomainSkill))
            updated = updated with { Skills = updated.Skills.Append(supplementalDomainSkill).Distinct().Order().ToArray() };
        if (NeedsIllumination && AdvancedClericArchetypes.Illumination.Contains(favoredIllumination))
            updated = updated with { Features = [.. updated.Features.Where(feature => feature.Key != "Favored Illumination"), new("Favored Illumination", favoredIllumination)] };
        updated = CasterProgressChoices.Apply(updated, CasterChoices, casterValues);
        if (ReplacedSignature is { Key: { } key, Spell: { } oldSpell })
            updated = updated with
            {
                Features = [.. updated.Features.Where(feature => feature.Key != key), new(key, signatureReplacement)],
                Magic = updated.Magic with { AlwaysPrepared = updated.Magic.AlwaysPrepared.Where(name => name != oldSpell).ToArray() }
            };
        if (TakingFeat && feat == SpellSniperRules.Feat)
            updated = updated with
            {
                Features = [.. updated.Features, new("Spell Sniper spell list", sniperClass), new("Spell Sniper cantrip", sniperCantrip)],
                Magic = updated.Magic with { Cantrips = updated.Magic.Cantrips.Append(new(sniperCantrip, 0)).DistinctBy(spell => spell.Name).ToArray() }
            };
        if (TakingFeat)
            updated = updated with
            {
                Features = [.. updated.Features, .. FeatSpellChoices.Where(choice => featSpellChoices.ContainsKey(choice.Id))
                    .Select(choice => KeyValuePair.Create(choice.Label, featSpellChoices[choice.Id]))]
            };
        return SubclassFeatureRules.ApplyGrants(updated, nextState);
    }

    private async Task Save()
    {
        if (IsNewClass && !MeetsMulticlassScores && !(Sheet.Advanced && multiclassApproved)) error = "This character does not meet the multiclass prerequisites.";
        else if (ClassName == "Cleric" && ClericRules.Validate(Sheet, NextLevel, clericChoices) is { } clericError) error = clericError;
        else if (NeedsArchetype && !ArchetypeOptions.Contains(archetype)) error = "Choose an archetype.";
        else if (TakingFeat && feat == SpellSniperRules.Feat && !SpellSniperRules.Cantrips(sniperClass, Books).Contains(sniperCantrip))
            error = "Choose a Spell Sniper cantrip from its spell list.";
        else if (TakingFeat && FeatSpellChoices.Any(choice => !choice.Options.Contains(featSpellChoices.GetValueOrDefault(choice.Id))))
            error = $"Complete your {feat} choices.";
        else if (NeedsIllumination && !AdvancedClericArchetypes.Illumination.Contains(favoredIllumination))
            error = "Choose a Favored Illumination cantrip.";
        else if (signatureReplacement.Length > 0 && ReplacedSignature.Key is null)
            error = "Choose an eligible replacement Signature Spell.";
        else if (CanSwapSorcererSpell && dropSorcererSpell.Length > 0 &&
            (!Sheet.Magic.Known.Any(spell => spell.Name == dropSorcererSpell) || !SorcererReplacementSpells.Contains(replacementSorcererSpell)))
            error = "Choose an eligible replacement Sorcerer spell.";
        else if (CasterChoices.Any(choice => !CasterProgressChoices.Options(Sheet, choice, casterValues).Contains(casterValues.GetValueOrDefault(choice.Key))))
            error = $"Complete your {ClassName} choices.";
        else if (SupplementalDomainSkills.Length > 0 && !SupplementalDomainSkills.Contains(supplementalDomainSkill))
            error = "Choose your domain skill proficiency.";
        else if (!ArcanaDomainRules.Complete(Sheet, ArcanaNextLevel, arcanaChoices))
            error = "Complete your Arcane Initiate and Arcane Mastery choices.";
        else if (TakingPhbDomain && DomainChoices.Any(choice => !choice.Options.Contains(domainChoices.GetValueOrDefault(choice.Label))))
            error = "Complete your unique domain choices.";
        else if (rolled && (roll < 1 || roll > HitDie)) error = $"Enter a d{HitDie} result from 1 to {HitDie}.";
        else if (GrantsImprovement && (improvement == "" || (improvement == "feat" && !AvailableFeats.Contains(feat)) ||
          (improvement == "asi" && !ValidAsi)))
            error = improvement switch
            {
                "asi" => "Choose both +1 increases. Each base score can reach 20.",
                "feat" => "Choose an available feat.",
                _ => "Choose an Ability Score Improvement or a feat."
            };
        else if (FeatAbilityOptions.Length > 0 && (!Enum.TryParse<Ability>(featAbility, out var chosenAbility) ||
                 !FeatAbilityOptions.Contains(chosenAbility)))
            error = "Choose an eligible ability for your feat.";
        else if (GrantsFeatSkill && ((FeatSkillOptions.Length > 0 && !FeatSkillOptions.Contains(featSkill)) ||
                 (FeatExpertiseOptions.Length > 0 && !FeatExpertiseOptions.Contains(featExpertise))))
            error = "Complete the feat’s skill and expertise choices.";
        else if (expertisePicks.Count != Math.Min(ExpertisePickCount, ExpertiseOptions.Length) ||
                 !expertisePicks.All(choice => ExpertiseOptions.Any(option => option.Name == choice)))
            error = "Complete your class expertise choices.";
        else if (ClassChoice is { } choice && classPicks.Count != Math.Min(choice.Count, ClassChoiceOptions.Length))
            error = $"Complete your {choice.Label} choices.";
        else if (classPicks.Contains("Expertise Training") && !TrainingOptions.Contains(training))
            error = "Choose an Expertise Training skill or tool.";
        else if (cantrips.Count != Math.Min(CantripGain, CantripOptions.Length) || cantrips.Any(name => !CantripOptions.Any(option => option.Name == name))
            || spells.Count != Math.Min(SpellGain, SpellOptions.Length) ||
            !spells.All(name => SpellOptions.Any(option => option.Name == name)) ||
            prepared.Count > PrepareGain || !prepared.All(name => PrepareOptions.Any(option => option.Name == name)))
            error = "Complete or review your spell choices.";
        else if (MulticlassSkills.Length > 0 && !MulticlassSkills.Contains(newSkill)) error = "Choose your multiclass skill.";
        else
        {
            error = "";
            var result = NextSheet() with { RefreshOnLevelUp = refreshOnLevelUp };
            var gained = Math.Max(0, NextMaxHp - PlayRules.MaxHp(EquipmentItems.EffectiveSheet(Character), State));
            var summary = $"{ClassName} {NextLevel} · +{gained} max HP";
            if (KnownGains.Length > 0) summary += $" · {string.Join(", ", KnownGains)}";
            if (feat.Length > 0 && improvement == "feat") summary += $" · {feat}{(featAbility.Length > 0 ? $" ({featAbility})" : "")}";
            if (classPicks.Count > 0) summary += $" · {string.Join(", ", classPicks.Order())}";
            if (notes.Trim().Length > 0) summary += $" · {notes.Trim()}";
            var uses = State.Uses;
            if (ReplacedSignature is { Key: not null, Spell: { } oldSpell })
            {
                uses = new(State.Uses);
                if (uses.Remove($"Wizard signature:{oldSpell}", out var used))
                    uses[$"Wizard signature:{signatureReplacement}"] = used;
            }
            if (refreshOnLevelUp)
                summary += " · Full resource refresh";
            var after = State with
            {
                Uses = uses,
                Classes = NextClasses(),
                HitPoints = Math.Min(NextMaxHp, State.HitPoints + gained),
                HitPointsFromLevels = State.HitPointsFromLevels + HpFromThisLevel,
                LevelHistory = [.. State.LevelHistory, summary]
            };
            if (refreshOnLevelUp)
                after = after with
                {
                    HitPoints = NextMaxHp,
                    SpentHitDice = null,
                    Uses = [],
                    CreatedSlots = null,
                    Intervention = after.Intervention is { } intervention
                        ? intervention with { NeedsLongRest = false, DaysRemaining = 0 } : null
                };
            await OnSave.InvokeAsync((result, after));
        }
    }
}
