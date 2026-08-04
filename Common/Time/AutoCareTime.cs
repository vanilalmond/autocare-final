using System.Globalization;

namespace AutoCare.Common.Time;

/// <summary>
/// Centralizes the AutoCare service timezone. Appointment inputs use Malaysia
/// local time while timestamps remain stored as UTC instants in PostgreSQL.
/// </summary>
// Type overview:
// Central time-zone conversion helper that keeps persisted UTC values and AutoCare local display/input values consistent.
public static class AutoCareTime
{
    // Canonical IANA time-zone identifier used for AutoCare business dates and user-facing timestamps.
    public const string DisplayTimeZoneId = "Asia/Kuala_Lumpur";

    private static readonly TimeZoneInfo ServiceTimeZone =
        ResolveServiceTimeZone();

    public static DateTimeOffset Now => ToAutoCareTime(DateTimeOffset.UtcNow);

    // Purpose:
    // Converts an absolute timestamp to the configured AutoCare service time zone while preserving the represented instant.
    //
    // Process:
    // Uses TimeZoneInfo conversion against the resolved service zone.
    //
    // Returns:
    // Returns a DateTimeOffset with the service-zone offset.
    public static DateTimeOffset ToAutoCareTime(
        this DateTimeOffset value
    )
    {
        return TimeZoneInfo.ConvertTime(value, ServiceTimeZone);
    }

    // Purpose:
    // Converts an absolute timestamp into an unspecified DateTime suitable for local date/time form fields.
    //
    // Process:
    // First converts to AutoCare time and removes the offset semantics deliberately.
    //
    // Returns:
    // Returns a local wall-clock DateTime.
    public static DateTime ToAutoCareLocalDateTime(
        this DateTimeOffset value
    )
    {
        return ToAutoCareTime(value).DateTime;
    }

    // Purpose:
    // Interprets a local wall-clock DateTime as AutoCare service time and converts it to an absolute timestamp.
    //
    // Process:
    // Marks the input as unspecified, handles invalid daylight-saving times, resolves ambiguous offsets consistently, and constructs the DateTimeOffset.
    //
    // Returns:
    // Returns the absolute service timestamp represented by the local input.
    public static DateTimeOffset FromAutoCareLocalDateTime(
        DateTime localDateTime
    )
    {
        var unspecifiedLocalTime = DateTime.SpecifyKind(
            localDateTime,
            DateTimeKind.Unspecified
        );

        var offset = ServiceTimeZone.GetUtcOffset(unspecifiedLocalTime);

        return new DateTimeOffset(unspecifiedLocalTime, offset);
    }

    /// <summary>
    /// Converts a calendar date selected in the AutoCare service timezone to
    /// the UTC instant at the beginning of that local date. This is intended
    /// for date-only values such as maintenance reminder due dates.
    /// </summary>
    // Purpose:
    // Creates the start-of-day timestamp for a DateOnly value in the AutoCare service time zone.
    //
    // Process:
    // Combines the date with midnight and delegates offset resolution to FromAutoCareLocalDateTime.
    //
    // Returns:
    // Returns an absolute timestamp for local midnight.
    public static DateTimeOffset FromAutoCareDate(DateOnly localDate)
    {
        return FromAutoCareLocalDateTime(
            localDate.ToDateTime(TimeOnly.MinValue)
        ).ToUniversalTime();
    }

    /// <summary>
    /// Normalizes an incoming timestamp to an AutoCare calendar date. The
    /// input time component is intentionally discarded because reminder due
    /// dates are date-only commitments, not appointment times.
    /// </summary>
    // Purpose:
    // Normalizes any timestamp to midnight of its calendar date in AutoCare local time.
    //
    // Process:
    // Converts to the service zone, extracts the local date, and rebuilds the local start of day.
    //
    // Returns:
    // Returns the normalized local-date timestamp.
    public static DateTimeOffset NormalizeAutoCareDate(
        DateTimeOffset value
    )
    {
        var localValue = value.ToAutoCareTime();

        return FromAutoCareDate(
            DateOnly.FromDateTime(localValue.DateTime)
        );
    }

    // Purpose:
    // Calculates the current calendar-day boundary in the AutoCare service time zone.
    //
    // Process:
    // Uses the current absolute time, converts it to the service zone, and rebuilds local midnight.
    //
    // Returns:
    // Returns today's local start-of-day timestamp.
    public static DateTimeOffset StartOfCurrentAutoCareDay()
    {
        var localNow = Now;

        return FromAutoCareLocalDateTime(
            new DateTime(
                localNow.Year,
                localNow.Month,
                localNow.Day,
                0,
                0,
                0,
                DateTimeKind.Unspecified
            )
        );
    }

    // Purpose:
    // Formats an absolute timestamp using AutoCare local time for user-facing display.
    //
    // Process:
    // Converts the value to the service zone before applying the supplied format string.
    //
    // Returns:
    // Returns the formatted local-time text.
    public static string ToAutoCareDisplayString(
        this DateTimeOffset value,
        string format
    )
    {
        return value.ToAutoCareTime().ToString(
            format,
            CultureInfo.InvariantCulture
        );
    }

    // Purpose:
    // Resolves the preferred service time-zone identifier with platform-compatible fallbacks.
    //
    // Process:
    // Attempts the configured IANA/Windows identifiers in order and falls back safely when a platform does not recognize one.
    //
    // Returns:
    // Returns the TimeZoneInfo used by all AutoCare time conversions.
    private static TimeZoneInfo ResolveServiceTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                DisplayTimeZoneId
            );
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "Singapore Standard Time"
            );
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "Singapore Standard Time"
            );
        }
    }
}
