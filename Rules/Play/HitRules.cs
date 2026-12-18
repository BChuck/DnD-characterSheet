namespace DndCharacterSheet;

// Shared by the player and DM. Only the player chooses optional reactions.
internal sealed class HitRules(SavedCharacter Character, PlayState State)
{
    private CharacterReviewData Sheet => Character.Sheet;
    private ActiveEffect? CurrentForm => TransformationRules.Active(State);
    private CreaturePreset? CurrentPreset => CreatureFormCatalog.Find(CurrentForm?.Form?.PresetName);
    private Conditions ConditionsNow => new(State);
    private (string Name, int Level) SupplementalDomain => SupplementalClericDomains.DomainOf(Sheet, State);
    private (string Name, int Level) NativeArchetype => AdvancedClericArchetypes.Of(Sheet, State);
    private (string Name, int Level) PhbDomain => PhbDomainRules.DomainOf(Sheet, State);
    private bool Feast => State.Effects.Any(e => e.AffectsSelf && e.AdvancedVersion != true &&
        HitPointEffects.Source(e.Name) == HitPointEffects.Feast);
    private bool PoisonImmunity => Feast || (!Sheet.Advanced && State.Classes.Any(c => c.Name == "Monk" && c.Level >= 10)
        && (CurrentForm == null || !TransformationRules.ReplacesFeatures(CurrentForm)));

    internal bool ImmuneTo(string condition) =>
        CurrentPreset?.Conditions?.Split(',', StringSplitOptions.TrimEntries).Contains(condition, StringComparer.OrdinalIgnoreCase) == true ||
        condition == "Poisoned" && (PoisonImmunity || ConditionsNow.Has("Petrified")) ||
        condition == "Frightened" && (Feast || ConditionsNow.Has("Heroism") || ConditionsNow.Has("Aura of Courage")) ||
        condition is "Charmed" or "Frightened" && ConditionsNow.Has("Mindless Rage");

    internal bool HasNonmagicalResistance(string damageType) => (NativeArchetype is (AdvancedClericArchetypes.Warpriest, >= 17)
        && (State.WarpriestResistance is "All three" || State.WarpriestResistance == damageType)) || PhbDomain is (PhbDomainRules.War, >= 17) ||
        (SupplementalDomain is (SupplementalClericDomains.Forge, >= 17) && SupplementalClericDomains.HeavyArmor(Character));
    internal string[] Resistances => PlayRules.Resistances(Sheet, State).Concat(EquipmentItems.ActiveEffects(Character)
        .Where(effect => effect.Kind == ItemEffectKind.Resistance).Select(effect => effect.Target))
        .Concat(HitPointEffects.AuraProtects(State) ? ["Necrotic"] : []).Distinct().Order().ToArray();

