using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    [Parameter, EditorRequired] public SavedCharacter Character { get; set; } = default!;
    [Parameter] public EventCallback<SavedCharacter> OnChange { get; set; }

    [Parameter] public EventCallback OnPrepareAfterRest { get; set; }

    [Parameter] public bool Focused { get; set; }
    [Parameter] public RenderFragment? CombatSaves { get; set; }

    private bool showLevel, Busy;
    private string status = "";

    private CharacterReviewData Sheet => Character.Sheet;
    private bool EquipmentBlocksCasting => CharacterStats.HasUntrainedArmor(Character);
    private SavedCharacter? calculatedCharacter;
    private CharacterReviewData? calculatedStats;
    private PlayState? calculatedState;

    private void UpdateCalculations()
    {
        if (ReferenceEquals(calculatedCharacter, Character))
            return;

        calculatedStats = EquipmentItems.EffectiveSheet(Character);
        calculatedState = Character.Play ?? PlayState.Start(Sheet);
        calculatedCharacter = Character;
    }

    private CharacterReviewData Stats
    {
        get { UpdateCalculations(); return calculatedStats!; }
    }
    private PlayState State
    {
        get { UpdateCalculations(); return calculatedState!; }
    }

    private Conditions ConditionsNow => new(State);
    private int MaxHp => PlayRules.MaxHp(Stats, State);
    private string[] Resistances => PlayRules.Resistances(Sheet, State).Concat(EquipmentItems.ActiveEffects(Character)
        .Where(effect => effect.Kind == ItemEffectKind.Resistance).Select(effect => effect.Target))
        .Concat(HitPointEffects.AuraProtects(State) ? ["Necrotic"] : []).Distinct().Order().ToArray();
    private string[] ItemDefenses(ItemEffectKind kind) =>
        (TransformationRules.CanUseEquipment(State)
            ? EquipmentItems.ActiveEffects(Character).Where(effect => effect.Kind == kind).Select(effect => effect.Target)
            : [])
        .Concat(kind == ItemEffectKind.Vulnerability ? ItemCurseRules.Vulnerabilities(State) : [])
        .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
    private int ClassLevel(string name) => State.Classes.FirstOrDefault(entry => entry.Name == name)?.Level ?? 0;
    private int Uses(string key) => State.Uses.GetValueOrDefault(key);
    private bool Used(string timing) => timing switch { Action => State.ActionUsed, Bonus => State.BonusUsed, _ => State.ReactionUsed };

    // All play panels use this save boundary. Resolve dependent effects before notifying
    // the parent so the repository never sees a half-applied action.
    private async Task<bool> Commit(PlayState state, string message, CharacterReviewData? sheet = null, SavedCharacter? updated = null,
        bool refillHp = false)
    {
        if (Busy)
            return false;
        Busy = true;
        try
        {
            if (new Conditions(state).NoActions && state.Effects.Any(e => e.Concentration))
            {
                state = state with { Effects = state.Effects.Where(e => !e.Concentration).ToArray() };
                message += " Concentration ended.";
            }
            var next = (updated ?? Character) with { Sheet = sheet ?? Sheet, Play = state, SavedAt = DateTimeOffset.UtcNow };
            var effective = EquipmentItems.EffectiveSheet(next);
            if (refillHp)
                state = state with { HitPoints = PlayRules.MaxHp(effective, state) };
            else if (!ReferenceEquals(state.Effects, State.Effects))
                state = HitPointEffects.Reconcile(State, state, effective);
            // Each successful play transaction saves its own log entry with the new state.
            var entry = new PlayEvent(next.SavedAt, message,
                TransformationRules.CurrentHp(state) - TransformationRules.CurrentHp(State));
            await OnChange.InvokeAsync(next with
            {
                Play = state,
                RecentActivity = [entry, .. (Character.RecentActivity ?? []).Take(59)]
            });
            status = message;
            return true;
        }
        catch (Microsoft.JSInterop.JSException)
        {
            status = "The change could not be saved in this browser. Try again.";
            return false;
        }
        finally
        {
            Busy = false;
        }
    }

    private async Task ApplyLevel((CharacterReviewData Sheet, PlayState State) change)
    {
        var message = $"Advanced to character level {change.Sheet.CharacterLevel}.";
        if (change.Sheet.RefreshOnLevelUp)
            message += " HP and spent resources restored.";
        if (await Commit(change.State, message, change.Sheet))
            showLevel = false;
    }
}
