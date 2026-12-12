using MarketVoyager;
using System.Diagnostics;

internal static class OfferChecks
{
    // Production ordering in 1.0.1.10, including stability on exact key ties.
    private static (int, Offer) Reference(List<Offer> rows, BuyRule rule, HashSet<ulong> attempted, bool canHq)
    {
        var options = rows.Where(x => !attempted.Contains(x.Id) && EligibleBefore(rule, x, canHq))
            .OrderBy(x => x.Price).ThenBy(x => x.Total).ThenBy(x => x.Id).ToList();
        return (options.Count, options.Count == 0 ? default : options[0]);
    }

    private static bool EligibleBefore(BuyRule rule, Offer offer, bool canHq) =>
        rule.ItemId != 0 && Enum.IsDefined(rule.Quality) && rule.UnitLimit > 0 && rule.QuantityLimit > 0 && rule.Purchased >= 0 &&
        offer.Id != 0 && offer.Item == rule.ItemId &&
        (rule.IncludeTax ? offer.Total <= (ulong)rule.UnitLimit * offer.Quantity : offer.Price <= (uint)rule.UnitLimit) &&
        offer.Quantity > 0 && offer.Quantity <= (long)rule.QuantityLimit - rule.Purchased &&
        (!canHq ? !offer.Hq : rule.Quality == Quality.Any || offer.Hq == (rule.Quality == Quality.Hq));

    public static void Verify(Action<bool, string> check)
    {
        var rng = new Random(817);
        HashSet<ulong> attempted = [3, 8, 23];
        var rule = new BuyRule { ItemId = 42, UnitLimit = 5000, QuantityLimit = 10, Quality = Quality.Any };
        Offer[] ties = [new(12,42,5000,2,0,true), new(9,42,5000,1,5000,true),
            new(9,42,5000,2,0,false), new(3,42,1,1,0,false)];
        check(Rules.Choose(rule, ties, attempted, true, out var best) == 3 && best == ties[1], "Stable first, ID tie and attempted exclusion");
        rule.UnitLimit = int.MaxValue;
        Offer[] large = [new(5,42,int.MaxValue,5,1,false), new(6,42,int.MaxValue,3,1,false)];
        check(Rules.Choose(rule, large, attempted, true, out best) == 2 && best == large[1], "64-bit total ordering");
        for (int n = 0; n < 5000; n++)
        {
            rule.Quality = (Quality)(n % 29 == 0 ? 99 : rng.Next(3));
            rule.UnitLimit = rng.Next(1, 12);
            rule.IncludeTax = rng.Next(2) == 1;
            rule.Purchased = rng.Next(-1,12);
            bool canHq = rng.Next(2) == 1;
            var rows = new Offer[n % 101];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = new((ulong)rng.Next(30), rng.Next(10) == 0 ? 43u : 42u, (uint)rng.Next(1,12),
                    (uint)rng.Next(12), (uint)rng.Next(10), rng.Next(2) == 1);
            int count = Rules.Choose(rule, rows, attempted, canHq, out best);
            check(rows.All(x => Rules.Eligible(rule, x, canHq) == EligibleBefore(rule, x, canHq)), "Confirmation eligibility matches old predicate");
            check((count, best) == Reference(rows.ToList(), rule, attempted, canHq), "Candidate count and complete winning offer match the old sort");
        }
    }
    public static void Measure()
    {
        var rows = Enumerable.Range(0,100).Select(i =>
            new Offer((ulong)i+1,42,(uint)(100 + (i * 71 % 100)),2,10,i%2==0)).ToArray();
        var list = rows.ToList();
        var rule = new BuyRule { ItemId = 42, QuantityLimit = 10, IncludeTax = true, Quality = Quality.Any };
        HashSet<ulong> attempted = [];
        foreach (int price in new[]{ 104, 154, 204 })
        {
            rule.UnitLimit = price;
            var expected = Reference(list,rule,attempted,true);
            Run("Old", () => Reference(list,rule,attempted,true), expected);
            Run("New", () => (Rules.Choose(rule,rows,attempted,true,out var best), best), expected);
        }
    }
    private static void Run(string name, Func<(int,Offer)> evaluate, (int,Offer) expected)
    {
        const int rounds = 10000;
        for (int i=0; i<rounds/2; i++) evaluate();
        var times = new double[9];
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int pass=0; pass<times.Length; pass++)
        {
            long start = Stopwatch.GetTimestamp();
            for (int i=0; i<rounds; i++)
                if (evaluate()!=expected) throw new Exception("Winner changed");
            times[pass] = Stopwatch.GetElapsedTime(start).TotalNanoseconds/rounds;
        }
        bytes = GC.GetAllocatedBytesForCurrentThread()-bytes;
        Array.Sort(times);
        Console.WriteLine($"{name} {expected.Item1}/100 candidates: {times[4]:F1} ns/op, {bytes/(9.0*rounds):F1} B/op");
    }
}
