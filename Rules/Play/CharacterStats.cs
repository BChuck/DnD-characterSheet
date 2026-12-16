namespace DndCharacterSheet;

internal static class CharacterStats
{
    internal record Armor(string Name, string Category, int Base, int? DexterityCap = null, int Strength = 0);
    internal record Attack(string Name, int Bonus, AttackDamage[] Parts, bool Proficient, string DamageSuffix = "", bool Disadvantage = false)
    {
        internal AttackDamage? FlameDamage { get; init; }
        internal bool Enlarged { get; init; }
        internal string RollNote { get; init; } = "";
        internal string Breakdown { get; init; } = "";
        internal Ability AttackAbility { get; init; }
        internal string AttackRoll => Signed(Bonus) + RollNote;
        internal string Damage => FormatDamage(critical: false) + DamageSuffix;
        internal string CriticalDamage => FormatDamage(critical: true);

        private string FormatDamage(bool critical) => Parts.Length == 0 ? "—" :
            string.Join(" + ", Parts.Select(part => WeaponDamage.Format(part.Dice, part.Type, part.Modifier, critical)));
    }
    internal record AttackDamage(string Dice, string Type, int Modifier = 0);
    internal record Weapon(string Name, string Die, string Type, string Flags);

    private static readonly Dictionary<Ability, string[]> Skills = new()
    {
        [Ability.Strength] = ["Athletics"],
        [Ability.Dexterity] = ["Acrobatics", "Sleight of Hand", "Stealth"],
        [Ability.Constitution] = [],
        [Ability.Intelligence] = ["Arcana", "Culture", "Engineering", "History", "Investigation", "Nature", "Religion"],
        [Ability.Wisdom] = ["Animal Handling", "Insight", "Medicine", "Perception", "Survival"],
        [Ability.Charisma] = ["Deception", "Intimidation", "Performance", "Persuasion"]
    };

    private static readonly Armor[] LegacyArmor =
    [
        new("Padded armor", "Light", 11), new("Leather armor", "Light", 11), new("Studded leather", "Light", 12),
        new("Hide armor", "Medium", 12, 2), new("Chain shirt", "Medium", 13, 2), new("Scale mail", "Medium", 14, 2),
        new("Breastplate", "Medium", 14, 2), new("Half plate", "Medium", 15, 2),
        new("Ring mail", "Heavy", 14), new("Chain mail", "Heavy", 16, Strength: 13),
        new("Splint", "Heavy", 17, Strength: 15), new("Plate", "Heavy", 18, Strength: 15)
    ];
    private static readonly Armor[] AdvancedArmor =
    [
        new("Padded cloth", "Light", 11), new("Padded leather", "Light", 12), new("Cloth brigandine", "Light", 12),
        new("Leather brigandine", "Light", 13), new("Hide armor", "Medium", 13, 2),
        new("Chain shirt", "Medium", 13, 2), new("Scale mail", "Medium", 14, 2, 14),
        new("Bone breastplate", "Medium", 14, 2), new("Hauberk", "Heavy", 16, Strength: 13),
        new("Splint", "Heavy", 17, Strength: 15), new("Full plate", "Heavy", 18, Strength: 15)
    ];

