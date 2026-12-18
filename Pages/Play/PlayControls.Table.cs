using Microsoft.AspNetCore.Components;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    [CascadingParameter] public SavedCharacter[] Members { get; set; } = [];
    private IEnumerable<SavedCharacter> Allies => Members.Where(m => m.Id != Character.Id &&
        CharacterStore.SameParty(m.Sheet.Party, Sheet.Party));

    private (string Timing, Move Move, bool Close, int Limit, string? Turn, bool Combat)? targeting;
    private readonly HashSet<Guid> selectedTargets = [];
    private ElementReference targetDialog;
    private bool openingTargets;

    private bool ChooseTargets(string timing, Move move, bool close)
    {
        healingSpell = HealingFor(move);
        healingTotal = move.Kind == "lay-ally" ? move.Cost : null;
        healingRoll = null;
        var limit = healingSpell?.Targets ?? 0;
        if (healingSpell == null)
        {
            if (move.Effect is not { } effect || !Allies.Any()) return false;
            limit = PartyTargetLimit(effect, CastRank(move));
            if (limit == 0 || (effect.Name == SubclassFeatureRules.VigilantBlessing && effect.AffectsSelf)) return false;
        }
        selectedTargets.Clear();
        targeting = (timing, move, close, limit, State.SharedTurn, State.InCombat);
        openingTargets = true;
        return true;
    }

    internal static int PartyTargetLimit(ActiveEffect effect, int rank) => effect.Name switch
    {
        HitPointEffects.Aid => 3,
        "Bless" => 3 + Math.Max(0, rank - 1),
        "Heroism" or "Longstrider" => Math.Max(1, rank),
        "Invisibility" or "Enhance Ability" => Math.Max(1, rank - 1),
        "Fly" => Math.Max(1, rank - 2),
        "Haste" when effect.AdvancedVersion == true => Math.Max(1, rank - 2),
        "Darkvision" when effect.AdvancedVersion == true => Math.Max(1, rank - 2),
        SubclassFeatureRules.VigilantBlessing or "Haste" or "Darkvision" or "Death Ward" or
        "Freedom of Movement" or "Greater Invisibility" or "Guidance" or "Mage Armor" or
        "Protection from Evil and Good" or "Resistance" or "Sanctuary" or "Shield of Faith" => 1,
        _ => 0
    };

    private void ToggleTarget(Guid id, int limit)
    {
        if (selectedTargets.Remove(id)) return;
        if (limit == 1) selectedTargets.Clear();
        if (selectedTargets.Count < limit) selectedTargets.Add(id);
    }

    private async Task CastAtTargets(bool manual)
    {
        if (Busy || targeting is not { } pick) return;
        if (pick.Turn != State.SharedTurn || pick.Combat != State.InCombat ||
            selectedTargets.Any(id => id != Character.Id && !Allies.Any(a => a.Id == id)))
        {
            targeting = null;
            status = "The turn or party changed. Choose your action again.";
            return;
        }
        if (!manual && (selectedTargets.Count == 0 || selectedTargets.Count > pick.Limit)) return;
        if (healingSpell != null)
        {
            if (pick.Move.Kind == "lay-ally")
            {
                if (healingTotal is not > 0 || healingTotal > LayOnHandsLimit - Uses(LayOnHandsKey)) return;
                pick.Move = pick.Move with { Cost = healingTotal.Value };
            }
            if (!manual && healingTotal is not > 0) return;
            var deliveries = manual ? null : selectedTargets.Select(id =>
                new PartyHealing(Guid.NewGuid(), id, healingSpell.Name, healingTotal!.Value,
                    healingRoll != null && SupplementalDomain.Name == SupplementalClericDomains.Grave
                        ? healingSpell.Maximum : null)).ToArray();
            targeting = null;
            await UseMenu(pick.Timing, pick.Move with { Healing = deliveries }, pick.Close, confirmed: true);
            return;
        }
        if (pick.Move.Effect is not { } effect) return;
        targeting = null;
        if (!manual)
            effect = effect with
            {
                DirectTargets = true, AffectsSelf = selectedTargets.Contains(Character.Id),
                Offers = selectedTargets.Where(id => id != Character.Id).ToDictionary(id => id, _ => Guid.NewGuid())
            };
        await UseMenu(pick.Timing, pick.Move with { Effect = effect }, pick.Close, confirmed: true);
    }

    // Each recipient gets a separate invitation. Revoking and re-offering creates a fresh decision.
    private record Invitation(Guid Id, string From, ActiveEffect Effect);
    private IEnumerable<Invitation> Invitations()
    {
        foreach (var ally in Allies)
            foreach (var effect in ally.Play?.Effects ?? [])
                if (effect.ReceivedOffer == null && effect.Offers != null &&
                    effect.Offers.TryGetValue(Character.Id, out var id))
                    yield return new(id, ally.Sheet.Name, effect);
    }

    private Task Offer(ActiveEffect effect, SavedCharacter ally)
    {
        var targets = new Dictionary<Guid, Guid>(effect.Offers ?? []);
        var revoked = targets.Remove(ally.Id);
        if (!revoked) targets.Add(ally.Id, Guid.NewGuid());
        return Commit(State with { Effects = State.Effects.Select(e =>
            ReferenceEquals(e, effect) ? e with { Offers = targets } : e).ToArray() },
            $"{effect.Name} {(revoked ? "withdrawn from" : "offered to")} {ally.Sheet.Name}.");
    }

    private bool AlreadyActive(Invitation invite) => State.Effects.Any(e =>
        e.Name.Equals(invite.Effect.Name, StringComparison.OrdinalIgnoreCase));

    private static ActiveEffect RecipientEffect(Invitation invite) => invite.Effect with
            {
                DirectTargets = false, ReceivedOffer = invite.Id, Offers = null, AffectsSelf = true, ControlledByOther = true,
                Concentration = false, ConcentrationId = null, ConcentrationMethod = null
            };

    private async Task Respond(Invitation invite, bool accept)
    {
        if (accept && AlreadyActive(invite)) return;
        var recipient = Character.Id;
        var next = State with { HandledOffers = [invite.Id, .. State.HandledOffers.Take(127)] };
        if (accept)
            next = TrackCombatEffect(next, RecipientEffect(invite));
        if (await Commit(next, $"{(accept ? "Accepted" : "Declined")} {invite.Effect.Name} from {invite.From}.") && accept)
            ShowPartyNotices(recipient, [new(invite.From, invite.Effect.Name, DescribeEffect(invite.Effect))]);
    }

    private bool BlessingSpent(ActiveEffect effect) =>
        effect is { Name: SubclassFeatureRules.VigilantBlessing, DirectTargets: true, AffectsSelf: false, Offers: { } offers } &&
        Allies.Any(a => a.Play is { } play && offers.TryGetValue(a.Id, out var id) &&
            play.HandledOffers.Contains(id) && !play.Effects.Any(e => e.ReceivedOffer == id));

    private sealed record PartyNotice(string Sender, string Benefit, string? Explanation = null);
    private readonly Queue<PartyNotice> partyNotices = new();
    private Guid noticeRecipient;
    private DateTimeOffset? lastDmUpdate;

    private void ShowPartyNotices(Guid recipient, List<PartyNotice> received)
    {
        if (Character.Id != recipient || received.Count == 0) return;
        foreach (var notice in received) partyNotices.Enqueue(notice);
        StateHasChanged();
    }

    private SavedCharacter[]? reviewedParty;
    private async Task SyncPartyEffects()
    {
        var recipient = Character.Id;
        if (noticeRecipient != recipient)
        {
            partyNotices.Clear();
            noticeRecipient = recipient;
            reviewedParty = null;
            lastDmUpdate = Character.RecentActivity?.FirstOrDefault(e => e.FromDm)?.At;
        }
        else if (Character.RecentActivity is {} log && log.FirstOrDefault(e => e.FromDm) is {} latest &&
                 (lastDmUpdate == null || latest.At > lastDmUpdate))
        {
            var updates = log.Where(e => e.FromDm && (lastDmUpdate == null || e.At > lastDmUpdate))
                .Select(e => new PartyNotice("DM", e.Message)).ToList();
            updates.Reverse();
            lastDmUpdate = latest.At;
            ShowPartyNotices(recipient, updates);
        }
        if (Busy || ReferenceEquals(reviewedParty, Members) ||
            !Members.Any(m => m.Id == Character.Id && CharacterStore.SameParty(m.Sheet.Party, Sheet.Party))) return;
        reviewedParty = Members;
        var invitations = Invitations().ToArray();
        var live = invitations.Select(i => i.Id).ToHashSet();
        var lost = State.Effects.Where(e => BlessingSpent(e) || (e.ReceivedOffer is Guid id && !live.Contains(id))).ToArray();
        var next = lost.Length == 0 ? State : RemoveEffects(lost);
        var received = new List<PartyNotice>();
        var changes = lost.Select(e => $"{e.Name} ended").ToList();
        // Record delivery with the effect so consumed benefits cannot reappear on polling.
        foreach (var invite in invitations.Where(i => i.Effect.DirectTargets))
        {
            if (next.HandledOffers.Contains(invite.Id) || next.Effects.Any(e => e.ReceivedOffer == invite.Id)) continue;
            next = TrackCombatEffect(next, RecipientEffect(invite));
            next = next with { HandledOffers = [invite.Id, .. next.HandledOffers.Where(live.Contains)] };
            received.Add(new(invite.From, invite.Effect.Name, DescribeEffect(invite.Effect)));
            changes.Add($"{invite.Effect.Name} from {invite.From}");
        }
        foreach (var ally in Allies)
            foreach (var heal in ally.Play?.PendingHealing ?? [])
                if (heal.Target == Character.Id && !next.HealingReceipts.Contains(heal.Id))
                {
                    next = ReceiveHealing(next, heal, MaxHp, out var detail);
                    received.Add(new(ally.Sheet.Name, detail));
                    changes.Add($"{detail} from {ally.Sheet.Name}");
                }
        // Show only newly committed deliveries. Existing receipts suppress repeats on refresh.
        if (changes.Count == 0) return;
        if (await Commit(next, string.Join(" · ", changes)))
            ShowPartyNotices(recipient, received);
        else
            reviewedParty = null;
    }

    private PlayState RemoveEffects(ActiveEffect[] removed)
    {
        var next = State with { Effects = State.Effects.Where(e => !removed.Contains(e)).ToArray() };
        if (PlayRules.IsHasted(State) && !PlayRules.IsHasted(next))
            next = next with { Effects = [.. next.Effects, new(PlayRules.HasteLethargy, State.TurnActive ? 2 : 1, AffectsSelf: true)] };
        return next;
    }

    private int? physicalSave;
    private PlayState QueueSave(PlayState next, int damage) =>
        new HitRules(Character, State).QueueSave(next, damage, Stats, ConcentrationBonus, ConcentrationMode);

    private int ConcentrationBonus => ConstitutionSave + SubclassFeatureRules.BladesongBonus(Stats, State);
    private string ConcentrationMode => Conditions.Roll(Sheet.Feats.Contains("War Caster"),
        ConditionsNow.Level("Strife") >= 2 || ConditionsNow.Save(Ability.Constitution));

    private Task ResolveSave(ConcentrationCheck check, int? total)
    {
        var details = "";
        if (total == null)
        {
            var roll = SheetRoll.Check(check.Bonus, check.Mode);
            if (check.Bless) roll.Terms.Add(new("Bless", 1, 4, 0));
            if (check.Bane) roll.Terms.Add(new("Bane", 1, 4, 0, -1));
            var result = roll.Resolve(roll.Mode, false, sides => Random.Shared.Next(1, sides + 1));
            total = result.Total;
            details = " · " + string.Join(" · ", result.Lines);
        }
        physicalSave = null;
        var passed = total >= check.Dc;
        var next = passed ? State : RemoveEffects(State.Effects.Where(e => e.Concentration &&
            e.ConcentrationId is Guid id && check.Spells.Contains(id)).ToArray());
        return Commit(next with { Checks = State.Checks.Skip(1).ToArray() },
            $"Concentration {(passed ? "maintained" : "lost")} · {total} vs DC {check.Dc}{details}");
    }

    private static PlayState CountAction(PlayState state, PinnedAction action)
    {
        var previous = state.Frequent.FirstOrDefault(f => f.Action.Timing == action.Timing && f.Action.Key == action.Key);
        return state with { Frequent = [new(action, (previous?.Count ?? 0) + 1),
            .. state.Frequent.Where(f => f != previous).Take(63)] };
    }
}
