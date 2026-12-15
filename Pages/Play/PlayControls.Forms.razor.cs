using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private int DruidLevel => ClassLevel("Druid");
    private string DruidArchetype => State.Classes.FirstOrDefault(entry => entry.Name == "Druid")?.Archetype ?? "";
    private bool Skinchanger => Sheet.Advanced && DruidArchetype == "Skinchanger";
    private int WildShapeLimit => Sheet.Advanced ? CharacterStats.Proficiency(Sheet) : DruidLevel >= 20 ? int.MaxValue : 2;
    private string WildShapeEligibility => Sheet.Advanced
        ? $"{(Skinchanger ? $"CR ≤ {Math.Max(1, DruidLevel / 3m):0.##}" : DruidLevel >= 4 ? $"CR ≤ {DruidLevel / 4}" : "CR ≤ ½")} · known beast or plant; enter the temporary HP granted"
        : $"{(DruidArchetype == "Circle of the Moon" ? $"CR ≤ {Math.Max(1, DruidLevel / 3)}" : DruidLevel >= 8 ? "CR ≤ 1" : DruidLevel >= 4 ? "CR ≤ ½" : "CR ≤ ¼")}{(DruidLevel < 4 ? " · no swimming or flying speed" : DruidLevel < 8 ? " · no flying speed" : "")}";

    private ActiveEffect? CurrentForm => TransformationRules.Active(State);
    private bool CanChangeForm => !ConditionsNow.NoActions && (!State.InCombat || State.TurnActive && !State.ActionUsed && !PlayRules.IsLethargic(State) &&
        (!ConditionsNow.OneAction || !State.BonusUsed));
    private string editingForm = "", formName = "", formAttack = "", formDamage = "", formOtherMovement = "",
        formResistances = "", formImmunities = "", formVulnerabilities = "";
    private string selectedPreset = "";
    private CreaturePreset? SelectedPreset => CreatureFormCatalog.Find(selectedPreset);
    private CreaturePreset? CurrentPreset => CreatureFormCatalog.Find(CurrentForm?.Form?.PresetName);
    private IEnumerable<CreaturePreset> AvailablePresets(ActiveEffect effect) => CreatureFormCatalog.All
        .Where(form => CanApplyPreset(form, effect));

    private bool CanApplyPreset(CreaturePreset form, ActiveEffect effect) =>
        CreatureFormCatalog.Eligible(form, effect, Sheet.CharacterLevel, DruidLevel, DruidArchetype) &&
        (!CostsAdditionalWildShape(form, effect) || Uses(TransformationRules.WildShape) < WildShapeLimit);

    private static bool CostsAdditionalWildShape(CreaturePreset form, ActiveEffect effect) =>
        form.Elemental && effect.Name == TransformationRules.WildShape && effect.AdvancedVersion != true;

    private bool useSkinchangerWisdom, formEquipmentUsable;
    private int formAc, formSpeed, formHp, formTemp, formAttackBonus;

    private void EditForm(ActiveEffect effect)
    {
        editingForm = effect.Name;
        selectedPreset = "";
        formName = formAttack = formDamage = formResistances = formImmunities = formVulnerabilities = "";
        formAc = 10;
        formSpeed = 30;
        formHp = 1;
        formTemp = formAttackBonus = 0;
        useSkinchangerWisdom = Skinchanger;
        formEquipmentUsable = false;
        formOtherMovement = "";
    }

    private bool ValidForm(ActiveEffect effect) => SelectedPreset is { } preset ? CanApplyPreset(preset, effect) :
        !string.IsNullOrWhiteSpace(formName) && formAc is >= 0 and <= 99 &&
        formSpeed is >= 0 and <= 999 && formAttackBonus is >= -20 and <= 99 &&
        ((TransformationRules.ReplacesHp(effect) || effect.Name == TransformationRules.MassPolymorph) ? formHp is >= 1 and <= 9999 : formTemp is >= 0 and <= 9999);

    private static string[] FormDamageTypes(string input) => PlayRules.DamageTypes
        .Intersect(input.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase).ToArray();

    private async Task SaveForm(ActiveEffect effect)
    {
        if (!ValidForm(effect) || effect.Form is not null && !CanChangeForm)
            return;
        var advancedWildShape = effect.Name == TransformationRules.WildShape && !TransformationRules.ReplacesHp(effect);
        var preset = SelectedPreset;
        var chosenAc = preset?.ArmorClass ?? formAc;
        var chosenHp = preset?.HitPoints ?? formHp;
        var ac = advancedWildShape ? Math.Max(chosenAc, 12 + DruidLevel / 4) : chosenAc;
        if (advancedWildShape && Skinchanger && useSkinchangerWisdom)
            ac = Math.Max(0, ac + CharacterStats.Modifier(Stats, Ability.Wisdom));
        var hp = effect.Name == TransformationRules.Shapechange && effect.Form is { } old && chosenHp > old.HitPoints
            ? old.HitPoints : chosenHp;
        var attack = preset?.Attacks.FirstOrDefault();
        var form = new CreatureForm(preset?.Name ?? formName.Trim(), ac, preset?.Speed ?? formSpeed,
            advancedWildShape ? 0 : chosenHp, advancedWildShape ? 0 : hp,
            attack?.Name ?? formAttack.Trim(), attack?.Bonus ?? formAttackBonus, attack?.Damage ?? formDamage.Trim(),
            preset?.Resistances ?? FormDamageTypes(formResistances), preset?.Immunities ?? FormDamageTypes(formImmunities),
            preset?.Vulnerabilities ?? FormDamageTypes(formVulnerabilities), formEquipmentUsable,
            preset?.OtherMovement ?? formOtherMovement.Trim(), preset?.Name);
        var state = TransformationRules.SetEffect(State, effect with { Form = form });
        if (advancedWildShape)
        {
            var temporary = preset is null ? formTemp : (int)(Random.Shared.Next(1, 5) *
                Math.Max(1, preset.ChallengeRating) * (Skinchanger ? 2 : 1));
            state = state with { TemporaryHp = Math.Max(state.TemporaryHp, temporary) };
        }
        if (preset is not null && CostsAdditionalWildShape(preset, effect) && WildShapeLimit != int.MaxValue)
            state = state with { Uses = new(state.Uses) { [TransformationRules.WildShape] = Uses(TransformationRules.WildShape) + 1 } };
        if (effect.Form is not null && state.InCombat)
            state = state with { ActionUsed = true, AttacksRemaining = 0 };
        if (await Commit(state, $"Assumed {form.Name}."))
            editingForm = "";
    }

    private static IEnumerable<string> AlterSelfModes(ActiveEffect effect)
    {
        yield return "Change appearance";
        yield return "Swim and breathe underwater";
        foreach (var type in PhbDomainRules.WeaponDamage)
            yield return $"Natural weapon ({type})";
        if (effect.AdvancedVersion != true || effect.CastSlot < 5)
            yield break;
        yield return "Fly";
        yield return "Mask of the Grave";
        foreach (var type in PhbDomainRules.WeaponDamage)
            yield return $"Greater natural weapon ({type})";
    }

    private Task ChooseAlterSelf(ActiveEffect effect, string mode)
    {
        if (!AlterSelfModes(effect).Contains(mode) || effect.AlterSelfMode == mode || effect.AlterSelfMode is not null && !CanChangeForm)
            return Task.CompletedTask;
        var state = TransformationRules.SetEffect(State, effect with { AlterSelfMode = mode });
        if (effect.AlterSelfMode is not null && state.InCombat)
            state = state with { ActionUsed = true, AttacksRemaining = 0 };
        return Commit(state, $"Alter Self · {mode}.");
    }

    private string? AlterSelfAttack()
    {
        var mode = State.Effects.FirstOrDefault(effect => effect.AffectsSelf && effect.Name == TransformationRules.AlterSelf)?.AlterSelfMode;
        if (mode is null || !mode.Contains("weapon (", StringComparison.Ordinal))
            return null;
        var greater = mode.StartsWith("Greater", StringComparison.Ordinal);
        var strength = CharacterStats.Modifier(Stats, Ability.Strength);
        var magic = greater ? 2 : 1;
        return $"{mode} ({CharacterStats.Signed(strength + CharacterStats.Proficiency(Sheet) + magic)} to hit, {(greater ? "2d6" : "1d6")}{CharacterStats.Signed(strength + magic)})";
    }
}
