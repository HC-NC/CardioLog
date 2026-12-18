using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Pure C# aggregation over local readings. Calendar-day filtering and high-pressure
/// day counting always use the local date of each timestamp, never UTC dates.
/// </summary>
public sealed class AnalyticsService : IAnalyticsService
{
    public PeriodAnalytics Calculate(
        IEnumerable<MeasurementEntry> entries,
        AppSettings settings,
        AnalyticsPeriod period,
        DateRange? customRange = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(settings);

        var range = ResolveRange(period, customRange);
        var filtered = entries
            .Where(entry => IsWithinRange(LocalDate(entry), range))
            .OrderBy(entry => entry.Timestamp)
            .ToArray();

        var overall = CalculateAverage(filtered);

        var morningEntries = filtered
            .Where(entry => IsTag(entry, "Morning"))
            .ToArray();
        var eveningEntries = filtered
            .Where(entry => IsTag(entry, "Evening"))
            .ToArray();

        MetricAverage? morning = morningEntries.Length > 0 ? CalculateAverage(morningEntries) : null;
        MetricAverage? evening = eveningEntries.Length > 0 ? CalculateAverage(eveningEntries) : null;

        MetricExtrema? min = filtered.Length > 0 ? BuildExtrema(filtered, findMaximum: false) : null;
        MetricExtrema? max = filtered.Length > 0 ? BuildExtrema(filtered, findMaximum: true) : null;

        var atOrAboveCount = filtered.Count(entry => IsHigh(entry, settings));
        var distribution = new ThresholdDistribution(
            filtered.Length - atOrAboveCount,
            atOrAboveCount);

        var highPressureDaysCount = filtered
            .Where(entry => IsHigh(entry, settings))
            .Select(LocalDate)
            .Distinct()
            .Count();

        var series = filtered
            .Select(entry => new ChartPoint(
                entry.Timestamp,
                entry.Sys,
                entry.Dia,
                entry.Pulse,
                entry.PulsePressure))
            .ToArray();

        return new PeriodAnalytics(
            range,
            overall,
            morning,
            evening,
            min,
            max,
            distribution,
            highPressureDaysCount,
            series);
    }

    private static DateRange ResolveRange(AnalyticsPeriod period, DateRange? customRange)
    {
        if (period == AnalyticsPeriod.Custom)
        {
            if (customRange is null)
            {
                throw new ArgumentException("A custom date range is required for the Custom period.", nameof(customRange));
            }

            if (customRange.Start > customRange.End)
            {
                throw new ArgumentException("The custom start date must not be after the end date.", nameof(customRange));
            }

            return customRange;
        }

        var days = period switch
        {
            AnalyticsPeriod.Days7 => 7,
            AnalyticsPeriod.Days14 => 14,
            AnalyticsPeriod.Days30 => 30,
            AnalyticsPeriod.Days90 => 90,
            _ => throw new ArgumentOutOfRangeException(nameof(period), period, "Unsupported analytics period.")
        };

        var today = DateOnly.FromDateTime(DateTime.Now);
        return new DateRange(today.AddDays(-(days - 1)), today);
    }

    private static DateOnly LocalDate(MeasurementEntry entry) =>
        DateOnly.FromDateTime(entry.Timestamp.ToLocalTime().DateTime);

    private static bool IsWithinRange(DateOnly date, DateRange range) =>
        date >= range.Start && date <= range.End;

    private static bool IsTag(MeasurementEntry entry, string tag) =>
        string.Equals(entry.ContextTag?.Trim(), tag, StringComparison.OrdinalIgnoreCase);

    private static bool IsHigh(MeasurementEntry entry, AppSettings settings) =>
        entry.Sys >= settings.HighSysThreshold || entry.Dia >= settings.HighDiaThreshold;

    private static MetricAverage CalculateAverage(IReadOnlyList<MeasurementEntry> entries)
    {
        if (entries.Count == 0)
        {
            return new MetricAverage(0, 0, 0, 0);
        }

        return new MetricAverage(
            entries.Average(entry => (double)entry.Sys),
            entries.Average(entry => (double)entry.Dia),
            entries.Average(entry => (double)entry.Pulse),
            entries.Average(entry => (double)entry.PulsePressure));
    }

    private static MetricExtrema BuildExtrema(IReadOnlyList<MeasurementEntry> entries, bool findMaximum)
    {
        var sys = PickExtreme(entries, entry => entry.Sys, findMaximum);
        var dia = PickExtreme(entries, entry => entry.Dia, findMaximum);
        var pulse = PickExtreme(entries, entry => entry.Pulse, findMaximum);
        var pulsePressure = PickExtreme(entries, entry => entry.PulsePressure, findMaximum);

        return new MetricExtrema(
            sys.Sys,
            sys.Timestamp,
            dia.Dia,
            dia.Timestamp,
            pulse.Pulse,
            pulse.Timestamp,
            pulsePressure.PulsePressure,
            pulsePressure.Timestamp);
    }

    private static MeasurementEntry PickExtreme(
        IReadOnlyList<MeasurementEntry> entries,
        Func<MeasurementEntry, int> selector,
        bool findMaximum)
    {
        // Ties resolve to the earliest reading so results stay deterministic.
        return findMaximum
            ? entries.OrderByDescending(selector).ThenBy(entry => entry.Timestamp).First()
            : entries.OrderBy(selector).ThenBy(entry => entry.Timestamp).First();
    }
}
