using Microsoft.AspNetCore.Components;

namespace DndCharacterSheet.Pages.Inventory;

public partial class AddInventoryItem
{
    [Parameter] public bool Advanced { get; set; }
    [Parameter] public string IdPrefix { get; set; } = "gear";
    [Parameter] public bool ShowRewardValue { get; set; }
    [Parameter] public string SubmitLabel { get; set; } = "Add to inventory";
    [Parameter] public string FormLabel { get; set; } = "Add a personal inventory item";
    [Parameter] public string PreviewId { get; set; } = "inventory-draft-preview";
    [Parameter] public bool InitiallyExpanded { get; set; }
    [Parameter] public Func<string, (string Name, ItemDefinition? Definition)?>? FindExisting { get; set; }

    private string FieldId(string key) => $"{IdPrefix}-{key}";
    [Parameter] public bool Busy { get; set; }
    [Parameter] public Func<string, int, ItemDefinition, Task<bool>> AddItem { get; set; } = default!;

    private string template = "", name = "", baseItem = "", description = "", damage = "", damageType = "", versatile = "", error = "";
    private string armorCategory = "Light";
    private EquipmentSlot? slot;
    private ItemKind kind;
    private int quantity = 1, baseAc = 11, requiredStrength;
    private decimal? weight;
    private ItemActivationTiming activationTiming;
    private bool hasActivation, shortRest;
    private int charges, rounds;
    private string activationEffect = "";
    private bool consumable, attunement, ranged, simple, finesse, twoHanded, stealthDisadvantage;
    private bool cursed, templateCursed, curseLockEquipment, curseLockInventory, curseLockAttunement, curseEndsWithTrigger;
    private CurseTrigger curseTrigger = CurseTrigger.Equipped;
    private int curseHp;
    private string curseDescription = "", curseRemoval = "";
    private readonly HashSet<string> curseTypes = new(StringComparer.OrdinalIgnoreCase);

    private void SetCurseType(string type, bool enabled)
    {
        if (enabled) curseTypes.Add(type);
        else curseTypes.Remove(type);
    }
    private bool UsesBaseItem => kind is ItemKind.Weapon or ItemKind.Armor or ItemKind.Shield;
    private StoreItem? ConfigurableTemplate => StoreCatalog.FindMagicItem(template) is { Configuration: not null } stock ? stock : null;
    private string catalogChoice = "";
    private string DraftName => ConfigurableTemplate is { } stock && name.Trim() == stock.Name
        ? stock.InventoryName(baseItem, catalogChoice.Trim()) : name.Trim();
    private sealed class DamageDraft(int id)
    {
        public int Id { get; } = id;
        public string Dice { get; set; } = "";
        public string Type { get; set; } = "";
        public WeaponDamageComponent Component => new(Dice.Trim().ToLowerInvariant(), Type);
    }
    private readonly List<DamageDraft> extraDamage = [];
    private int nextDamageId;
    private void AddDamageRow() => extraDamage.Add(new(++nextDamageId));
    private IEnumerable<IGrouping<ItemKind, string>> Templates => EquipmentItems.PresetNames(Advanced)
        .Concat(StoreCatalog.ConfigurableItems().Select(item => item.Name)).Distinct().Order()
        .GroupBy(option => EquipmentItems.Preset(Advanced, option)?.Kind ??
            StoreCatalog.FindMagicItem(option)?.Definition(Advanced, "").Kind ?? ItemKind.Gear)
        .OrderBy(group => EquipmentItems.KindLabel(group.Key));

    private IEnumerable<string> BaseOptions => ConfigurableTemplate is { } stock ? stock.Bases(Advanced) : kind switch
    {
        ItemKind.Weapon => CharacterStats.WeaponNames(Advanced).Order(),
        ItemKind.Armor => CharacterStats.ArmorNames(Advanced).Order(),
        _ => EquipmentItems.ShieldNames(Advanced)
    };

    private void ChangeKind()
    {
        baseItem = "";
        if (!UsesBaseItem)
            effectRows.RemoveAll(row => row.Kind == ItemEffectKind.Enhancement);
    }

