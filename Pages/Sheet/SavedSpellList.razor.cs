using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Sheet;

public partial class SavedSpellList
{
    [Parameter, EditorRequired] public SavedCharacter Character { get; set; } = default!;
    [Parameter] public EventCallback<SavedCharacter> OnChange { get; set; }

    [Parameter] public int PreparationRequest { get; set; }

    private int handledPreparationRequest;
    private ElementReference preparationHeading;
    private const string PanelId = "saved-spell-info";
    private ChoiceInfo? openSpell;
    private string? openId;
    private CustomSpell[] customSpells = [];
    private string copyName = "", status = "";
    private bool dirty, busy, restConfirmed;
    private string? editingRing;
    private string storedName = "";
    private int storedLevel = 1;
    private int? storedDc, storedAttack;
    private Ability? storedAbility;

    private void StartStoring(string ring)
    {
        editingRing = ring;
        storedName = status = "";
        storedLevel = 1;
        storedDc = storedAttack = null;
        storedAbility = null;
    }

    private Task AddStored(string ring)
    {
        var name = storedName.Trim();
        var knownName = SpellDetails.NamesFor(Sheet.Advanced, Books).Concat(customSpells.Select(spell => spell.Name))
            .FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));
        var baseLevel = customSpells.FirstOrDefault(spell => spell.Name == knownName)?.Level ??
            SpellDetails.LevelFor(knownName ?? "", Sheet.Advanced, Books);
        var contents = ItemSpellRules.StoredSpells(Character, ring);
        if (knownName is null || baseLevel is null or < 1 || storedLevel < baseLevel || storedLevel > 5 ||
            contents.Sum(entry => entry.Level) + storedLevel > 5 || storedDc is < 1 or > 40 || storedAttack is < -10 or > 30)
        {
            status = "Choose a spell of levels 1–5, enter a valid slot level and casting stats, and stay within the ring’s 5-level capacity.";
            return Task.CompletedTask;
        }
        return SaveStored(ring, [.. contents, new(knownName, storedLevel, storedDc, storedAttack, storedAbility)]);
    }

    private async Task SaveStored(string ring, StoredItemSpell[] contents)
    {
        if (busy || Sheet.Equipment.Items.Count(item => item == ring) != 1)
            return;
        busy = true;
        try
        {
            await OnChange.InvokeAsync(ItemSpellRules.UpdateStored(Character, ring, contents));
            status = "Ring contents saved.";
            editingRing = null;
        }
        catch (Microsoft.JSInterop.JSException)
        {
            status = "The ring could not be updated. Review the latest sheet and try again.";
        }
        finally { busy = false; }
    }

    private async Task SetElementalUnlock(string ring, bool unlocked)
    {
        if (busy || !Sheet.Equipment.Items.Contains(ring)) return;
        busy = true;
        try
        {
            var uses = new Dictionary<string, int>(State.Uses);
            var key = ItemSpellRules.ElementalUnlockKey(ring);
            if (unlocked) uses[key] = 1;
            else uses.Remove(key);
            await OnChange.InvokeAsync(Character with { Play = State with { Uses = uses } });
        }
        catch (Microsoft.JSInterop.JSException)
        {
            status = "The ring could not be updated. Review the latest sheet and try again.";
        }
        finally { busy = false; }
    }
    private readonly HashSet<string> selected = [];
    private CharacterReviewData Sheet => Character.Sheet;
    private PlayState State => Character.Play ?? PlayState.Start(Sheet);
    private ReviewMagic Magic => Sheet.Magic;
    private HashSet<string> Books => PlayRules.Books(Sheet);
    private PlayedClass? Wizard => State.Classes.FirstOrDefault(entry => entry.Name == "Wizard");
    private PlayedClass? PreparationClass => SpellcastingRules.PreparationClass(Sheet, State);
    private SpellcastingRules.Profile? Preparation => PreparationClass is { } entry ? Profile(entry) : null;
    private string favoriteName = "";
    private string[] Favorites => Sheet.FavoriteSpells ?? [];

    private ReviewSpell[] GrantedSpells
    {
        get
        {
            var grants = RitualCastingRules.GrantedSpells(Sheet, State);
            return grants.Concat(Magic.AlwaysPrepared.Concat(Magic.GrantedSpells).Except(grants.Select(spell => spell.Name))
                .Select(name => new ReviewSpell(name, SpellDetails.LevelFor(name, Sheet.Advanced, Books) ??
                    customSpells.FirstOrDefault(spell => spell.Name == name)?.Level ?? -1)))
                .DistinctBy(spell => spell.Name).ToArray();
        }
    }

    private ReviewSpell[] FavoriteEligible => Candidates.Concat(Magic.Prepared).Concat(Magic.Known).Concat(Magic.Spellbook)
        .Concat(GrantedSpells).Where(spell => spell.Level > 0).DistinctBy(spell => spell.Name)
        .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();

    private ReviewSpell[] FavoriteOptions => FavoriteEligible.Where(spell => !Favorites.Contains(spell.Name)).ToArray();

    private sealed record LevelCard(int Level, (int Level, int Count, string Key)[] Slots,
        string[] Prepared, string[] Granted, string[] Known, string[] Favorites, string[] Rituals);

    private LevelCard[] BuildCards(ReviewSpell[] candidates, HashSet<string> eligibleToPrepare)
    {
        var granted = GrantedSpells;
        var prepared = dirty ? Magic.Prepared.Where(spell => !eligibleToPrepare.Contains(spell.Name))
            .Concat(candidates.Where(spell => selected.Contains(spell.Name))).ToArray() : Magic.Prepared;
        var favorites = FavoriteEligible.Where(spell => Favorites.Contains(spell.Name)).ToArray();
        var rituals = Magic.Prepared.Concat(Magic.Known).Concat(granted)
            .Concat(RitualCastingRules.ExtraCandidates(Sheet, State, customSpells))
            .Where(spell => spell.Level > 0).DistinctBy(spell => spell.Name)
            .Where(spell => RitualCastingRules.IsRitual(Describe(spell.Name)) &&
                RitualCastingRules.CanCast(Sheet, State, spell, granted, customSpells)).ToArray();
        var slots = PlayRules.AvailableSpellSlots(Sheet, State).ToArray();

        static string[] Names(ReviewSpell[] spells, int level) => spells.Where(spell => spell.Level == level)
            .Select(spell => spell.Name).Distinct().Order().ToArray();
        return slots.Select(slot => slot.Level).Concat(prepared.Concat(granted).Concat(Magic.Known).Concat(favorites).Concat(rituals)
            .Select(spell => spell.Level)).Where(level => level > 0).Distinct().Order()
            .Select(level => new LevelCard(level, slots.Where(slot => slot.Level == level).ToArray(),
                Names(prepared, level), Names(granted, level), Names(Magic.Known, level), Names(favorites, level), Names(rituals, level)))
            .ToArray();
    }

    private async Task FocusPreparation() => await preparationHeading.FocusAsync();

    private async Task AddFavorite()
    {
        if (await UpdateFavorite(favoriteName, true))
            favoriteName = "";
    }

    private Task<bool> UpdateFavorite(string name, bool add) =>
        add && !FavoriteOptions.Any(spell => spell.Name == name) ? Task.FromResult(false) :
        Save(Sheet with { FavoriteSpells = add ? [.. Favorites, name] : Favorites.Where(spell => spell != name).ToArray() },
            add ? $"{name} added to favorites." : $"{name} removed from favorites.");

    private int WizardMaxLevel => Wizard is { } entry ? Profile(entry)?.MaxSpellLevel ?? 0 : 0;
    private SpellCatalog.Spell[] WizardCatalog => CatalogFor("Wizard");
    private SpellCatalog.Spell[] Copyable => WizardCatalog.Where(spell => spell.Level > 0 && spell.Level <= WizardMaxLevel &&
        !Magic.Spellbook.Any(known => known.Name == spell.Name)).ToArray();
    private int PreparationLimit => Preparation is { } profile ? Math.Max(1,
        profile.PreparationLevel + CharacterStats.Modifier(Sheet, profile.Ability)) : 0;
    private SpellcastingRules.Profile? Profile(PlayedClass entry) =>
        SpellcastingRules.For(Sheet.Advanced, entry.Name, entry.Archetype, entry.Level);

    private SpellCatalog.Spell[] CatalogFor(string className)
    {
        var canonical = CharacterOptions.Classes.FirstOrDefault(option => option.DisplayName(Sheet.Advanced) == className)?.Name ?? className;
        return SpellCatalog.For(className, Sheet.Advanced, Books).Concat(customSpells.Where(spell => spell.Classes.Contains(canonical))
            .Select(spell => new SpellCatalog.Spell(spell.Name, spell.Level, "Custom setting")))
            .DistinctBy(spell => spell.Name, StringComparer.OrdinalIgnoreCase).OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();
    }

    private ReviewSpell[] Candidates => Preparation is not { } profile ? [] :
        (profile.Selection == SpellcastingRules.SpellSelection.Spellbook ? Magic.Spellbook :
             CatalogFor(profile.SpellList).Select(spell => new ReviewSpell(spell.Name, spell.Level)))
        .Where(spell => spell.Level > 0 && spell.Level <= profile.MaxSpellLevel && !Magic.AlwaysPrepared.Contains(spell.Name))
        .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();

    private PickerOption[] PreparationOptions => Candidates
        .Select(spell => new PickerOption(spell.Name, $"· level {spell.Level}", spell.Level)).ToArray();

    protected override async Task OnInitializedAsync()
    {
        try { customSpells = await Store.ListCustomSpellsAsync(); }
        catch (JSException) { status = "Custom spell details couldn’t be loaded."; }
    }

    protected override void OnParametersSet()
    {
        if (!dirty)
        {
            selected.Clear();
            selected.UnionWith(Magic.Prepared.Where(spell => Candidates.Any(candidate => candidate.Name == spell.Name)).Select(spell => spell.Name));
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (PreparationRequest == 0 || PreparationRequest == handledPreparationRequest || PreparationClass is null)
            return;
        handledPreparationRequest = PreparationRequest;
        restConfirmed = true;
        await preparationHeading.FocusAsync();
        StateHasChanged();
    }

    private ChoiceInfo Describe(string name) => customSpells.FirstOrDefault(spell => spell.Name == name)?.ToInfo()
         ?? SpellDetails.For(name, null, Sheet.Advanced, Books);

    private Task ToggleInfo(string id, Func<ChoiceInfo> describe)
    {
        if (openId == id) CloseInfo();
        else { openId = id; openSpell = describe(); }
        return InvokeAsync(StateHasChanged);
    }

    private void CloseInfo() { openId = null; openSpell = null; }

    private void TogglePreparation((string Name, bool Checked) choice)
    {
        if (!choice.Checked)
            selected.Remove(choice.Name);
        else if (selected.Count < PreparationLimit && Candidates.Any(spell => spell.Name == choice.Name))
            selected.Add(choice.Name);
        dirty = true;
    }

    private async Task SavePreparation()
    {
        var candidates = Candidates;
        if (State.InCombat || !restConfirmed || selected.Count > PreparationLimit || selected.Any(name => !candidates.Any(spell => spell.Name == name)))
            return;
        var prepared = Magic.Prepared.Where(spell => !candidates.Any(candidate => candidate.Name == spell.Name))
            .Concat(candidates.Where(spell => selected.Contains(spell.Name))).DistinctBy(spell => spell.Name)
            .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();
        if (await Save(Sheet with { Magic = Magic with { Prepared = prepared } }, "Prepared spells updated."))
        {
            dirty = false;
            restConfirmed = false;
        }
    }

    private async Task Copy()
    {
        var spell = WizardCatalog.FirstOrDefault(option => option.Name == copyName && option.Level > 0 && option.Level <= WizardMaxLevel);
        if (State.InCombat || spell is null || Magic.Spellbook.Any(option => option.Name == spell.Name))
            return;
        var book = Magic.Spellbook.Append(new(spell.Name, spell.Level)).OrderBy(option => option.Level).ThenBy(option => option.Name).ToArray();
        if (await Save(Sheet with { Magic = Magic with { Spellbook = book } }, $"{spell.Name} recorded in your spellbook."))
            copyName = "";
    }

    private async Task<bool> Save(CharacterReviewData updated, string message)
    {
        if (busy) return false;
        busy = true;
        try
        {
            await OnChange.InvokeAsync(Character with { Sheet = updated, SavedAt = DateTimeOffset.UtcNow });
            status = message;
            return true;
        }
        catch (JSException)
        {
            status = "Spell changes couldn’t be saved in this browser.";
            return false;
        }
        finally { busy = false; }
    }
}