    private static readonly Weapon[] LegacyWeapons =
        ("Club,1d4,bludgeoning,s|Dagger,1d4,piercing,sf|Greatclub,1d8,bludgeoning,s|Handaxe,1d6,slashing,s|Javelin,1d6,piercing,s|Light hammer,1d4,bludgeoning,s|Mace,1d6,bludgeoning,s|Quarterstaff,1d6,bludgeoning,s|Sickle,1d4,slashing,s|Spear,1d6,piercing,s|Light crossbow,1d8,piercing,sr|Dart,1d4,piercing,srf|Shortbow,1d6,piercing,sr|Sling,1d4,bludgeoning,sr|Battleaxe,1d8,slashing,m|Flail,1d8,bludgeoning,m|Glaive,1d10,slashing,m|Greataxe,1d12,slashing,m|Greatsword,2d6,slashing,m|Halberd,1d10,slashing,m|Lance,1d12,piercing,m|Longsword,1d8,slashing,m|Maul,2d6,bludgeoning,m|Morningstar,1d8,piercing,m|Pike,1d10,piercing,m|Rapier,1d8,piercing,mf|Scimitar,1d6,slashing,mf|Shortsword,1d6,piercing,mf|Trident,1d6,piercing,m|War pick,1d8,piercing,m|Warhammer,1d8,bludgeoning,m|Whip,1d4,slashing,mf|Blowgun,1,piercing,mr|Hand crossbow,1d6,piercing,mr|Heavy crossbow,1d10,piercing,mr|Longbow,1d8,piercing,mr|Net,0,,mr")
        .Split('|').Select(entry => entry.Split(',')).Select(p => new Weapon(p[0], p[1], p[2], p[3])).ToArray();

    internal static int Modifier(CharacterReviewData data, Ability ability) => SpellcastingRules.Modifier(data.Scores[(int)ability]);
    internal static int Proficiency(CharacterReviewData data) => 2 + (data.CharacterLevel - 1) / 4;
    internal static string Signed(int value) => value.ToString("+0;-0;+0");
    internal static int Initiative(CharacterReviewData data) =>
        Modifier(data, Ability.Dexterity) + (data.Feats.Contains("Alert") ? 5 : 0) +
        (data.Advanced && data.Origin == "Elf" && Feature(data, "Heritage Gift") == "Preternatural Awareness"
            ? Modifier(data, Ability.Wisdom) : 0);
    internal static int Darkvision(CharacterReviewData data, PlayState? play, IEnumerable<ItemEffect> effects)
    {
        var natural = TwilightDomainRules.Level(data, play) > 0 ? 300 :
            ArtificerSorcererRules.Sorcerer(data, play)?.Archetype == "Shadow Magic" ||
            data.Origin is RaceSpellRules.Duergar or "Elf (Drow)" ? 120 :
            data.Origin.StartsWith("Elf (", StringComparison.Ordinal) || data.Origin == "Elf" ? 60 : 0;
        return Math.Max(natural, ItemEffectRules.Maximum(effects, ItemEffectKind.Darkvision, 0));
    }
    internal static bool HasStyle(CharacterReviewData data, string style) =>
        data.Features.Any(entry => (entry.Key is "Fighting Style" or "Additional Fighting Style" or "Subclass Fighting Style") && entry.Value == style);

    internal static string? Feature(CharacterReviewData data, string name) => data.Features.FirstOrDefault(entry => entry.Key == name).Value;

    internal static IEnumerable<string> SkillsUnder(Ability ability, bool advanced) =>
        Skills[ability].Where(skill => advanced || skill is not ("Culture" or "Engineering"));

    internal static int SkillBonus(CharacterReviewData data, Ability ability, string skill) =>
        Modifier(data, ability) + Proficiency(data) *
        (data.Expertise.Contains(skill) && !data.Advanced ? 2 : data.Skills.Contains(skill) ? 1 : 0);

    internal static int HitDie(CharacterReviewData data) => data.ClassName switch
    {
        "Barbarian" or "Berserker" => 12,
        "Fighter" or "Paladin" or "Herald" or "Marshal" or "Ranger" => 10,
        "Sorcerer" or "Wizard" => 6,
        _ => 8
    };

    internal static int HitPoints(CharacterReviewData data) => Math.Max(1, HitDie(data) + Modifier(data, Ability.Constitution)
        + (data.Feats.Contains("Tough") ? 2 : 0) + (data.Origin == "Dwarf (Hill)" ? 1 : 0)
        + (data.Archetype is "Draconic Bloodline" or "Draconist" ? 1 : 0));

