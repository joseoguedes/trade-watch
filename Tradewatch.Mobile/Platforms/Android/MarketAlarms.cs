using Android.App;
using Android.Content;
using AndroidX.Core.App;
using Tradewatch.Mobile.Services;

namespace Tradewatch.Mobile;

// Open/close notifications and heads-ups, the phone's version of the desktop's tray balloons.
// Instead of a timer running all day, one alarm is set for the next event (worked out ahead
// of time by Tradewatch.Core's MarketEvents); when it fires we post the notification and set
// the alarm for the event after that. No battery is used in between.
public static class MarketAlarms
{
    private const string Channel = "markets";
    private const int StatusId = 1, HeadsUpId = 2;
    internal const string ActionFire = "com.joseoguedes.tradewatch.MARKET_EVENT";

    private static readonly TimeSpan Horizon = TimeSpan.FromDays(8);
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(30);   // alarms may fire a little early
    private static readonly TimeSpan Stale = TimeSpan.FromMinutes(10);   // older than this: don't announce

    public static bool CanBeExact(Context c)
        => !OperatingSystem.IsAndroidVersionAtLeast(31) || Alarms(c).CanScheduleExactAlarms();

    // Call after anything that changes which notifications are due (settings, stars, boot, clock change).
    public static void Reschedule(Context c)
    {
        try
        {
            var settings = SettingsStore.Load(c);
            var alarms = Alarms(c);
            alarms.Cancel(FireIntent(c));
            if (settings.NotifyMode == "Off") return;

            var now = DateTime.UtcNow;
            var from = SettingsStore.LastNotified(c) is var last && last > now ? last : now;
            var next = Upcoming(settings, from, Horizon).FirstOrDefault();
            // Nothing within 8 days (a long holiday): look again in a week.
            var at = next == default ? now + TimeSpan.FromDays(7) : next.Utc;

            long ms = new DateTimeOffset(at).ToUnixTimeMilliseconds();
            if (CanBeExact(c)) alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, ms, FireIntent(c));
            else alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, ms, FireIntent(c));
        }
        catch (Exception ex) { Android.Util.Log.Error("Tradewatch", $"Could not schedule notifications: {ex}"); }
    }

    // The alarm went off: announce everything due now, then set the next alarm.
    internal static void Fire(Context c)
    {
        var settings = SettingsStore.Load(c);
        var now = DateTime.UtcNow;
        var last = SettingsStore.LastNotified(c);
        var from = last > now - Stale ? last : now - Stale;
        var until = now + Slack;

        if (settings.NotifyMode != "Off" && until > from)
        {
            var due = Upcoming(settings, from, until - from);
            var opened = due.Where(x => x.Kind == MarketEventKind.Opened).Select(x => x.Exchange).ToList();
            var closed = due.Where(x => x.Kind == MarketEventKind.Closed).Select(x => x.Exchange).ToList();
            var soon = due.Where(x => x.Kind == MarketEventKind.OpeningSoon).ToList();

            var parts = new List<string>();
            if (opened.Count > 0) parts.Add($"{string.Join(", ", opened)} now Open");
            if (closed.Count > 0) parts.Add($"{string.Join(", ", closed)} now Closed");
            if (parts.Count > 0) Post(c, StatusId, string.Join(" | ", parts));
            if (soon.Count > 0)
                Post(c, HeadsUpId, "Opening soon: " + string.Join(", ", soon.Select(x => $"{x.Exchange} in {x.Minutes} min")));
        }

        SettingsStore.SetLastNotified(c, until);
        Reschedule(c);
    }

    public static void EnsureChannel(Context c)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var channel = new NotificationChannel(Channel, "Market open and close", NotificationImportance.Default)
        {
            Description = "When your exchanges open or close, and heads-ups before they open",
        };
        ((NotificationManager)c.GetSystemService(Context.NotificationService)!).CreateNotificationChannel(channel);
    }

    private static List<MarketEvent> Upcoming(AppSettings s, DateTime fromUtc, TimeSpan horizon)
    {
        MarketData.EnsureLoaded();
        var watched = ExchangeData.GetExchanges().Where(e => s.ShouldNotify(e.Name));
        return MarketEvents.Upcoming(watched, MarketData.TimeZoneOf, MarketData.Holidays, MarketData.EarlyCloses,
            fromUtc, horizon, s.HeadsUpMinutes);
    }

    private static void Post(Context c, int id, string text)
    {
        EnsureChannel(c);
        var open = PendingIntent.GetActivity(c, 0,
            new Intent(c, typeof(MainActivity)).SetFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var b = new NotificationCompat.Builder(c, Channel);
        b.SetSmallIcon(Resource.Drawable.ic_stat_tradewatch);
        b.SetContentTitle("Tradewatch");
        b.SetContentText(text);
        b.SetStyle(new NotificationCompat.BigTextStyle().BigText(text));
        b.SetContentIntent(open);
        b.SetAutoCancel(true);
        var n = b.Build();
        if (n == null) return;
        try { NotificationManagerCompat.From(c)!.Notify(id, n); }   // never null for a real Context
        catch (Java.Lang.SecurityException) { /* notifications not allowed by the user */ }
    }

    private static AlarmManager Alarms(Context c) => (AlarmManager)c.GetSystemService(Context.AlarmService)!;

    private static PendingIntent FireIntent(Context c)
        => PendingIntent.GetBroadcast(c, 0,
            new Intent(c, typeof(MarketAlarmReceiver)).SetAction(ActionFire),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
}

// Gets the alarm, and re-arms it after a reboot, an app update or a clock/time zone change
// (Android forgets alarms on reboot).
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged,
                      Intent.ActionTimezoneChanged, AlarmManager.ActionScheduleExactAlarmPermissionStateChanged })]
public class MarketAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null) return;
        try
        {
            if (intent?.Action == MarketAlarms.ActionFire) MarketAlarms.Fire(context);
            else MarketAlarms.Reschedule(context);
        }
        catch (Exception ex) { Android.Util.Log.Error("Tradewatch", $"Alarm receiver failed: {ex}"); }
    }
}
