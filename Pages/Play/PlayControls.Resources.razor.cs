using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private int resourceLimit = 1;
    private string resourceName = "", resourceTiming = Action, resourceRecharge = "Short rest";
    private bool resourceProficiency;
    private CustomSpell[] customSpells = [];
    private TrackedResource[] TrackedResources => State.Resources ?? [];
    private int Limit(TrackedResource resource) => resource.UseProficiencyBonus ? CharacterStats.Proficiency(Sheet) : resource.Maximum;
    private static string ResourceKey(TrackedResource resource) => $"tracked:{resource.Name}";
    private int Remaining(TrackedResource resource) => Math.Max(0, Limit(resource) - Uses(ResourceKey(resource)));

    protected override async Task OnInitializedAsync()
    {
        try { customSpells = await Store.ListCustomSpellsAsync(); statusSpellNames.Clear(); }
        catch (Microsoft.JSInterop.JSException) { status = "Custom spell information couldn’t be loaded."; }
    }

    private Task AddResource()
    {
        var name = resourceName.Trim();
        if (TrackedResources.Any(resource => resource.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            status = "A resource with that name is already tracked.";
            return Task.CompletedTask;
        }
        var resource = new TrackedResource(name, resourceTiming, resourceLimit, resourceProficiency, resourceRecharge);
        resourceName = "";
        return Commit(State with { Resources = [.. TrackedResources, resource] }, $"{name} added to {resource.Timing}.");
    }

    private Task RemoveResource(TrackedResource resource)
    {
        var uses = new Dictionary<string, int>(State.Uses);
        uses.Remove(ResourceKey(resource));
        return Commit(State with { Resources = TrackedResources.Where(item => item != resource).ToArray(), Uses = uses },
            $"{resource.Name} tracker removed.");
    }

    private sealed record ChargedItem(string Name, MagicItemCharges.Pool Pool, string? Description,
        bool CatalogManaged, bool VariableCapacity = false);

    private string chargeItem = "";
    private int chargeCapacity = 1, chargeAmount = 1;
    private bool showOtherChargeItems;
    private void ResetChargeEntry()
    {
        chargeCapacity = Math.Max(1, Uses(MagicItemCharges.CustomPoolKey(chargeItem)));
        chargeAmount = 1;
    }

    private ChargedItem[] ChargedItems => Sheet.Equipment.Items.Distinct()
        .Select(ChargeInfo).OfType<ChargedItem>().ToArray();
    private bool HasOtherChargeItems => Sheet.Equipment.Items.Any(name =>
        MagicItemCharges.CatalogDescription(name) is not null || EquipmentItems.Find(Sheet, name)?.Kind == ItemKind.MagicItem);

    private ChargedItem? ChargeInfo(string name)
    {
        if (Uses(ItemSpellRules.IndependentItemPrefix(name) + "manual:Magic lost") > 0)
            return null;
        var definition = EquipmentItems.Find(Sheet, name);
        var catalogDescription = MagicItemCharges.CatalogDescription(name);
        var description = catalogDescription ?? definition?.Description;
        if (definition?.Activation is { Charges: > 0 } activation)
        {
            var dawn = activation.DawnDie > 0;
            return new(name, new(activation.Charges, dawn ? MagicItemCharges.Recharge.Dawn : MagicItemCharges.Recharge.Manual,
                dawn ? 1 : 0, activation.DawnDie, activation.DawnBonus), description, dawn);
        }
        if (MagicItemCharges.For(name) is { } pool)
            return pool.Capacity > 0 ? new(name, pool, description, true) :
                new(name, pool with { Capacity = Uses(MagicItemCharges.CustomPoolKey(name)) }, description, true, VariableCapacity: true);
        var configuredCapacity = Uses(MagicItemCharges.CustomPoolKey(name));
        if (configuredCapacity > 0 || (showOtherChargeItems && (catalogDescription is not null || definition?.Kind == ItemKind.MagicItem)) ||
            (description is not null && MagicItemCharges.HasSpecialUses(description)))
            return new(name, new(configuredCapacity, MagicItemCharges.Recharge.Manual, 0, 0, 0),
                description, true, VariableCapacity: true);
        return null;
    }

    private int ItemChargesRemaining(ChargedItem item) =>
        Math.Max(0, item.Pool.Capacity - Uses(EquipmentItems.ChargeKey(item.Name)));

    private IEnumerable<MagicItemCharges.Recharge> ItemRechargeEvents => ChargedItems
        .Select(entry => entry.Pool.Event).Where(moment => moment is MagicItemCharges.Recharge.Dawn or MagicItemCharges.Recharge.Dusk or MagicItemCharges.Recharge.Moonrise)
        .Concat(ItemSpellRules.Sources(Character).Any(source => ItemSpellRules.RechargesAtDawn(source.Key)) ? [MagicItemCharges.Recharge.Dawn] : [])
        .Concat(DawnReminder ? [MagicItemCharges.Recharge.Dawn] : [])
        .Distinct().Order();

    private bool DawnReminder => Character.Reminders?.Any(r => r.Enabled && r.Trigger == ReminderTrigger.Dawn) == true;

    private bool HasItemRecharge(MagicItemCharges.Recharge moment) =>
        moment == MagicItemCharges.Recharge.Dawn && DawnReminder || ChargedItems.Any(entry =>
        entry.Pool.Event == moment && Uses(EquipmentItems.ChargeKey(entry.Name)) > 0) ||
        moment == MagicItemCharges.Recharge.Dawn && State.Uses.Any(entry => ItemSpellRules.RechargesAtDawn(entry.Key) && entry.Value > 0);

    private Task ConfigureChargePool(ChargedItem item) =>
        item.VariableCapacity && chargeCapacity >= 1 && chargeCapacity <= VariableChargeMaximum(item.Name) &&
        chargeCapacity >= Uses(EquipmentItems.ChargeKey(item.Name))
            ? Commit(State with { Uses = new(State.Uses) { [MagicItemCharges.CustomPoolKey(item.Name)] = chargeCapacity } },
                $"{item.Name} charge pool set to {chargeCapacity}.")
            : Task.CompletedTask;

    private static int VariableChargeMaximum(string item) => ItemSpellRules.CatalogName(item) switch
    {
        "Wand of the Scribe" => 6,
        "Luck Blade" => 3,
        _ => 9999
    };

    private Task RecordItemCharges(ChargedItem item, bool spend)
    {
        var key = EquipmentItems.ChargeKey(item.Name);
        var spent = Uses(key);
        if (chargeAmount < 1 || chargeAmount > (spend ? ItemChargesRemaining(item) : spent))
            return Task.CompletedTask;
        var uses = new Dictionary<string, int>(State.Uses) { [key] = spent + (spend ? chargeAmount : -chargeAmount) };
        return Commit(State with { Uses = uses }, $"{item.Name} · {(spend ? "spent" : "recovered")} {chargeAmount}.");
    }

    private Task RechargeItems(MagicItemCharges.Recharge moment)
    {
        if (Busy || State.InCombat || moment == MagicItemCharges.Recharge.Manual || !HasItemRecharge(moment))
            return Task.CompletedTask;
        var uses = new Dictionary<string, int>(State.Uses);
        var results = new List<string>();
        if (moment == MagicItemCharges.Recharge.Dawn)
        {
            var renewed = uses.Keys.Where(ItemSpellRules.RechargesAtDawn).ToArray();
            foreach (var key in renewed) uses.Remove(key);
            if (renewed.Length > 0) results.Add("Per-spell item uses renewed");
        }
        foreach (var item in ChargedItems.Where(entry => entry.Pool.Event == moment))
        {
            var key = EquipmentItems.ChargeKey(item.Name);
            var spent = Uses(key);
            if (spent <= 0) continue;
            var roll = item.Pool.Roll();
            var restored = Math.Min(spent, roll);
            uses[key] = spent - restored;
            results.Add($"{item.Name} regained {restored}, {item.Pool.Capacity - uses[key]}/{item.Pool.Capacity} charges");
        }
        return Commit(State with { Uses = uses }, results.Count == 0 ? $"{moment} recorded." : $"{moment} · {string.Join(" · ", results)}.",
            trigger: moment == MagicItemCharges.Recharge.Dawn ? ReminderTrigger.Dawn : null);
    }

    private record Pool(string Key, string Name, int Left, int Max, string Reset);
    private IEnumerable<Pool> ResourcePools()
    {
        Pool Counter(string key, int max, string reset, string? name = null) =>
            new(key, name ?? key, Math.Max(0, max - Uses(key)), max, reset);
        const string shortRest = "Short or long rest", longRest = "Long rest";
        foreach (var pool in RestRules.HitDice(Sheet, State))
            yield return new($"hit:{pool.Sides}", $"Hit dice · d{pool.Sides}", pool.Available, pool.Maximum, longRest);
        if (SorceryMaximum > 0) yield return Counter(SorceryKey, SorceryMaximum, longRest, "Sorcery points");
        if (ClericRules.ChannelUses(ClericLevel) is > 0 and var channel)
            yield return Counter(SubclassFeatureRules.ChannelDivinity, channel, shortRest);
        if (DruidLevel >= 2) yield return Counter(TransformationRules.WildShape, WildShapeLimit, Sheet.Advanced ? longRest : shortRest);
        if (BardLevel > 0) yield return Counter(InspirationKey, InspirationLimit, BardLevel >= 5 ? shortRest : longRest, "Bardic Inspiration");
        if (LayOnHandsLimit > 0) yield return Counter(LayOnHandsKey, LayOnHandsLimit, longRest, "Lay on Hands");
        if (FocusLimit > 0) yield return Counter(FocusKey, FocusLimit, shortRest);
        if (Wizard is not null) yield return Counter(RecoveryKey, 1, longRest, "Arcane Recovery");
        if (ArtificerSorcererRules.Artificer(Sheet, State) is { Level: >= 7 })
            yield return Counter("Flash of Genius", Math.Max(1, CharacterStats.Modifier(Stats, Ability.Intelligence)), longRest);
        foreach (var item in ChargedItems.Where(item => item.Pool.Capacity > 0))
            yield return new(EquipmentItems.ChargeKey(item.Name), item.Name, ItemChargesRemaining(item), item.Pool.Capacity, item.Pool.RechargeText);
        foreach (var resource in TrackedResources)
            yield return new(ResourceKey(resource), resource.Name, Remaining(resource), Limit(resource), resource.Recharge);
        foreach (var (level, count, key) in Slots())
        {
            var pact = key.StartsWith("pact:");
            yield return Counter(key, count, pact ? shortRest : longRest, $"{(pact ? "Pact" : "Spell")} slots · {level}");
        }
        if (Sheet.Advanced && ClassLevel("Warlock") is var warlock && warlock > 0)
            yield return Counter("pact-points", PlayRules.AdvancedPactPoints[warlock], shortRest, "Pact points");
        if (SupplementalDomain is (SupplementalClericDomains.Order, >= 6))
            yield return Counter(SupplementalClericDomains.Embodiment, Math.Max(1, CharacterStats.Modifier(Stats, Ability.Wisdom)), longRest);
        // Read feature pools directly. Building the entire action menu here would also
        // enumerate every spell and upcast on each render, even with the summary closed.
        if (RageLimit is > 0 and var rage) yield return Counter("Rage", rage, longRest);
        if (ActionSurgeLimit is > 0 and var surge) yield return Counter("Action Surge", surge, shortRest);
        foreach (var (_, move) in FeatureMoves())
            if (move.Kind == "resource" && move.Limit > 0)
                yield return Counter(move.Key, move.Limit, move.Key == "Second Wind" ? shortRest : "");
    }

    private int ActionSurgeLimit => Sheet.Advanced ? 0 : ClassLevel("Fighter") switch
    {
        >= 17 => 2,
        >= 2 => 1,
        _ => 0
    };

    private int RageLimit
    {
        get
        {
            var level = ClassLevel(Sheet.Advanced ? "Berserker" : "Barbarian");
            return level >= 20 ? int.MaxValue : level >= (Sheet.Advanced ? 16 : 17) ? 6 :
                level >= 12 ? 5 : level >= 6 ? 4 : level >= 3 ? 3 : level > 0 ? 2 : 0;
        }
    }
}
