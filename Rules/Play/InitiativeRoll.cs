namespace DndCharacterSheet;

internal sealed record InitiativeRoll(int Bonus, bool Blessing, bool FeralInstinct, bool Disadvantage)
{
    internal bool Advantage => Blessing || FeralInstinct;
    internal bool TwoDice => Advantage != Disadvantage;
    internal string Note => Conditions.Roll(Advantage, Disadvantage);
    internal static bool Feral(CharacterReviewData sheet, PlayState? play) => !sheet.Advanced &&
        (play?.Classes.Any(c => c.Name == "Barbarian" && c.Level >= 7) ??
            (sheet.ClassName == "Barbarian" && sheet.ClassLevel >= 7));

    internal static InitiativeRoll For(SavedCharacter character)
    {
        var items = EquipmentItems.ActiveEffects(character).ToArray();
        var stats = EquipmentItems.EffectiveSheet(character, items);
        return new(CharacterStats.Initiative(stats) + ItemEffectRules.Total(items, ItemEffectKind.Initiative),
            PlayRules.HasSelfEffect(character.Play, SubclassFeatureRules.VigilantBlessing),
            Feral(stats, character.Play), CharacterStats.HasUntrainedArmor(character) ||
            new Conditions(character.Play).Check(Ability.Dexterity));
    }

    internal Participant Resolve(SavedCharacter member, int first, int? second, bool physical)
    {
        if (first is < 1 or > 20 || TwoDice && second is not (>= 1 and <= 20))
            throw new ArgumentOutOfRangeException(nameof(first));
        var kept = !TwoDice ? first : Advantage ? Math.Max(first, second!.Value) : Math.Min(first, second!.Value);
        var dice = TwoDice ? $"{first}, {second} → {kept}" : first.ToString();
        return new(member.Id, member.Sheet.Name, kept + Bonus)
        {
            RollDetail = $"{(physical ? "Physical" : "App")} d20 · {dice} {CharacterStats.Signed(Bonus)}{Note}" +
                (Blessing ? " · Vigilant Blessing" : "") + (FeralInstinct ? " · Feral Instinct" : "")
        };
    }
}
