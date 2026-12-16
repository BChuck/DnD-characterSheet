namespace DndCharacterSheet;

internal sealed record CompanionMove(string Name, string Timing, int Limit = 1,
    CreaturePresetAttack? Attack = null, string? Dice = null, string? Note = null,
    int Daily = 0, int Recharge = 0, string? Pool = null, string? Requires = null)
{
    internal string Resource => Pool ?? Name;
    internal string Key => $"{Timing}:{Name}";
    internal int Uses(CompanionCreature pet) => pet.Spent?.GetValueOrDefault(Resource) ?? 0;

    internal int Remaining(CompanionCreature pet)
    {
        var moves = pet.Moves ?? [];
        if (pet.Hp <= 0 && Name != "Death Throes" || pet.Waiting?.Contains(Resource) == true || Daily > 0 && Uses(pet) >= Daily) return 0;
        if (Requires != null && !moves.Contains(Requires)) return 0;
        if (Timing == "Effect") return 1;
        if (Timing == "Multiattack")
        {
            if (moves.Any(m => m.StartsWith("Action:"))) return 0;
            return Math.Max(0, Limit - moves.Count(m => m == Key));
        }
        if (Timing == "Action" && moves.Any(m => m.StartsWith("Multiattack:"))) return 0;
        return moves.Any(m => m.StartsWith(Timing + ":")) ? 0 : 1;
    }

    internal CompanionCreature Spend(CompanionCreature pet)
    {
        if (Remaining(pet) == 0 || Timing == "Effect") return pet;
        var spent = pet.Spent;
        if (Daily > 0) spent = new(spent ?? []) { [Resource] = Uses(pet) + 1 };
        return pet with
        {
            Moves = [.. pet.Moves ?? [], Key], Spent = spent,
            Waiting = Recharge > 0 ? [.. pet.Waiting ?? [], Resource] : pet.Waiting
        };
    }

    internal CompanionCreature RechargeRoll(CompanionCreature pet, int face)
    {
        if (face is < 1 or > 6 || Recharge is 0 or > 6 || pet.Waiting?.Contains(Resource) != true ||
            pet.Moves?.Any(m => m == Key || Pool == "Breath" && m.EndsWith(" Breath")) == true ||
            pet.RechargeAttempts?.Contains(Resource) == true) return pet;
        return pet with
        {
            Waiting = face >= Recharge ? pet.Waiting.Where(n => n != Resource).ToArray() : pet.Waiting,
            RechargeAttempts = [.. pet.RechargeAttempts ?? [], Resource],
            RechargeResult = $"{Resource} · rolled {face} · {(face >= Recharge ? "ready" : "try again next turn")}"
        };
    }
}

internal static class CompanionActions
{
    // Each component of a mixed Multiattack has its own limit. Alternatives like
    // throwing a rock instead of making two fists consume the whole action.
    private static int MultiLimit(CreaturePreset block, string attack) => block.Name switch
    {
        "Ape" or "Giant Ape" => attack == "Fist" ? 2 : 0,
        "Adult Gold Dragon" => attack switch { "Claw" => 2, "Bite" => 1, _ => 0 },
        "Giant Scorpion" => attack == "Claw" ? 2 : 1,
        _ when block.SpiritAttacks > 1 => block.SpiritAttacks,
        _ when block.Multiattack != null => block.Attacks.Length == 1 ? 2 : 1,
        _ => 0
    };

