using System.Globalization;
using CardioLog.Models;

namespace CardioLog.Services;

/// <summary>
/// Self-contained localization for the Blazor WebAssembly PWA. All translations
/// are compiled into the application, so switching languages never requires a
/// network request or a satellite assembly.
/// </summary>
public interface ILocalizationService
{
    /// <summary>Effective interface language: <c>"en"</c> or <c>"ru"</c>.</summary>
    string Language { get; }

    /// <summary>Persisted preference: <c>"auto"</c>, <c>"en"</c>, or <c>"ru"</c>.</summary>
    string LanguagePreference { get; }

    /// <summary>Culture matching <see cref="Language"/>, used for dates and numbers.</summary>
    CultureInfo Culture { get; }

    /// <summary>Raised after the preference or effective language changes.</summary>
    event Action? OnLanguageChanged;

    string this[LocalizationKey key] { get; }

    /// <summary>Loads the saved preference and resolves automatic language detection.</summary>
    Task InitializeAsync();

    /// <summary>
    /// Persists a new preference and switches the active language immediately.
    /// Accepts <c>"auto"</c>, <c>"en"</c>, or <c>"ru"</c>.
    /// </summary>
    Task SetLanguagePreferenceAsync(string preference);

    string Get(LocalizationKey key);

    /// <summary>Formats a translated template using the active culture.</summary>
    string Format(LocalizationKey key, params object?[] args);

    /// <summary>
    /// Selects a plural form for <paramref name="count"/> and formats the
    /// selected template with <paramref name="args"/>.
    /// </summary>
    string FormatPlural(
        int count,
        LocalizationKey one,
        LocalizationKey few,
        LocalizationKey many,
        params object?[] args);

    /// <summary>Returns the plural form of a translated noun phrase.</summary>
    string Plural(
        int count,
        LocalizationKey one,
        LocalizationKey few,
        LocalizationKey many);

    /// <summary>Translates canonical stored context tags for display.</summary>
    string TranslateContextTag(string? canonicalTag);

    string FormatDate(DateOnly date);

    string FormatShortDate(DateOnly date);

    /// <summary>Local date and time with the year included.</summary>
    string FormatDateTime(DateTimeOffset timestamp);

    /// <summary>Local month/day and time, used for compact reading labels.</summary>
    string FormatShortDateTime(DateTimeOffset timestamp);

    /// <summary>Local date and time; omits the year for current-year timestamps.</summary>
    string FormatContextDateTime(DateTimeOffset timestamp);

    /// <summary>Formats a date range using locale-appropriate month ordering.</summary>
    string FormatDateRange(DateRange? range);
}
