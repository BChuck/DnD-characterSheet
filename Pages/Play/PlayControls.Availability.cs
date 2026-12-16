using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public sealed record CastingStatus(bool Ready, string Text);

public partial class PlayControls
{
    [Parameter] public bool SpellbookOpen { get; set; }
    [Parameter] public EventCallback<Dictionary<string, CastingStatus>> StatusChanged { get; set; }
    private SavedCharacter? evaluatedFor;

    // The spellbook is a sibling of the controls. Publish only when visible and
    // use the same casting options as the picker, including alternate costs.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (openingTargets && targeting != null)
        {
            openingTargets = false;
            await using var module = await TargetJs.InvokeAsync<IJSObjectReference>( "import", "./restDialog.js");
            await module.InvokeVoidAsync( "show", targetDialog);
        }
        await SyncPartyEffects();
        if (!SpellbookOpen)
        {
            evaluatedFor = null;
            return;
        }
        if (ReferenceEquals(evaluatedFor, Character)) return;
        evaluatedFor = Character;
        var statuses = new Dictionary<string, CastingStatus>(StringComparer.OrdinalIgnoreCase);
        foreach (var timing in State.InCombat ? Timings : new[] { ExplorationCasting })
        {
            foreach (var move in SpellMoves(timing).Concat(ItemSpellMoves(timing)))
            {
                var key = move.ItemSpell is { } source ? ItemKey(source) :
                    (move.IsRitual ? "ritual:" : "") + SpellRowName(move);
                if (statuses.TryGetValue(key, out var previous) && previous.Ready) continue;
                var reason = MenuBlock(timing, move);
                var text = State.InCombat ? $"Ready · {timing}" : "Ready";
                if ((move.Key.StartsWith("slot:") || move.Key.StartsWith("pact:")) &&
                    int.TryParse(move.Key.Split(':')[1], out var rank) && rank > move.SpellLevel)
                    text += $" · L{rank}";
                statuses[key] = new(reason is null, reason ?? text);
            }
        }
        await StatusChanged.InvokeAsync(statuses);
    }

    internal static string ItemKey(ItemSpellRules.Source source) =>
        $"item:{source.Item}:{source.StoredIndex}:{source.Spell.Name}";
}
