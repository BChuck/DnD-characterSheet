namespace DndCharacterSheet;

internal static class StandardStoreStock
{
    private static readonly Lazy<StoreItem[]> Legacy = new(() => Build(false));
    private static readonly Lazy<StoreItem[]> Advanced = new(() => Build(true));

    internal static StoreItem[] For(bool advanced) => (advanced ? Advanced : Legacy).Value;

    internal static ItemDefinition? Definition(bool advanced, string name)
    {
        var item = For(advanced).FirstOrDefault(entry => entry.Name == name);
        return item is null ? null : EquipmentItems.CustomDefinition(advanced, name, item.Definition(advanced, ""));
    }

    private static StoreItem[] Build(bool advanced)
    {
        var stock = new Dictionary<string, StoreItem>(StringComparer.OrdinalIgnoreCase);

        void Add(string name, decimal? price, string category, string source, string[]? contents = null)
        {
            stock[name] = new(name, category, "", "Standard", price, name == "Focus tattoo", 0, "", source, contents);
        }

        void AddPrices(string category, string source, string prices)
        {
            foreach (var entry in StartingEquipmentRules.Split(prices))
            {
                var pair = entry.Split(':');
                Add(pair[0], decimal.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture), category, source);
            }
        }

        const string legacySource = "2014 equipment list";
        const string advancedSource = "Level Up: Adventurer’s Guide";
        AddPrices("Gear", legacySource,
            "Abacus:2|Acid (vial):25|Alchemist’s fire:50|Antitoxin:50|Ball bearings (bag of 1,000):1|Bell:1|Blanket:0.5|Block and tackle:1|Book:25|Caltrops (bag of 20):1|Candle:0.01|Chain (10 feet):5|Chalk:0.01|Fishing tackle:1|Grappling hook:2|Hammer:1|Holy water:25|Hunting trap:5|Hooded lantern:5|Bullseye lantern:10|Lamp:0.5|Lock:10|Manacles:2|Magnifying glass:100|Mess kit:0.2|Mirror, steel:5|Paper:0.2|Parchment:0.1|Pick, miner’s:2|Pitons:0.05|Pole (10 feet):0.05|Portable ram:4|Shovel:2|Signal whistle:0.05|Signet ring:5|Silk rope (50 feet):10|Soap:0.02|Spyglass:100|Tent:2|Tinderbox:0.5|Whetstone:0.01|Ink bottle:10|Ink pen:0.02|Basic poison:100");
        AddPrices("Containers", legacySource,
            "Barrel:2|Basket:0.4|Bottle:2|Bucket:0.05|Chest:5|Flask:0.02|Jug:0.02|Pouch:0.5|Quiver:1|Sack:0.01|Vial:1|Iron pot:2");
        AddPrices("Clothing", legacySource, "Common clothes:0.5|Costume:5|Fine clothes:15|Robes:1|Traveler’s clothes:2");
        AddPrices("Tools", legacySource,
            "Alchemist’s supplies:50|Brewer’s supplies:20|Calligrapher’s supplies:10|Carpenter’s tools:8|Cartographer’s tools:15|Cobbler’s tools:5|Cook’s utensils:1|Glassblower’s tools:30|Jeweler’s tools:25|Leatherworker’s tools:5|Mason’s tools:10|Painter’s supplies:10|Potter’s tools:10|Smith’s tools:20|Tinker’s tools:50|Weaver’s tools:1|Woodcarver’s tools:1|Navigator’s tools:25|Disguise kit:25|Forgery kit:15|Poisoner’s kit:50|Dice set:0.1|Playing card set:0.5|Dragonchess set:1|Three-Dragon Ante set:1");
        AddPrices("Instruments", legacySource, "Bagpipes:30|Drum:6|Dulcimer:25|Flute:2|Horn:3|Lute:35|Lyre:30|Pan flute:12|Shawm:2|Viol:30");
        AddPrices("Spellcasting supplies", legacySource,
            "Arcane focus (crystal):10|Arcane focus (orb):20|Arcane focus (rod):10|Arcane focus (wand):10|Druidic focus (totem):1|Druidic focus (wooden staff):5|Druidic focus (yew wand):10|Holy symbol (amulet):5|Holy symbol (reliquary):5");
        AddPrices("Ammunition", legacySource, "Blowgun needles (50):1");
        AddPrices("Mounts", legacySource, "Camel:50|Donkey:8|Mule:8|Draft horse:50|Riding horse:75|Mastiff:25|Pony:30|Warhorse:400|Elephant:200");
        AddPrices("Vehicles", legacySource, "Carriage:100|Cart:15|Chariot:250|Sled:20|Wagon:35|Rowboat:50|Keelboat:3000|Sailing ship:10000|Galley:30000|Longship:10000|Warship:25000");
        AddPrices("Tack", legacySource, "Pack saddle:5|Saddlebags:4|Bit and bridle:2|Military saddle:20|Riding saddle:10|Exotic saddle:60");
        AddPrices("Provisions", legacySource, "Feed (1 day):0.05|Bread (loaf):0.02|Cheese (hunk):0.1|Meat (chunk):0.3");
        AddPrices("Trade goods", legacySource, "Wheat (1 lb.):0.01|Flour (1 lb.):0.02|Salt (1 lb.):0.05|Iron (1 lb.):0.1|Copper (1 lb.):0.5|Silver (1 lb.):5|Silk (1 sq. yd.):10|Pepper (1 lb.):2|Canvas (1 sq. yd.):0.1");

