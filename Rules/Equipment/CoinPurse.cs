namespace DndCharacterSheet;

public enum CoinDenomination { CP, SP, GP, PP }

public sealed record CoinPurse(long Copper = 0, long Silver = 0, decimal Gold = 0, long Platinum = 0)
{
    internal decimal TotalGold => Copper / 100m + Silver / 10m + Gold + Platinum * 10m;

    internal decimal Count(CoinDenomination denomination) => denomination switch
    {
        CoinDenomination.CP => Copper,
        CoinDenomination.SP => Silver,
        CoinDenomination.GP => Gold,
        CoinDenomination.PP => Platinum,
        _ => throw new ArgumentOutOfRangeException(nameof(denomination))
    };

    internal CoinPurse Adjust(CoinDenomination denomination, long amount) => denomination switch
    {
        CoinDenomination.CP => this with { Copper = checked(Copper + amount) },
        CoinDenomination.SP => this with { Silver = checked(Silver + amount) },
        CoinDenomination.GP => this with { Gold = Gold + amount },
        CoinDenomination.PP => this with { Platinum = checked(Platinum + amount) },
        _ => throw new ArgumentOutOfRangeException(nameof(denomination))
    };

    // Spend only whole bundles of the selected source coin. Leave any remainder in place.
    internal long ExchangeMaximum(CoinDenomination from, CoinDenomination to)
    {
        if (!Enum.IsDefined(from) || !Enum.IsDefined(to) || Math.Abs(from - to) != 1)
            return 0;

        var cost = from > to ? 1 : 10;
        var payout = from > to ? 10 : 1;
        var available = Math.Min(long.MaxValue, Count(from)) / cost;
        var capacity = (long.MaxValue - Count(to)) / payout;
        return (long)decimal.Floor(Math.Max(0, Math.Min(available, capacity))) * cost;
    }

    internal CoinPurse? Exchange(CoinDenomination from, CoinDenomination to, long? amount = null)
    {
        var spend = amount ?? (from > to ? 1 : 10);
        if (spend <= 0 || spend > ExchangeMaximum(from, to) || (from < to && spend % 10 != 0))
            return null;

        return Adjust(from, -spend).Adjust(to, from > to ? spend * 10 : spend / 10);
    }

    internal static CoinPurse FromGold(decimal gold)
    {
        var whole = decimal.Truncate(gold);
        var silver = (long)((gold - whole) * 10m);
        var copper = (long)((gold - whole - silver / 10m) * 100m);
        return new(copper, silver, gold - silver / 10m - copper / 100m);
    }

    private static readonly int[] CopperValues = [1000, 100, 10, 1];
    private static readonly string[] CoinLabels = ["pp", "gp", "sp", "cp"];

    internal static string FormatPrice(decimal gold) => FromGold(gold).FormatCoins();

    internal string FormatCoins()
    {
        var counts = WholeCoins();
        var parts = counts.Select((count, index) => (count, index))
            .Where(entry => entry.count != 0)
            .Select(entry => $"{entry.count:N0} {CoinLabels[entry.index]}").ToArray();
        return parts.Length > 0 ? string.Join(" ", parts) : "0 gp";
    }

    private decimal[] WholeCoins()
    {
        // Earlier checkout could leave fractional GP in the wallet.
        var gold = FromGold(decimal.Truncate(Gold * 100m) / 100m);
        return [Platinum, gold.Gold, (decimal)Silver + gold.Silver, (decimal)Copper + gold.Copper];
    }

    internal CoinPurse? Pay(decimal gold)
    {
        var due = gold * 100m;
        if (due < 0 || due != decimal.Truncate(due) || gold > TotalGold)
            return null;

        var coins = WholeCoins();
        for (var index = 0; index < coins.Length; index++)
        {
            var spent = Math.Min(coins[index], decimal.Truncate(due / CopperValues[index]));
            coins[index] -= spent;
            due -= spent * CopperValues[index];
        }

        if (due > 0)
        {
            var index = Array.FindLastIndex(coins, count => count > 0);
            if (index < 0)
                return null;
            coins[index]--;
            var change = CopperValues[index] - due;
            for (var smaller = index + 1; smaller < coins.Length; smaller++)
            {
                coins[smaller] += decimal.Truncate(change / CopperValues[smaller]);
                change %= CopperValues[smaller];
            }
        }

        var legacyRemainder = Gold - decimal.Truncate(Gold * 100m) / 100m;
        return new((long)coins[3], (long)coins[2], coins[1] + legacyRemainder, (long)coins[0]);
    }

    internal CoinPurse CreditGold(decimal amount)
    {
        var credit = FromGold(amount);
        return new(checked(Copper + credit.Copper), checked(Silver + credit.Silver), Gold + credit.Gold, Platinum);
    }
}
