namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private PlayState RecordLeadWeapon(PlayState state, string? weapon)
    {
        if (weapon is null) return state;
        var gear = GearState.From(Character);
        var other = weapon == gear.Right ? gear.Left : gear.Right;
        if (!CharacterStats.CanPair(Character, weapon, other)) return state;
        return state with { OffHandOptions = (state.OffHandOptions ?? []).Append(other).Distinct().ToArray() };
    }

    private IEnumerable<Move> OffHandMoves()
    {
        if (!TransformationRules.CanUseEquipment(State)) yield break;
        var gear = GearState.From(Character);
        foreach (var equipped in CharacterStats.EquippedAttacks(Character))
        {
            var first = equipped.Name == gear.Left ? gear.Right : gear.Left;
            if (!CharacterStats.CanPair(Character, first, equipped.Name)) continue;
            if (State.SecondOffHand is { } second && second != equipped.Name) continue;
            if (State.OffHandOptions is { Length: > 0 } options && !options.Contains(equipped.Name)) continue;
            var attack = CharacterStats.OffHandDamage(Stats, equipped);
            yield return new($"Off-hand attack · {attack.Name}", "off-hand", MeleeAttack:true,
                WeaponName:attack.Name, OffHand:attack,
                Instruction:State.SecondOffHand is not null ? "Second attack · same bonus action" :
                    Sheet.Advanced && PlayRules.AttackCount(State, true) > 1 ? "Two attacks with one bonus action" : null);
        }
    }

    private IEnumerable<Move> BonusMovement()
    {
        var rogue = ClassLevel("Rogue") >= 2;
        var sprint = CharacterStats.Feature(Sheet, "Rewoven With Magic") == "Quickling Sprint";
        var escape = Sheet.Origin.Contains("Goblin", StringComparison.OrdinalIgnoreCase) && !Sheet.Origin.Contains("Hobgoblin", StringComparison.OrdinalIgnoreCase);
        foreach (var option in new[] { "Dash", "Disengage", "Hide" })
        {
            if (rogue) yield return new($"Cunning Action · {option}", "movement");
            else if (escape && option != "Dash") yield return new($"Nimble Escape · {option}", "movement");
            else if (sprint && option != "Hide")
                yield return new($"Quickling Sprint · {option}", "movement", "Quickling Sprint", CharacterStats.Proficiency(Sheet));
        }
        if (rogue && (Sheet.Advanced || State.Classes.Any(c => c.Name == "Rogue" && c.Level >= 3 && c.Archetype == "Thief")))
            yield return new("Cunning Action · Use an Object", "movement");
        if (Sheet.Advanced)
        {
            yield return new("Tumble", "movement", Instruction:"Resolve the contest to move through a hostile creature’s space.");
            yield return new("Back-to-Back", "movement", Instruction:"Stand beside an ally to prevent flanking. While both stay still, add 2 to passive Perception until your next turn.");
        }
    }
}
