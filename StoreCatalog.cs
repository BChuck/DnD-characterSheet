using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record StoreItem(string Name, string Category, string Subtype, string Rarity, decimal? Price,
    bool Attunement, int Page, string Description, string Tags, string[]? Contents = null)
{
    internal bool IsMagic => Page > 0;
    internal int EnhancementTier => IsMagic && Name.Length > 3 && Name[^3] == ' ' &&
        Name[^2] == '+' && Name[^1] is >= '1' and <= '3' ? Name[^1] - '0' : 0;
    internal string VariantFamily => EnhancementTier == 0 ? Name : Name[..^3];
    internal bool Consumable => Category is "Potion" or "Scroll" || Subtype == "ammunition" ||
        Name == "Supply" || Name.StartsWith("Ammunition ", StringComparison.OrdinalIgnoreCase) || GearRules.UsuallyConsumable(Name);

    internal string[] Bases(bool advanced)
    {
        if (!IsMagic) return [];
        var options = Category switch
        {
            "Armor" when Subtype.Contains("shield", StringComparison.OrdinalIgnoreCase) => EquipmentItems.ShieldNames(advanced),
            "Armor" => ReviewRules.ArmorNames(advanced).ToArray(),
            "Weapon" when !Name.StartsWith("Ammunition ", StringComparison.OrdinalIgnoreCase) => ReviewRules.WeaponNames(advanced).ToArray(),
            _ => []
        };
        var exact = options.FirstOrDefault(option => option.Equals(Subtype, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return [exact];

        // The store lists A5E base gear. Preserve the book's item name when the equivalent differs.
        if (Category is "Armor" or "Weapon" && !Subtype.Contains("shield", StringComparison.OrdinalIgnoreCase))
        {
            var alternate = (Category == "Armor" ? ReviewRules.ArmorNames(!advanced) : ReviewRules.WeaponNames(!advanced))
                .FirstOrDefault(option => option.Equals(Subtype, StringComparison.OrdinalIgnoreCase));
            if (alternate is not null)
                return [alternate];
        }

        if (Category == "Armor" && !Subtype.Contains("shield", StringComparison.OrdinalIgnoreCase))
        {
            var matches = options.Where(option => ReviewRules.ArmorProfile(advanced, option, null) is { } armor &&
                Subtype.Contains(armor.Category, StringComparison.OrdinalIgnoreCase)).ToArray();
            return matches.Length == 0 ? options : matches;
        }

        if (Category == "Weapon")
        {
            var matches = options.Where(option => Subtype.Contains(option, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (Subtype.Contains("sword", StringComparison.OrdinalIgnoreCase) && Subtype.Contains("any", StringComparison.OrdinalIgnoreCase))
                matches = options.Where(option => option.Contains("sword", StringComparison.OrdinalIgnoreCase) ||
                    Subtype.Contains("axe", StringComparison.OrdinalIgnoreCase) && option.Contains("axe", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length > 0)
                return matches;
        }

        return options;
    }

    internal string InventoryName(string basis) => BasesRequired(basis) ? $"{Name} ({basis})" : Name;

    private bool BasesRequired(string basis) => basis.Length > 0 &&
        (Subtype.Length == 0 || !basis.Equals(Subtype, StringComparison.OrdinalIgnoreCase)) &&
        !Name.Contains(basis, StringComparison.OrdinalIgnoreCase);

    internal ItemDefinition Definition(bool advanced, string basis)
    {
        var preset = EquipmentItems.Preset(advanced, Name);
        if (!IsMagic)
        {
            var standardKind = Category switch
            {
                "Clothing" => ItemKind.Clothing,
                "Containers" or "Equipment packs" => ItemKind.Container,
                "Tools" or "Instruments" => ItemKind.Tool,
                "Ammunition" => ItemKind.Ammunition,
                "Mounts" => ItemKind.Mount,
                "Vehicles" => ItemKind.Vehicle,
                "Trade goods" => ItemKind.TradeGood,
                "Spellcasting supplies" when Name != "Spellbook" => ItemKind.Focus,
                _ => ItemKind.Gear
            };

            return (preset ?? new(standardKind)) with { Attunement = Attunement, Consumable = Consumable || preset?.Consumable == true, Description = Description.Length > 0 ? Description : preset?.Description ?? "" };
        }
        var kind = Category switch
        {
            "Weapon" when Name.StartsWith("Ammunition ", StringComparison.OrdinalIgnoreCase) => ItemKind.Ammunition,
            "Weapon" => ItemKind.Weapon,
            "Armor" when EquipmentItems.ShieldNames(advanced).Contains(basis) => ItemKind.Shield,
            "Armor" => ItemKind.Armor,
            _ => preset?.Kind ?? ItemKind.MagicItem
        };
        var slot = Category == "Ring" ? EquipmentSlot.RingOne : Name.Split(' ', 2)[0] switch
        {
            "Amulet" or "Necklace" or "Pendant" or "Periapt" => EquipmentSlot.Neck,
            "Cloak" or "Cape" or "Mantle" => EquipmentSlot.Shoulders,
            "Crown" or "Circlet" or "Helm" or "Hat" => EquipmentSlot.Head,
            "Robe" or "Vest" => EquipmentSlot.Torso,
            "Belt" => EquipmentSlot.Waist,
            "Bracers" => EquipmentSlot.Wrists,
            "Gloves" or "Gauntlets" => EquipmentSlot.Hands,
            "Boots" or "Slippers" or "Sandals" => EquipmentSlot.Feet,
            "Goggles" or "Eyes" => EquipmentSlot.Eyes,
            _ => preset?.Slot
        };
        var bonus = Category is "Weapon" or "Armor" ? EnhancementTier : 0;
        var effects = preset?.Effects;
        if (bonus > 0)
            effects = kind is ItemKind.Shield or ItemKind.Armor ? new(ArmorClass: bonus) : new(Enhancement: bonus);

        return (preset ?? new(kind)) with
        {
            Kind = kind, BaseItem = basis, Slot = slot, Effects = effects, Attunement = Attunement,
            Consumable = Consumable, Description = Description.Length == 0 ? Tags : Description
        };
    }
}

public sealed record StorePurchase(StoreItem Item, string Basis, int Quantity, decimal Discount, decimal? OverridePrice,
    bool GroupPays, bool ToGroup)
{
    internal decimal? UnitPrice => OverridePrice ?? (Item.Price is { } listed
        ? decimal.Round(listed * (100m - Discount) / 100m, 2, MidpointRounding.AwayFromZero) : null);
    internal decimal? Total => UnitPrice * Quantity;

    internal (SavedCharacter Character, GroupInventoryState Group) Apply(SavedCharacter character, GroupInventoryState group)
    {
        if (Quantity is < 1 or > 999 || Discount is < 0 or > 100 || OverridePrice is < 0 or > 10_000_000 ||
            OverridePrice is { } price && price != decimal.Round(price, 2))
            throw new InvalidOperationException("Enter a valid quantity, discount, and price.");
        var cost = Total ?? throw new InvalidOperationException("Enter the DMÃ¢â‚¬â„¢s unit price for this item.");
        var personal = character.Sheet.Equipment.Wallet;
        var wallet = GroupPays ? group.Coins : personal;
        var remaining = wallet.Pay(cost) ?? throw new InvalidOperationException(
            $"The {(GroupPays ? "group" : "personal")} purse has only {wallet.FormatCoins()}.");

        var advanced = character.Sheet.Advanced;
        var bases = Item.Bases(advanced);
        if (bases.Length > 0 && !bases.Contains(Basis) || bases.Length == 0 && Basis.Length > 0)
            throw new InvalidOperationException("Choose a base item.");
        var items = Item.Contents is { Length: > 0 } contents
            ? contents.GroupBy(name => name).Select(entry =>
                new GroupItem(entry.Key, entry.Count() * Quantity, StandardStoreStock.Definition(advanced, entry.Key))).ToArray()
            : [new GroupItem(Item.InventoryName(Basis), Quantity,
                EquipmentItems.CustomDefinition(advanced, Item.InventoryName(Basis), Item.Definition(advanced, Basis)))];
        foreach (var purchase in items)
        {
            var item = purchase;
            var name = item.Name;
            var definition = item.Definition;
            if (ToGroup)
            {
                var previous = group.Items.FirstOrDefault(entry => entry.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (CanUpgrade(previous, definition))
                {
                    group = group with { Items = group.Items.Select(entry => entry == previous ? entry with { Definition = definition } : entry).ToArray() };
                    item = item with { Notes = previous!.Notes };
                }
                group = InventoryTransfer.AddToGroup(group, item);
            }
            else
            {
                var previousName = character.Sheet.Equipment.Items.FirstOrDefault(entry => entry.Equals(name, StringComparison.OrdinalIgnoreCase));
                var previous = previousName is null ? null : InventoryTransfer.Describe(character, previousName);
                if (CanUpgrade(previous, definition))
                {
                    var equipment = character.Sheet.Equipment;
                    equipment = equipment with
                    {
                        Definitions = new Dictionary<string, ItemDefinition>(equipment.Definitions ?? []) { [previous!.Name] = definition! }
                    };
                    character = character with { Sheet = character.Sheet with { Equipment = equipment } };
                    item = item with { Notes = previous.Notes };
                }
                (character, _) = InventoryTransfer.Move(character, new([item], new()), name, item.Quantity, false);
            }

        }

        if (cost > 0)
        {
            if (GroupPays)
                group = group with { Coins = remaining };
            else
                character = character with { Sheet = character.Sheet with { Equipment = character.Sheet.Equipment.WithWallet(remaining) } };
        }

        return (character, group);
    }

    private static bool CanUpgrade(GroupItem? item, ItemDefinition? definition) =>
        definition is not null && item is { Definition: null, Consumable: false, RequiresAttunement: false, SpentCharges: 0 };
}

internal static class StoreCatalog
{
    private static readonly Lazy<StoreItem[]> Catalog = new(() =>
    {
        using var stream = typeof(StoreCatalog).Assembly.GetManifestResourceStream("StoreItems.json");
        return stream is null ? [] : JsonSerializer.Deserialize(stream, StoreCatalogJsonContext.Default.StoreItemArray) ?? [];
    });

    internal static string? MagicItemDescription(string name) =>
        Catalog.Value.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Description;

    internal static StoreItem[] For(bool advanced, string shop, HashSet<string> books)
    {
        IEnumerable<StoreItem> MagicStock() => Catalog.Value
            .Concat(SpellShopStock.Reagents()).Concat(SpellShopStock.Scrolls(advanced, books));
        if (shop == "magic")
            return MagicStock().OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();

        var standard = StandardStoreStock.For(advanced);
        return shop switch
        {
            "smith" => standard.Where(item => item.Category is "Weapons" or "Armor" or "Shields" or "Ammunition" ||
                item.Name is "Smith’s tools" or "Iron (1 lb.)").ToArray(),
            "provisions" => standard.Where(item => item.Category is "Provisions" or "Trade goods").ToArray(),
            "outfitter" => standard.Where(item => item.Category is "Gear" or "Containers" or "Clothing" or
                "Tools" or "Instruments" or "Spellcasting supplies" or "Equipment packs").ToArray(),
            "equipment" => standard.Where(item => item.Category is "Equipment packs" or "Starting sets").ToArray(),
            "transport" => standard.Where(item => item.Category is "Mounts" or "Vehicles" or "Tack").ToArray(),
            _ => MagicStock().Concat(standard).OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }
}

[JsonSerializable(typeof(StoreItem[]))]
internal sealed partial class StoreCatalogJsonContext : JsonSerializerContext;