    internal static IEnumerable<CompanionMove> List(CreaturePreset block, bool familiar)
    {
        if (!familiar)
        {
            foreach (var attack in block.Attacks)
            {
                var count = MultiLimit(block, attack.Name);
                var web = attack.Name == "Web";
                // Spider venom is a separate save, not part of the critical hit.
                var damage = block.Name is "Giant Spider" or "Giant Wolf Spider" or "Spider"
                    ? attack.Damage.Split(" + ", 3) : [];
                var dice = damage.Length == 3 ? string.Join(" + ", damage.Take(2)) :
                    damage.Length == 2 ? damage[0] : attack.Damage;
                yield return new(attack.Name, count > 0 ? "Multiattack" : "Action", Math.Max(1, count),
                    attack, web ? null : dice, web ? "Restrained on hit. DC 12 STR check to escape." : null,
                    Recharge: web ? 5 : 0);
            }
        }
        foreach (var move in Special(block))
            if (!familiar || move.Attack == null && move.Name != "Venom") yield return move;
        foreach (var name in new[] { "Help", "Dodge", "Dash", "Disengage", "Hide", "Search" })
            yield return new(name, "Action");
        if (familiar) yield return new("Deliver touch spell", "Reaction", Note: "Within 100 ft. of the caster.");
    }

