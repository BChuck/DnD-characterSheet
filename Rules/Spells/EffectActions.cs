namespace DndCharacterSheet;

// Continuing an effect is a use of that effect, not another casting.
// Keep the original slot and item stats even after the item is put away.
internal sealed record EffectAction(string Timing, string Name, string Detail, bool Attack = false,
    bool Ends = false, int Spend = 0, int Capacity = 0, bool Melee = false);

internal static class EffectActions
{
    internal static IEnumerable<EffectAction> For(ActiveEffect effect, bool advanced, int? attack, int? dc, int mod, int level, int warlockLevel = 0)
    {
        const string action = "Action", bonus = "Bonus action", reaction = "Reaction";
        if (effect.ControlledByOther) yield break;
        var rank = effect.CastSlot;
        var a5e = effect.AdvancedVersion ?? advanced;
        var later = !effect.CastThisTurn;
        var hit = (effect.SourceAttack ?? attack) is int value ? CharacterStats.Signed(value) + " to hit" : "Spell attack";
        var save = (effect.SourceDc ?? dc) is int difficulty ? $"DC {difficulty} " : "";
        var plus = CharacterStats.Signed(mod);
        int AtLeast(int minimum) => Math.Max(rank, minimum);
        var name = effect.Name.Trim().Replace('’', (char)39).ToLowerInvariant();
        switch (name)
        {
            case "spiritual weapon" when later:
                yield return new(bonus, "Move and attack", $"Move up to 20 ft. Attack within 5 ft. · {hit} · {AtLeast(2) / 2}d8{plus} force", true, Melee:true);
                break;
            case "arcane sword" when later:
            case "mordenkainen's sword":
                yield return new(bonus, "Move and attack", $"Move up to 20 ft. Attack within 5 ft. · {hit} · 3d10 force", true, Melee:true);
                break;
            case "flaming sphere":
                yield return new(bonus, "Move or ram", $"Move up to 30 ft. · {save}DEX save for half · {AtLeast(2)}d6 fire");
                break;
            case "heat metal" when later:
                yield return new(bonus, "Repeat damage", $"{AtLeast(2)}d8 fire to creatures touching the object. {save}CON save to keep holding it.");
                break;
            case "call lightning" when later:
                yield return new(action, "Call another bolt", $"{save}DEX save for half · {AtLeast(3)}d10 lightning in a 5 ft. radius. Add 1d10 in an existing storm.");
                break;
            case "moonbeam":
                yield return new(action, "Move beam", $"Move up to 60 ft. · {save}CON save for half · {AtLeast(2)}d10 radiant on entry or turn start.");
                break;
            case "dawn": yield return new(bonus, "Move light", "While within 60 ft. of the cylinder, move it up to 60 ft."); break;
            case "witch bolt" when later:
                yield return new(action, "Sustain arc", "1d12 lightning automatically while linked. End if the link breaks or you use your action for something else.");
                break;
            case "enervation" when later:
                yield return new(action, "Drain again", $"{AtLeast(5)-1}d8 necrotic while linked. Regain half the damage dealt.");
                break;
            case "vampiric touch" when later:
                yield return new(action, "Repeat attack", $"{hit} · {AtLeast(3)}d6 necrotic. Regain half the damage dealt.", true, Melee:true);
                break;
            case "flame blade":
                yield return new(action, "Blade attack", $"{hit} · {2 + AtLeast(2)/2}d6 fire", true, Melee:true);
                yield return new(bonus, "Recall blade", "Recreate the blade if you let go of it.");
                break;
            case "shadow blade": yield return new(bonus, "Recall blade", "Return the dropped or thrown blade to your hand."); break;
            case "storm sphere":
                yield return new(bonus, "Lightning bolt", $"{hit} · {AtLeast(4)}d6 lightning. Advantage against targets in the sphere.", true);
                break;
            case "crown of stars":
                yield return new(bonus, "Hurl a mote", $"{hit} · 4d12 radiant", true, Spend:1, Capacity:7 + 2*(AtLeast(7)-7));
                break;
            case "melf's minute meteors" when !later && effect.EffectUses == 0:
                for (int count = 1; count <= 2; count++)
                    yield return new(PhbDomainRules.Trigger, count == 1 ? "Launch one on cast" : "Launch two on cast", $"{save}DEX save for half · 2d6 fire per meteor", Spend:count, Capacity:2*AtLeast(3));
                break;
            case "melf's minute meteors" when later:
                for (int count = 1; count <= 2; count++)
                    yield return new(bonus, count == 1 ? "Launch one meteor" : "Launch two meteors", $"{save}DEX save for half · 2d6 fire per meteor", Spend:count, Capacity:2*AtLeast(3));
                break;
            case "arcane hand" or "bigby's hand" when later:
                yield return new(bonus, "Move and direct hand", a5e ? "Move up to 60 ft. Choose Shove, Smash, Snatch or Stop." :
                    $"Move up to 60 ft. Choose fist ({hit}, {4+2*(AtLeast(5)-5)}d8 force), push, grasp or interpose.");
                break;
            case "aura of vitality": yield return new(bonus, "Heal a creature", "Roll 2d6 healing for one creature in the aura, including yourself."); break;
            case "hex" or "hunter's mark":
                yield return new(bonus, "Transfer mark", "After the target drops to 0 HP, mark another eligible creature on a subsequent turn.");
                break;
            case "animate objects" or "danse macabre" or "tiny servant" or "enrage architecture" or "animate dead" or "create undead":
            case "conjure animals" or "giant insect" when a5e:
                yield return new(bonus, "Command creatures", "Give a new order to eligible creatures under your control."); break;
            case "expeditious retreat" when later: yield return new(bonus, "Dash", "Gain extra movement equal to your speed."); break;
            case "far step" when later: yield return new(bonus, "Teleport", "Choose a visible unoccupied space within 60 ft."); break;
            case "dancing lights": yield return new(bonus, "Move lights", "Move the lights up to 60 ft. within range."); break;
            case "gust of wind": yield return new(bonus, "Redirect gust", "Change the direction of the line."); break;
            case "healing spirit": yield return new(bonus, "Move spirit", "Move up to 30 ft. to a visible space."); break;
            case "grasping vine": yield return new(bonus, "Lash out", $"{save}DEX save or pull the target up to 20 ft. toward the vine."); break;
            case "dust devil": yield return new(bonus, "Move dust devil", "Move it up to 30 ft. in any direction."); break;
            case "eldritch cube": yield return new(bonus, "Move cube", "Move up to 10 ft. without passing through creatures."); break;
            case "illusory dragon": yield return new(bonus, "Move dragon", "Move up to 60 ft. and resolve its breath if applicable."); break;
            case "unseen servant": yield return new(bonus, "Command servant", "Move up to 15 ft. and interact with an object."); break;
            case "mage hand": yield return new(action, "Control hand", "Move up to 30 ft. and manipulate an object."); break;
            case "arcane gate": yield return new(bonus, "Rotate portals", "Turn the active side of the rings."); break;
            case "compulsion": yield return new(bonus, "Direct movement", "Designate a horizontal direction for affected targets."); break;
            case "control water" when later: yield return new(action, "Direct water", "Repeat the effect or select another option."); break;
            case "control winds" when later: yield return new(action, "Change wind", "Change, suspend or resume the wind effect."); break;
            case "whirlwind": yield return new(action, "Move whirlwind", "Move up to 30 ft. in any direction."); break;
            case "wall of light": yield return new(action, "Launch beam", $"{hit} · {AtLeast(5)-1}d8 radiant. Shorten the wall by 10 ft. and end it if exhausted.", true); break;
            case "wrath of nature": yield return new(bonus, "Hurl rock", $"{hit} · 3d8 bludgeoning. On a hit, {save}STR save or fall prone.", true); break;
            case "investiture of flame": yield return new(action, "Line of fire", $"{save}DEX save for half · 4d8 fire in a 15 ft. line."); break;
            case "investiture of ice": yield return new(action, "Freezing wind", $"{save}CON save for half · 4d6 cold in a 15 ft. cone."); break;
            case "investiture of stone": yield return new(action, "Earthquake", $"{save}DEX save or fall prone within 15 ft."); break;
            case "investiture of wind": yield return new(action, "Swirling wind", $"{save}CON save for half · 2d10 bludgeoning in a 15 ft. cube."); break;
            case "soul cage":
                yield return new(bonus, "Steal life", "Regain 2d8 HP.", Spend:1, Capacity:6);
                yield return new(bonus, "Borrow experience", "Advantage on the next attack, ability check or saving throw before your next turn.", Spend:1, Capacity:6);
                yield return new(action, "Eyes of the dead", "Observe a place the soul saw in life.", Spend:1, Capacity:6);
                yield return new(PhbDomainRules.Trigger, "Query soul", "Ask a question without using an action.", Spend:1, Capacity:6);
                break;
            case "mental grip": yield return new(action, "Grapple", "Attempt to grapple a creature within range."); break;
            case "inescapable malady": yield return new(action, "Deal damage", $"{AtLeast(7)}d10 necrotic against the affected target."); break;
            case "mass heal" when a5e: yield return new(bonus, "Distribute remaining healing", "Apply unused healing from the original pool, then end when depleted."); break;
            case "arcane eye": yield return new(action, "Move eye", "Move the eye up to 30 ft."); break;
            case "silent image" or "major image": yield return new(action, "Move illusion", "Move the image within range and adjust its appearance."); break;
            case "mislead" or "project image":
                yield return new(action, "Move duplicate", "Move the duplicate up to twice your speed.");
                yield return new(bonus, "Switch senses", "Switch between your senses and the duplicate’s."); break;
            case "detect magic": yield return new(action, "Study aura", "Examine a visible magical creature or object and identify its school if applicable."); break;
            case "detect thoughts": yield return new(action, "Focus thoughts", "Switch attention or probe deeper into the current mind."); break;
            case "levitate": yield return new(action, "Adjust altitude", "Change the target’s altitude by up to 20 ft."); break;
            case "telekinesis" when later: yield return new(action, "Exert control", "Maintain control or select a different creature or object."); break;
            case "dominate person" or "dominate monster" or "dominate beast":
                yield return new(action, "Take direct control", "Direct the target until the end of your next turn."); break;
            case "crown of madness" when later: yield return new(action, "Maintain control", "Maintain control of the charmed target."); break;
            case "eyebite" when later: yield return new(action, "Choose another target", $"{save}WIS save against the chosen effect."); break;
            case "sunbeam" when later: yield return new(action, "Create another beam", $"{save}CON save · 6d8 radiant in a 60 ft. line."); break;
            case "dragon's breath" when effect.AffectsSelf: yield return new(action, "Exhale", $"{save}DEX save for half · {AtLeast(2)+1}d6 in a 15 ft. cone."); break;
            case "alter self" or "shapechange": yield return new(action, "Change form", "Choose the new form under Current Status Effects."); break;
            case "dispel evil and good": yield return new(action, "Break enchantment or dismiss", "Resolve the chosen option and end the spell.", Ends:true); break;
            case "holy weapon": yield return new(bonus, "Radiant burst", $"{save}CON save · 4d8 radiant and possible blindness. Ends the spell.", Ends:true); break;
            case "primordial ward": yield return new(reaction, "Gain immunity", "On taking a covered damage type, gain immunity to that type until your next turn. End the ward.", Ends:true); break;
            case "calculated retribution": yield return new(reaction, "Halve incoming damage", "Resolve the weapon hit at half damage and record a retribution charge.", Spend:1, Capacity:AtLeast(1)); break;
            case "cobra's spit": yield return new(action, "Spit venom", $"{hit} · {AtLeast(3)+1}d8 poison within 30 ft.", true); break;
            case "infernal weapon": yield return new(action, "Strike", $"{hit} · 5d8 of the chosen type within 10 ft.", true, Melee:true); break;
            case "harmonic resonance": yield return new(bonus, "Help", "Take the Help action."); break;
            case "wild companion" or "nature’s bond" or "nature's bond" or "find familiar":
                yield return new(action, "Share familiar senses", "See and hear through your familiar until your next turn."); break;
            case "tentacle of the deeps" when later:
                yield return new(bonus, "Move and strike", $"Move up to 30 ft. · {hit} · {(warlockLevel >= 10 ? 2 : 1)}d8 cold. Reduce speed by 10 ft. on a hit.", true, Melee:true); break;
            case "starry form (archer)" when later:
                yield return new(bonus, "Archer shot", $"{hit} · {(level >= 10 ? 2 : 1)}d8{plus} radiant within 60 ft.", true); break;
            case "wildfire spirit": yield return new(bonus, "Command spirit", "Choose its action for its turn immediately after yours."); break;
            case "bladesong": yield return new(bonus, "End Bladesong", "Stop the song early.", Ends:true); break;
            case "rage" when !a5e: yield return new(bonus, "End Rage", "End your rage early.", Ends:true); break;
        }
    }
}
