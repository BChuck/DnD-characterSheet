using System.Text.Json.Serialization;

namespace DndCharacterSheet;

[JsonConverter(typeof(JsonStringEnumConverter<ReminderTrigger>))]
public enum ReminderTrigger
{
    CombatStart, TurnStart, TurnEnd, Round, CombatEnd, Attack, Spell,
    Damage, LowHp, EffectStarted, EffectEnded, ShortRest, LongRest, Dawn
}

public sealed record CustomReminder(Guid Id, string Message, ReminderTrigger Trigger,
    bool Repeat, int Number = 0, string Filter = "", bool Enabled = true, DateTimeOffset? Pending = null);
