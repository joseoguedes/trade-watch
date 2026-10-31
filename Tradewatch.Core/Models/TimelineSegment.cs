namespace Tradewatch
{
    // A piece of an exchange's trading day, as fractions (0..1) of the viewer's local day.
    // Extended = pre-market / after-hours.
    public readonly record struct TimelineSegment(double Start, double End, bool Extended);
}
