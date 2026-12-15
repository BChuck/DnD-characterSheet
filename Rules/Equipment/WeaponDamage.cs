using System.Globalization;
using System.Text.RegularExpressions;

namespace DndCharacterSheet;

public sealed record WeaponDamageComponent(string Dice, string DamageType);

internal static partial class WeaponDamage
{
    internal static bool ValidDice(string value) => DicePattern().IsMatch(value);

    internal static bool ValidComponent(WeaponDamageComponent component) =>
        ValidDice(component.Dice) && component.Dice != "0" && PlayRules.DamageTypes.Contains(component.DamageType, StringComparer.OrdinalIgnoreCase);

    internal static string Format(string dice, string type, int modifier = 0, bool critical = false)
    {
        var separator = dice.IndexOf('d');
        if (critical && separator > 0 && int.TryParse(dice.AsSpan(0, separator), NumberStyles.None, CultureInfo.InvariantCulture, out var count))
            dice = $"{count * 2}{dice[separator..]}";
        return $"{dice}{(modifier == 0 ? "" : CharacterStats.Signed(modifier))} {type}";
    }

    [GeneratedRegex(@"^(?:[1-9][0-9]?d(?:2|3|4|6|8|10|12|20|100)|0|[1-9][0-9]{0,2})$", RegexOptions.CultureInvariant)]
    private static partial Regex DicePattern();
}