        foreach (var item in StartingEquipmentRules.Shop(false).Where(item => !advanced || IsSharedGear(item.Name)))
            Add(item.Name, item.Cost, Category(item.Name, advanced), legacySource);
        if (advanced)
        {
            foreach (var item in StartingEquipmentRules.Shop(true))
                Add(item.Name, item.Cost, Category(item.Name, advanced), advancedSource);
            AddPrices("Weapons", advancedSource,
                "Brass knuckles:4|Club:0.1|Dueling dagger:6|Light hammer:2|Punching dagger:4|Throwing dagger:3|Whip:2|Trident:10|Bastard sword:35|Flail:20|Greatclub:0.5|Morningstar:15|Saber:30|War pick:5|Glaive:12|Halberd:25|Pike:5|Scythe:1|Maul:20|Blowgun:1|Composite bow:200|Light crossbow:45|Heavy crossbow:100|Lance:10|Net:1|Garrotte:0.3|Spear-thrower:10");
            AddPrices("Armor", advancedSource, "Cloth brigandine:5");
            AddPrices("Ammunition", advancedSource, "Needles (50):1|Firearm bullets (10):10|Explosive arrows (4):80|Flaming arrows (4):60|Punching arrows (4):100");
            AddPrices("Spellcasting supplies", advancedSource,
                "Amulet divine focus:5|Emblem divine focus:5|Reliquary divine focus:5|Focus tattoo:75|Crystal arcane focus:10|Grimoire arcane focus:25|Orb arcane focus:10|Wand arcane focus:10|Staff nature focus:5|Totem nature focus:1");
            AddPrices("Provisions", advancedSource, "Supply:0.5");
            AddPrices("Gear", advancedSource, "One-person tent:1");
            foreach (var package in CharacterOptions.Classes.SelectMany(option => StartingEquipmentRules.AdvancedKit(option.DisplayName(true)).Packages))
            {
                Add(package.Name, package.Cost, "Starting sets", advancedSource, package.Items);
                foreach (var item in package.Items.Where(item => !stock.ContainsKey(item)))
                    Add(item, null, Category(item, advanced), "A5E starting equipment");
            }
        }

        foreach (var name in EquipmentItems.PresetNames(advanced).Where(name => !stock.ContainsKey(name)))
        {
            var definition = EquipmentItems.Preset(advanced, name);
            if (definition is not null && definition.Kind != ItemKind.MagicItem &&
                definition.Effects is null && definition.Activation is null && !definition.Attunement && name != "Bag of Holding")
                Add(name, null, Category(name, advanced), "Equipment catalog");
        }
        return stock.Values.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool IsSharedGear(string name) =>
        Category(name, false) is not ("Weapons" or "Armor" or "Shields" or "Equipment packs");

    private static string Category(string name, bool advanced)
    {
        if (name.EndsWith(" pack", StringComparison.OrdinalIgnoreCase))
            return "Equipment packs";
        if (name.StartsWith("Rations", StringComparison.OrdinalIgnoreCase) || name == "Waterskin" || name.StartsWith("Supply", StringComparison.Ordinal))
            return "Provisions";
        if (name.StartsWith("Needles (", StringComparison.OrdinalIgnoreCase))
            return "Ammunition";
        if (name == "Spellbook" || name.Contains("focus", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Holy symbol", StringComparison.OrdinalIgnoreCase))
            return "Spellcasting supplies";
        if (name is "Oil flask" or "Torch" or "Bedroll")
            return "Provisions";
        return EquipmentItems.Preset(advanced, name)?.Kind switch
        {
            ItemKind.Weapon => "Weapons",
            ItemKind.Armor => "Armor",
            ItemKind.Shield => "Shields",
            ItemKind.Ammunition => "Ammunition",
            ItemKind.Focus => "Spellcasting supplies",
            ItemKind.Container => "Containers",
            ItemKind.Clothing => "Clothing",
            ItemKind.Mount => "Mounts",
            ItemKind.Vehicle => "Vehicles",
            ItemKind.TradeGood => "Trade goods",
            ItemKind.Tool => "Tools",
            _ => "Gear"
        };
    }
}