    private static readonly Weapon[] AdvancedWeapons =
        ("Brass knuckles,1d4,bludgeoning,m|Club,1d4,bludgeoning,s|Dagger,1d4,piercing,sf|Dueling dagger,1d4,piercing,mf|Light hammer,1d4,bludgeoning,m|Punching dagger,1d4,piercing,m|Sickle,1d4,slashing,s|Throwing dagger,1d4,piercing,mf|Whip,1d4,slashing,mf|Handaxe,1d6,slashing,s|Javelin,1d6,piercing,m|Mace,1d6,bludgeoning,s|Quarterstaff,1d6,bludgeoning,s|Scimitar,1d6,slashing,mf|Shortsword,1d6,slashing,mf|Spear,1d6,piercing,s|Trident,1d6,piercing,m|Bastard sword,1d8,slashing,m|Battleaxe,1d8,slashing,m|Flail,1d8,bludgeoning,m|Greatclub,1d8,bludgeoning,s|Longsword,1d8,slashing,m|Morningstar,1d8,bludgeoning,m|Rapier,1d8,piercing,mf|Saber,1d8,slashing,mf|Warhammer,1d8,bludgeoning,m|War pick,1d8,piercing,m|Glaive,1d10,slashing,m|Halberd,1d10,piercing or slashing,m|Pike,1d10,piercing,m|Scythe,1d10,slashing,m|Greataxe,1d12,slashing,m|Greatsword,2d6,slashing,m|Maul,2d6,bludgeoning,m|Blowgun,1d4,piercing,sr|Dart,1d4,piercing,mr|Sling,1d4,bludgeoning,sr|Hand crossbow,1d6,piercing,mr|Shortbow,1d6,piercing,mr|Composite bow,1d8,piercing,mr|Light crossbow,1d8,piercing,sr|Longbow,1d8,piercing,mr|Heavy crossbow,1d10,piercing,sr")
        .Split('|').Select(entry => entry.Split(',')).Select(parts => new Weapon(parts[0], parts[1], parts[2], parts[3])).ToArray();

    private static readonly Weapon[] RareWeapons =
    [
        new("Assassin’s gauntlet", "1d4", "piercing", "xf"), new("Boot dagger", "1d4", "piercing", "xf"),
        new("Ring blade", "1d6", "slashing", "x"), new("Double weapon", "1d8", "selected type", "x"),
        new("Sword pistol", "1d8", "piercing", "xf"), new("Spiked chain", "2d4", "bludgeoning and slashing", "x"),
        new("Mercurial maul", "2d6", "bludgeoning", "x"), new("Geared slingshot", "1d6", "bludgeoning", "xr"),
        new("Pistol", "1d10", "piercing", "xr"), new("Shotgun", "1d10", "piercing", "xr"),
        new("Carbine", "1d12", "piercing", "xr"), new("Ratcheting crossbow", "1d12", "piercing", "xr"),
        new("Revolver", "2d6", "piercing", "xr"), new("Musket", "2d8", "piercing", "xr"),
        new("Improvised weapon", "1d4", "appropriate type", "x")
    ];

    internal static bool IsRangedWeapon(CharacterReviewData data, string name) => FindWeapon(data, name)?.Flags.Contains('r') == true;

    internal static bool IsShield(string name) =>
        name is "Shield" or "Wooden shield" or "Light shield" or "Medium shield" or "Heavy shield" or "Tower shield";

    internal static string ItemBase(CharacterReviewData data, string name) =>
        data.Equipment.Definitions?.GetValueOrDefault(name)?.BaseItem is { Length: > 0 } basis ? basis : name;

    internal static bool IsShield(CharacterReviewData data, string name) =>
        data.Equipment.Definitions?.GetValueOrDefault(name)?.Kind == ItemKind.Shield || IsShield(ItemBase(data, name));

