using System;
using System.Collections.Generic;
using System.Linq;

namespace Tradewatch
{
    public enum MarketEventKind { Opened, Closed, OpeningSoon }

    // A moment when an exchange opens or closes (lunch breaks included, like the desktop
    // notifications), or a heads-up a few minutes before a regular open.
    public readonly record struct MarketEvent(DateTime Utc, string Exchange, MarketEventKind Kind, int Minutes = 0);

    // Works out upcoming events ahead of time, so a phone can schedule one alarm for the next
    // one instead of running a timer. Uses MarketClock, so it agrees with the live list.
    public static class MarketEvents
    {
        // Events with fromUtc < Utc <= fromUtc + horizon, sorted by time.
        public static List<MarketEvent> Upcoming(IEnumerable<Exchange> exchanges, Func<Exchange, TimeZoneInfo?> tzOf,
            IReadOnlyDictionary<string, Dictionary<string, string>> holidays,
            IReadOnlyDictionary<string, Dictionary<string, TimeSpan>> earlyCloses,
            DateTime fromUtc, TimeSpan horizon, int headsUpMinutes)
        {
            var toUtc = fromUtc + horizon;
            var found = new HashSet<MarketEvent>();

            foreach (var e in exchanges)
            {
                var tz = tzOf(e);
                if (tz == null) continue;
                holidays.TryGetValue(e.Name, out var h);
                earlyCloses.TryGetValue(e.Name, out var ec);
                MarketSnapshot At(DateTime utc) => MarketClock.Evaluate(e, tz, utc, h, ec);

                var first = TimeZoneInfo.ConvertTimeFromUtc(fromUtc, tz).Date.AddDays(-1);
                var last = TimeZoneInfo.ConvertTimeFromUtc(toUtc, tz).Date;
                for (var d = first; d <= last; d = d.AddDays(1))
                {
                    // Every moment the regular session can start or stop on that local date.
                    MarketClock.EarlyCloseOn(e, d, ec, out var normalClose);
                    var candidates = new List<TimeSpan> { e.Open, normalClose };
                    if (ec != null && ec.TryGetValue(MarketClock.DateKey(d), out var early)) candidates.Add(early);
                    if (e.LunchStart.HasValue) candidates.Add(e.LunchStart.Value);
                    if (MarketClock.LunchEndOn(e, d.DayOfWeek) is TimeSpan lunchEnd) candidates.Add(lunchEnd);

                    foreach (var c in candidates.Distinct())
                    {
                        var t = MarketClock.ToUtc(d + c, tz);
                        var lead = headsUpMinutes > 0 ? TimeSpan.FromMinutes(headsUpMinutes) : TimeSpan.Zero;
                        if (t <= fromUtc || t - lead > toUtc) continue;

                        var before = At(t.AddSeconds(-1));
                        bool wasOpen = before.Status == MarketStatus.Open;
                        bool isOpen = At(t).Status == MarketStatus.Open;
                        if (wasOpen == isOpen) continue;

                        if (t <= toUtc)
                            found.Add(new MarketEvent(t, e.Name, isOpen ? MarketEventKind.Opened : MarketEventKind.Closed));
                        // Heads-up only before a regular open, not when reopening after lunch.
                        if (isOpen && headsUpMinutes > 0 && !before.InLunch)
                        {
                            var soon = t - lead;
                            if (soon > fromUtc && soon <= toUtc)
                                found.Add(new MarketEvent(soon, e.Name, MarketEventKind.OpeningSoon, headsUpMinutes));
                        }
                    }
                }
            }

            return found.OrderBy(x => x.Utc).ThenBy(x => x.Exchange).ToList();
        }
    }
}
