using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record CustomSpell(string Name, int Level, string School, string CastingTime, string Range,
    string Components, string Duration, string Effect, string Description, string[] Classes)
{
    internal ChoiceInfo ToInfo() => new(Name, Description,
        [Level == 0 ? $"Cantrip · {School}" : $"Level {Level} · {School}",
         $"Casting time: {CastingTime}", $"Range: {Range}", $"Components: {Components}", $"Duration: {Duration}",
         $"Effect: {Effect}", $"Classes: {string.Join(", ", Classes)}"], "Custom setting spell");
}

[JsonSerializable(typeof(CustomSpell))]
internal partial class CustomSpellJsonContext : JsonSerializerContext;
