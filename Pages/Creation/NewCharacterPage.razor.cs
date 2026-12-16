using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Creation;

public partial class NewCharacterPage
{
    private (int Step, string Id, Func<ChoiceInfo> Read)? openInfo;
    private ChoiceInfo? VisibleInfo => openInfo is { } info && info.Step == step ? info.Read() : null;
    internal bool IsInfoOpen(string id) => openInfo is { } info && info.Step == step && info.Id == id;

    internal Task ToggleInfo(string id, Func<ChoiceInfo> read)
    {
        openInfo = IsInfoOpen(id) ? null : (step, id, read);
        return InvokeAsync(StateHasChanged);
    }

    internal Task RefreshInfo() => openInfo is null ? Task.CompletedTask : InvokeAsync(StateHasChanged);
    private void CloseInfo()
    {
        openInfo = null;
    }

    private ChoiceInfo Describe(string field, string value) =>
        field == "Background" && value == CustomBackground.Option && CurrentCustomBackground is { Name.Length: > 0 } custom
            ? custom.Info
            : CharacterDetailInfo.For(field, value, useAdvancedRules, SelectedClass, culture, selectedBooks);

    private static (string Id, string Title)[] Sourcebooks => ReferenceScope.Sourcebooks;
    private readonly HashSet<string> selectedBooks = Sourcebooks.Select(book => book.Id).ToHashSet();
    private bool useAdvancedRules;
    private int step = 1;
    private int startingLevel = 1;
    private SavedCharacter? draft;
    private string AdvanceLabel => draft?.Sheet.CharacterLevel is not int level ? "Continue to level 2"
        : level >= startingLevel ? $"Review level {startingLevel} character" : $"Resume level {level + 1} build";

    private void ResetAdvancement() => draft = null;

    private void BeginAdvancement(SavedCharacter levelOne)
    {
        draft ??= levelOne with { Play = PlayState.Start(levelOne.Sheet) };
        step = draft.Sheet.CharacterLevel >= startingLevel ? 13 : 12;
    }

    private void ApplyDraftLevel((CharacterReviewData Sheet, PlayState State) advancement)
    {
        if (draft is null)
            return;

        draft = draft with { Sheet = advancement.Sheet, Play = advancement.State };
        if (draft.Sheet.CharacterLevel >= startingLevel)
            step = 13;
    }
    private string characterName = "";
    private string className = "";
    private CharacterProgression Progression { get; set; } = CharacterProgression.Start("", false);
    private int ClassLevel => Progression.Classes.FirstOrDefault()?.Level ?? 0;
    private string archetype = "";
    private string background = "";
    private string customBackgroundName = "", customBackgroundDescription = "", customBackgroundFeature = "", customBackgroundGear = "";
    private int customBackgroundTools;
    private decimal customBackgroundGold;
    private CustomBackground? CurrentCustomBackground => background == CustomBackground.Option
        ? new(customBackgroundName.Trim(), customBackgroundDescription.Trim(), customBackgroundFeature.Trim(), customBackgroundTools,
            useAdvancedRules ? "" : customBackgroundGear.Trim(), useAdvancedRules ? 0 : Math.Clamp(customBackgroundGold, 0, 9999))
        : null;
    private bool CustomBackgroundReady => CurrentCustomBackground is null || !string.IsNullOrWhiteSpace(customBackgroundName);
    private string origin = "";
    private string culture = "";
    private string cultureTrait = "";
    private string alignment = "";
    private BaseAbilityScore[]? baseScores;
    private bool hasVisitedSkills;
    private AbilityBonuses? abilityBonuses;
    private string[]? featureSkills;
    private string[] featureExpertise = [];
    private int[]? featureScores;
    private int[]? combatScores;
    private string[] combatFeats = [];
    private string[] knownLanguages = [];
    private CharacterProficiencies? proficiencies;
    private Dictionary<string, string> levelOneChoices = [];
    private bool hasVisitedEquipment;
    private CharacterFeatures? featStep;
    private LevelOneFeatures? levelOneStep;
    private CharacterSpellcasting? spellcastingStep;
    private StartingEquipment? equipmentStep;
    private AbilityScores? scoresStep;
    private CharacterSkills? skillsStep;
    private CharacterReviewData? review;
    private bool editingReview;
    private ReviewIssue[] editConflicts = [];
    private enum ReviewRefresh { None, ScoresAndSkills, Features, Validate }
    private ReviewRefresh reviewRefresh;

