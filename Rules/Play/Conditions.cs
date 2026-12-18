namespace DndCharacterSheet;

// PHB appendix A, Adventurer's Guide pp. 616–619. Only effects applied to this
// character count. Conditions share the existing duration and save machinery.
internal readonly struct Conditions(PlayState? play)
{
    internal static readonly string[] Common = ["Blinded", "Charmed", "Deafened", "Frightened", "Grappled",
        "Incapacitated", "Invisible", "Paralyzed", "Petrified", "Poisoned", "Prone", "Restrained", "Stunned", "Unconscious"];
    internal static readonly string[] Advanced = ["Confused", "Doomed", "Rattled", "Slowed"];
    internal static string[] Tracks(bool advanced) => advanced ? ["Fatigue", "Strife"] : ["Exhaustion"];
    internal static bool OnTrack(ActiveEffect effect, string track) => effect.AffectsSelf &&
        effect.Name.StartsWith(track + " ", StringComparison.OrdinalIgnoreCase) &&
        int.TryParse(effect.Name.AsSpan(track.Length + 1), out var level) && level >= 1 && level <= (track == "Exhaustion" ? 6 : 7);
    internal static bool Persistent(ActiveEffect e) => e.AffectsSelf && e.Rounds == 0 &&
        (Common.Contains(e.Name, StringComparer.OrdinalIgnoreCase) || Advanced.Contains(e.Name, StringComparer.OrdinalIgnoreCase)
        || e.Name == HiddenFear || OnTrack(e,"Exhaustion") || OnTrack(e,"Fatigue") || OnTrack(e,"Strife"));
    internal const string HiddenFear = "Frightened (source unseen)";
    internal static string? SanctuaryCondition(ActiveEffect effect) => !effect.AffectsSelf ? null :
        effect.Name.Trim().ToUpperInvariant() switch
        {
            "CHARMED" or "CHARM PERSON" or "CHARM MONSTER" or "HYPNOTIC PATTERN" or
                "DOMINATE PERSON" or "DOMINATE MONSTER" or "DOMINATE BEAST" => "Charmed",
            "FRIGHTENED" or "FRIGHTENED (SOURCE UNSEEN)" or "FEAR" or "CAUSE FEAR" => "Frightened",
            _ => null
        };

    internal int Level(string track)
    {
        var highest = 0;
        if (play != null)
            foreach (var e in play.Effects)
                if (OnTrack(e, track)) highest = Math.Max(highest, e.Name[^1] - '0');
        return highest;
    }
    internal bool Has(string name) => PlayRules.HasSelfEffect(play, name) || (name switch
    {
        "Paralyzed" => PlayRules.HasSelfEffect(play, "Hold Person") || PlayRules.HasSelfEffect(play, "Hold Monster"),
        "Stunned" => PlayRules.HasSelfEffect(play, "Power Word Stun"),
        "Unconscious" => PlayRules.HasSelfEffect(play, "Sleep"),
        "Incapacitated" => PlayRules.HasSelfEffect(play, "Hypnotic Pattern"),
        "Confused" => PlayRules.HasSelfEffect(play, "Confusion"),
        "Frightened" => PlayRules.HasSelfEffect(play, "Fear"),
        _ => false
    });
    internal bool Helpless => Has("Stunned") || Has("Paralyzed") || Has("Petrified") || Has("Unconscious");
    internal bool NoActions => Helpless || Has("Incapacitated") || Level("Exhaustion") >= 6;
    internal bool NoReaction => NoActions || Has("Confused") || Has("Rattled") || PlayRules.IsSlowed(play) || Has("Shocking Grasp");
    internal bool OneAction => Level("Strife") >= 3 || PlayRules.IsSlowed(play);
    internal bool NoExpertise => Has("Rattled");
    internal bool Fear => Has("Frightened") && !Has("Blinded");
    internal bool AutoFail(Ability ability) => Helpless && ability is Ability.Strength or Ability.Dexterity;
    private static bool Physical(Ability a) => a is Ability.Strength or Ability.Dexterity or Ability.Constitution;
    internal bool Check(Ability a) => Has("Poisoned") || Fear || Level("Exhaustion") >= 1 ||
        (Physical(a) ? Level("Fatigue") >= 2 : Level("Strife") >= 1);
    private bool Impaired(Ability a) => Level("Exhaustion") >= 3 || Level(Physical(a) ? "Fatigue" : "Strife") >= 4;
    internal bool Save(Ability a) => Impaired(a) || a == Ability.Dexterity && Has("Restrained");
    internal static string Roll(bool advantage, bool disadvantage) => (advantage, disadvantage) switch
    {
        (true,true) => " · Straight roll (advantage cancels disadvantage)",
        (true,false) => " · Advantage",
        (false,true) => " · Disadvantage",
        _ => ""
    };
    internal string Attack(Ability a, bool melee, bool advanced, bool disadvantaged = false) =>
        Roll(Has("Invisible") || Has("Invisibility") || Has("Greater Invisibility"),
            disadvantaged || Impaired(a) || Has("Blinded") || Has("Poisoned") || Fear ||
            Has("Restrained") || Has("Prone") && (!advanced || melee));
    internal int Speed(int feet)
    {
        if (Helpless || Has("Hypnotic Pattern") || Has("Grappled") || Has("Restrained") || Level("Exhaustion") >= 5) return 0;
        if (Level("Fatigue") >= 6) return Math.Min(5, feet);
        return Level("Exhaustion") >= 2 || Level("Fatigue") >= 3 ? feet / 2 : feet;
    }

    internal static string Summary(string name, bool advanced) => name switch
    {
        "Blinded" => "Sight checks fail. Attack with disadvantage. Attacks against you have advantage.",
        "Charmed" => "Do not harm the charmer. They have advantage on social checks against you.",
        "Confused" => "No reactions. Roll d8 each turn. 1–4 do nothing, 5–6 move randomly only, 7–8 make a random melee attack if possible.",
        "Deafened" => "Hearing checks fail.",
        "Doomed" => "Resolve death timing with the Narrator (normally 2d12 hours). Persists through death until removed by powerful magic.",
        "Frightened" => "Disadvantage on attacks and checks while the source is visible. You cannot willingly move closer.",
        HiddenFear => "You cannot willingly approach the source. No roll penalty while it remains unseen.",
        "Grappled" => "Speed 0 until released, moved out of reach or the grappler is incapacitated.",
        "Incapacitated" => "No actions, bonus actions or reactions. Concentration ends.",
        "Invisible" => "Advantage on attacks and disadvantage for attackers unless they can see you. Noise or tracks can give away your location.",
        "Paralyzed" or "Unconscious" or "Stunned" or "Petrified" =>
            "Incapacitated. Speed 0. STR and DEX saves fail. Attackers have advantage." + (name switch {
            "Petrified" => " Resist all damage. Immune to poison and disease.",
            "Unconscious" => " Drop held objects and fall prone. Hits from within 5 ft. are critical.",
            "Paralyzed" => " Cannot speak. Hits from within 5 ft. are critical.", _ => "" }),
        "Poisoned" => "Disadvantage on attacks and ability checks, including initiative.",
        "Prone" => (advanced ? "Disadvantage on melee attacks." : "Disadvantage on attacks.") +
            " Crawl at double cost or spend half your speed to stand. Attackers within 5 ft. have advantage, others disadvantage.",
        "Rattled" => "No reactions or expertise dice.",
        "Restrained" => "Speed 0. Disadvantage on attacks and DEX saves. Attackers have advantage.",
        "Slowed" => "Half speed, −2 AC and DEX saves. No reactions. Choose action or bonus action and attack at most once per turn.",
        _ => ""
    };

    internal static string TrackSummary(string track, int level)
    {
        string[] steps = track switch {
            "Exhaustion" => ["Checks at disadvantage", "Half speed", "Attacks and saves at disadvantage", "Half maximum HP", "Speed 0", "Death"],
            "Fatigue" => ["Cannot Sprint", "STR, DEX and CON checks at disadvantage", "Half speed, no fast pace", "Physical attacks and saves at disadvantage, no normal pace", "Half Hit Dice", "Speed capped at 5 ft., no slow pace", "Doomed — resolve with Narrator"],
            _ => ["INT, WIS and CHA checks at disadvantage", "Concentration at disadvantage", "Action or bonus action", "Mental attacks and saves at disadvantage", "Roll short-term mental stress", "Cantrips only", "Resolve long-term mental stress with Narrator"]
        };
        return string.Join(" · ", steps.Take(level));
    }
}
