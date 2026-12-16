namespace DndCharacterSheet;

// Tasha’s Cauldron of Everything, pp. 109–114. The slot determines the spirit’s
// statistics. Item spells can supply their own attack modifier and save DC.
internal static class SummonedSpirits
{
    internal static int MinimumSlot(string name) => name switch
    {
        "Summon Beast" => 2,
        "Summon Fey" or "Summon Shadowspawn" or "Summon Undead" => 3,
        "Summon Aberration" or "Summon Construct" or "Summon Elemental" => 4,
        "Summon Celestial" => 5,
        "Summon Fiend" => 6,
        _ => 0
    };

    internal static IEnumerable<CreaturePreset> For(ActiveEffect spell, CharacterReviewData stats)
    {
        var minimum = MinimumSlot(spell.Name);
        if (minimum == 0) yield break;
        var level = Math.Clamp(spell.CastSlot > 0 ? spell.CastSlot : spell.ConcentrationSpellLevel ?? minimum, minimum, 9);
        var attack = spell.SourceAttack ?? stats.Magic.AttackBonus ?? CharacterStats.Proficiency(stats) + CharacterStats.Modifier(stats, Ability.Wisdom);
        var dc = spell.SourceDc ?? stats.Magic.SaveDc ?? 8 + attack;
        const string languages = "Understands your languages";
        const string near = "reach 5 ft.";
        const string far = "range 150 ft.";

        CreaturePreset Form(string name, string size, string type, int page, int ac, int hp, int speed,
            int[] scores, string action, string damage, string notes, string movement = "", string reach = near,
            string? conditions = null, string[]? resist = null, string[]? immune = null,
            string speech = languages, int sight = 60)
        {
            var passive = 10 + (int)Math.Floor((scores[4] - 10) / 2.0);
            var attacks = level / 2;
            return new(name, size, type, "—", ac + level, hp, speed, movement, scores,
                $"Darkvision {sight} ft., passive Perception {passive}", null, null, speech, conditions,
                resist ?? [], immune ?? [], [], false, [new(action, attack, damage, reach)], null,
                $"Level {level} cast · Multiattack: {attacks} {(attacks == 1 ? "attack" : "attacks")}. {notes}", page) { SpiritAttacks = attacks, SummonLevel = level };
        }

        switch (spell.Name)
        {
            case "Summon Celestial":
                foreach (var role in new[] { "Avenger", "Defender" })
                {
                    var defender = role == "Defender";
                    var touch = $"Healing Touch (1/day) restores 2d8 + {level} HP to another creature you touch.";
                    yield return Form($"Celestial Spirit ({role})", "Large", "Celestial", 110,
                        defender ? 13 : 11, 40 + 10 * (level - 5), 30, [16,14,16,10,14,16],
                        defender ? "Radiant Mace" : "Radiant Bow",
                        defender ? $"1d10 + {3+level} radiant" : $"2d6 + {2+level} radiant",
                        (defender ? "On a hit, grant 1d10 temporary HP to the spirit or another visible creature within 10 ft. of the target. " : "") + touch,
                        "fly 40 ft.", defender ? near : "range 150/600 ft.", "Charmed, frightened",
                        ["Radiant"], speech: "Celestial, " + languages);
                }
                break;
            case "Summon Aberration":
                foreach (var kind in new[] { "Beholderkin", "Slaad", "Star Spawn" })
                {
                    var (action, damage, trait) = kind switch
                    {
                        "Beholderkin" => ("Eye Ray", $"1d8 + {level+3} psychic", "Can hover and target a creature at range."),
                        "Slaad" => ("Claws", $"1d10 + {level+3} slashing", "Hits prevent healing until the spirit’s next turn starts. Regain 5 HP at the start of its turn if above 0 HP."),
                        _ => ("Psychic Slam", $"1d8 + {level+3} psychic", $"Whispering Aura at turn start unless incapacitated. Creatures within 5 ft. must pass DC {dc} WIS or take 2d6 psychic.")
                    };
                    yield return Form($"Aberrant Spirit ({kind})", "Medium", "Aberration", 109,
                        11, 40 + 10 * (level - 4), 30, [16,10,15,16,10,6], action, damage, trait,
                        kind == "Beholderkin" ? "fly 30 ft. (hover)" : "", kind == "Beholderkin" ? far : near,
                        immune: ["Psychic"], speech: "Deep Speech, " + languages);
                }
                break;
            case "Summon Beast":
                foreach (var kind in new[] { "Land", "Air", "Water" })
                {
                    var movement = kind switch { "Air" => "fly 60 ft.", "Water" => "swim 30 ft.", _ => "climb 30 ft." };
                    var traits = kind == "Air" ? "Flyby prevents opportunity attacks when flying out of reach." :
                        "Pack Tactics grants advantage when a non-incapacitated ally is within 5 ft. of the target." +
                        (kind == "Water" ? " Breathes only underwater." : "");
                    yield return Form($"Bestial Spirit ({kind})", "Small", "Beast", 109, 11,
                        (kind == "Air" ? 20 : 30) + 5 * (level - 2), 30, [18,11,16,4,14,5],
                        "Maul", $"1d8 + {4+level} piercing", traits, movement);
                }
                break;
            case "Summon Construct":
                foreach (var kind in new[] { "Clay", "Metal", "Stone" })
                {
                    var trait = kind switch
                    {
                        "Clay" => "Berserk Lashing (reaction when damaged) makes a Slam against a random creature within 5 ft. If none, move up to half speed toward a visible enemy without provoking opportunity attacks.",
                        "Metal" => "Heated Body deals 1d10 fire to creatures touching the spirit or hitting it in melee within 5 ft.",
                        _ => $"Stony Lethargy can target a visible creature starting its turn within 10 ft. On a failed DC {dc} WIS save, halve speed and prevent reactions until its next turn starts."
                    };
                    // The printed HP formula counts levels above third, including the fourth-level base cast.
                    yield return Form($"Construct Spirit ({kind})", "Medium", "Construct", 111, 13,
                        40 + 15 * (level - 3), 30, [18,10,18,14,11,5], "Slam", $"1d8 + {level+4} bludgeoning", trait,
                        conditions: "Charmed, exhaustion, frightened, incapacitated, paralyzed, petrified, poisoned", resist: ["Poison"]);
                }
                break;
            case "Summon Elemental":
                foreach (var kind in new[] { "Air", "Earth", "Fire", "Water" })
                {
                    var movement = kind switch { "Air" => "fly 40 ft. (hover)", "Earth" => "burrow 40 ft.", "Water" => "swim 40 ft.", _ => "" };
                    string[] resist = kind switch { "Air" => ["Lightning", "Thunder"], "Earth" => ["Piercing", "Slashing"], "Water" => ["Acid"], _ => [] };
                    yield return Form($"Elemental Spirit ({kind})", "Medium", "Elemental", 111,
                        11, 50 + 10 * (level - 4), 40, [18,15,17,4,10,16], "Slam",
                        $"1d10 + {level+4} {(kind == "Fire" ? "fire" : "bludgeoning")}",
                        kind == "Earth" ? "Can burrow." : "Amorphous Form passes through 1-inch gaps without squeezing.",
                        movement, conditions: "Exhaustion, paralyzed, petrified, poisoned, unconscious", resist: resist,
                        immune: kind == "Fire" ? ["Poison", "Fire"] : ["Poison"], speech: "Primordial, " + languages);
                }
                break;
            case "Summon Fey":
                foreach (var mood in new[] { "Fuming", "Mirthful", "Tricksy" })
                {
                    var trait = mood switch
                    {
                        "Fuming" => "Gain advantage on the next attack this turn.",
                        "Mirthful" => $"One visible creature within 10 ft. must pass a DC {dc} WIS save or be charmed by you and the fey for 1 minute or until damaged.",
                        _ => "Create a 5-ft. cube of magical darkness within 5 ft. until the end of the fey’s next turn."
                    };
                    yield return Form($"Fey Spirit ({mood})", "Small", "Fey", 112, 12, 30 + 10 * (level - 3),
                        40, [13,16,14,14,11,16], "Shortsword", $"1d6 + {level+3} piercing + 1d6 force",
                        "Fey Step (bonus action) teleports up to 30 ft. to a visible empty space. " + trait,
                        conditions: "Charmed", speech: "Sylvan, " + languages);
                }
                break;
            case "Summon Fiend":
                foreach (var kind in new[] { "Demon", "Devil", "Yugoloth" })
                {
                    var (hp, movement, action, damage, trait) = kind switch
                    {
                        "Demon" => (50, "climb 40 ft.", "Bite", $"1d12 + {level+3} necrotic", $"At 0 HP or spell end, Death Throes deals 2d10 + {level} fire within 10 ft. DC {dc} DEX halves damage."),
                        "Devil" => (40, "fly 60 ft.", "Hurl Flame", $"2d6 + {level+3} fire", "Sees through magical darkness. Hits ignite unattended flammable objects."),
                        _ => (60, "", "Claws", $"1d8 + {level+3} slashing", "After attacking, hit or miss, teleport up to 30 ft. to a visible empty space.")
                    };
                    yield return Form($"Fiendish Spirit ({kind})", "Large", "Fiend", 112, 12,
                        hp + 15 * (level - 6), 40, [13,16,15,10,10,16], action, damage,
                        "Advantage on saves against spells and magical effects. " + trait, movement,
                        kind == "Devil" ? far : near, "Poisoned", ["Fire"], ["Poison"], "Abyssal, Infernal, telepathy 60 ft.");
                }
                break;
            case "Summon Shadowspawn":
                foreach (var kind in new[] { "Fury", "Despair", "Fear" })
                {
                    var trait = kind switch
                    {
                        "Fury" => "Advantage on attacks against frightened creatures.",
                        "Despair" => "Other creatures except the caster starting within 5 ft. lose 20 ft. of speed until their next turn starts.",
                        _ => "In dim light or darkness, Hide as a bonus action."
                    };
                    yield return Form($"Shadow Spirit ({kind})", "Medium", "Monstrosity", 114, 11,
                        35 + 15 * (level - 3), 40, [13,16,15,4,10,16], "Chilling Rend", $"1d12 + {level+3} cold",
                        trait + $" Dreadful Scream (1/day) forces creatures within 30 ft. to pass DC {dc} WIS or be frightened for 1 minute. Repeat at each turn’s end.",
                        conditions: "Frightened", resist: ["Necrotic"], sight: 120);
                }
                break;
            case "Summon Undead":
                foreach (var kind in new[] { "Ghostly", "Putrid", "Skeletal" })
                {
                    var (action, damage, trait) = kind switch
                    {
                        "Ghostly" => ("Deathly Touch", $"1d8 + {level+3} necrotic", $"On hit, DC {dc} WIS or frightened until the target’s next turn ends. Treat creatures and objects as difficult terrain. Ending inside an object forces ejection for 1d10 force per 5 ft."),
                        "Putrid" => ("Rotting Claw", $"1d6 + {level+3} slashing", $"Creatures except you starting within 5 ft. must pass DC {dc} CON or be poisoned until their next turn starts. On hit against a poisoned target, DC {dc} CON or paralyzed until its next turn ends."),
                        _ => ("Grave Bolt", $"2d4 + {level+3} necrotic", "Targets one creature at range.")
                    };
                    yield return Form($"Undead Spirit ({kind})", "Medium", "Undead", 114, 11,
                        (kind == "Skeletal" ? 20 : 30) + 10 * (level - 3), 30, [12,16,15,4,10,9], action, damage, trait,
                        kind == "Ghostly" ? "fly 40 ft. (hover)" : "", kind == "Skeletal" ? far : near,
                        "Exhaustion, frightened, paralyzed, poisoned", immune: ["Necrotic", "Poison"]);
                }
                break;
        }
    }
}