    private void BeginReviewEdit(int target)
    {
        editingReview = true;
        editConflicts = [];
        step = target;
    }

    private void SaveReviewChanges()
    {
        if (!editingReview || reviewRefresh != ReviewRefresh.None)
            return;

        ValidateDetails();
        if (scoresStep?.GetScores() is not { } scores)
        {
            ShowEditConflicts([new(3, "Complete your ability score assignments.")]);
            return;
        }

        baseScores = scores;
        reviewRefresh = ReviewRefresh.ScoresAndSkills;
    }

    // Let mounted steps receive updated parameters before reading back their choices.
    protected override void OnAfterRender(bool firstRender)
    {
        if (openInfo is { } info && info.Step != step)
            CloseInfo();

        switch (reviewRefresh)
        {
            case ReviewRefresh.ScoresAndSkills:
                if (skillsStep is not null)
                    (featureSkills, featureExpertise) = skillsStep.GetSelection();
                featureScores = abilityBonuses?.GetTotals();
                knownLanguages = proficiencies?.KnownLanguages() ?? [];
                reviewRefresh = ReviewRefresh.Features;
                break;
            case ReviewRefresh.Features:
                if (featStep is not null)
                    (combatScores, combatFeats) = featStep.GetSelection();
                levelOneChoices = levelOneStep?.GetSelection() ?? [];
                reviewRefresh = ReviewRefresh.Validate;
                break;
            case ReviewRefresh.Validate:
                reviewRefresh = ReviewRefresh.None;
                var issues = ReviewIssues();
                var detailsChanged = review is not null && (review.Advanced != useAdvancedRules ||
                    review.ClassName != className || review.Archetype != archetype || review.Origin != origin ||
                    review.Background != background || review.CustomBackground != CurrentCustomBackground || review.Culture != culture || review.CultureTrait != cultureTrait ||
                    !review.Books.SequenceEqual(EnabledBookTitles()));
                var conflicts = issues.Where(issue => detailsChanged || review?.Issues.Contains(issue) != true).ToArray();
                if (conflicts.Length > 0)
                    ShowEditConflicts(conflicts);
                else
                {
                    editingReview = false;
                    editConflicts = [];
                    BuildReview(issues);
                }
                break;
            default:
                return;
        }
        StateHasChanged();
    }

    private void ShowEditConflicts(ReviewIssue[] conflicts)
    {
        editConflicts = conflicts;
        step = conflicts[0].Step;
    }

    private string[] EnabledBookTitles() => Sourcebooks.Where(book => selectedBooks.Contains(book.Id))
        .Select(book => book.Title).ToArray();

    private void ShowReview()
    {
        if (editingReview)
            SaveReviewChanges();
        else
            BuildReview(ReviewIssues());
    }

    private ReviewIssue[] ReviewIssues()
    {
        var issues = new List<ReviewIssue>();
        if (SelectedClass is null || !BonusSourceSelected || background.Length == 0 || origin.Length == 0)
            issues.Add(new(2, "Complete your class, origin, and background choices."));
        else if (!CustomBackgroundReady)
            issues.Add(new(2, "Enter a name for your custom background."));
        else if (SelectedClass is { } selectedClass && ClassLevel >= selectedClass.RequiredLevel(useAdvancedRules)
            && archetype.Length == 0)
            issues.Add(new(2, "Choose your level-1 archetype."));
        if (abilityBonuses?.UnassignedBonuses is > 0)
            issues.Add(new(4, "Assign your remaining ability bonuses."));
        if (skillsStep?.RequiredChoices is > 0)
            issues.Add(new(5, "Choose your remaining skill proficiencies."));
        if (proficiencies?.Remaining is > 0)
            issues.Add(new(6, "Choose your remaining proficiencies and languages."));
        if (featStep?.HasIncompleteChoices() == true)
            issues.Add(new(7, "Review remaining feat, expertise, or specialty choices."));
        if (levelOneStep?.Remaining is > 0)
            issues.Add(new(8, "Choose your remaining level-1 features."));
        if (spellcastingStep?.HasUnusedChoices() == true)
            issues.Add(new(9, "Review your unused spell or maneuver choices."));
        if (equipmentStep?.ToReview().Issue is { } equipmentIssue)
            issues.Add(new(10, equipmentIssue));
        return issues.ToArray();
    }