    private static IEnumerable<Weapon> Weapons(bool advanced) => advanced ? AdvancedWeapons.Concat(RareWeapons) : LegacyWeapons;
    private static Armor[] ArmorOptions(bool advanced) => advanced ? AdvancedArmor : LegacyArmor;
    internal static IEnumerable<string> WeaponNames(bool advanced) => Weapons(advanced).Select(weapon => weapon.Name);
    internal static IEnumerable<string> ArmorNames(bool advanced) => ArmorOptions(advanced).Select(armor => armor.Name);

    internal static bool IsWeapon(CharacterReviewData data, string name) => FindWeapon(data, name) is not null;

    internal static bool IsTwoHanded(CharacterReviewData data, string name)
    {
        if (data.Equipment.Definitions?.GetValueOrDefault(name) is { Kind: ItemKind.Weapon, BaseItem.Length: 0 } custom)
            return custom.TwoHanded;
        return RequiresTwoHands(data.Advanced, ItemBase(data, name));
    }

    internal static bool RequiresTwoHands(bool advanced, string name) => name is
        "Glaive" or "Greataxe" or "Greatsword" or "Halberd" or "Maul" or "Scythe" or "Composite bow"
        or "Shortbow" or "Longbow" or "Light crossbow" or "Heavy crossbow"
        or "Double weapon" or "Spiked chain" or "Mercurial maul" or "Geared slingshot" or "Carbine" or "Ratcheting crossbow" or "Musket"
        || (advanced ? name == "Quarterstaff" : name is "Greatclub" or "Pike" or "Lance");

    internal static string? VersatileDie(CharacterReviewData data, string name) =>
        data.Equipment.Definitions?.GetValueOrDefault(name) is { Kind: ItemKind.Weapon, VersatileDamage.Length: > 0 } custom
            ? custom.VersatileDamage : StockVersatileDie(data.Advanced, ItemBase(data, name));

    internal static string? StockVersatileDie(bool advanced, string name) => name switch
    {
        "Battleaxe" or "Warhammer" => "1d10",
        "Spear" or "Trident" => "1d8",
        "Bastard sword" or "Greatclub" when advanced => "1d10",
        "Longsword" when !advanced => "1d10",
        "Quarterstaff" when !advanced => "1d8",
        _ => null
    };

    private static Weapon? FindWeapon(CharacterReviewData data, string name) =>
        WeaponProfile(data.Advanced, name, EquipmentItems.Find(data, name));

    internal static Weapon? WeaponProfile(bool advanced, string name, ItemDefinition? definition)
    {
        var basis = definition?.BaseItem is { Length: > 0 } baseItem ? baseItem : name;
        var stock = Weapons(advanced).FirstOrDefault(weapon => weapon.Name == (basis == "Belaying pin (club)" ? "Club" : basis));
        if (definition is not { Kind: ItemKind.Weapon } custom)
            return stock;
        if (stock is null && custom.BaseItem.Length > 0)
            stock = Weapons(!advanced).FirstOrDefault(weapon => weapon.Name == basis);
        if (stock is null)
            return new(name, custom.Damage, custom.DamageType,
                $"{(custom.Simple ? "s" : "m")}{(custom.Ranged ? "r" : "")}{(custom.Finesse ? "f" : "")}");
        return stock with
        {
            Die = custom.Damage.Length > 0 ? custom.Damage : stock.Die,
            Type = custom.DamageType.Length > 0 ? custom.DamageType : stock.Type
        };
    }

    internal static IEnumerable<Armor> OwnedArmor(CharacterReviewData data) =>
        data.Equipment.Items.Distinct()
            .Select(name => ArmorProfile(data.Advanced, name, data.Equipment.Definitions?.GetValueOrDefault(name)))
            .OfType<Armor>();

