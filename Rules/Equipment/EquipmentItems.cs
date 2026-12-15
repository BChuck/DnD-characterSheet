namespace DndCharacterSheet;

public enum ItemKind { Gear, Weapon, Armor, Shield, Ammunition, Tool, Focus, Container, Clothing, Mount, Vehicle, TradeGood, MagicItem }

public enum EquipmentSlot { Head, Neck, Shoulders, Torso, Waist, Wrists, Hands, Feet, RingOne, RingTwo, Back, Eyes }

public sealed record ItemAbilityFloor(Ability Ability, int Score);

public sealed record ItemEffects(int Enhancement = 0, int ArmorClass = 0, int Saves = 0, int Speed = 0,
    int MinimumSpeed = 0, int JumpMultiplier = 1, bool IgnoreArmorSpeedPenalty = false, string Resistance = "",
    bool UnarmoredOnly = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ItemAbilityFloor? AbilityFloor { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ItemEffect[]? Rows { get; init; }
}

public enum ItemActivationTiming { Action, BonusAction, Reaction }

// Charges are spent one at a time. A maximum of zero means unlimited use.
public sealed record ItemActivation(ItemActivationTiming Timing, int Charges, bool ShortRest, int Rounds, string Effect)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int DawnDie { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int DawnBonus { get; init; }

    internal string Recharge => DawnDie > 0 ? $"regains 1d{DawnDie}{(DawnBonus > 0 ? $"+{DawnBonus}" : "")} at dawn" :
        $"recharges on a {(ShortRest ? "short or long" : "long")} rest";
}

public sealed record ItemDefinition(ItemKind Kind, string BaseItem = "", EquipmentSlot? Slot = null, ItemEffects? Effects = null,
    bool Attunement = false, bool Consumable = false, string Description = "", decimal? Weight = null,
    string Damage = "", string DamageType = "", string VersatileDamage = "", bool Simple = false,
    bool Ranged = false, bool Finesse = false, bool TwoHanded = false,
    string ArmorCategory = "Light", int BaseArmorClass = 11, int RequiredStrength = 0, bool StealthDisadvantage = false, ItemActivation? Activation = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WeaponDamageComponent[]? ExtraDamage { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ItemCurse? Curse { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SuppressCatalogCurse { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StoredItemSpell[]? StoredSpells { get; init; }
}

internal static class EquipmentItems
{
    internal static readonly (EquipmentSlot Slot, string Label)[] Slots =
    [
        (EquipmentSlot.Head, "Head"), (EquipmentSlot.Eyes, "Eyes"), (EquipmentSlot.Neck, "Neck"), (EquipmentSlot.Shoulders, "Cloak / shoulders"),
        (EquipmentSlot.Torso, "Clothing / torso"), (EquipmentSlot.Waist, "Belt"), (EquipmentSlot.Wrists, "Bracers / wrists"),
        (EquipmentSlot.Hands, "Gloves / gauntlets"), (EquipmentSlot.Feet, "Boots / feet"),
        (EquipmentSlot.RingOne, "Ring 1"), (EquipmentSlot.RingTwo, "Ring 2"), (EquipmentSlot.Back, "Pack / back")
    ];

    private static readonly Dictionary<string, (EquipmentSlot Slot, ItemAbilityFloor Floor)> AbilityItems = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Gauntlets of Ogre Power"] = (EquipmentSlot.Hands, new(Ability.Strength, 19)),
        ["Headband of Intellect"] = (EquipmentSlot.Head, new(Ability.Intelligence, 19)),
        ["Amulet of Health"] = (EquipmentSlot.Neck, new(Ability.Constitution, 19)),
        ["Belt of Hill Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 21)),
        ["Belt of Stone Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 23)),
        ["Belt of Frost Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 23)),
        ["Belt of Stone or Frost Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 23)),
        ["Belt of Fire Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 25)),
        ["Belt of Cloud Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 27)),
        ["Belt of Storm Giant Strength"] = (EquipmentSlot.Waist, new(Ability.Strength, 29))
    };

    private static readonly Dictionary<string, ItemDefinition> Catalog = new(StringComparer.OrdinalIgnoreCase)
    {
        [ItemSpellRules.StoringRing] = new(ItemKind.MagicItem, Slot: EquipmentSlot.RingOne, Attunement: true),
        ["Wand of Fireballs"] = new(ItemKind.MagicItem, Attunement: true,
            Activation: new(ItemActivationTiming.Action, 7, false, 0,
                "Cast Fireball at level 3 for one charge. Each additional charge raises the spell one level. Dexterity save DC 15. The last charge risks destroying the wand.")
                { DawnDie = 6, DawnBonus = 1 }),
        ["Wand of Secrets"] = new(ItemKind.MagicItem,
            Activation: new(ItemActivationTiming.Action, 3, false, 0,
                "The wand pulses and points toward the nearest secret door or trap within 30 feet, if there is one.")
                { DawnDie = 3 }),
        ["Wand of Lightning Bolts"] = new(ItemKind.MagicItem, Attunement: true,
            Activation: new(ItemActivationTiming.Action, 7, false, 0,
                "Cast Lightning Bolt, Dexterity save DC 15. The last charge risks destroying the wand.")
                { DawnDie = 6, DawnBonus = 1 }),
        ["Wand of Magic Missile"] = new(ItemKind.MagicItem,
            Activation: new(ItemActivationTiming.Action, 7, false, 0,
                "Cast Magic Missile. The last charge risks destroying the wand.")
                { DawnDie = 6, DawnBonus = 1 }),
        ["Boots of Striding and Springing"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Feet, Attunement: true,
            Effects: new(MinimumSpeed: 30, JumpMultiplier: 3, IgnoreArmorSpeedPenalty: true),
            Description: "Heavy armor and encumbrance do not reduce your pace. You jump three times as far, within your remaining movement."),
        ["Cloak of Protection"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Shoulders, Attunement: true,
            Effects: new(ArmorClass: 1, Saves: 1)),
        ["Ring of Protection"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.RingOne, Attunement: true,
            Effects: new(ArmorClass: 1, Saves: 1)),
        ["Bracers of Defense"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Wrists, Attunement: true,
            Effects: new(ArmorClass: 2, UnarmoredOnly: true),
            Description: "The bonus applies when you wear no armor and use no shield."),
        ["Boots of the Winterlands"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Feet, Attunement: true,
            Effects: new(Resistance: "Cold"), Description: "Ignore difficult terrain caused by ice or snow and withstand intense cold."),
        ["Goggles of Night"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Eyes,
            Description: "See in darkness out to 60 feet, or extend existing darkvision by 60 feet."),
        ["Gloves of Thievery"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Hands,
            Description: "Add +5 to Sleight of Hand checks and Dexterity checks to pick locks while wearing these gloves."),
        ["Cloak of Elvenkind"] = new(ItemKind.MagicItem, Slot: EquipmentSlot.Shoulders, Attunement: true,
            Description: "With the hood raised, you are harder to spot and have advantage on Stealth checks to hide."),
        ["Bag of Holding"] = new(ItemKind.Container, Weight: 15,
            Description: "Holds up to 500 lb. or 64 cubic feet. Track its contents at the table."),
        ["Backpack"] = new(ItemKind.Container, Slot: EquipmentSlot.Back, Weight: 5,
            Description: "Holds 1 cubic foot or up to 30 lb. of gear."),
        ["Pouch"] = new(ItemKind.Container, Slot: EquipmentSlot.Waist, Weight: 1),
        ["Common clothes"] = new(ItemKind.Clothing, Slot: EquipmentSlot.Torso, Weight: 3),
        ["Traveler’s clothes"] = new(ItemKind.Clothing, Slot: EquipmentSlot.Torso, Weight: 4),
        ["Robes"] = new(ItemKind.Clothing, Slot: EquipmentSlot.Torso, Weight: 4),
        ["Clothes, fine"] = new(ItemKind.Clothing, Slot: EquipmentSlot.Torso, Weight: 6),
        ["Healer’s kit"] = new(ItemKind.Gear, Weight: 3, Description: "Ten uses. Spend one use to stabilize a creature at 0 HP without a Medicine check."),
        ["Climber’s kit"] = new(ItemKind.Gear, Weight: 12, Description: "Use the kit to anchor yourself while climbing."),
        ["Ball bearings (bag of 1,000)"] = new(ItemKind.Gear, Consumable: true, Weight: 2,
            Description: "Scatter the bag to create a slipping hazard on a level surface."),
        ["Caltrops (bag of 20)"] = new(ItemKind.Gear, Consumable: true, Weight: 2, Description: "Scatter the bag to impede movement through a small area."),
        ["Potion of healing"] = new(ItemKind.MagicItem, Consumable: true, Weight: 0.5m)
    };

    private static readonly (ItemKind Kind, string Names)[] Categories =
    [
        (ItemKind.Ammunition, "Arrows (20)|Crossbow bolts (20)|Sling bullets (20)|Blowgun needles (50)"),
        (ItemKind.Focus, "Component pouch|Arcane focus (crystal)|Arcane focus (orb)|Arcane focus (rod)|Arcane focus (staff)|Arcane focus (wand)|Druidic focus (sprig)|Druidic focus (totem)|Druidic focus (wooden staff)|Druidic focus (yew wand)|Holy symbol (amulet)|Holy symbol (emblem)|Holy symbol (reliquary)"),
        (ItemKind.Tool, "Alchemist’s supplies|Brewer’s supplies|Calligrapher’s supplies|Carpenter’s tools|Cartographer’s tools|Cobbler’s tools|Cook’s utensils|Glassblower’s tools|Jeweler’s tools|Leatherworker’s tools|Mason’s tools|Painter’s supplies|Potter’s tools|Smith’s tools|Tinker’s tools|Weaver’s tools|Woodcarver’s tools|Thieves’ tools|Navigator’s tools|Disguise kit|Forgery kit|Herbalism kit|Poisoner’s kit|Dice set|Playing card set|Flute|Lute|Lyre"),
        (ItemKind.Container, "Barrel|Basket|Bottle|Bucket|Chest|Flask|Jug|Quiver|Sack|Waterskin"),
        (ItemKind.Mount, "Camel|Donkey|Mule|Draft horse|Riding horse|Mastiff|Pony|Warhorse|Elephant"),
        (ItemKind.Vehicle, "Carriage|Cart|Chariot|Sled|Wagon|Rowboat|Keelboat|Sailing ship"),
        (ItemKind.TradeGood, "Wheat (1 lb.)|Flour (1 lb.)|Salt (1 lb.)|Iron (1 lb.)|Copper (1 lb.)|Silver (1 lb.)|Silk (1 sq. yd.)|Spices (1 lb.)"),
        (ItemKind.Gear, "Abacus|Acid (vial)|Alchemist’s fire|Antitoxin|Bedroll|Blanket|Block and tackle|Candle|Chain (10 feet)|Chalk|Crowbar|Fishing tackle|Grappling hook|Hammer|Hempen rope (50 feet)|Holy water|Hunting trap|Hooded lantern|Lamp|Lock|Manacles|Mess kit|Mirror, steel|Oil flask|Paper|Parchment|Pole (10 feet)|Portable ram|Rations (1 day)|Saddle|Saddlebags|Signal whistle|Silk rope (50 feet)|Spellbook|Tent|Tinderbox|Torch")
    ];

    private static readonly Dictionary<string, string> LegacyWeaponProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Dagger"] = "Finesse, light, thrown (20/60 ft.)", ["Handaxe"] = "Light, thrown (20/60 ft.)",
        ["Javelin"] = "Thrown (30/120 ft.)", ["Light hammer"] = "Light, thrown (20/60 ft.)",
        ["Spear"] = "Thrown (20/60 ft.), versatile", ["Trident"] = "Thrown (20/60 ft.), versatile",
        ["Dart"] = "Finesse, thrown (20/60 ft.)", ["Rapier"] = "Finesse", ["Shortsword"] = "Finesse, light",
        ["Scimitar"] = "Finesse, light", ["Whip"] = "Finesse, reach", ["Lance"] = "Reach, special mounted rules",
        ["Glaive"] = "Heavy, reach, two-handed", ["Halberd"] = "Heavy, reach, two-handed", ["Pike"] = "Heavy, reach, two-handed",
        ["Longbow"] = "Ammunition (150/600 ft.), heavy, two-handed", ["Shortbow"] = "Ammunition (80/320 ft.), two-handed",
        ["Light crossbow"] = "Ammunition (80/320 ft.), loading, two-handed", ["Heavy crossbow"] = "Ammunition (100/400 ft.), heavy, loading, two-handed",
        ["Hand crossbow"] = "Ammunition (30/120 ft.), light, loading", ["Sling"] = "Ammunition (30/120 ft.)",
        ["Blowgun"] = "Ammunition (25/100 ft.), loading", ["Net"] = "Thrown (5/15 ft.), special restraint rules"
    };

    internal static string WeaponProperties(CharacterReviewData sheet, string name) =>
        !sheet.Advanced ? LegacyWeaponProperties.GetValueOrDefault(CharacterStats.ItemBase(sheet, name)) ?? "" : "";

    internal static ItemDefinition? Find(CharacterReviewData sheet, string name) =>
        sheet.Equipment.Definitions?.GetValueOrDefault(name) is { } definition
            ? WithCatalogActivation(name, WithNamedArmorBonus(name, WithAbilityFloor(name, WithStoreEffects(sheet.Advanced, name, WithStoreCurse(name, definition)))))
            : Preset(sheet.Advanced, name) ?? CatalogSpellDefinition(sheet.Advanced, name);

    private static ItemDefinition? CatalogSpellDefinition(bool advanced, string item)
    {
        if (StoreCatalog.FindMagicItem(item) is not { } stock || !stock.IsMagic ||
            (!ItemSpellRules.HasSpells(item) && stock.Category != "Wand"))
            return null;
        var nameParts = item.Split(" · ", 2);
        var bases = stock.Bases(advanced);
        var basis = bases.Length == 1 ? bases[0] : bases.FirstOrDefault(candidate =>
            nameParts[0].EndsWith($" ({candidate})", StringComparison.OrdinalIgnoreCase)) ?? "";
        return stock.Definition(advanced, basis, nameParts.Length == 2 ? nameParts[1] : "");
    }

    private static ItemDefinition WithStoreCurse(string name, ItemDefinition definition)
    {
        if (definition.Curse is not null || definition.SuppressCatalogCurse || StoreCatalog.FindMagicItem(name) is not { } stock ||
            stock.Description.Length == 0 || !definition.Description.EndsWith(stock.Description, StringComparison.Ordinal))
            return definition;
        var separator = name.LastIndexOf(" · ", StringComparison.Ordinal);
        var choice = separator >= 0 ? name[(separator + 3)..] : "";
        var curse = StoreItemCurses.Find(stock.Name, choice);
        return definition with { Curse = curse, Consumable = definition.Consumable || curse?.Trigger == CurseTrigger.Consumed };
    }

    private static ItemDefinition WithStoreEffects(bool advanced, string name, ItemDefinition definition)
    {
        if (definition.Effects?.Rows is not null || StoreCatalog.FindMagicItem(name) is not { } stock ||
            stock.Description.Length == 0 || definition.Description != stock.Description)
            return definition;
        var basis = definition.BaseItem.Length > 0 ? definition.BaseItem :
            stock.Category == "Staff" ? "Quarterstaff" : "";
        var mapped = stock.Definition(advanced, basis);
        var rows = ItemEffectRules.Read(definition.Effects).Concat(ItemEffectRules.Read(mapped.Effects)).Distinct().ToArray();
        return definition with
        {
            Kind = stock.Category == "Staff" ? mapped.Kind : definition.Kind,
            BaseItem = basis,
            Slot = definition.Slot ?? mapped.Slot,
            Effects = rows.Length > 0 ? new() { Rows = rows } : definition.Effects,
            ExtraDamage = definition.ExtraDamage ?? mapped.ExtraDamage
        };
    }

    private static ItemDefinition WithCatalogActivation(string name, ItemDefinition definition) =>
        Catalog.TryGetValue(name, out var preset) && preset.Activation is { DawnDie: > 0 } activation
            ? definition with { Activation = definition.Activation ?? activation, Attunement = preset.Attunement || definition.Attunement }
            : definition;

    private static ItemDefinition WithNamedArmorBonus(string name, ItemDefinition definition)
    {
        if (definition.Kind is not (ItemKind.Armor or ItemKind.Shield) || definition.Effects?.Rows is not null || ProtectionBonus(definition) != 0)
            return definition;

        // Older or manually added equipment may have the tier in its name but no effects.
        var baseSuffix = $" ({definition.BaseItem})";
        if (name.EndsWith(baseSuffix, StringComparison.OrdinalIgnoreCase))
            name = name[..^baseSuffix.Length];
        if (name.Length >= 3 && name[^3] == ' ' && name[^2] == '+' && name[^1] is >= '1' and <= '3')
            return definition with { Effects = (definition.Effects ?? new()) with { ArmorClass = name[^1] - '0' } };
        return definition;
    }

    internal static int ProtectionBonus(ItemDefinition? definition) =>
        ItemEffectRules.Read(definition?.Effects).Where(effect => effect.Kind is ItemEffectKind.ArmorClass or ItemEffectKind.Enhancement)
            .Sum(effect => effect.Amount);

    internal static ItemDefinition WithAbilityFloor(string name, ItemDefinition definition) =>
        definition.Effects?.Rows is null && AbilityItems.TryGetValue(name, out var item) ? definition with
        {
            Slot = item.Slot, Attunement = true,
            Effects = (definition.Effects ?? new()) with { AbilityFloor = definition.Effects?.AbilityFloor ?? item.Floor }
        } : definition;

    internal static ItemDefinition? Preset(bool advanced, string name)
    {
        if (Catalog.TryGetValue(name, out var entry)) return entry;
        if (AbilityItems.ContainsKey(name)) return WithAbilityFloor(name, new(ItemKind.MagicItem));
        if (CharacterStats.WeaponNames(advanced).Contains(name)) return new(ItemKind.Weapon, BaseItem: name);
        if (CharacterStats.ArmorNames(advanced).Contains(name)) return new(ItemKind.Armor, BaseItem: name);
        if (CharacterStats.IsShield(name)) return new(ItemKind.Shield, BaseItem: name);
        foreach (var (kind, names) in Categories)
            if (StartingEquipmentRules.Split(names).Contains(name, StringComparer.OrdinalIgnoreCase))
                return new(kind, Slot: name == "Holy symbol (amulet)" ? EquipmentSlot.Neck : null);
        return null;
    }

    internal static string[] PresetNames(bool advanced) => Catalog.Keys.Concat(AbilityItems.Keys).Concat(CharacterStats.WeaponNames(advanced))
        .Concat(CharacterStats.ArmorNames(advanced)).Concat(ShieldNames(advanced))
        .Concat(Categories.SelectMany(category => StartingEquipmentRules.Split(category.Names)))
        .Concat(StartingEquipmentRules.Shop(advanced).Select(item => item.Name))
        .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();

    internal static ItemDefinition? CustomDefinition(bool advanced, string name, ItemDefinition? definition)
    {
        var preset = Preset(advanced, name) ?? new ItemDefinition(ItemKind.Gear);
        return ItemEffectRules.SameDefinition(definition, preset) || ItemEffectRules.SameDefinition(definition, preset with
        {
            Consumable = preset.Consumable || GearRules.UsuallyConsumable(name) || GearRules.HealingDice(name) is not null,
            Attunement = preset.Attunement || GearRules.UsuallyAttunable(name)
        }) ? null : definition;
    }

    internal static string[] ShieldNames(bool advanced) => advanced
        ? ["Light shield", "Medium shield", "Heavy shield", "Tower shield", "Wooden shield"] : ["Shield", "Wooden shield"];

    internal static bool Fits(EquipmentSlot? item, EquipmentSlot slot) =>
        item == slot || (item is EquipmentSlot.RingOne or EquipmentSlot.RingTwo && slot is EquipmentSlot.RingOne or EquipmentSlot.RingTwo);

    internal static string SlotLabel(EquipmentSlot slot) => Slots.First(entry => entry.Slot == slot).Label;

    internal static bool IsAttuned(SavedCharacter character, string name) =>
        !RequiresAttunement(character, name) || GearState.From(character).Attuned.Contains(name);

    internal static bool RequiresAttunement(SavedCharacter character, string name) =>
        GearState.From(character).RequiresAttunement.Contains(name) || GearRules.UsuallyAttunable(name) ||
        Find(character.Sheet, name)?.Attunement == true;

    internal const string ChargePrefix = "equipment-charge:";
    internal static string ChargeKey(string name) => ChargePrefix + name;

    internal static IEnumerable<string> EquippedNames(SavedCharacter character)
    {
        var gear = GearState.From(character);
        return new[] { character.WornArmor, gear.Right, gear.Left }
            .Concat(gear.WornItems?.Values ?? Enumerable.Empty<string>())
            .Where(name => name.Length > 0 && character.Sheet.Equipment.Items.Contains(name)).Distinct();
    }

    internal static IEnumerable<ItemEffect> ActiveEffects(SavedCharacter character)
    {
        foreach (var name in EquippedNames(character))
            foreach (var effect in EffectsFor(character, name))
                yield return effect;
    }

    private static IEnumerable<ItemEffect> EffectsFor(SavedCharacter character, string name) =>
        IsAttuned(character, name) ? ItemEffectRules.Read(Find(character.Sheet, name)?.Effects)
            .Where(effect => effect.Kind is not (ItemEffectKind.ArmorClass or ItemEffectKind.Enhancement) ||
                !CharacterStats.SuppressesShieldAc(character.Sheet, name))
            .Where(effect => !effect.UnarmoredOnly || (character.WornArmor.Length == 0 && GearRules.Shield(character).Length == 0)) : [];

    internal static CharacterReviewData EffectiveSheet(SavedCharacter character, ItemEffect[]? activeEffects = null)
    {
        var sheet = character.Sheet;
        if (!TransformationRules.CanUseEquipment(character.Play))
            return sheet;

        // Apply score floors to a copy. Never let equipment change the permanent scores used for ASIs.
        var effects = activeEffects ?? ActiveEffects(character).ToArray();
        int[]? scores = null;
        foreach (var effect in effects)
        {
            if (effect.Kind != ItemEffectKind.AbilityFloor || !Enum.TryParse<Ability>(effect.Target, out var abilityScore) || !Enum.IsDefined(abilityScore))
                continue;
            var index = (int)abilityScore;
            if ((scores ?? sheet.Scores)[index] >= effect.Amount)
                continue;
            scores ??= (int[])sheet.Scores.Clone();
            scores[index] = effect.Amount;
        }
        var spellAttack = ItemEffectRules.Total(effects, ItemEffectKind.SpellAttack);
        var spellDc = ItemEffectRules.Total(effects, ItemEffectKind.SpellSaveDc);
        if (scores is null && spellAttack == 0 && spellDc == 0)
            return sheet;

        var magic = sheet.Magic;
        if (scores is not null && Enum.TryParse<Ability>(magic.Ability, true, out var ability) && Enum.IsDefined(ability))
        {
            var delta = SpellcastingRules.Modifier(scores[(int)ability]) - CharacterStats.Modifier(sheet, ability);
            spellDc += delta;
            spellAttack += delta;
        }
        return sheet with { Scores = scores ?? sheet.Scores, Magic = magic with
        {
            SaveDc = magic.SaveDc + spellDc,
            AttackBonus = magic.AttackBonus + spellAttack
        } };
    }

    internal static int Enhancement(SavedCharacter character, string name) =>
        ItemEffectRules.Total(EffectsFor(character, name), ItemEffectKind.Enhancement);

    internal static int Speed(SavedCharacter character, CharacterStats.Armor? armor)
    {
        var effects = ActiveEffects(character).ToArray();
        var speed = CharacterStats.Speed(EffectiveSheet(character), effects.Any(effect => effect.Kind == ItemEffectKind.IgnoreArmorSpeedPenalty) && armor is not null
            ? armor with { Strength = 0 } : armor);
        // A speed floor changes the base walking speed, then other speed modifiers still apply.
        var baseline = CharacterStats.BaseSpeed(character.Sheet);
        return Math.Max(0, speed + Math.Max(0, ItemEffectRules.Maximum(effects, ItemEffectKind.MinimumSpeed, 0) - baseline)
            + ItemEffectRules.Total(effects, ItemEffectKind.WalkingSpeed));
    }

    internal static ChoiceInfo Describe(bool advanced, string name, ItemDefinition? draft = null, decimal? price = null)
    {
        if (string.IsNullOrWhiteSpace(name) && draft is null)
            return new("Equipment preview", "Select an item to see its properties and how it is used.", []);

        name = name.Trim();
        var item = draft is null ? Preset(advanced, name) ?? new(ItemKind.Gear) :
            WithCatalogActivation(name, WithNamedArmorBonus(name, WithAbilityFloor(name, draft)));
        var basis = item.BaseItem.Length > 0 ? item.BaseItem : name;
        var facts = new List<string> { KindLabel(item.Kind) };
        price ??= StartingEquipmentRules.Shop(advanced).FirstOrDefault(stock => stock.Name == name)?.Cost;
        if (price is { } cost)
            facts.Add($"Listed price {cost:0.##} gp");
        if (item.Weight is { } weight)
            facts.Add($"{weight:0.##} lb. per item");
        if (item.Slot is { } slot)
            facts.Add($"Equipment slot · {(slot is EquipmentSlot.RingOne or EquipmentSlot.RingTwo ? "Ring" : SlotLabel(slot))}");
        if (item.Attunement || GearRules.UsuallyAttunable(name))
            facts.Add("Requires attunement");
        if (item.Consumable || GearRules.UsuallyConsumable(name))
            facts.Add("Consumable");
        if (item.Curse is { } curse)
        {
            facts.Add($"Cursed · {curse.Description}");
            facts.Add($"Lift the curse · {curse.RemovalCondition}");
        }

        if (CharacterStats.WeaponProfile(advanced, name, item) is { } weapon)
        {
            var category = weapon.Flags.Contains('x') ? "Special proficiency" : weapon.Flags.Contains('s') ? "Simple weapon" : "Martial weapon";
            facts.Add($"{category} · {(weapon.Flags.Contains('r') ? "ranged" : "melee")}");
            if (weapon.Die == "0")
                facts.Add("Deals no damage");
            else if (weapon.Die.Length > 0)
                facts.Add($"Base damage · {weapon.Die} {weapon.Type}".TrimEnd());
            if (item.ExtraDamage is { Length: > 0 } extraDamage)
                facts.Add($"Extra damage · {string.Join(" + ", extraDamage.Select(component => WeaponDamage.Format(component.Dice, component.DamageType)))}");
            if (item.VersatileDamage.Length > 0)
                facts.Add($"Versatile · {item.VersatileDamage} damage dice in two hands");
            else if (CharacterStats.StockVersatileDie(advanced, basis) is { } versatile)
                facts.Add($"Versatile · {versatile} damage dice in two hands");
            if (!advanced && LegacyWeaponProperties.TryGetValue(basis, out var properties))
                facts.Add(properties);
            else
            {
                if (weapon.Flags.Contains('f')) facts.Add("Finesse");
                if (item.TwoHanded || CharacterStats.RequiresTwoHands(advanced, basis)) facts.Add("Two-handed");
            }
        }
        if (item.Kind == ItemKind.Shield)
            facts.Add($"Shield · {CharacterStats.Signed(CharacterStats.BaseShieldBonus(basis) + ProtectionBonus(item))} AC when wielded");
        if (CharacterStats.ArmorProfile(advanced, name, item) is { } armor)
        {
            var armorAc = armor.Base + ProtectionBonus(item);
            facts.Add(armor.Category == "Heavy" ? $"Heavy armor · AC {armorAc}" :
                $"{armor.Category} armor · AC {armorAc} + Dexterity modifier{(armor.DexterityCap is { } cap ? $" (max {cap})" : "")}");
            if (armor.Strength > 0) facts.Add($"Strength {armor.Strength} to avoid a speed penalty");
            if (CharacterStats.ArmorStealthDisadvantage(advanced, basis, item)) facts.Add("Disadvantage on Stealth");
        }
        if (GearRules.HealingDice(name) is { } healing)
            facts.Add($"Restores {healing.Dice}d4 + {healing.Bonus} HP");
        if (item.Effects is { } effect)
            facts.AddRange(EffectDescriptions(effect));
        if (item.Activation is { } action)
        {
            var timing = action.Timing == ItemActivationTiming.BonusAction ? "Bonus action" : action.Timing.ToString();
            facts.Add(action.Charges > 0 ? $"{timing} · {action.Charges} charges, {action.Recharge}" : $"{timing} · unlimited uses");
            if (action.Rounds > 0) facts.Add($"Duration · {action.Rounds} rounds");
            if (action.Effect.Length > 0) facts.Add(action.Effect);
        }
        else if (MagicItemCharges.For(name) is { } pool)
        {
            facts.Add($"Charge or use capacity · {pool.Capacity}");
            facts.Add(pool.RechargeText);
        }

        var description = item.Description.Length > 0 ? item.Description : StockUses.GetValueOrDefault(basis) ?? item.Kind switch
        {
            ItemKind.Weapon => "Equip this weapon in a hand slot. Your sheet calculates attack and damage bonuses using your abilities and proficiencies.",
            ItemKind.Armor => "Wear this armor to use its AC calculation. Check your armor proficiency before equipping it.",
            ItemKind.Shield => "Equip this in a hand slot to use its AC bonus.",
            ItemKind.Ammunition => "Use this ammunition with a compatible ranged weapon.",
            ItemKind.Focus => "A compatible spellcasting class can use this focus in place of eligible material components.",
            ItemKind.Tool => "Use this for the tasks its tool proficiency covers. The DM determines which ability check applies.",
            ItemKind.Container => "Use it to carry or store gear. Its contents are tracked at the table.",
            ItemKind.Mount or ItemKind.Vehicle => "Use it to transport passengers or cargo. Resolve travel and carrying capacity at the table.",
            ItemKind.TradeGood => "A commodity for buying, selling, or barter.",
            _ => "Review the listed properties and any notes from your DM before adding the item."
        };
        return new(name.Length > 0 ? name : "Custom item preview", description, facts.ToArray());
    }

    private static readonly Dictionary<string, string> StockUses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Acid (vial)"] = "Splash or throw the vial at a target to deal acid damage.",
        ["Alchemist’s fire"] = "Throw the flask to ignite a target. The fire keeps burning until extinguished.",
        ["Antitoxin"] = "Drink it for advantage on saving throws against poison for 1 hour.",
        ["Bedroll"] = "Portable bedding used when resting away from a bed.",
        ["Component pouch"] = "Supplies material components that have no listed cost and are not consumed by the spell.",
        ["Crowbar"] = "Grants advantage on Strength checks when the extra leverage helps.",
        ["Holy water"] = "Splash or throw it to deal radiant damage to a fiend or undead.",
        ["Oil flask"] = "Use as lamp fuel, coat a target, or spread it on the ground and ignite it.",
        ["Rations (1 day)"] = "One day of preserved food for a traveler.",
        ["Hempen rope (50 feet)"] = "Use it for climbing, securing loads, tying objects, or setting up anchors.",
        ["Spellbook"] = "A Wizard records learned spells here and uses the book to prepare spells.",
        ["Torch"] = "Burns for one hour and sheds bright light for 20 feet and dim light for another 20 feet.",
        ["Waterskin"] = "Carries up to four pints of liquid.",
        ["Explorer’s pack"] = "A backpack with camping supplies, torches, rations, a waterskin, and rope.",
        ["Dungeoneer’s pack"] = "A backpack with basic supplies for exploring underground, including a crowbar, hammer, pitons, and torches.",
        ["Burglar’s pack"] = "A backpack with tools for infiltration, including ball bearings, a bell, a crowbar, and a hooded lantern.",
        ["Diplomat’s pack"] = "A chest with writing supplies, document cases, fine clothes, and other travel supplies.",
        ["Entertainer’s pack"] = "A backpack with costumes, candles, a disguise kit, and travel supplies.",
        ["Priest’s pack"] = "A backpack with candles, incense, vestments, and supplies for travel and rites.",
        ["Scholar’s pack"] = "A backpack with a book of lore, writing supplies, and a small knife."
    };

    internal static string KindLabel(ItemKind kind) => kind switch
    {
        ItemKind.Gear => "Adventuring gear",
        ItemKind.TradeGood => "Trade goods",
        ItemKind.MagicItem => "Magic item",
        ItemKind.Focus => "Spellcasting focus",
        _ => kind.ToString()
    };

    internal static IEnumerable<string> EffectDescriptions(ItemEffects effect) =>
        ItemEffectRules.Read(effect).Select(ItemEffectRules.Describe);
}
