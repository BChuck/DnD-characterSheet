namespace DndCharacterSheet;

public enum CurseTrigger { Equipped, Attuned, EquippedAndAttuned, Manual, Consumed }

public sealed record ItemCurse(CurseTrigger Trigger, bool LockEquipment, bool LockInventory, bool LockAttunement,
    string Description, string RemovalCondition, int MaxHpReduction = 0, string Vulnerabilities = "", bool EndsWithTrigger = false);

public sealed record ActiveItemCurse(string Item, ItemCurse Curse);

internal static class ItemCurseRules
{
    internal static ActiveItemCurse[] Active(PlayState? play) => play?.ItemCurses ?? [];
    internal static bool BlocksRemoval(SavedCharacter character, string item) => Active(character.Play)
        .Any(entry => entry.Item == item && (entry.Curse.LockInventory || entry.Curse.LockEquipment));

    private static int Equipped(SavedCharacter character, string item)
    {
        var gear = GearState.From(character);
        return (character.WornArmor == item ? 1 : 0) + (gear.Right == item ? 1 : 0) +
            (gear.Left == item ? 1 : 0) + (gear.WornItems?.Values.Count(value => value == item) ?? 0);
    }

    private static bool Triggered(SavedCharacter character, string item, CurseTrigger trigger)
    {
        var attuned = GearState.From(character).Attuned.Contains(item);
        return trigger switch
        {
            CurseTrigger.Equipped => Equipped(character, item) > 0,
            CurseTrigger.Attuned => attuned,
            CurseTrigger.EquippedAndAttuned => attuned && Equipped(character, item) > 0,
            _ => false
        };
    }

    internal static string? BlockedChange(SavedCharacter before, SavedCharacter after)
    {
        foreach (var (item, curse) in Active(before.Play))
        {
            if (!Active(after.Play).Any(entry => entry.Item == item))
                continue;
            if (curse.LockEquipment && Equipped(after, item) < Equipped(before, item))
                return $"Lift the curse on {item} before removing or replacing it.";
            if (curse.LockAttunement && GearState.From(before).Attuned.Contains(item) && !GearState.From(after).Attuned.Contains(item))
                return $"Lift the curse on {item} before ending attunement.";
        }
        return null;
    }

    internal static SavedCharacter Reconcile(SavedCharacter? before, SavedCharacter after)
    {
        if (after.Play is { } play)
            after = after with { Play = play with
            {
                ItemCurses = Active(play).Where(entry => !entry.Curse.EndsWithTrigger || Triggered(after, entry.Item, entry.Curse.Trigger)).ToArray()
            } };
        foreach (var item in after.Sheet.Equipment.Items.Distinct())
        {
            var curse = EquipmentItems.Find(after.Sheet, item)?.Curse;
            if (curse is not null && Triggered(after, item, curse.Trigger) &&
                (before is null || !Triggered(before, item, curse.Trigger)))
                after = Apply(after, item, curse);
        }
        return after;
    }

    internal static SavedCharacter Initialize(SavedCharacter character) =>
        character.Play?.ItemCurses is null ? Reconcile(null, character) : character;

    internal static SavedCharacter Apply(SavedCharacter character, string item, ItemCurse curse)
    {
        var play = character.Play ?? PlayState.Start(character.Sheet);
        if (Active(play).Any(entry => entry.Item == item))
            return character;
        play = play with { ItemCurses = [.. Active(play), new(item, curse)] };
        var maxHp = PlayRules.MaxHp(EquipmentItems.EffectiveSheet(character), play);
        return character with { Play = play with { HitPoints = Math.Min(play.HitPoints, maxHp) } };
    }

    internal static SavedCharacter Lift(SavedCharacter character, ActiveItemCurse entry)
    {
        if (character.Play is not { } play)
            return character;
        var gear = GearState.From(character);
        if (entry.Curse.LockAttunement)
            gear = gear with { Attuned = gear.Attuned.Where(item => item != entry.Item).ToArray() };
        return character with { Gear = gear, Play = play with { ItemCurses = Active(play).Where(curse => curse != entry).ToArray() } };
    }

    internal static IEnumerable<string> Vulnerabilities(PlayState play) => Active(play).SelectMany(entry =>
        entry.Curse.Vulnerabilities.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    internal static bool IsVulnerable(PlayState play, string damageType) =>
        Vulnerabilities(play).Contains(damageType, StringComparer.OrdinalIgnoreCase);
}