    private void UseTemplate()
    {
        catalogChoice = "";
        var stock = ConfigurableTemplate;
        var stockBases = stock?.Bases(Advanced) ?? [];
        var item = stock?.Definition(Advanced, stockBases.Length == 1 ? stockBases[0] : "") ??
            EquipmentItems.Preset(Advanced, template) ?? new ItemDefinition(ItemKind.Gear);
        name = template;
        kind = item.Kind;
        baseItem = item.BaseItem;
        slot = item.Slot;
        description = item.Description;
        weight = item.Weight;
        attunement = item.Attunement;
        var curse = item.Curse;
        templateCursed = cursed = curse is not null;
        curseTrigger = curse?.Trigger ?? CurseTrigger.Equipped;
        curseLockEquipment = curse?.LockEquipment == true;
        curseLockInventory = curse?.LockInventory == true;
        curseLockAttunement = curse?.LockAttunement == true;
        curseEndsWithTrigger = curse?.EndsWithTrigger == true;
        curseHp = curse?.MaxHpReduction ?? 0;
        curseDescription = curse?.Description ?? "";
        curseRemoval = curse?.RemovalCondition ?? "";
        curseTypes.Clear();
        if (curse is not null)
            curseTypes.UnionWith(curse.Vulnerabilities.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        consumable = item.Consumable || GearRules.UsuallyConsumable(template);
        damage = damageType = versatile = error = "";
        extraDamage.Clear();
        foreach (var component in item.ExtraDamage ?? [])
            extraDamage.Add(new(++nextDamageId) { Dice = component.Dice, Type = component.DamageType });
        ranged = simple = finesse = twoHanded = stealthDisadvantage = false;
        armorCategory = "Light";
        baseAc = 11;
        requiredStrength = 0;
        hasActivation = item.Activation is not null;
        var activation = item.Activation ?? new(ItemActivationTiming.Action, 0, false, 0, "");
        (activationTiming, charges, shortRest, rounds, activationEffect) = activation;
        effectRows.Clear();
        templateHasEffects = item.Effects is not null;
        foreach (var effect in ItemEffectRules.Read(item.Effects))
            effectRows.Add(new(++nextEffectId) { Kind = effect.Kind, Amount = effect.Amount, Target = effect.Target, UnarmoredOnly = effect.UnarmoredOnly });
        expandEffects = effectRows.Count > 0;
    }

    private sealed class EffectDraft(int id)
    {
        public int Id { get; } = id;
        public ItemEffectKind? Kind { get; set; }
        public int Amount { get; set; }
        public string Target { get; set; } = "";
        public bool UnarmoredOnly { get; set; }
    }

    private readonly List<EffectDraft> effectRows = [];
    private int nextEffectId;
    private bool templateHasEffects, expandEffects;

    private void AddEffectRow()
    {
        expandEffects = true;
        effectRows.Add(new(++nextEffectId));
    }

    private string EffectLabel(ItemEffectKind effect) => effect switch
    {
        ItemEffectKind.Enhancement => kind == ItemKind.Weapon ? "Magic enhancement (attack and damage)" : "Magic enhancement (AC)",
        ItemEffectKind.ArmorClass => "Armor Class bonus",
        ItemEffectKind.SavingThrow => "Saving throw bonus",
        ItemEffectKind.SkillCheck => "Skill check bonus",
        ItemEffectKind.AbilityFloor => "Minimum ability score",
        ItemEffectKind.Resistance => "Damage resistance",
        ItemEffectKind.Immunity => "Damage immunity",
        ItemEffectKind.Vulnerability => "Damage vulnerability",
        ItemEffectKind.WalkingSpeed => "Walking speed bonus",
        ItemEffectKind.MinimumSpeed => "Minimum walking speed",
        ItemEffectKind.JumpMultiplier => "Jump multiplier",
        ItemEffectKind.IgnoreArmorSpeedPenalty => "Ignore armor Strength speed penalty",
        ItemEffectKind.Initiative => "Initiative bonus",
        ItemEffectKind.SpellAttack => "Spell attack bonus",
        ItemEffectKind.SpellSaveDc => "Spell save DC bonus",
        ItemEffectKind.Darkvision => "Minimum darkvision range",
        _ => "Other passive trait (rule text)"
    };

    private static (string Label, int Min, int Max)? EffectRange(ItemEffectKind kind) => kind switch
    {
        ItemEffectKind.Enhancement => ("Modifier", 1, 10),
        ItemEffectKind.ArmorClass or ItemEffectKind.SavingThrow or ItemEffectKind.SkillCheck or ItemEffectKind.Initiative
            or ItemEffectKind.SpellAttack or ItemEffectKind.SpellSaveDc => ("Modifier", -10, 10),
        ItemEffectKind.AbilityFloor => ("Minimum score", 1, 30),
        ItemEffectKind.WalkingSpeed => ("Feet", -100, 100),
        ItemEffectKind.MinimumSpeed => ("Feet", 1, 100),
        ItemEffectKind.Darkvision => ("Feet", 1, 999),
        ItemEffectKind.JumpMultiplier => ("Multiplier", 2, 10),
        _ => null
    };

    private string[]? EffectTargets(ItemEffectKind kind) => kind switch
    {
        ItemEffectKind.SavingThrow or ItemEffectKind.AbilityFloor => Enum.GetNames<Ability>(),
        ItemEffectKind.Resistance or ItemEffectKind.Immunity or ItemEffectKind.Vulnerability => PlayRules.DamageTypes,
        ItemEffectKind.SkillCheck => Enum.GetValues<Ability>().SelectMany(ability => CharacterStats.SkillsUnder(ability, Advanced)).Order().ToArray(),
        _ => null
    };

    private static string TargetLabel(ItemEffectKind kind) => kind switch
    {
        ItemEffectKind.SavingThrow or ItemEffectKind.AbilityFloor => "Ability",
        ItemEffectKind.SkillCheck => "Skill",
        _ => "Damage type"
    };

    private static void ResetEffect(EffectDraft row)
    {
        row.Amount = row.Kind is { } kind && EffectRange(kind) is { } range ? Math.Max(range.Min, 1) : 0;
        row.Target = "";
    }

    private bool ValidEffect(EffectDraft row)
    {
        if (row.Kind is not { } kind)
            return false;
        if (EffectRange(kind) is { } range && (row.Amount < range.Min || row.Amount > range.Max || row.Amount == 0))
            return false;
        if (EffectTargets(kind) is { } targets && !targets.Contains(row.Target))
            return kind == ItemEffectKind.SavingThrow && row.Target.Length == 0;
        return kind != ItemEffectKind.PassiveTrait || !string.IsNullOrWhiteSpace(row.Target);
    }

    private ItemEffects? BuildEffects()
    {
        var selectedEffects = ConfigurableTemplate is { } stock && stock.Configuration!.Accepts(catalogChoice.Trim())
            ? StoreMagicRules.Effects(stock.Name, catalogChoice.Trim()).Except(StoreMagicRules.Effects(stock.Name, "")) : [];
        var rows = effectRows.Where(ValidEffect)
            .Select(row => new ItemEffect(row.Kind!.Value, row.Amount, row.Target.Trim(), row.UnarmoredOnly))
            .Concat(selectedEffects).ToArray();
        return rows.Length == 0 && !templateHasEffects ? null : new() { Rows = rows };
    }

    private async Task SubmitAsync()
    {
        error = "";
        if (Busy || string.IsNullOrWhiteSpace(name) || quantity is < 1 or > 999)
            return;
        if (ConfigurableTemplate is { } stock && (!stock.Configuration!.Accepts(catalogChoice.Trim()) ||
            stock.Bases(Advanced) is { Length: > 0 } options && !options.Contains(baseItem)))
        {
            error = "Complete the required options for this item.";
            return;
        }
        var die = damage.Trim().ToLowerInvariant();
        var both = versatile.Trim().ToLowerInvariant();
        if (kind == ItemKind.Weapon && ((baseItem.Length == 0 && (!WeaponDamage.ValidDice(die) || damageType.Length == 0)) ||
            (die.Length > 0 && !WeaponDamage.ValidDice(die)) || (both.Length > 0 && !WeaponDamage.ValidDice(both)) ||
            (twoHanded && baseItem.Length == 0 && both.Length > 0)))
        {
            error = "Enter valid damage dice and a damage type for a custom weapon. Versatile dice are for weapons that can be held in one hand.";
            return;
        }
        if (kind == ItemKind.Weapon && extraDamage.Any(row => !WeaponDamage.ValidComponent(row.Component)))
        {
            error = "Complete or remove each extra damage row. Enter positive damage dice or a flat amount and select a type.";
            return;
        }
        if (hasActivation && (consumable || activationEffect.Trim().Length == 0))
        {
            error = "Describe the item action. Use charges for reusable items or mark the item consumable for one-use gear.";
            return;
        }

        if (effectRows.Any(row => !ValidEffect(row)))
        {
            error = "Complete or remove each unfinished magic effect.";
            return;
        }

        if (cursed && (string.IsNullOrWhiteSpace(curseRemoval) || curseHp is < 0 or > 9999 ||
            (curseTrigger is CurseTrigger.Attuned or CurseTrigger.EquippedAndAttuned || curseLockAttunement) && !attunement ||
            curseTrigger == CurseTrigger.Consumed && (!consumable || curseLockEquipment || curseLockInventory || curseLockAttunement)))
        {
            error = "Enter a removal condition and a valid HP reduction. Attunement curses need an attunable item. A consumption curse needs a consumable and cannot lock the item.";
            return;
        }

        if (await AddItem(DraftName, quantity, DraftDefinition()))
        {
            template = "";
            quantity = 1;
            UseTemplate();
        }
    }

    private ItemDefinition DraftDefinition() => new(kind, baseItem, UsesBaseItem ? null : slot, BuildEffects(),
        attunement, consumable, ConfigurableTemplate?.Configuration is { } choice && catalogChoice.Trim().Length > 0
            ? $"{choice.Label}: {catalogChoice.Trim()}.\n\n{description.Trim()}" : description.Trim(), weight, damage.Trim().ToLowerInvariant(), damageType,
        versatile.Trim().ToLowerInvariant(), simple, ranged, finesse, twoHanded, armorCategory, baseAc,
        requiredStrength, stealthDisadvantage,
        hasActivation ? new(activationTiming, charges, shortRest, rounds, activationEffect.Trim()) : null)
    {
        Curse = cursed ? new(curseTrigger, curseLockEquipment, curseLockInventory, curseLockAttunement,
            curseDescription.Trim(), curseRemoval.Trim(), curseHp, BuildCurseVulnerabilities(), curseEndsWithTrigger) : null,
        SuppressCatalogCurse = templateCursed && !cursed,
        ExtraDamage = kind == ItemKind.Weapon && extraDamage.Count > 0
            ? extraDamage.Select(row => row.Component).Where(WeaponDamage.ValidComponent).ToArray() : null
    };

    private string BuildCurseVulnerabilities()
    {
        var configured = ConfigurableTemplate is { } stock ? StoreItemCurses.Find(stock.Name, catalogChoice.Trim()) : null;
        return string.Join(", ", curseTypes.Concat(configured?.Vulnerabilities.Split(',',
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? []).Distinct(StringComparer.OrdinalIgnoreCase).Order());
    }

    private ChoiceInfo PreviewItem()
    {
        var itemName = DraftName;
        if (FindExisting?.Invoke(itemName) is { } owned)
            return EquipmentItems.Describe(Advanced, owned.Name, owned.Definition);

        var draft = DraftDefinition();
        if (draft == new ItemDefinition(ItemKind.Gear))
        {
            var presetName = EquipmentItems.PresetNames(Advanced)
                .FirstOrDefault(option => option.Equals(itemName, StringComparison.OrdinalIgnoreCase));
            if (presetName is not null)
                return EquipmentItems.Describe(Advanced, presetName);
        }
        return EquipmentItems.Describe(Advanced, itemName, draft);
    }
}
