namespace TDSequential.Engine;

/// <summary>
/// Bar-time helpers for chart spans that extend past loaded history.
/// </summary>
public static class BarClock
{
    public static TimeSpan TypicalStep(IReadOnlyList<DateTime> times)
    {
        var gaps = RecentPositiveGaps(times);
        if (gaps.Count == 0)
            return TimeSpan.FromMinutes(1);

        var clusters = ClusterByJump(gaps);
        var modal = ModalCluster(clusters);
        var chosen = SelectTiedCluster(clusters.Where(cluster => cluster.Count == modal.Count).ToList());

        if (LowerMedian(chosen) >= TimeSpan.FromHours(2).Ticks)
        {
            var shorter = clusters
                .Where(cluster => LowerMedian(cluster) * 3 < LowerMedian(chosen))
                .ToList();
            if (shorter.Count > 0)
            {
                var reference = shorter
                    .OrderByDescending(cluster => cluster.Count)
                    .ThenByDescending(LowerMedian)
                    .First();
                var barClusters = shorter
                    .Where(cluster => LowerMedian(cluster) * 10 >= LowerMedian(reference))
                    .ToList();
                int barGapCount = barClusters.Sum(cluster => cluster.Count);
                if (barGapCount >= 3 && barGapCount * 3 >= chosen.Count)
                {
                    int topCount = barClusters.Max(cluster => cluster.Count);
                    chosen = SelectTiedCluster(barClusters.Where(cluster => cluster.Count == topCount).ToList());
                }
            }
        }

        return TimeSpan.FromTicks(LowerMedian(chosen));
    }

    public static DateTime TimeAtOrBeyond(IReadOnlyList<DateTime> times, int absBar)
    {
        if (times.Count == 0)
            throw new ArgumentOutOfRangeException(nameof(times));
        if (absBar < times.Count)
            return times[Math.Max(0, absBar)];

        return Extrapolate(times[^1], TypicalStep(times), absBar - (times.Count - 1));
    }

    public static DateTime Extrapolate(DateTime last, TimeSpan step, int barsAhead) =>
        last + TimeSpan.FromTicks(step.Ticks * barsAhead);

    private static List<long> RecentPositiveGaps(IReadOnlyList<DateTime> times)
    {
        var gaps = new List<long>();
        int start = Math.Max(1, times.Count - 30);
        for (int i = start; i < times.Count; i++)
        {
            long ticks = (times[i] - times[i - 1]).Ticks;
            if (ticks > 0)
                gaps.Add(ticks);
        }
        return gaps;
    }

    private static List<List<long>> ClusterByJump(List<long> gaps)
    {
        var sorted = gaps.OrderBy(gap => gap).ToList();
        var clusters = new List<List<long>> { new() { sorted[0] } };
        for (int i = 1; i < sorted.Count; i++)
        {
            if (sorted[i] > sorted[i - 1] * 3)
                clusters.Add(new List<long>());
            clusters[^1].Add(sorted[i]);
        }
        return clusters;
    }

    private static List<long> ModalCluster(List<List<long>> clusters) =>
        clusters
            .OrderByDescending(cluster => cluster.Count)
            .ThenBy(LowerMedian)
            .First();

    private static List<long> SelectTiedCluster(List<List<long>> tied)
    {
        var inSession = tied
            .Where(cluster => LowerMedian(cluster) < TimeSpan.FromHours(2).Ticks)
            .ToList();
        if (inSession.Count > 0)
            tied = inSession;

        var longer = tied.OrderByDescending(LowerMedian).First();
        var split = tied
            .Where(cluster => CanWinTie(cluster, longer))
            .OrderBy(LowerMedian)
            .FirstOrDefault();
        return split ?? longer;
    }

    private static bool CanWinTie(List<long> cluster, List<long> longer)
    {
        long shorterTicks = LowerMedian(cluster);
        long longerTicks = LowerMedian(longer);
        if (shorterTicks >= longerTicks)
            return true;
        if (IsPartialMinuteGap(cluster, longer))
            return false;
        if (longerTicks < TimeSpan.FromMinutes(1).Ticks
            && shorterTicks <= TimeSpan.FromSeconds(1).Ticks)
            return false;
        return true;
    }

    private static bool IsPartialMinuteGap(List<long> shorter, List<long> longer) =>
        LowerMedian(shorter) < TimeSpan.FromMinutes(1).Ticks
        && LowerMedian(longer) >= TimeSpan.FromMinutes(1).Ticks;

    private static long LowerMedian(List<long> gaps)
    {
        var sorted = gaps.OrderBy(gap => gap).ToList();
        return sorted[(sorted.Count - 1) / 2];
    }
}
