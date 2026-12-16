using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Sheet;

public partial class CharacterReview
{
    [Inject] private IJSRuntime LayoutJs { get; set; } = default!;
    private static readonly Dictionary<string, string> Blocks = new()
    {
        ["play"] = "Actions and resources",
        ["abilities"] = "Abilities, saves and skills",
        ["gear"] = "Equipment and inventory",
        ["features"] = "Features and traits",
        ["magic"] = "Spells and maneuvers"
    };
    private ElementReference sheetElement;
    private bool fullSheet, wasInCombat, scrollToSheet;
    private bool Focused => Saved?.Play?.InCombat == true && !fullSheet;
    private IEnumerable<string> DisplayOrder => Focused ? layout.OrderBy(key => key != "play") : layout;

    private void SwitchCombatView()
    {
        fullSheet = !fullSheet;
        scrollToSheet = true;
    }

    private (int Bonus, string Note) SaveRoll(Ability ability)
    {
        var play = SheetRecord?.Play;
        var soul = ArtificerSorcererRules.Artificer(Data, play)?.Level >= 20 && Saved is { } artificer
            ? GearState.From(artificer).Attuned.Length : 0;
        var bonus = CharacterStats.Modifier(EffectiveData, ability) + soul + ItemEffectRules.SavingThrow(ItemEffects, ability)
            + (Data.Saves.Contains(ability.ToString()) ? CharacterStats.Proficiency(Data) : 0)
            - (ability == Ability.Dexterity && PlayRules.IsSlowed(play) ? 2 : 0);
        var note = CurrentConditions.AutoFail(ability) ? " · Automatic failure" : Conditions.Roll(
            ability == Ability.Strength && CurrentConditions.Has(RaceSpellRules.EnlargeEffect) ||
            ability == Ability.Dexterity && PlayRules.IsHasted(play),
            (UntrainedArmorPenalty && ability is Ability.Strength or Ability.Dexterity) || CurrentConditions.Save(ability));
        return (bonus, note);
    }

    private string[] layout = Blocks.Keys.ToArray();
    private Guid? loadedLayout;
    private bool storageWarning;
    private string LayoutKey => $"sheet-layout:{Saved?.Id}";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var inCombat = Saved?.Play?.InCombat == true;
        if (scrollToSheet || inCombat && !wasInCombat && !firstRender)
        {
            scrollToSheet = false;
            try { await LayoutJs.InvokeVoidAsync("focusCombatSheet", sheetElement); }
            catch (JSException) { /* The sheet is still usable without scrolling. */ }
        }
        if (!inCombat) fullSheet = false;
        wasInCombat = inCombat;
        if (!inCombat) fullSheet = false;
        if (Saved is null || loadedLayout == Saved.Id) return;
        loadedLayout = Saved.Id;
        try
        {
            var stored = await LayoutJs.InvokeAsync<string?>("localStorage.getItem", LayoutKey);
            layout = (stored ?? "").Split(',').Where(Blocks.ContainsKey).Union(Blocks.Keys).ToArray();
        }
        catch (JSException) { storageWarning = true; }
        StateHasChanged();
    }

    private Task MoveBlock(string key, int offset)
    {
        var next = layout.ToArray();
        var i = Array.IndexOf(next, key);
        var j = i + offset;
        if (j < 0 || j >= next.Length) return Task.CompletedTask;
        (next[i], next[j]) = (next[j], next[i]);
        return ApplyLayout(next);
    }

    private async Task ApplyLayout(string[] order)
    {
        layout = order;
        try { await LayoutJs.InvokeVoidAsync("localStorage.setItem", LayoutKey, string.Join(",", layout)); }
        catch (JSException) { storageWarning = true; }
    }
}
