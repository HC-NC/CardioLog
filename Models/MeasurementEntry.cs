using System.Text.Json.Serialization;

namespace CardioLog.Models;

/// <summary>
/// A single blood-pressure reading. Stored in IndexedDB and exported as part of the
/// versioned data document.
/// </summary>
public sealed record MeasurementEntry
{
    public Guid Id { get; init; }

    public DateTimeOffset Timestamp { get; init; }

    /// <summary>Systolic pressure in mmHg.</summary>
    public int Sys { get; init; }

    /// <summary>Diastolic pressure in mmHg.</summary>
    public int Dia { get; init; }

    /// <summary>Pulse in beats per minute.</summary>
    public int Pulse { get; init; }

    /// <summary>Free-form context such as Morning, Evening, Spike, Medication, or Other.</summary>
    public string ContextTag { get; init; } = "Other";

    public string? Note { get; init; }

    [JsonIgnore]
    public int PulsePressure => Sys - Dia;
}
