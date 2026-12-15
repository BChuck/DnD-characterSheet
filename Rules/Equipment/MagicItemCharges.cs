using System.Globalization;
using System.Text.RegularExpressions;

namespace DndCharacterSheet;

internal static class MagicItemCharges
{
    internal enum Recharge { Manual, Dawn, Dusk, Moonrise, ShortRest, LongRest }

    internal sealed record Pool(int Capacity, Recharge Event, int Dice, int Sides, int Bonus)
    {
        internal int Roll() => Bonus + Enumerable.Range(0, Dice).Sum(_ => Random.Shared.Next(1, Sides + 1));

        internal string RechargeText => Event switch
        {
            Recharge.Manual => "Follow the item’s recharge rules",
            Recharge.ShortRest => "Short or long rest",
            Recharge.LongRest => "Long rest",
            _ =>
            Dice == 0 ? $"{Bonus} at {Event.ToString().ToLowerInvariant()}" :
            $"{Dice}d{Sides}{(Bonus > 0 ? $"+{Bonus}" : "")} at {Event.ToString().ToLowerInvariant()}"
        };
    }

    // Capacity, recharge event, number of dice, die size, flat recovery.
    // A Manual entry has no automatic recovery.
    private const string CatalogPools = """
        Aegis of the Eternal Moon|3|Moonrise|0|0|1
        Amulet of the Pleasing Bouquet|3|Dawn|1|3|0
        Assembling Armor|6|Dawn|1|4|0
        Barbed Devil’s Bracelet|0|Manual|0|0|0
        Boots of Levitation|3|LongRest|0|0|3
        Bowl of Commanding Water Elementals|1|Dawn|0|0|1
        Brazier of Commanding Fire Elementals|1|Dawn|0|0|1
        Box of Bees|3|Dawn|1|3|0
        Bubble Wand|7|Dawn|1|6|1
        Candle of the Surreptitious Scholar|3|Dawn|1|3|0
        Cape of the Mountebank|1|LongRest|0|0|1
        Censer of Controlling Air Elementals|1|Dawn|0|0|1
        Charcoal Stick of Aversion|2|Dusk|0|0|1
        Circlet of Blasting|1|Dawn|0|0|1
        Cloak of Arachnida|1|LongRest|0|0|1
        Cloak of the Bat|1|LongRest|0|0|1
        Crystal Ball|1|ShortRest|0|0|1
        Crystal Ball of Mind Reading|1|ShortRest|0|0|1
        Crystal Ball of Telepathy|1|ShortRest|0|0|1
        Crystal Ball of True Seeing|1|ShortRest|0|0|1
        Cube of Force|36|Dawn|1|20|0
        Cubic Gate|3|Dawn|1|3|0
        Dagger of Venom|1|Dawn|0|0|1
        Death’s Essence Pendant|5|Dawn|1|4|0
        Elemental Quiver|20|Dawn|1|4|2
        Explorer’s Chalk|6|Dawn|1|6|0
        Faerie Love Letter|1|LongRest|0|0|1
        Eyes of Charming|3|Dawn|0|0|3
        Flask of Inebriation|2|Dawn|0|0|1
        Focusing Eye|3|Dusk|0|0|1
        Gem of Brightness|50|Manual|0|0|0
        Gem of Seeing|3|Dawn|1|3|0
        Glass Ring|2|Dawn|0|0|1
        Goblin Mask|5|Dawn|1|4|1
        Hammer of Thunderbolts|5|Dawn|1|4|1
        Helm of Teleportation|3|Dawn|1|3|0
        Helm of Telepathy|1|LongRest|0|0|1
        Inkpot of the Thrifty Apprentice|3|Dawn|1|3|0
        Inspiring Pahu|2|Dawn|0|0|1
        Javelin of Lightning|1|Dawn|0|0|1
        Library Scarf|3|Dawn|1|3|0
        Listening Quills|3|Dawn|1|3|0
        Luck Blade|0|Manual|0|0|0
        Mace of Terror|3|Dawn|1|3|0
        Medallion of Thoughts|3|Dawn|1|3|0
        Memory Leaf|3|Dawn|0|0|3
        Message Stones|1|Dawn|0|0|1
        Mindrazor|1|ShortRest|0|0|1
        Mirror Shield|3|Dawn|1|3|0
        Mug of Warming|3|Dawn|0|0|1
        Orb of Dragonkind|7|Dawn|1|4|3
        Perfect Disguise|3|Dawn|0|0|1
        Pipes of Haunting|3|Dawn|1|3|0
        Pipes of the Sewers|3|Dawn|1|3|0
        Plate Armor of Etherealness|1|Dawn|0|0|1
        Quick Canoe Paddle|2|Dawn|0|0|1
        Ring of Animal Influence|3|Dawn|1|3|0
        Ring of Elemental Command|5|Dawn|1|4|1
        Ring of Evasion|3|Dawn|1|3|0
        Ring of Shooting Stars|6|Dawn|1|6|0
        Ring of the Ram|3|Dawn|1|3|0
        Ring of Three Wishes|3|Manual|0|0|0
        Robe of Scintillating Colors|3|Dawn|1|3|0
        Robe of Stars|6|Dusk|1|6|0
        Rod of Alertness|1|Dawn|0|0|1
        Rod of Rulership|1|Dawn|0|0|1
        Scarab of Protection|12|Manual|0|0|0
        Sea Witch’s Amulet|3|Manual|0|0|0
        Second-Light Lantern|4|Dusk|0|0|1
        Snake-Eye Bones|2|Dawn|0|0|1
        Staff of Charming|10|Dawn|1|8|2
        Staff of Fire|10|Dawn|1|6|4
        Staff of Frost|10|Dawn|1|6|4
        Staff of Gravity Bending|10|Dawn|1|6|4
        Staff of Healing|10|Dawn|1|6|4
        Staff of Power|20|Dawn|2|8|4
        Staff of Striking|10|Dawn|1|6|4
        Staff of Swarming Insects|10|Dawn|1|6|4
        Staff of the Magi|50|Dawn|4|6|2
        Staff of the Web-Tender|8|Dawn|1|6|2
        Staff of the Woodlands|10|Dawn|1|6|4
        Staff of Withering|3|Dawn|1|3|0
        Subtle Mage Gloves|4|Dawn|1|3|0
        Talisman of Pure Good|7|Manual|0|0|0
        Talisman of Ultimate Evil|6|Manual|0|0|0
        Tome of the Endless Tale|3|Dawn|1|3|0
        Trident of Fish Command|3|Dawn|1|3|0
        Veil of Fate|2|LongRest|0|0|2
        Wand of Binding|7|Dawn|1|6|1
        Wand of Cobwebs|10|Dusk|1|6|4
        Wand of Elocution|5|Dawn|1|4|1
        Wand of Enemy Detection|7|Dawn|1|6|1
        Wand of Erudition|5|Dawn|1|4|1
        Wand of Fear|7|Dawn|1|6|1
        Wand of Magic Detection|7|Dawn|1|6|1
        Wand of Paralysis|7|Dawn|1|6|1
        Wand of Polymorph|7|Dawn|1|6|1
        Wand of the Scribe|0|Dawn|0|0|3
        Wand of Web|7|Dawn|1|6|1
        Wand of Wonder|7|Dawn|1|6|1
        Warpblade|5|Dawn|1|4|1
        Waystone|3|Dawn|0|0|1
        Wig of Styling|2|Dawn|0|0|1
        Wood Woad Amulet|1|Dusk|0|0|1
        """;