    internal static Armor? ArmorProfile(bool advanced, string name, ItemDefinition? definition)
    {
        var basis = definition?.BaseItem is { Length: > 0 } baseItem ? baseItem : name;
        var stock = ArmorOptions(advanced).FirstOrDefault(armor => armor.Name == basis);
        if (stock is null && basis != name)
            stock = ArmorOptions(!advanced).FirstOrDefault(armor => armor.Name == basis);
        if (stock is not null)
            return stock with { Name = name };
        return definition is { Kind: ItemKind.Armor } custom
            ? new Armor(name, custom.ArmorCategory, custom.BaseArmorClass,
                custom.ArmorCategory == "Medium" ? 2 : null, custom.RequiredStrength)
            : null;
    }

    internal static IEnumerable<string> OwnedShields(CharacterReviewData data) => data.Equipment.Items
        .Where(name => IsShield(data, name)).Distinct();

    internal static bool ArmorProficient(CharacterReviewData data, Armor armor) =>
        data.Armor.Contains($"{armor.Category} armor") ||
        (data.Armor.Contains($"{armor.Category} armor (nonmetal)") &&
            ItemBase(data, armor.Name) is "Padded armor" or "Leather armor" or "Padded cloth" or "Padded leather" or "Hide armor" or "Bone breastplate") ||
        (armor.Category == "Light" && Feature(data, "Adroit Defense") == "Brutal Defense") ||
        (armor.Category == "Heavy" && Feature(data, "Battle Defense") == "Juggernaut");

    internal static bool ArmorStealthDisadvantage(CharacterReviewData data, Armor armor) =>
        ArmorStealthDisadvantage(data.Advanced, ItemBase(data, armor.Name), data.Equipment.Definitions?.GetValueOrDefault(armor.Name));

    internal static bool ArmorStealthDisadvantage(bool advanced, string name, ItemDefinition? definition) =>
        definition?.StealthDisadvantage == true ||
        (!advanced && name is ("Padded armor" or "Scale mail" or "Half plate" or "Ring mail" or "Chain mail" or "Splint" or "Plate"));

    internal static bool ShieldProficient(CharacterReviewData data, string shield) =>
        data.Armor.Contains("Shields") || (ItemBase(data, shield) == "Wooden shield" && data.Armor.Contains("Shields (nonmetal)"));

    internal static bool HasUntrainedArmor(CharacterReviewData data, Armor? armor, string shield) =>
        armor is not null && !ArmorProficient(data, armor) ||
        !data.Advanced && shield.Length > 0 && !ShieldProficient(data, shield);

    internal static bool HasUntrainedArmor(SavedCharacter character) =>
        TransformationRules.CanUseEquipment(character.Play) &&
        HasUntrainedArmor(character.Sheet, OwnedArmor(character.Sheet).FirstOrDefault(armor => armor.Name == character.WornArmor),
            GearRules.Shield(character));

    internal static bool SuppressesShieldAc(CharacterReviewData data, string shield) =>
        data.Advanced && IsShield(data, shield) && !ShieldProficient(data, shield);

    internal static int BaseShieldBonus(string basis) => basis switch { "" => 0, "Light shield" => 1, _ => 2 };

