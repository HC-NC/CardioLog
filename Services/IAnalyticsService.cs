using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Pure C# aggregation over locally stored readings. No browser APIs are used here.
/// </summary>
public interface IAnalyticsService
{
    PeriodAnalytics Calculate(
        IEnumerable<MeasurementEntry> entries,
        AppSettings settings,
        AnalyticsPeriod period,
        DateRange? customRange = null);
}
