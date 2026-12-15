using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Sheet;

public partial class CharacterPrint
{
    [Parameter] public Guid Id { get; set; }

    private SavedCharacter? record;
    private CustomSpell[] custom = [];
    private PrintableSpell[] spells = [];
    private (int Level, int Count, string Key)[] slots = [];
    private IJSObjectReference? module;
    private bool loaded, printError, printPending;
    private CharacterReviewData Sheet => record!.Sheet;
    private CharacterReviewData Stats { get; set; } = default!;
    private PlayState State { get; set; } = default!;
    private GearState Gear => GearState.From(record!);
    private CoinPurse Wallet => Sheet.Equipment.Wallet;
    private CharacterStats.Armor? Armor => CharacterStats.OwnedArmor(Sheet).FirstOrDefault(armor => armor.Name == record!.WornArmor);
    private string Shield => GearRules.Shield(record!);
    private RaceSpellRules.Grant[] RaceSpells => RaceSpellRules.For(Sheet.Origin, Sheet.CharacterLevel);
    private ItemEffect[] ItemEffects { get; set; } = [];
    private int SkillBonus(Ability ability, string skill) =>
        CharacterStats.SkillBonus(Stats, ability, skill) + ItemEffectRules.SkillCheck(ItemEffects, skill);
    private IEnumerable<string> ItemDamageTypes(ItemEffectKind kind) =>
        ItemEffects.Where(effect => effect.Kind == kind).Select(effect => effect.Target);
    private CreatureForm? Form => TransformationRules.Active(State)?.Form;
    private int MaxHp => TransformationRules.MaximumHp(State, PlayRules.MaxHp(Stats, State));
    private int Initiative => CharacterStats.Initiative(Stats) + ItemEffectRules.Total(ItemEffects, ItemEffectKind.Initiative);
    private int Speed => PlayRules.HasSelfEffect(State, TransformationRules.GaseousForm) ? 0 :
        PlayRules.StatusSpeed(Form?.Speed ?? EquipmentItems.Speed(record!, Armor), State);
    private int ArmorClass => CharacterStats.DisplayedArmorClass(Stats, Armor, record!.WornArmor, Shield, record);
    private int PactPoints => Sheet.Advanced && State.Classes.FirstOrDefault(entry => entry.Name == "Warlock") is { } warlock
        ? PlayRules.AdvancedPactPoints[warlock.Level] : 0;

    protected override async Task OnParametersSetAsync()
    {
        loaded = false;
        record = null;
        try
        {
            if (await Store.LoadAsync(Id) is not { } saved)
                return;
            record = SavedCharacterPage.ApplyGrants(saved);
            Stats = EquipmentItems.EffectiveSheet(record);
            State = record.Play ?? PlayState.Start(Sheet);
            ItemEffects = EquipmentItems.ActiveEffects(record).ToArray();
            try { custom = await Store.ListCustomSpellsAsync(); }
            catch (JSException) { custom = []; }
            slots = PlayRules.AvailableSpellSlots(Sheet, State).ToArray();
            spells = BuildSpells();
            printPending = true;
        }
        catch (Exception exception) when (exception is JSException or System.Text.Json.JsonException)
        {
            record = null;
        }
        finally { loaded = true; }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!printPending)
            return;
        printPending = false;
        await Print();
    }

    private async Task Print()
    {
        try
        {
            module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./characterPrint.js");
            await module.InvokeVoidAsync("printCharacter");
        }
        catch (JSException)
        {
            printError = true;
            StateHasChanged();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
            await module.DisposeAsync();
    }

    private int SkillExpertise(string skill)
    {
        if (!Sheet.Advanced) return 0;
        var sources = Sheet.Features.Count(choice =>
            (choice.Key == "Expertise Training skill or tool" || choice.Key == "Academic skill") && choice.Value == skill ||
            choice.Key.StartsWith("Skill Trick", StringComparison.OrdinalIgnoreCase) && LevelBenefits.TrickExpertise(choice.Value).Contains(skill));
        return Math.Max(Sheet.Expertise.Contains(skill) ? 1 : 0, sources) +
            (ClericRules.ExpertiseDie(Sheet, skill) is null ? 0 : 1);
    }

    private int Remaining(string key, int maximum) => Math.Max(0, maximum - State.Uses.GetValueOrDefault(key));
    private static string Signed(int value) => CharacterStats.Signed(value);
    private static string Show(string value) => value.Length > 0 ? value : "—";
    private static string Join(IEnumerable<string> names) => string.Join(" · ", names.Where(name => !string.IsNullOrWhiteSpace(name)));

    private sealed record PrintableSpell(string Name, int Level, string Access, string Facts);

    private PrintableSpell[] BuildSpells()
    {
        var books = PlayRules.Books(Sheet);
        var magic = Sheet.Magic;
        var granted = RitualCastingRules.GrantedSpells(Sheet, State).Concat(
            magic.AlwaysPrepared.Concat(magic.GrantedSpells).Select(name =>
                new ReviewSpell(name, custom.FirstOrDefault(spell => spell.Name == name)?.Level ??
                    SpellDetails.LevelFor(name, Sheet.Advanced, books) ?? 0))).DistinctBy(spell => spell.Name).ToArray();
        ChoiceInfo Info(string name) => custom.FirstOrDefault(spell => spell.Name == name)?.ToInfo() ??
            SpellDetails.For(name, null, Sheet.Advanced, books);
        IEnumerable<(ReviewSpell Spell, string Access)> Group(IEnumerable<ReviewSpell> entries, string access) =>
            entries.Select(spell => (spell, access));
        var rituals = magic.Prepared.Concat(magic.Known).Concat(granted)
            .Concat(RitualCastingRules.ExtraCandidates(Sheet, State, custom))
            .Where(spell => spell.Level > 0 && RitualCastingRules.IsRitual(Info(spell.Name)) &&
                RitualCastingRules.CanCast(Sheet, State, spell, granted, custom));
        return Group(magic.Cantrips.Concat(magic.Known), "Known").Concat(Group(magic.Prepared, "Prepared"))
            .Concat(Group(granted, "Granted")).Concat(Group(magic.Spellbook, "In spellbook"))
            .Concat(Group(rituals, "Ritual"))
            .Concat(FeatSpellRules.FreeSpells(Sheet).Select(grant => (grant.Spell,
                $"{grant.Feat} ({Remaining($"feat-spell:{grant.Feat}:{grant.Spell.Name}", 1)}/1 free)")))
            .GroupBy(entry => entry.Spell.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => new PrintableSpell(group.Key, group.First().Spell.Level,
                Join(group.Select(entry => entry.Item2).Distinct()), Join(Info(group.Key).Benefits
                    .Where(fact => new[] { "casting time:", "range:", "components:", "duration:" }
                        .Any(prefix => fact.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))))))
            .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();
    }
}
