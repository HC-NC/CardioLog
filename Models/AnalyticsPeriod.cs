namespace CardioLog.Models;

/// <summary>
/// Preset reporting windows. <see cref="Custom"/> requires an explicit <see cref="DateRange"/>.
/// </summary>
public enum AnalyticsPeriod
{
    Days7,
    Days14,
    Days30,
    Days90,
    Custom
}

/// <summary>
/// Inclusive local-calendar date range.
/// </summary>
public sealed record DateRange(DateOnly Start, DateOnly End);