    internal static int DisplayedArmorClass(CharacterReviewData stats, Armor? armor, string armorName, string shield,
        SavedCharacter? character = null, List<string>? steps = null)
    {
        var sheet = character?.Sheet ?? stats;
        var play = character?.Play;
        int total = 0;
        void Add(string label, int amount)
        {
            total += amount;
            if (steps != null && amount != 0) steps.Add($"{label} {Signed(amount)}");
        }

        if (TransformationRules.Active(play)?.Form is { } form)
            Add("Form", form.ArmorClass);
        else
        {
            var basis = ArmorClass(stats, armor, shield);
            var shieldAc = SuppressesShieldAc(sheet, shield) ? 0 : BaseShieldBonus(ItemBase(stats, shield));
            var defense = armor != null && HasStyle(stats, "Defense") ? 1 : 0;
            var baseAc = armor?.Base ?? 10;
            Add(armor?.Name ?? "Base", baseAc);
            Add(armor is null ? "DEX and unarmored features" :
                armor.Category == "Light" && Feature(stats, "Adroit Defense") == "Brutal Defense" ? "STR" : "DEX after armor cap",
                basis - baseAc - defense - shieldAc);
            Add("Defense style", defense);
            Add("Shield", shieldAc);
            if (character != null)
            {
                Add("Armor enhancement", EquipmentItems.Enhancement(character, armorName));
                Add("Shield enhancement", EquipmentItems.Enhancement(character, shield));
                Add("Magic effects", ItemEffectRules.Total(EquipmentItems.ActiveEffects(character), ItemEffectKind.ArmorClass));
            }
            Add("Bladesong", SubclassFeatureRules.BladesongBonus(stats, play));
            Add("Warforged", sheet.Origin == RaceSpellRules.Warforged ? 1 : 0);
            Add("Armor infusion", ArtificerSorcererRules.InfusionBonus(sheet, play, armorName, true));
            if (!SuppressesShieldAc(sheet, shield)) Add("Shield infusion", ArtificerSorcererRules.InfusionBonus(sheet, play, shield, true));
            Add("Domain", SupplementalClericDomains.ArmorBonus(sheet, play, armor));
        }
        Add("Haste", PlayRules.IsHasted(play) ? 2 : 0);
        Add("Shield of Faith", PlayRules.HasSelfEffect(play, "Shield of Faith") ? 2 : 0);
        Add("Slow", PlayRules.IsSlowed(play) ? -2 : 0);
        return total;
    }

    internal static int ArmorClass(CharacterReviewData data, Armor? armor, string shield)
    {
        var dex = Modifier(data, Ability.Dexterity);
        var shieldBonus = data.Advanced && !ShieldProficient(data, shield) ? 0 : BaseShieldBonus(ItemBase(data, shield));
        if (armor is not null)
        {
            var armorModifier = armor.Category == "Light" && Feature(data, "Adroit Defense") == "Brutal Defense"
                ? Modifier(data, Ability.Strength) : dex;
            return armor.Base + (armor.Category == "Heavy" ? 0 : Math.Min(armorModifier, armor.DexterityCap ?? armorModifier))
                + shieldBonus + (HasStyle(data, "Defense") ? 1 : 0);
        }
        var ac = 10 + dex;
        if (data.ClassName == "Barbarian" || Feature(data, "Battle Defense") == "Rugged Defense")
            ac = Math.Max(ac, 10 + dex + Modifier(data, Ability.Constitution));
        if (shield.Length == 0 && (data.ClassName == "Monk" || Feature(data, "Adroit Defense") == "Agile Defense" ||
            Feature(data, "Defensive Blessing") == "Armor of Conviction"))
            ac = Math.Max(ac, 10 + dex + Modifier(data, Ability.Wisdom));
        if (data.Archetype == "Draconic Bloodline" || Feature(data, "Heritage Gift") == "Draconic Armor")
            ac = Math.Max(ac, 13 + dex);
        return ac + shieldBonus;
    }

    internal static int BaseSpeed(CharacterReviewData data) => data.Origin == "Elf (Wood)" ? 35 :
        data.Origin.StartsWith("Dwarf") || data.Origin.StartsWith("Gnome") || data.Origin.StartsWith("Halfling") ? 25 : 30;

    internal static int Speed(CharacterReviewData data, Armor? armor)
    {
        var dwarf = data.Origin.StartsWith("Dwarf");
        var speed = BaseSpeed(data);
        if (data.Advanced && Feature(data, "Battle Defense") == "Rugged Defense" && armor?.Category != "Heavy")
            speed += 5;
        if (data.Feats.Contains("Mobile"))
            speed += 10;
        if (!dwarf && armor is not null && data.Scores[(int)Ability.Strength] < armor.Strength &&
            Feature(data, "Battle Defense") != "Juggernaut")
            speed -= 10;
        return speed;
    }