    private static readonly Dictionary<string, Pool> Pools = CatalogPools.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split('|'))
        .ToDictionary(parts => parts[0], parts => new Pool(
            int.Parse(parts[1], CultureInfo.InvariantCulture), Enum.Parse<Recharge>(parts[2]),
            int.Parse(parts[3], CultureInfo.InvariantCulture), int.Parse(parts[4], CultureInfo.InvariantCulture),
            int.Parse(parts[5], CultureInfo.InvariantCulture)), StringComparer.OrdinalIgnoreCase);

    internal static Pool? For(string name) =>
        Pools.GetValueOrDefault(name) ??
        (StoreCatalog.FindMagicItem(name) is { } stock ? Pools.GetValueOrDefault(stock.Name) : null);

    internal static string? CatalogDescription(string name) => StoreCatalog.FindMagicItem(name)?.Description;

    internal static bool HasSpecialUses(string description) => Regex.IsMatch(description,
        @"\b(?:charges?|recharges?|once (?:each|per|every)|can(?:not|['’]t) be used again|until the next (?:dawn|dusk)|regain(?:s)? (?:all|any) expended uses)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static string CustomPoolKey(string name) => "equipment-capacity:" + name;

    internal static int CastingCapacity(SavedCharacter character, string item, ItemDefinition? definition) =>
        definition?.Activation?.Charges ?? (For(item) is { Capacity: > 0 } fixedPool
            ? fixedPool.Capacity : character.Play?.Uses.GetValueOrDefault(CustomPoolKey(item)) ?? 0);

}
