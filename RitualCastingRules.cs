namespace DndCharacterSheet;

internal static class RitualCastingRules
{
    internal static ReviewSpell[] GrantedSpells(CharacterReviewData sheet, PlayState state)
    {
        var (phb, phbLevel) = PhbDomainRules.DomainOf(sheet, state);
        var (supplemental, supplementalLevel) = SupplementalClericDomains.DomainOf(sheet, state);
        var (native, nativeLevel) = AdvancedClericArchetypes.Of(sheet, state);
        return TwilightDomainRules.Spells(TwilightDomainRules.Level(sheet, state), sheet.Advanced)
            .Concat(PhbDomainRules.Spells(phb, phbLevel))
            .Concat(ArcanaDomainRules.Spells(sheet, ArcanaDomainRules.Level(sheet, state)))
            .Concat(SupplementalClericDomains.Spells(supplemental, supplementalLevel, sheet.Advanced))
            .Concat(AdvancedClericArchetypes.Spells(native, nativeLevel))
            .Concat(ArtificerSorcererRules.CombatGrants(sheet, state)).ToArray();
    }

    internal static ReviewSpell[] ExtraCandidates(CharacterReviewData sheet, PlayState state, IEnumerable<CustomSpell> custom)
    {
        var spells = FeatSpellRules.Rituals(sheet).ToList();
        if (state.Classes.Any(entry => entry.Name == "Wizard"))
            spells.AddRange(sheet.Magic.Spellbook);
        var clericLevel = ClericRules.Level(sheet, state);
        if (sheet.Advanced && clericLevel > 0)
        {
            spells.Add(new("Ceremony", 1));
            if (ClericRules.Has(sheet, "Master Ritualist"))
            {
                var max = SpellcastingRules.FullCasterSpellLevel(clericLevel);
                spells.AddRange(SpellCatalog.For("Cleric", true, PlayRules.Books(sheet)).Select(spell => new ReviewSpell(spell.Name, spell.Level))
                    .Concat(custom.Where(spell => spell.Classes.Contains("Cleric")).Select(spell => new ReviewSpell(spell.Name, spell.Level)))
                    .Where(spell => spell.Level > 0 && spell.Level <= max));
            }
        }
        return spells.ToArray();
    }

    internal static bool CanCast(CharacterReviewData sheet, PlayState state, ReviewSpell spell, ReviewSpell[] granted, IEnumerable<CustomSpell> custom)
    {
        if (state.Classes.Any(entry => entry.Name == "Wizard") && sheet.Magic.Spellbook.Any(known => known.Name == spell.Name))
            return true;
        if (FeatSpellRules.Rituals(sheet).Any(known => known.Name == spell.Name))
            return true;
        var prepared = sheet.Magic.Prepared.Any(known => known.Name == spell.Name) || sheet.Magic.AlwaysPrepared.Contains(spell.Name);
        var books = PlayRules.Books(sheet);
        bool OnList(string name) => SpellCatalog.For(name, sheet.Advanced, books).Any(candidate => candidate.Name == spell.Name) ||
            custom.Any(candidate => candidate.Name == spell.Name && candidate.Classes.Contains(name));
        if (ClericRules.Level(sheet, state) > 0 && (sheet.Advanced && spell.Name == "Ceremony" ||
            granted.Any(known => known.Name == spell.Name) || OnList("Cleric") && (prepared || ClericRules.Has(sheet, "Master Ritualist"))))
            return true;
        return state.Classes.Any(entry =>
            (entry.Name is "Druid" or "Artificer" && prepared ||
             entry.Name == "Bard" && sheet.Magic.Known.Any(known => known.Name == spell.Name)) && OnList(entry.Name));
    }

    internal static bool IsRitual(ChoiceInfo info) =>
        info.Benefits.Any(fact => fact.StartsWith("Casting Time:", StringComparison.OrdinalIgnoreCase) &&
            fact.Contains("(ritual)", StringComparison.OrdinalIgnoreCase));
}
