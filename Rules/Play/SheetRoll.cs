namespace DndCharacterSheet;

// A roll is a snapshot. Rolling never spends a resource or writes to a character.
public sealed class SheetRoll
{
    internal record Term(string Label, int Count, int Sides, int Flat, int Sign = 1);
    internal List<Term> Terms { get; } = [];
    internal bool Damage { get; private init; }
    internal string Note { get; private init; } = "";
    internal string Mode => Note.Trim(' ', '·') switch
    {
        "Advantage" => "Advantage",
        "Disadvantage" => "Disadvantage",
        _ => "Normal"
    };

    internal static SheetRoll Check(int bonus, string note = "", int expertise = 0,
        PlayState? effects = null)
    {
        var roll = new SheetRoll { Note = note };
        roll.Terms.Add(new("Roll", 1, 20, bonus));
        if (expertise > 0) roll.Terms.Add(new("Expertise", 1, expertise, 0));
        var conditions = new Conditions(effects);
        if (conditions.Has("Bless")) roll.Terms.Add(new("Bless", 1, 4, 0));
        if (conditions.Has("Bane")) roll.Terms.Add(new("Bane", 1, 4, 0, -1));
        return roll;
    }

    internal bool DiceOnly { get; private init; }

    // Creature attack lines may contain several damage types. Only double dice on a critical hit.
    internal static SheetRoll CreatureDice(string expression, bool critical = true)
    {
        var roll = new SheetRoll { Damage = critical, DiceOnly = !critical };
        foreach (var part in System.Text.RegularExpressions.Regex.Split(expression, @"\s+\+\s+(?=\d+d)"))
        {
            var match = System.Text.RegularExpressions.Regex.Match(part.Trim(),
                @"^(\d+)(?:d(\d+))?(?:\s*([+−-])\s*(\d+))?(?:\s+(.+))?$");
            if (!match.Success) return new();
            var first = int.Parse(match.Groups[1].Value);
            var dice = match.Groups[2].Success;
            var modifier = match.Groups[4].Success ? int.Parse(match.Groups[4].Value) *
                (match.Groups[3].Value == "+" ? 1 : -1) : 0;
            roll.Terms.Add(new(match.Groups[5].Value, dice ? first : 0, dice ? int.Parse(match.Groups[2].Value) : 0,
                (dice ? 0 : first) + modifier));
        }
        return roll;
    }

    internal static SheetRoll Weapon(CharacterStats.Attack attack)
    {
        var roll = new SheetRoll { Damage = true };
        foreach (var part in attack.Parts)
        {
            var split = part.Dice.Split('d');
            if (split.Length == 2 && int.TryParse(split[0], out var count) &&
                int.TryParse(split[1], out var sides) && count is > 0 and <= 99 && sides is >= 2 and <= 100)
                roll.Terms.Add(new(part.Type, count, sides, part.Modifier));
            else if (int.TryParse(part.Dice, out var flat))
                roll.Terms.Add(new(part.Type, 0, 0, flat + part.Modifier));
            else return new SheetRoll { Damage = true };
        }
        if (attack.FlameDamage is { } flame) roll.Terms.Add(new(flame.Type, 0, 0, flame.Modifier));
        if (attack.Enlarged) roll.Terms.Add(new("Enlarge", 1, 4, 0));
        return roll;
    }

    internal IEnumerable<Term> Pool(string mode, bool critical) =>
        Terms.Select((term, i) => term with { Count = term.Count *
            (Damage ? (critical ? 2 : 1) : (i == 0 && mode != "Normal" ? 2 : 1)) });

    internal (int Total, string[] Lines) Resolve(string mode, bool critical, Func<int,int> next, List<RolledPart>? parts = null)
    {
        var lines = new List<string>();
        var total = 0;
        foreach (var term in Pool(mode, critical))
        {
            var values = Enumerable.Range(0, term.Count).Select(_ => next(term.Sides)).ToArray();
            if (values.Any(n => n < 1 || n > term.Sides)) throw new ArgumentOutOfRangeException(nameof(next));
            var choose = !Damage && term.Label == "Roll" && values.Length == 2;
            var kept = choose ? (mode == "Advantage" ? values.Max() : values.Min()) : values.Sum();
            var subtotal = kept * term.Sign + term.Flat;
            var dice = values.Length == 0 ? "" : $"d{term.Sides} [{string.Join(", ", values)}]";
            var modifier = term.Flat == 0 ? "" : " " + CharacterStats.Signed(term.Flat);
            lines.Add($"{term.Label} {dice}{(choose ? $" keep {kept}" : "")}{modifier} = {subtotal}");
            parts?.Add(new(term.Label, subtotal));
            total += subtotal;
        }
        return (Damage ? Math.Max(0, total) : total, lines.ToArray());
    }
}