    private void BuildReview(ReviewIssue[] issues)
    {
        if (baseScores is null || combatScores is null || equipmentStep is null || spellcastingStep is null ||
            featStep is null || levelOneStep is null || abilityBonuses is null || proficiencies is null)
            return;

        var equipment = equipmentStep.ToReview();

        var skills = (featureSkills ?? []).Concat(featStep.ExtraSkills()).ToList();
        if (levelOneChoices.GetValueOrDefault("sacred-call") == "Clerical Charisma")
            skills.Add(levelOneChoices.GetValueOrDefault("sacred-call-skill", "Performance"));
        var expertise = featureExpertise.Concat(featStep.ExpertiseChoices()).ToList();
        if (levelOneChoices.TryGetValue("canny", out var canny))
            expertise.Add(canny);

        var languages = proficiencies.KnownLanguages().Concat(levelOneChoices
            .Where(choice => choice.Key.StartsWith("language-") && choice.Value != "No language granted")
            .Select(choice => choice.Value));
        var armor = proficiencies.SelectedProficiencies(ProficiencyRules.Kind.Armor);
        armor = levelOneChoices.GetValueOrDefault("defensive-blessing") switch
        {
            "Sacred Archery" => [.. armor, "Light armor", "Medium armor"],
            "Spirit Soldier" => [.. armor, "Light armor", "Medium armor", "Shields"],
            _ => armor
        };
        var weapons = proficiencies.SelectedProficiencies(ProficiencyRules.Kind.Weapons);
        if (levelOneChoices.GetValueOrDefault("defensive-blessing") == "Sacred Archery")
            weapons = [.. weapons, "Ranged martial weapons"];

        review = new(characterName.Trim(), useAdvancedRules, className, Progression.CharacterLevel, ClassLevel,
            Progression.CasterLevel, Progression.PactMagicLevel, archetype, origin, background, culture, cultureTrait,
            alignment, EnabledBookTitles(),
            baseScores, combatScores, skills.Distinct().Order().ToArray(), expertise.Distinct().Order().ToArray(),
            featStep.Specialties(), proficiencies.SelectedProficiencies(ProficiencyRules.Kind.SavingThrows).Concat(featStep.ExtraSaves()).Distinct().ToArray(),
            armor.Distinct().Order().ToArray(), weapons, proficiencies.SelectedProficiencies(ProficiencyRules.Kind.Tools),
            languages.Distinct().Order().ToArray(), combatFeats, LevelOneRules.Automatic(useAdvancedRules, className),
            levelOneStep.ReviewChoices(), spellcastingStep.ToReview(), equipment, issues, CustomBackground: CurrentCustomBackground);
        review = SubclassFeatureRules.ApplyGrants(review, null);
        ResetAdvancement();
        step = 11;
    }

    private void ShowStartingEquipment()
    {
        hasVisitedEquipment = true;
        step = 10;
    }

    private string[] FeatProficiencies() => proficiencies is null ? [] :
        proficiencies.SelectedProficiencies(ProficiencyRules.Kind.Armor)
            .Concat(proficiencies.SelectedProficiencies(ProficiencyRules.Kind.Weapons))
            .Concat(proficiencies.SelectedProficiencies(ProficiencyRules.Kind.Tools)).ToArray();

    private void ShowLevelOneFeatures((int[] Scores, string[] Feats) selection)
    {
        combatScores = selection.Scores;
        combatFeats = selection.Feats;
        knownLanguages = proficiencies?.KnownLanguages() ?? [];
        step = 8;
    }

    private void ShowCombatOptions(Dictionary<string, string> selection)
    {
        levelOneChoices = selection;
        step = 9;
    }