    internal static IEnumerable<Attack> Attacks(CharacterReviewData data) =>
        data.Equipment.Items.Distinct().Select(name => WeaponAttack(data, name, false)).OfType<Attack>();

    // PHB p. 195 and Adventurer’s Guide p. 446. Either hand can lead.
    internal static bool CanPair(SavedCharacter character, string first, string other)
    {
        var data = character.Sheet;
        var gear = GearState.From(character);
        if (gear.TwoHanded || string.IsNullOrEmpty(first) || string.IsNullOrEmpty(other) ||
            GearRules.RequiresBothHands(character, gear, first) || GearRules.RequiresBothHands(character, gear, other) ||
            !IsWeapon(data, first) || !IsWeapon(data, other) || IsRangedWeapon(data, other) ||
            first == other && data.Equipment.Items.Count(name => name == other) < 2)
            return false;
        var main = ItemBase(data, first);
        var off = ItemBase(data, other);
        if (data.Advanced)
        {
            if (main is "Heavy crossbow" or "Longbow" or "Composite bow" or "Halberd" or "Pike" or "Scythe" or "Greataxe" or "Greatsword" or "Maul") return false;
            return off is "Brass knuckles" or "Dagger" or "Dueling dagger" or "Light hammer" or "Punching dagger" or
                "Sickle" or "Throwing dagger" or "Handaxe" or "Scimitar" or "Boot dagger" ||
                !IsRangedWeapon(data, first) && data.Feats.Contains("Dual-Wielding Expert");
        }
        static bool Light(string name) => name is "Club" or "Dagger" or "Handaxe" or "Light hammer" or
            "Sickle" or "Scimitar" or "Shortsword" or "Belaying pin (club)";
        return !IsRangedWeapon(data, first) && (data.Feats.Contains("Dual Wielder") || Light(main) && Light(off));
    }

    internal static Attack OffHandDamage(CharacterReviewData sheet, Attack attack)
    {
        var modifier = Modifier(sheet, attack.AttackAbility);
        if (modifier <= 0 || HasStyle(sheet, "Two-Weapon Fighting") || attack.Parts.Length == 0) return attack;
        // Change only the ability component. Enhancement and extra damage still apply.
        var parts = attack.Parts.ToArray();
        parts[0] = parts[0] with { Modifier = parts[0].Modifier - modifier };
        return attack with { Parts = parts };
    }

    internal static IEnumerable<Attack> EquippedAttacks(SavedCharacter character)
    {
        var sheet = EquipmentItems.EffectiveSheet(character);
        var gear = GearState.From(character);
        var (archetype, level) = AdvancedClericArchetypes.Of(sheet, character.Play);
        var fury = archetype == AdvancedClericArchetypes.Warpriest && level >= 8 ? Modifier(sheet, Ability.Wisdom) : 0;
        var victory = ElfBladesingerRules.BladesingerLevel(sheet, character.Play) >= 14
            ? SubclassFeatureRules.BladesongBonus(sheet, character.Play) : 0;
        var flame = archetype == AdvancedClericArchetypes.SunPriest && level >= 8 ? character.Play?.HarnessFlameType : null;
        var disadvantage = HasUntrainedArmor(character);
        return new[] { gear.Right, gear.Left }.Distinct()
            .Select(name => WeaponAttackWithBonus(sheet, name, gear.TwoHanded && name == gear.Right,
                EquipmentItems.Enhancement(character, name) + (character.Play?.ForgeBlessedItem == name ? 1 : 0) + ArtificerSorcererRules.InfusionBonus(sheet, character.Play, name, false), fury + (IsRangedWeapon(sheet, name) || gear.TwoHanded && name == gear.Right ? 0 : victory),
                character.Play?.BlessedWeapon == name ||
                (name == "Improvised weapon" && character.Play?.BlessedWeapon == "Improvised weapons"),
                includeItemDamage: EquipmentItems.IsAttuned(character, name))).OfType<Attack>()
            .Select(attack => attack with { Disadvantage = disadvantage,
                RollNote = new Conditions(character.Play).Attack(attack.AttackAbility, !IsRangedWeapon(sheet, attack.Name), sheet.Advanced, disadvantage) })
            .Select(attack => flame is null || attack.Damage == "—" ? attack : attack with
            {
                FlameDamage = new("0", flame, Modifier(sheet, Ability.Wisdom)),
                DamageSuffix = $" ({Signed(Modifier(sheet, Ability.Wisdom))} {flame.ToLowerInvariant()})"
            }).Select(attack => PlayRules.HasSelfEffect(character.Play, RaceSpellRules.EnlargeEffect) && attack.Damage != "—"
                ? attack with { Enlarged = true, DamageSuffix = $"{attack.DamageSuffix} + 1d4 (Enlarge)" } : attack);
    }

