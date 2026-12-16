namespace DndCharacterSheet;

// These forms depend on the summoner. Keep them out of the fixed-CR transformation list.
internal static class CompanionPresets
{
    internal static IEnumerable<CreaturePreset> For(CompanionTurn turn, PlayState state, CharacterReviewData stats)
    {
        int Level(string name) => state.Classes.FirstOrDefault(c => c.Name == name)?.Level ?? 0;
        var pb = CharacterStats.Proficiency(stats);
        var intelligence = CharacterStats.Modifier(stats, Ability.Intelligence);
        var artificer = Level("Artificer");
        var attack = stats.Magic.AttackBonus ?? pb + intelligence;
        var senses = $"Darkvision 60 ft., passive Perception {10 + 2 * pb}";
        const string languages = "Understands your languages";
        if (turn.Key == "defender")
        {
            yield return new("Steel Defender", "Medium", "Construct", "—", artificer >= 15 ? 17 : 15,
                Math.Max(1, 2 + intelligence + 5 * artificer), 40, "", [14,12,14,4,10,6],
                senses, $"Athletics +{2+pb}, Perception +{2*pb}", $"DEX +{1+pb}, CON +{2+pb}",
                languages, "Charmed, exhaustion, poisoned", [], ["Poison"], [], false,
                [new("Force-Empowered Rend", attack, $"1d8 + {pb} force", "reach 5 ft.")], null,
                $"Cannot be surprised. Repair (3/day) restores 2d8 + {pb} HP to itself or a construct or object within 5 ft. Deflect Attack (reaction) imposes disadvantage on a visible attacker within 5 ft. targeting someone else." +
                (artificer >= 15 ? $" Deflect also deals 1d4 {CharacterStats.Signed(intelligence)} force to the attacker." : ""), 19)
                { OwnerProficiency = pb, ReactionDice = artificer >= 15 ? $"1d4 {CharacterStats.Signed(intelligence)} force" : null };
        }
        if (turn.Key == "servant")
        {
            yield return new("Homunculus Servant", "Tiny", "Construct", "—", 13,
                Math.Max(1, 1 + intelligence + artificer), 20, "fly 30 ft.", [4,15,12,10,10,7],
                senses, $"Perception +{2*pb}, Stealth +{2+pb}", $"DEX +{2+pb}", languages,
                "Exhaustion, poisoned", [], ["Poison"], [], false,
                [new("Force Strike", attack, $"1d4 + {pb} force", "range 30 ft.")], null,
                "Evasion on DEX saves for half damage unless incapacitated. Channel Magic (reaction) can deliver your touch spell while within 120 ft. of you.", 22);
        }
        if (turn.Name == "Wildfire Spirit" && !turn.Custom)
        {
            yield return new(turn.Name, "Small", "Elemental", "—", 13, 5 + 5 * Level("Druid"),
                30, "fly 30 ft. (hover)", [10,14,14,13,15,11], "Darkvision 60 ft., passive Perception 12",
                null, null, languages, "Charmed, frightened, grappled, prone, restrained", [], ["Fire"], [], false,
                [new("Flame Seed", attack, $"1d6 + {pb} fire", "range 60 ft.")], null,
                $"Fiery Teleportation moves the spirit and willing creatures within 5 ft. up to 15 ft. Creatures within 5 ft. of the departure point make a DC {stats.Magic.SaveDc} DEX save or take 1d6 + {pb} fire.", 40) { OwnerProficiency = pb };
        }
        if (!turn.Custom && state.Effects.FirstOrDefault(e => e.Name == turn.Name) is { } spell)
            foreach (var spirit in SummonedSpirits.For(spell, stats))
                yield return spirit;
    }
}
