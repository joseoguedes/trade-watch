using System;
using System.Collections.Generic;

namespace Tradewatch
{
    // An exchange's sessions mapped onto the viewer's local day, for the timeline bar.
    // Shared by the Windows and Android apps.
    public static class MarketTimeline
    {
        // Segments as fractions (0..1) of [dayStartUtc, dayEndUtc), and the regular sessions
        // as "HH:mm–HH:mm" in the viewer's local time.
        public static (List<TimelineSegment> Segments, List<string> Sessions) Build(Exchange e, TimeZoneInfo tz,
            DateTime dayStartUtc, DateTime dayEndUtc,
            IReadOnlyDictionary<string, string>? holidays, IReadOnlyDictionary<string, TimeSpan>? earlyCloses)
        {
            var segments = new List<TimelineSegment>();
            var sessions = new List<string>();
            double total = (dayEndUtc - dayStartUtc).TotalMinutes;

            // The viewer's day can overlap up to three exchange-local dates.
            var last = TimeZoneInfo.ConvertTimeFromUtc(dayEndUtc, tz).Date;
            for (var d = TimeZoneInfo.ConvertTimeFromUtc(dayStartUtc, tz).Date.AddDays(-1); d <= last; d = d.AddDays(1))
            {
                if (e.WeekendDays.Contains(d.DayOfWeek)) continue;
                if (holidays != null && holidays.ContainsKey(MarketClock.DateKey(d))) continue;

                var earlyClose = MarketClock.EarlyCloseOn(e, d, earlyCloses, out var normalClose);
                var close = earlyClose ?? normalClose;
                var lunchEnd = MarketClock.LunchEndOn(e, d.DayOfWeek);

                void Add(TimeSpan from, TimeSpan to, bool extended)
                {
                    if (to <= from) return;
                    var a = MarketClock.ToUtc(d + from, tz);
                    var b = MarketClock.ToUtc(d + to, tz);
                    double s = Math.Max(0, (a - dayStartUtc).TotalMinutes / total);
                    double en = Math.Min(1, (b - dayStartUtc).TotalMinutes / total);
                    if (en <= s) return;
                    segments.Add(new TimelineSegment(s, en, extended));
                    if (!extended)
                        sessions.Add($"{a.ToLocalTime():HH:mm}–{b.ToLocalTime():HH:mm}");
                }

                if (e.PreMarketOpen.HasValue && e.PreMarketClose.HasValue)
                    Add(e.PreMarketOpen.Value, e.PreMarketClose.Value, true);
                if (e.LunchStart.HasValue && lunchEnd.HasValue && e.LunchStart.Value < close)
                {
                    Add(e.Open, e.LunchStart.Value, false);
                    Add(lunchEnd.Value, close, false);
                }
                else
                    Add(e.Open, close, false);
                if (e.AfterHoursOpen.HasValue && e.AfterHoursClose.HasValue)
                    Add(earlyClose ?? e.AfterHoursOpen.Value, e.AfterHoursClose.Value, true);
            }

            return (segments, sessions);
        }

        public static string Tooltip(List<string> sessions) => sessions.Count > 0
            ? "Trading today (your time): " + string.Join(", ", sessions)
            : "No trading during your day";
    }
}
