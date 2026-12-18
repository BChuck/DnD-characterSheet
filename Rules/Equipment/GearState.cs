namespace DndCharacterSheet;

public sealed record GearState(string Right, string Left, bool TwoHanded,
    string[] Attuned, string[] RequiresAttunement, string[] Consumables, string[] OneHandedExceptions,
    int AttunementBonus = 0, Dictionary<string, string>? ItemNotes = null, Dictionary<EquipmentSlot, string>? WornItems = null)
{
    internal static GearState From(SavedCharacter character) => character.Gear ??
        new("", character.WieldedShield, false, [], [], [], []);
}

internal static class GearRules
{
    internal static bool RequiresBothHands(SavedCharacter character, GearState gear, string item) =>
        CharacterStats.IsTwoHanded(character.Sheet, item) && !gear.OneHandedExceptions.Contains(item);

    internal static GearState Equip(SavedCharacter character, GearState gear, string item, bool right)
    {
        if (item.Length > 0 && !character.Sheet.Equipment.Items.Contains(item))
            return gear;
        if (item.Length > 0 && RequiresBothHands(character, gear, item))
            return gear with { Right = item, Left = "", TwoHanded = true };

        if (gear.TwoHanded)
        {
            if (right || item.Length > 0)
                gear = gear with { Right = right ? gear.Right : "", TwoHanded = false };
        }
        var other = right ? gear.Left : gear.Right;
        if (item.Length > 0 && other == item && character.Sheet.Equipment.Items.Count(value => value == item) < 2)
            gear = right ? gear with { Left = "" } : gear with { Right = "" };

        return right ? gear with { Right = item } : gear with { Left = item };
    }

    internal static string Shield(SavedCharacter character)
    {
        var gear = GearState.From(character);
        return new[] { gear.Right, gear.Left }.Where(name => CharacterStats.IsShield(character.Sheet, name))
            .OrderBy(name => CharacterStats.SuppressesShieldAc(character.Sheet, name))
            .ThenByDescending(name => CharacterStats.ItemBase(character.Sheet, name) != "Light shield").FirstOrDefault() ?? "";
    }

    internal static int AttunementLimit(SavedCharacter character)
    {
        var artificer = character.Play?.Classes.FirstOrDefault(entry => entry.Name == "Artificer")?.Level ??
            (character.Sheet.ClassName == "Artificer" ? character.Sheet.ClassLevel : 0);
        return (artificer >= 18 ? 6 : artificer >= 14 ? 5 : artificer >= 10 ? 4 : 3) + GearState.From(character).AttunementBonus;
    }

