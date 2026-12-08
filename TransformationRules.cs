namespace DndCharacterSheet;

public sealed record CreatureForm(string Name, int ArmorClass, int Speed, int MaximumHp, int HitPoints,
    string Attack, int AttackBonus, string Damage, string[] Resistances, string[] Immunities, string[] Vulnerabilities, bool EquipmentUsable = false, string? OtherMovement = null, string? PresetName = null);

internal static class TransformationRules
{
    internal const string WildShape = "Wild Shape";
    internal const string Shapechange = "Shapechange";
    internal const string AlterSelf = "Alter Self";
    internal const string MassPolymorph = "Mass Polymorph";
    internal const string TruePolymorph = "True Polymorph";
    internal const string GaseousForm = "Gaseous Form";

    internal static bool IsCreatureForm(string name) =>
        name is WildShape or Shapechange or "Polymorph" or TruePolymorph or MassPolymorph or "Animal Shapes";

    internal static ActiveEffect? Active(PlayState? state) =>
        state?.Effects.LastOrDefault(effect => effect.AffectsSelf && effect.Form is not null);

    internal static bool ReplacesHp(ActiveEffect effect) =>
        effect.Name != MassPolymorph && (effect.Name != WildShape || effect.AdvancedVersion != true);

    internal static bool ReplacesFeatures(ActiveEffect effect) =>
        effect.Name is "Polymorph" or TruePolymorph or MassPolymorph or "Animal Shapes";

    internal static bool CanKeepEquipment(ActiveEffect effect) =>
        effect.AdvancedVersion != true && effect.Name is Shapechange or WildShape;

    internal static bool CanUseEquipment(PlayState? state) =>
        !PlayRules.HasSelfEffect(state, GaseousForm) &&
        (Active(state) is not { Form: { } form } effect || CanKeepEquipment(effect) && form.EquipmentUsable);

    internal static PlayState SetEffect(PlayState state, ActiveEffect effect) => state with
    {
        Effects = state.Effects.Where(current => current.Name == effect.Name || effect.Form is null || current.Form is null)
            .Select(current => current.Name == effect.Name ? effect : current).ToArray()
    };

    internal static PlayState ApplyDamage(PlayState state, int damage)
    {
        if (Active(state) is { Form: { } form } effect && (ReplacesHp(effect) || effect.Name == MassPolymorph))
        {
            if (damage < form.HitPoints)
                return SetEffect(state, effect with { Form = form with { HitPoints = form.HitPoints - damage } });

            return state with
            {
                HitPoints = Math.Max(0, state.HitPoints - (damage - form.HitPoints)),
                Effects = state.Effects.Where(current => current != effect).ToArray()
            };
        }

        var hp = Math.Max(0, state.HitPoints - damage);
        return state with
        {
            HitPoints = hp,
            Effects = hp == 0 ? state.Effects.Where(current => current.Form is null && !(current.AffectsSelf && current.Name == GaseousForm)).ToArray() : state.Effects
        };
    }

    internal static PlayState Heal(PlayState state, int amount, int normalMax)
    {
        if (Active(state) is { Form: { } form } effect && ReplacesHp(effect))
            return SetEffect(state, effect with { Form = form with { HitPoints = (int)Math.Min(form.MaximumHp, (long)form.HitPoints + amount) } });

        return state with { HitPoints = (int)Math.Min(normalMax, (long)state.HitPoints + amount) };
    }

    internal static int TemporaryHp(PlayState state) =>
        Active(state) is { Name: MassPolymorph, Form: { } form } ? form.HitPoints : state.TemporaryHp;

    internal static int FlyingSpeed(PlayState? state) =>
        state?.Effects.FirstOrDefault(effect => effect.AffectsSelf && effect.Name == GaseousForm) is { } gas
            ? PlayRules.StatusSpeed(10 + (gas.AdvancedVersion == true ? 10 * Math.Max(0, gas.CastSlot - 3) : 0), state)
            : 0;

    internal static int CurrentHp(PlayState state) =>
        Active(state) is { Form: { } form } effect && ReplacesHp(effect) ? form.HitPoints : state.HitPoints;

    internal static int MaximumHp(PlayState state, int normalMaximum) =>
        Active(state) is { Form: { } form } effect && ReplacesHp(effect) ? form.MaximumHp : normalMaximum;
}