    internal (int Damage, bool Immune, bool Resisted, bool Vulnerable, (int Level, int Count, string Key) Defense)
        Resolve(int amount, string damageType, bool nonmagicalWeaponDamage, bool dampened = false, bool intercepted = false,
            (int Level, int Count, string Key) selected = default)
    {
        intercepted |= PlayRules.HasSelfEffect(State, "Protective Bond transfer");
        var form = CurrentForm?.Form;
        var keepNormalDefenses = CurrentForm is not { } transformation || !TransformationRules.ReplacesFeatures(transformation);
        var itemEffects = keepNormalDefenses && TransformationRules.CanUseEquipment(State)
            ? EquipmentItems.ActiveEffects(Character).ToArray() : [];
        var immune = damageType == "Poison" && PoisonImmunity || ConditionsNow.Has("Petrified") && damageType == "Poison" || form?.Immunities.Contains(damageType) == true ||
            ItemEffectRules.HasDamageType(itemEffects, ItemEffectKind.Immunity, damageType) ||
            State.Effects.Any(effect => effect.AffectsSelf && effect.AlterSelfMode == "Mask of the Grave" && damageType == "Poison") ||
            keepNormalDefenses && ((damageType == "Fire" && SupplementalDomain is (SupplementalClericDomains.Forge, >= 17)) ||
            (damageType is "Lightning" or "Thunder" && ArtificerSorcererRules.Sorcerer(Sheet, State) is { Archetype: "Storm Sorcery", Level: >= 18 }));
        var resisted = ConditionsNow.Has("Petrified") || form?.Resistances.Contains(damageType) == true ||
            ((keepNormalDefenses ? Resistances : State.ExtraResistances).Contains(damageType)) || dampened ||
            (nonmagicalWeaponDamage && (PlayRules.HasSelfEffect(State, TransformationRules.GaseousForm) || (HasNonmagicalResistance(damageType) || CurrentPreset?.ResistsNonmagical == true) && PhbDomainRules.WeaponDamage.Contains(damageType))) ||
            (intercepted && SupplementalDomain.Level >= 17);
        var defense = keepNormalDefenses && !immune && !dampened && !intercepted ? selected : default;
        var afterDefense = Math.Max(0, amount - 5 * defense.Level);
        var adjustedDamage = resisted ? afterDefense / 2 : afterDefense;
        var vulnerable = form?.Vulnerabilities.Contains(damageType) == true ||
            ItemCurseRules.IsVulnerable(State, damageType) ||
            ItemEffectRules.HasDamageType(itemEffects, ItemEffectKind.Vulnerability, damageType);
        var damage = immune ? 0 : vulnerable ? (int)Math.Min(int.MaxValue, 2L * adjustedDamage) : adjustedDamage;
        return (damage, immune, resisted, vulnerable, defense);
    }

    // DM updates bypass PlayControls.Commit. Both paths must retire checks
    // and companion turns when their associated effects end.
    internal static PlayState CleanUp(PlayState state)
    {
        if (state.Creatures is { Length: > 0 } creatures)
        {
            var keys = CompanionTurns.For(state).Select(c => c.Key).ToHashSet();
            state = state with { Creatures = creatures.Where(c => keys.Contains(c.TurnKey)).ToArray() };
        }
        if (state.CompletedCompanions is { Length: > 0 } completed)
            state = state with { CompletedCompanions = completed.Intersect(CompanionTurns.For(state).Select(c => c.Key)).ToArray() };
        if (state.Checks.Length > 0)
            state = state with { Checks = state.Checks.Where(check => state.Effects.Any(e =>
                e.Concentration && e.ConcentrationId is Guid id && check.Spells.Contains(id))).ToArray() };
        return state;
    }

    internal static PlayState Apply(PlayState state, int damage, out int absorbed)
    {
        if (damage <= 0)
        {
            absorbed = 0;
            return state;
        }
        absorbed = TransformationRules.Active(state)?.Name == TransformationRules.MassPolymorph
            ? 0 : Math.Min(state.TemporaryHp, damage);
        var damaged = TransformationRules.ApplyDamage(state, damage - absorbed);
        return damaged with
        {
            TemporaryHp = state.TemporaryHp - absorbed,
            Effects = damaged.Effects.Where(effect => effect.Name != "Protective Bond transfer" &&
                (damaged.HitPoints > 0 || !effect.Concentration) &&
                !(effect.AffectsSelf && effect.Name == "Sleep" && damage > 0) &&
                (damaged.HitPoints > 0 || effect.Name is not (SubclassFeatureRules.Bladesong or TwilightDomainRules.Sanctuary))).ToArray() };
    }

    internal PlayState QueueSave(PlayState next, int damage, CharacterReviewData stats, int bonus, string mode)
    {
        if (damage <= 0 || !next.Effects.Any(e => e.Concentration)) return next;
        var effects = next.Effects.Select(e => e.Concentration && e.ConcentrationId == null
            ? e with { ConcentrationId = Guid.NewGuid() } : e).ToArray();
        var check = new ConcentrationCheck(ConcentrationRules.SaveDc(stats, State, damage),
            effects.Where(e => e.Concentration).Select(e => e.ConcentrationId!.Value).ToArray(),
            bonus, mode, ConditionsNow.Has("Bless"), ConditionsNow.Has("Bane"));
        return next with { Effects = effects, Checks = [.. next.Checks, check] };
    }

}