    internal static bool UsuallyConsumable(string name) => name.StartsWith("Potion of ", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("Spell scroll", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Rations", StringComparison.OrdinalIgnoreCase) ||
        name is "Torch" or "Oil flask" or "Antitoxin" or "Holy water" or "Acid (vial)" or "Alchemist’s fire";

    internal static bool UsuallyAttunable(string name) => name is "Ring of Protection" or "Cloak of Protection"
        or "Boots of Speed" or "Amulet of Health" or "Headband of Intellect" or "Gauntlets of Ogre Power";

    internal static bool IsConsumable(SavedCharacter character, string item) =>
        UsuallyConsumable(item) || HealingDice(item) is not null || GearState.From(character).Consumables.Contains(item) ||
        EquipmentItems.Find(character.Sheet, item)?.Consumable == true;

    internal static (int Dice, int Bonus)? HealingDice(string name) => name.ToLowerInvariant() switch
    {
        "potion of healing" or "healing potion" => (2, 2),
        "potion of greater healing" => (4, 4),
        "potion of superior healing" => (8, 8),
        "potion of supreme healing" => (10, 20),
        _ => null
    };

    internal static SavedCharacter? RemoveOne(SavedCharacter character, string name, decimal received = 0)
        => RemoveItems(character, name, 1, received);

    internal static SavedCharacter? RemoveItems(SavedCharacter character, string name, int quantity, decimal received = 0)
    {
        var original = character.Sheet.Equipment.Items;
        if (quantity < 1 || original.Count(item => item == name) < quantity || ItemCurseRules.BlocksRemoval(character, name))
            return null;
        var items = new List<string>(original.Length - quantity);
        var remaining = quantity;
        foreach (var item in original)
        {
            if (item == name && remaining > 0)
                remaining--;
            else
                items.Add(item);
        }

        var gear = GearState.From(character);
        var armor = character.WornArmor;
        var count = items.Count(item => item == name);
        if (count < 2 && gear.Left == name && gear.Right == name)
            gear = gear with { Left = "" };
        if (count == 0)
        {
            if (gear.Right == name) gear = gear with { Right = "", TwoHanded = false };
            if (gear.Left == name) gear = gear with { Left = "" };
            if (armor == name) armor = "";
            gear = gear with
            {
                Attuned = ItemCurseRules.Active(character.Play).Any(entry => entry.Item == name && entry.Curse.LockAttunement)
                    ? gear.Attuned : gear.Attuned.Where(item => item != name).ToArray(),
                WornItems = gear.WornItems?.Where(entry => entry.Value != name).ToDictionary()
            };
        }
        var equipment = character.Sheet.Equipment with { Items = items.ToArray() };
        if (count == 0 && equipment.Appraisals?.ContainsKey(name) == true)
            equipment = equipment with { Appraisals = equipment.Appraisals.Where(entry => entry.Key != name).ToDictionary() };
        if (count == 0 && equipment.Definitions?.ContainsKey(name) == true)
            equipment = equipment with { Definitions = equipment.Definitions.Where(entry => entry.Key != name).ToDictionary() };
        if (received > 0)
            equipment = equipment.WithWallet(equipment.Wallet.CreditGold(received));
        var play = character.Play;
        if (count == 0 && play is not null)
        {
            var charges = EquipmentItems.ChargeKey(name);
            var capacity = MagicItemCharges.CustomPoolKey(name);
            var spellPrefix = ItemSpellRules.IndependentItemPrefix(name);
            play = play with { Uses = play.Uses.Where(entry => entry.Key != charges && entry.Key != capacity &&
                !entry.Key.StartsWith(spellPrefix, StringComparison.Ordinal)).ToDictionary() };
        }
        var updated = character with { Sheet = character.Sheet with { Equipment = equipment }, WornArmor = armor, Gear = gear, Play = play };
        return ReconcileEquipmentHp(character, updated with { WieldedShield = Shield(updated) });
    }

    internal static SavedCharacter ReconcileEquipmentHp(SavedCharacter previous, SavedCharacter updated)
    {
        if (updated.Play is not { } play || previous.Gear == updated.Gear && previous.WornArmor == updated.WornArmor)
            return updated;
        var original = EquipmentItems.EffectiveSheet(previous);
        var current = EquipmentItems.EffectiveSheet(updated);
        if (CharacterStats.Modifier(original, Ability.Constitution) == CharacterStats.Modifier(current, Ability.Constitution))
            return updated;
        var maximum = PlayRules.MaxHp(current, play);
        return play.HitPoints > maximum ? updated with { Play = play with { HitPoints = maximum } } : updated;
    }

    internal static bool CanUseItem(SavedCharacter character) =>
        TransformationRules.CanUseEquipment(character.Play) && !PlayRules.IsLethargic(character.Play) && (character.Play is not { InCombat: true } || character.Play is { TurnActive: true, ActionUsed: false } &&
            !(PlayRules.IsSlowed(character.Play) && character.Play.BonusUsed));

    internal static (SavedCharacter? Character, string Message) Consume(SavedCharacter character, string name)
    {
        if (!EquipmentItems.IsAttuned(character, name))
            return (null, $"Attune to {name} before using it.");
        if (!TransformationRules.CanUseEquipment(character.Play))
            return (null, "Your equipment is unavailable in this form.");
        if (!CanUseItem(character))
            return (null, "Using this item in combat requires an available action on your turn.");
        if (!IsConsumable(character, name) || RemoveOne(character, name) is not { } updated)
            return (null, "That consumable is no longer available.");

        if (EquipmentItems.Find(character.Sheet, name)?.Curse is { Trigger: CurseTrigger.Consumed } curse)
            updated = ItemCurseRules.Apply(updated, name, curse);
        var play = updated.Play ?? PlayState.Start(updated.Sheet);
        if (play.InCombat)
            play = play with { ActionUsed = true };
        var message = $"Used one {name}.";
        if (StoreCatalog.FindMagicItem(name)?.Name == "Potion of Resistance" &&
            ItemEffectRules.Read(EquipmentItems.Find(character.Sheet, name)?.Effects)
                .FirstOrDefault(effect => effect.Kind == ItemEffectKind.Resistance) is { } resistance)
        {
            var resistanceEffect = new ActiveEffect(name, 600, AffectsSelf: true, Summary: $"{resistance.Target} resistance for 1 hour.")
            {
                DamageResistance = resistance.Target
            };
            play = play with
            {
                Effects = [.. play.Effects.Where(effect => effect.Name != name), resistanceEffect]
            };
            message += $" Gained {resistance.Target.ToLowerInvariant()} resistance for 1 hour.";
        }
        if (HealingDice(name) is not null && !PlayRules.CanRegainHp(play))
            return (updated with { Play = play }, $"{message} Chill Touch prevented healing.");
        if (HealingDice(name) is { } potion)
        {
            var healing = potion.Bonus + Enumerable.Range(0, potion.Dice).Sum(_ => Random.Shared.Next(1, 5));
            var before = TransformationRules.CurrentHp(play);
            play = TransformationRules.Heal(play, healing, PlayRules.MaxHp(EquipmentItems.EffectiveSheet(updated), play));
            var actual = TransformationRules.CurrentHp(play) - before;
            message += $" Restored {actual} HP (rolled {healing}).";
        }
        return (updated with { Play = play }, message);
    }
}