    internal static Attack? WeaponAttack(CharacterReviewData data, string name, bool twoHanded, bool includeItemDamage = true) =>
        WeaponAttackWithBonus(data, name, twoHanded, 0, includeItemDamage: includeItemDamage);

    private static Attack? WeaponAttackWithBonus(CharacterReviewData data, string name, bool twoHanded, int magicBonus, int extraDamage = 0,
        bool temporaryProficiency = false, bool includeItemDamage = true)
    {
        if (FindWeapon(data, name) is not { } weapon)
            return null;

        var ranged = weapon.Flags.Contains('r');
        var modifier = ranged ? Modifier(data, Ability.Dexterity) : Modifier(data, Ability.Strength);
        if (weapon.Flags.Contains('f'))
            modifier = Math.Max(Modifier(data, Ability.Strength), Modifier(data, Ability.Dexterity));
        var trained = temporaryProficiency || (!weapon.Flags.Contains('x') &&
            ((ranged && !weapon.Flags.Contains('s') && data.Weapons.Contains("Ranged martial weapons")) ||
             data.Weapons.Contains(weapon.Flags.Contains('s') ? "Simple weapons" : "Martial weapons"))) ||
            data.Weapons.Any(proficiency => proficiency.Equals(weapon.Name, StringComparison.OrdinalIgnoreCase) ||
                proficiency.Equals(weapon.Name + "s", StringComparison.OrdinalIgnoreCase) ||
                proficiency.Equals(weapon.Name + "es", StringComparison.OrdinalIgnoreCase));
        var bonus = modifier + magicBonus + (trained ? Proficiency(data) : 0)
            + (ranged && HasStyle(data, "Archery") ? 2 : 0);
        var die = (twoHanded ? VersatileDie(data, name) : null) ?? weapon.Die;
        var ability = weapon.Flags.Contains('f') ? (Modifier(data, Ability.Dexterity) > Modifier(data, Ability.Strength)
            ? Ability.Dexterity : Ability.Strength) : ranged ? Ability.Dexterity : Ability.Strength;
        var detail = $"{ability} {Signed(modifier)}" + (trained ? $" · Proficiency +{Proficiency(data)}" : " · Untrained")
            + (magicBonus == 0 ? "" : $" · Enhancement {Signed(magicBonus)}")
            + (ranged && HasStyle(data, "Archery") ? " · Archery +2" : "");
        modifier += magicBonus + extraDamage;
        var parts = new List<AttackDamage>();
        if (die != "0")
            parts.Add(new(die, weapon.Type, modifier));
        if (includeItemDamage && EquipmentItems.Find(data, name)?.ExtraDamage is { } extraComponents)
            parts.AddRange(extraComponents.Select(component => new AttackDamage(component.Dice, component.DamageType)));
        return new(name, bonus, parts.ToArray(), trained) { Breakdown = detail, AttackAbility = ability };
    }
}