    private void ShowProficiencies((string[] Skills, string[] Expertise) selection)
    {
        if (abilityBonuses is null)
            return;

        featureSkills = selection.Skills;
        featureExpertise = selection.Expertise;
        featureScores = abilityBonuses.GetTotals();
        hasVisitedSkills = true;
        step = 6;
    }

    private void BackFromSkills()
    {
        hasVisitedSkills = true;
        step = 4;
    }

    private string BonusSource => useAdvancedRules ? background : origin;
    private string[] CultureTraits => SkillRules.CultureTraits(culture);
    private bool BonusSourceSelected => BonusSource.Length > 0 &&
        (!useAdvancedRules || (culture.Length > 0 && (CultureTraits.Length == 0 || cultureTrait.Length > 0)));
    private bool TashasAllowed => selectedBooks.Contains("tashas");

    private void ShowAbilityBonuses(BaseAbilityScore[] scores)
    {
        baseScores = scores;
        step = 4;
    }

    private IEnumerable<CharacterOptions.ClassOptions> AvailableClasses => CharacterOptions.AvailableClasses(useAdvancedRules, selectedBooks);
    private IEnumerable<string> ClassNames => AvailableClasses.Select(option => option.DisplayName(useAdvancedRules));
    private CharacterOptions.ClassOptions? SelectedClass =>
        AvailableClasses.FirstOrDefault(option => option.DisplayName(useAdvancedRules) == className);
    private IEnumerable<string> Archetypes => CharacterOptions.Archetypes(SelectedClass, useAdvancedRules, ClassLevel, selectedBooks)
        .Where(name => name != ElfBladesingerRules.Bladesinging || !ElfBladesingerRules.SwordCoastOnly(selectedBooks) ||
            ElfBladesingerRules.EligibleForSwordCoast(origin));
    private IEnumerable<string> Backgrounds => CharacterOptions.Backgrounds(useAdvancedRules, selectedBooks);
    private IEnumerable<string> Origins => CharacterOptions.Origins(useAdvancedRules, selectedBooks);
    private string ArchetypePrompt => SelectedClass?.RequiredLevel(useAdvancedRules) is int requiredLevel
        ? ClassLevel < requiredLevel ? $"Available at {className} level {requiredLevel}" : "Choose an archetype"
        : "Choose a class first";

    private void ShowDetails()
    {
        ValidateDetails();
        step = 2;
    }

    private void ValidateDetails()
    {
        if (SelectedClass is null)
        {
            className = "";
        }

        if (!Backgrounds.Contains(background))
        {
            background = "";
        }

        if (!Origins.Contains(origin))
        {
            origin = "";
        }

        ValidateArchetype();
    }

    private void ValidateArchetype()
    {
        UpdateProgression();
        if (!Archetypes.Contains(archetype))
        {
            archetype = "";
            UpdateProgression();
        }
    }

    private void UpdateProgression() => Progression = CharacterProgression.Start(className, useAdvancedRules, archetype);

    private void SetSourcebook(string id, bool isSelected)
    {
        if (isSelected)
        {
            selectedBooks.Add(id);
        }
        else
        {
            selectedBooks.Remove(id);
        }
    }

    private bool CanSuggestCharacterName() => CharacterNameSuggestions.CanSuggestName(origin, culture, useAdvancedRules);

    private CharacterNameSuggestions.Part[] nameParts = [];
    private (string Origin, string Culture, bool Advanced) nameSource;
    private bool HasSuggestion => nameParts.Length > 0 && nameSource == (origin, culture, useAdvancedRules);

    private void SuggestCharacterName()
    {
        nameParts = CharacterNameSuggestions.SuggestParts(origin, culture, useAdvancedRules, HasSuggestion ? nameParts : []);
        nameSource = (origin, culture, useAdvancedRules);
        characterName = string.Join(" ", nameParts.Select(part => part.ToString()));
    }

    private void ToggleNameLock(CharacterNameSuggestions.Part part)
    {
        var index = Array.IndexOf(nameParts, part);
        if (index >= 0) nameParts[index] = part with { Locked = !part.Locked };
    }
}
