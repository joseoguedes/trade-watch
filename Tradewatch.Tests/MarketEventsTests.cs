using Tradewatch;

namespace Tradewatch.Tests;

// The phone schedules its notifications from MarketEvents, so these check it against the real data.
public class MarketEventsTests
{
    private static readonly List<Exchange> Exchanges = ExchangeData.GetExchanges();
    private static readonly Dictionary<string, Dictionary<string, string>> Holidays = new();
    private static readonly Dictionary<string, Dictionary<string, TimeSpan>> EarlyCloses = new();

    static MarketEventsTests() => ExchangeData.ReadEmbeddedHolidays(Holidays, EarlyCloses);

    private static List<MarketEvent> For(string nameContains, string fromUtc, int hours, int headsUp = 0)
    {
        var e = Exchanges.Single(x => x.Name.Contains(nameContains));
        var from = DateTime.SpecifyKind(DateTime.Parse(fromUtc), DateTimeKind.Utc);
        return MarketEvents.Upcoming(new[] { e }, x => ExchangeData.FindTimeZone(x.TimeZone),
            Holidays, EarlyCloses, from, TimeSpan.FromHours(hours), headsUp);
    }

    private static string Show(List<MarketEvent> events)
        => string.Join(", ", events.Select(x => $"{x.Kind} {x.Utc:HH:mm}"));

    [Fact]
    public void Nyse_normal_day_opens_and_closes_with_heads_up()
        // Wednesday 16 Dec 2026, New York is UTC-5.
        => Assert.Equal("OpeningSoon 14:15, Opened 14:30, Closed 21:00",
            Show(For("NYSE", "2026-12-16 00:00", 24, headsUp: 15)));

    [Fact]
    public void Nyse_early_close_day()
        // Christmas Eve closes at 13:00 local.
        => Assert.Equal("Opened 14:30, Closed 18:00", Show(For("NYSE", "2026-12-24 00:00", 24)));

    [Fact]
    public void Nyse_holiday_has_no_events()
        => Assert.Empty(For("NYSE", "2026-12-25 00:00", 24));

    [Fact]
    public void Shanghai_lunch_break_closes_and_reopens_without_a_second_heads_up()
        // China is UTC+8: open 01:30, lunch 03:30-05:00, close 07:00.
        => Assert.Equal("OpeningSoon 01:25, Opened 01:30, Closed 03:30, Opened 05:00, Closed 07:00",
            Show(For("Shanghai", "2026-12-16 00:00", 12, headsUp: 5)));

    [Fact]
    public void Weekend_has_no_events()
        // Saturday 19 Dec 2026, midnight to midnight in New York.
        => Assert.Empty(For("NYSE", "2026-12-19 05:00", 24));

    [Fact]
    public void Matches_the_live_clock_minute_by_minute()
    {
        // Every open/close MarketEvents predicts must be a real status change in MarketClock,
        // and MarketClock must not change between Open and not-Open anywhere else.
        var from = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc);
        foreach (var e in Exchanges.Where((_, i) => i % 7 == 0))
        {
            var tz = ExchangeData.FindTimeZone(e.TimeZone);
            Holidays.TryGetValue(e.Name, out var h);
            EarlyCloses.TryGetValue(e.Name, out var ec);
            var predicted = MarketEvents.Upcoming(new[] { e }, _ => tz, Holidays, EarlyCloses, from, TimeSpan.FromDays(3), 0)
                .Select(x => x.Utc).ToHashSet();

            bool prev = MarketClock.Evaluate(e, tz, from, h, ec).Status == MarketStatus.Open;
            for (var t = from.AddMinutes(1); t <= from.AddDays(3); t = t.AddMinutes(1))
            {
                bool now = MarketClock.Evaluate(e, tz, t, h, ec).Status == MarketStatus.Open;
                Assert.True((now != prev) == predicted.Contains(t), $"{e.Name} at {t:yyyy-MM-dd HH:mm} UTC");
                prev = now;
            }
        }
    }
}
