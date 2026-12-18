namespace CardioLog.Models;

public sealed record MetricAverage(
    double Sys,
    double Dia,
    double Pulse,
    double PulsePressure);

/// <summary>
/// Counts filtered readings below the configured thresholds versus at or above
/// either threshold. Percentages are safe for an empty collection.
/// </summary>
public sealed record ThresholdDistribution(
    int BelowCount,
    int AtOrAboveCount)
{
    public int Total => BelowCount + AtOrAboveCount;

    public double BelowPercent => Total == 0 ? 0 : BelowCount * 100d / Total;

    public double AtOrAbovePercent => Total == 0 ? 0 : AtOrAboveCount * 100d / Total;
}

/// <summary>
/// Minimum or maximum value for each metric together with the timestamp at which it occurred.
/// </summary>
public sealed record MetricExtrema(
    int Sys,
    DateTimeOffset SysTimestamp,
    int Dia,
    DateTimeOffset DiaTimestamp,
    int Pulse,
    DateTimeOffset PulseTimestamp,
    int PulsePressure,
    DateTimeOffset PulsePressureTimestamp);

public sealed record ChartPoint(
    DateTimeOffset Timestamp,
    int Sys,
    int Dia,
    int Pulse,
    int PulsePressure);

/// <summary>
/// Aggregated analytics for a selected period. Morning/Evening averages and extrema are
/// null when the filtered collection contains no matching readings.
/// </summary>
public sealed record PeriodAnalytics(
    DateRange Range,
    MetricAverage Overall,
    MetricAverage? Morning,
    MetricAverage? Evening,
    MetricExtrema? Min,
    MetricExtrema? Max,
    ThresholdDistribution Distribution,
    int HighPressureDaysCount,
    IReadOnlyList<ChartPoint> Series);