    private static IEnumerable<CompanionMove> Special(CreaturePreset b)
    {
        var strike = b.Attacks.FirstOrDefault();
        var level = b.SummonLevel;
        switch (b.Name)
        {
            case "Celestial Spirit (Defender)":
                yield return new("Mace · temporary HP", "Effect", Dice: "1d10 temporary HP", Note: "On a hit. Choose the spirit or a visible ally within 10 ft. of the target.");
                goto case "Celestial Spirit (Avenger)";
            case "Celestial Spirit (Avenger)":
                yield return new("Healing Touch", "Action", Dice: $"2d8 + {level} healing", Daily: 1);
                break;
            case "Aberrant Spirit (Star Spawn)":
                yield return new("Whispering Aura", "Effect", Dice: "2d6 psychic", Note: "Start of turn · WIS save within 5 ft."); break;
            case "Aberrant Spirit (Slaad)":
                yield return new("Regenerate", "Start", Note: "Restore 5 HP at turn start if above 0 HP."); break;
            case "Construct Spirit (Clay)":
                yield return new("Berserk Lashing", "Reaction", Attack: strike, Dice: strike?.Damage, Note: "When damaged. Random adjacent target, otherwise move toward an enemy."); break;
            case "Construct Spirit (Metal)":
                yield return new("Heated Body", "Effect", Dice: "1d10 fire", Note: "Touch or melee hit within 5 ft."); break;
            case "Construct Spirit (Stone)":
                yield return new("Stony Lethargy", "Effect", Note: "WIS save when a visible creature starts within 10 ft."); break;
            case "Fey Spirit (Fuming)" or "Fey Spirit (Mirthful)" or "Fey Spirit (Tricksy)":
                yield return new("Fey Step", "Bonus", Note: "Teleport up to 30 ft. and apply the selected mood."); break;
            case "Fiendish Spirit (Demon)":
                yield return new("Death Throes", "Effect", Dice: $"2d10 + {level} fire", Note: "At 0 HP or spell end · DEX save for half within 10 ft."); break;
            case "Fiendish Spirit (Yugoloth)":
                yield return new("Teleport", "Effect", Note: "After each attack, teleport up to 30 ft. to a visible unoccupied space."); break;
            case "Shadow Spirit (Fear)":
                yield return new("Shadow Stealth", "Bonus", Note: "Hide in dim light or darkness.");
                goto case "Shadow Spirit (Fury)";
            case "Shadow Spirit (Fury)":
            case "Shadow Spirit (Despair)":
                yield return new("Dreadful Scream", "Action", Note: "WIS save within 30 ft. against frightened.", Daily: 1); break;
            case "Undead Spirit (Ghostly)":
                yield return new("Incorporeal Passage", "Effect", Dice: "1d10 force", Note: "Per 5 ft. ejected from an object."); break;
            case "Steel Defender":
                yield return new("Repair", "Action", Dice: $"2d8 + {b.OwnerProficiency} healing", Daily: 3);
                yield return new("Deflect Attack", "Reaction", Dice: b.ReactionDice, Note: "Impose disadvantage on a visible attacker within 5 ft. targeting someone else."); break;
            case "Homunculus Servant":
                yield return new("Channel Magic", "Reaction", Note: "Deliver a touch spell within 120 ft. of the caster."); break;
            case "Wildfire Spirit":
                yield return new("Fiery Teleportation", "Action", Dice: $"1d6 + {b.OwnerProficiency} fire", Note: "Teleport up to 15 ft. DEX save near the departure point."); break;
            case "Planetar":
                yield return new("Healing Touch", "Action", Dice: "6d8 + 3 healing", Daily: 4); break;
            case "Adult Gold Dragon":
                yield return new("Frightful Presence", "Multiattack", Note: "DC 21 WIS.");
                yield return new("Fire Breath", "Action", Dice: "12d10 fire", Note: "60 ft. cone · DC 21 DEX for half.", Recharge: 5, Pool: "Breath");
                yield return new("Weakening Breath", "Action", Note: "60 ft. cone · DC 21 STR.", Recharge: 5, Pool: "Breath"); break;
            case "Air Elemental":
                yield return new("Whirlwind", "Action", Dice: "3d8 + 2 bludgeoning", Note: "DC 13 STR.", Recharge: 4); break;
            case "Water Elemental":
                yield return new("Whelm", "Action", Dice: "2d8 + 4 bludgeoning", Note: "DC 15 STR · escape DC 14.", Recharge: 4); break;
            case "Fire Elemental":
                yield return new("Fire Form", "Effect", Dice: "1d10 fire"); break;
            case "Spider" or "Giant Spider" or "Giant Wolf Spider" or "Poisonous Snake" or "Giant Poisonous Snake" or "Imp" or "Giant Scorpion" or "Quasit":
                var (dice, dc) = b.Name switch
                {
                    "Spider" => ("1d4", 9), "Giant Spider" => ("2d8", 11), "Giant Wolf Spider" => ("2d6", 11),
                    "Giant Scorpion" => ("4d10", 12), "Quasit" or "Poisonous Snake" => ("2d4", 10), _ => ("3d6", 11)
                };
                yield return new("Venom", "Effect", Dice: dice + " poison", Note: $"DC {dc} CON after a venomous hit." +
                    (b.Name is "Spider" or "Quasit" ? "" : " Half on success."));
                break;
            case "Lion" or "Panther" or "Tiger" or "Warhorse":
                var follow = b.Attacks.First(a => a.Name is "Bite" or "Hooves");
                yield return new("Follow-up " + follow.Name, "Bonus", Attack: follow, Dice: follow.Damage, Note: "Only after the qualifying charge or pounce against a prone target.",
                    Requires: b.Name == "Warhorse" ? "Action:Hooves" : "Action:Claw"); break;
            case "Boar" or "Giant Boar" or "Elk" or "Giant Elk":
                yield return new("Charge", "Effect", Dice: b.Name == "Boar" ? "1d6 damage" : "2d6 damage", Note: "After moving 20 ft. straight toward the target and hitting."); break;
            case "Giant Toad":
                yield return new("Swallow", "Action", Attack: strike, Dice: strike?.Damage, Note: "Bite a grappled Medium or smaller target.");
                yield return new("Digestion", "Effect", Dice: "3d6 acid", Note: "Start of turn while swallowed."); break;
            case "Giant Octopus" or "Octopus":
                yield return new("Ink Cloud", "Action", Note: "Underwater. Recharge on short or long rest.", Recharge: 7);
                yield return new("Escape with Dash", "Bonus", Requires: "Action:Ink Cloud"); break;
        }
        if (b.Name is "Boar" or "Giant Boar")
            yield return new("Relentless", "Trigger", Note: $"Stay at 1 HP instead of dropping to 0 from { (b.Name == "Boar" ? 7 : 10) } damage or less. Use before recording damage. Recharges on rest.", Recharge: 7);
        if (b.Name is "Sprite" or "Quasit" or "Imp") yield return new("Invisibility", "Action");
        if (b.Name is "Quasit" or "Imp") yield return new("Shapechanger", "Action");
        if (b.Name == "Quasit") yield return new("Scare", "Action", Note: "DC 10 WIS.", Daily: 1);
        if (b.Name == "Sprite") yield return new("Heart Sight", "Action");
    }
}
