namespace DndCharacterSheet;

public sealed record AreaSave(Guid Id, string Source, Ability Ability, int Dc, string Type, int Damage,
    bool HalfOnSave, bool Evasion)
{
    internal (int Bonus, string Note) RollFor(SavedCharacter target)
    {
        var effects = EquipmentItems.ActiveEffects(target).ToArray();
        return Modifier(Ability, target, target.Sheet, EquipmentItems.EffectiveSheet(target, effects), effects,
            TransformationRules.CanUseEquipment(target.Play) && CharacterStats.HasUntrainedArmor(target));
    }

    internal static (int Bonus, string Note) Modifier(Ability ability, SavedCharacter? Saved,
        CharacterReviewData Data, CharacterReviewData EffectiveData, ItemEffect[] ItemEffects, bool UntrainedArmorPenalty)
    {
        var CurrentConditions = new Conditions(Saved?.Play);
        var play = Saved?.Play;
        var soul = ArtificerSorcererRules.Artificer(Data, play)?.Level >= 20 && Saved is { } artificer
            ? GearState.From(artificer).Attuned.Length : 0;
        var bonus = CharacterStats.Modifier(EffectiveData, ability) + soul + ItemEffectRules.SavingThrow(ItemEffects, ability)
            + (Data.Saves.Contains(ability.ToString()) ? CharacterStats.Proficiency(Data) : 0)
            - (ability == Ability.Dexterity && PlayRules.IsSlowed(play) ? 2 : 0);
        var note = CurrentConditions.AutoFail(ability) ? " · Automatic failure" : Conditions.Roll(
            ability == Ability.Strength && CurrentConditions.Has(RaceSpellRules.EnlargeEffect) ||
            ability == Ability.Dexterity && PlayRules.IsHasted(play),
            (UntrainedArmorPenalty && ability is Ability.Strength or Ability.Dexterity) || CurrentConditions.Save(ability));
        return (bonus, note);
    }

    internal SavedCharacter Resolve(SavedCharacter target, int? total)
    {
        if (target.PendingSave != this) throw new InvalidOperationException("This save is no longer pending.");
        var automatic = new Conditions(target.Play).AutoFail(Ability);
        if (!automatic && total == null) throw new InvalidOperationException("Enter a saving throw total.");
        var success = !automatic && total >= Dc;
        // The save modifies the incoming hit before resistance, temporary HP and concentration.
        var evade = Evasion && Ability == Ability.Dexterity && HalfOnSave;
        var amount = success ? (HalfOnSave && !evade ? Damage / 2 : 0) : evade ? Damage / 2 : Damage;
        var result = DmEffects.Damage(target, [new(Type, amount)], false);
        var roll = automatic ? "automatic failure" : $"{total} · {(success ? "saved" : "failed")}";
        return DmEffects.Record(target, result, $"{Source} · {Ability} DC {Dc} · {roll}", areaResult: true) with { PendingSave = null };
    }
}
