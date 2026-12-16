using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Sheet;

public partial class CharacterReview
{
    [Parameter, EditorRequired] public CharacterReviewData Data { get; set; } = default!;
    [Parameter] public EventCallback<int> OnEdit { get; set; }
    [Parameter] public EventCallback OnBack { get; set; }
    [Parameter] public SavedCharacter? Saved { get; set; }
    [Parameter] public SavedCharacter? Draft { get; set; }
    [Parameter] public EventCallback<SavedCharacter> OnAdvance { get; set; }
    [Parameter] public string AdvanceLabel { get; set; } = "";
    private SavedCharacter? SheetRecord => Saved ?? Draft;
    private bool UntrainedArmorPenalty => TransformationRules.CanUseEquipment(SheetRecord?.Play) &&
        CharacterStats.HasUntrainedArmor(Data, EquippedArmor, shield);
    [Parameter] public EventCallback<SavedCharacter> OnSheetChange { get; set; }
    [Parameter] public Func<CoinDenomination, long, Task<string?>>? DepositCoins { get; set; }
    [Parameter] public Func<string, int, Task<string?>>? MoveToGroup { get; set; }
    [Parameter] public bool SpellbookOpen { get; set; }
    [Parameter] public EventCallback<Dictionary<string, Play.CastingStatus>> StatusChanged { get; set; }
    [Parameter] public EventCallback OnPrepareAfterRest { get; set; }

    private readonly Guid saveId = Guid.NewGuid();
    private bool saving;
    private bool saveFailed;
    private string armorName = "";
    private string shield = "";
    private CharacterStats.Armor[] OwnedArmor => CharacterStats.OwnedArmor(Data).ToArray();
    private string[] OwnedShields => CharacterStats.OwnedShields(Data).ToArray();
    private (string Group, string Value)? openExplanation;

    private bool showRollMath;
    private static string Adjustment(string name, int value) => value == 0 ? "" : $" · {name} {CharacterStats.Signed(value)}";
    private Conditions CurrentConditions => new(SheetRecord?.Play);
    private int PassiveAdjustment => CurrentConditions.Check(Ability.Wisdom) ? -5 : 0;
    private bool HasTwilightShroud => TwilightDomainRules.HasShroud(Data, SheetRecord?.Play);
    private string? TemporaryProficiency => SheetRecord?.Play?.Effects.FirstOrDefault(effect => effect.Name == "Knowledge of the Ages" && effect.AffectsSelf)?.GrantedProficiency;
    private int SheetSkillBonus(Ability ability, string skill) => CharacterStats.SkillBonus(EffectiveData, ability, skill) + ItemEffectRules.SkillCheck(ItemEffects, skill) +
        (TemporaryProficiency == skill && !Data.Skills.Contains(skill) && !Data.Expertise.Contains(skill) ? CharacterStats.Proficiency(Data) : 0);
    private CharacterReviewData EffectiveData = default!;
    private ItemEffect[] ItemEffects = [];
    private CreatureForm? CurrentCreatureForm => TransformationRules.Active(SheetRecord?.Play)?.Form;
    private int WalkingSpeed => PlayRules.HasSelfEffect(SheetRecord?.Play, TransformationRules.GaseousForm) ? 0 : PlayRules.StatusSpeed(CurrentCreatureForm?.Speed ?? (Saved is { } character
        ? EquipmentItems.Speed(character, EquippedArmor) : CharacterStats.Speed(Data, EquippedArmor)), SheetRecord?.Play);
    private CharacterStats.Armor? EquippedArmor => OwnedArmor.FirstOrDefault(armor => armor.Name == armorName);

    protected override void OnInitialized()
    {
        if (SheetRecord is { } saved)
        {
            shield = GearRules.Shield(saved);
            armorName = OwnedArmor.Any(armor => armor.Name == saved.WornArmor) ? saved.WornArmor : "";
            return;
        }

        shield = OwnedShields.Where(item => CharacterStats.ShieldProficient(Data, item))
            .OrderByDescending(item => CharacterStats.ArmorClass(Data, null, item)).FirstOrDefault() ?? "";
        armorName = OwnedArmor.Where(armor => CharacterStats.ArmorProficient(Data, armor))
            .Where(armor => CharacterStats.ArmorClass(Data, armor, shield) > CharacterStats.ArmorClass(Data, null, shield))
            .OrderByDescending(armor => CharacterStats.ArmorClass(Data, armor, shield)).FirstOrDefault()?.Name ?? "";
    }

    protected override void OnParametersSet()
    {
        featureSections = BuildFeatureSections();
        // Compute the equipment snapshot once per parameter update, shared by every roll on the sheet.
        ItemEffects = Saved is null ? [] : EquipmentItems.ActiveEffects(Saved).ToArray();
        EffectiveData = Saved is null ? Data : EquipmentItems.EffectiveSheet(Saved, ItemEffects);
        if (SheetRecord is { } saved)
        {
            armorName = saved.WornArmor;
            shield = GearRules.Shield(saved);
        }

        if (!OwnedShields.Contains(shield))
            shield = "";
        if (!OwnedArmor.Any(armor => armor.Name == armorName))
            armorName = "";
    }

    private async Task SaveAsync()
    {
        if (saving)
            return;

        saving = true;
        saveFailed = false;
        try
        {
            var character = Draft is { } draft
                ? draft with { SavedAt = DateTimeOffset.UtcNow, WornArmor = armorName, WieldedShield = shield }
                : new SavedCharacter(CharacterStore.SchemaVersion, saveId, DateTimeOffset.UtcNow, Data, armorName, shield);
            if (OnAdvance.HasDelegate)
            {
                await OnAdvance.InvokeAsync(character);
                return;
            }

            await CharacterStore.SaveAsync(character);
            Navigation.NavigateTo($"characters/{character.Id:D}");
        }
        catch (JSException)
        {
            saveFailed = true;
        }
        finally
        {
            saving = false;
        }
    }
}
