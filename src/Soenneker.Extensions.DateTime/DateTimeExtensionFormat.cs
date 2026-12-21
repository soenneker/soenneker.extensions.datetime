using System;
using System.Diagnostics.Contracts;
using System.Globalization;
using Soenneker.Extensions.TimeZoneInfos;

namespace Soenneker.Extensions.DateTime;

/// <summary>
/// Represents the date time extension format.
/// </summary>
public static class DateTimeExtensionFormat
{
    // Round-trip formatting is equivalent to the numeric patterns only for Gregorian dates and a literal colon.
    private static bool CanUseRoundTrip()
    {
        DateTimeFormatInfo format = DateTimeFormatInfo.CurrentInfo;
        return format.Calendar.GetType() == typeof(GregorianCalendar) && format.TimeSeparator == ":";
    }

    /// <summary><code>hh tt {timezone}</code></summary>
    /// <returns><code>hh tt {timezone}</code>.</returns>
    [Pure]
    public static string ToHourFormat(this System.DateTime dateTime, TimeZoneInfo timeZoneInfo)
    {
        string abbreviation = timeZoneInfo.ToSimpleAbbreviation();
        return string.Create(CultureInfo.CurrentCulture, $"{dateTime:hh tt} {abbreviation}");
    }

    /// <summary>
    /// Not typically for UI display, for admin/debug purposes
    /// </summary>
    /// <code>"yyyy-MM-ddTHH:mm:ss.fffffff"</code>
    /// <returns>Not typically for UI display, for admin/debug purposes.</returns>
    [Pure]
    public static string ToPreciseFormat(this System.DateTime dateTime)
    {
        if (CanUseRoundTrip())
            return System.DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified).ToString("O", CultureInfo.InvariantCulture);

        return dateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffffff");
    }

    /// <summary>"MM-dd-yyyy"</summary>
    /// <returns>"MM-dd-yyyy".</returns>
    [Pure]
    public static string ToMonthFirstDateFormat(this System.DateTime dateTime)
    {
        return dateTime.ToString("MM-dd-yyyy");
    }

    /// <summary>
    /// Not typically for UI display, for admin/debug purposes. Appends Zulu ("Z") to string. Does not do any conversion.
    /// </summary>
    /// <param name="utc">Needs to be in UTC already.</param>
    /// <code>"yyyy-MM-ddTHH:mm:ss.fffffffZ"</code>
    /// <returns>Not typically for UI display, for admin/debug purposes. Appends Zulu ("Z") to string. Does not do any conversion.</returns>
    [Pure]
    public static string ToPreciseUtcFormat(this System.DateTime utc)
    {
        if (CanUseRoundTrip())
            return System.DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);

        return utc.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ");
    }

    /// <summary>
    /// yyyy-MM-ddTHH:mm:ss.fffZ. ISO 8601. Can be used for Cosmos queries.
    /// </summary>
    /// <param name="utc">Needs to be UTC</param>
    /// <code>"yyyy-MM-ddTHH:mm:ss.fffZ"</code>
    /// <returns>Yyyy-MM-ddTHH:mm:ss.fffZ. ISO 8601. Can be used for Cosmos queries.</returns>
    [Pure]
    public static string ToIso8601(this System.DateTime utc)
    {
        if (!CanUseRoundTrip())
            return utc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

        Span<char> buffer = stackalloc char[28];
        if (!System.DateTime.SpecifyKind(utc, DateTimeKind.Utc).TryFormat(buffer, out _, "O", CultureInfo.InvariantCulture))
            throw new InvalidOperationException("Unexpected round-trip timestamp length.");

        buffer[23] = 'Z';
        return new string(buffer[..24]);
    }

    /// <summary>
    /// Formats a UTC date and time as the library's ISO 8601 web representation.
    /// </summary>
    /// <param name="utc">The UTC value to format.</param>
    /// <returns>The ISO 8601 text.</returns>
    [Pure]
    public static string ToWebString(this System.DateTime utc)
    {
        return utc.ToIso8601();
    }

    /// <summary>
    /// Converts UTC time into Eastern, and then appends a timezone display (i.e. 'ET') <para/>
    /// <code>MM/dd/yyyy hh:mm:ss tt ET</code>
    /// </summary>
    /// <param name="utcTime">Needs to be UTC</param>
    /// <param name="tzInfo"></param>
    /// <returns>Converts UTC time into Eastern, and then appends a timezone display (i.e. 'ET') <para/> <code>MM/dd/yyyy hh:mm:ss tt ET</code>.</returns>
    [Pure]
    public static string ToTzDateTimeFormat(this System.DateTime utcTime, TimeZoneInfo tzInfo)
    {
        return utcTime.ToTz(tzInfo).ToDateTimeFormatAsTz(tzInfo);
    }

    /// <summary>
    /// Converts UTC time into Tz first<para/>
    /// <code>MM/dd/yyyy</code>
    /// </summary>
    /// <param name="utcTime">Needs to be UTC</param>
    /// <param name="tzInfo"></param>
    /// <returns>Converts UTC time into Tz first<para/> <code>MM/dd/yyyy</code>.</returns>
    [Pure]
    public static string ToTzDateFormat(this System.DateTime utcTime, TimeZoneInfo tzInfo)
    {
        return utcTime.ToTz(tzInfo).ToString("MM/dd/yyyy");
    }

    /// <summary>
    /// Essentially <see cref="ToTzDateTimeFormat"/> but doesn't include minutes or seconds <para/>
    /// <code>MM/dd/yyyy h tt ET</code>
    /// </summary>
    /// <param name="utcTime">Needs to be UTC</param>
    /// <param name="tzInfo"></param>
    /// <returns>Essentially <see cref="ToTzDateTimeFormat"/> but doesn't include minutes or seconds <para/> <code>MM/dd/yyyy h tt ET</code>.</returns>
    [Pure]
    public static string ToTzDateHourFormat(this System.DateTime utcTime, TimeZoneInfo tzInfo)
    {
        System.DateTime converted = utcTime.ToTz(tzInfo);
        string abbreviation = tzInfo.ToSimpleAbbreviation();
        return string.Create(CultureInfo.CurrentCulture, $"{converted:MM/dd/yyyy h tt} {abbreviation}");
    }

    /// <summary>
    /// Does NOT convert to Tz. Formats and appends a timezone display (i.e. 'ET') <para/>
    /// <code>MM/dd/yyyy hh:mm:ss tt ET</code>
    /// </summary>
    /// <returns>Does NOT convert to Tz. Formats and appends a timezone display (i.e. 'ET') <para/> <code>MM/dd/yyyy hh:mm:ss tt ET</code>.</returns>
    [Pure]
    public static string ToDateTimeFormatAsTz(this System.DateTime tzTime, TimeZoneInfo tzInfo)
    {
        string abbreviation = tzInfo.ToSimpleAbbreviation();
        return string.Create(CultureInfo.CurrentCulture, $"{tzTime:MM/dd/yyyy hh:mm:ss tt} {abbreviation}");
    }

    /// <summary>
    /// Does NOT convert.<para/>
    /// <code>MM/dd/yyyy hh:mm:ss tt UTC</code>
    /// </summary>
    /// <param name="utc">Needs to be UTC</param>
    /// <returns>Does NOT convert.<para/> <code>MM/dd/yyyy hh:mm:ss tt UTC</code>.</returns>
    [Pure]
    public static string ToUtcDateTimeFormat(this System.DateTime utc)
    {
        return utc.ToString("MM/dd/yyyy hh:mm:ss tt UTC");
    }

    /// <summary>
    /// Converts to tzTime and then formats <para/>
    /// <code>yyyy-MM-dd--HH-mm-ss</code>
    /// </summary>
    /// <returns>Converts to tzTime and then formats <para/> <code>yyyy-MM-dd--HH-mm-ss</code>.</returns>
    [Pure]
    public static string ToTzFileName(this System.DateTime utcTime, TimeZoneInfo tzInfo)
    {
        return utcTime.ToTz(tzInfo).ToFileName();
    }

    /// <summary>
    /// Simply formats <para/>
    /// <code>yyyy-MM-dd--HH-mm-ss</code>
    /// </summary>
    /// <returns>Simply formats <para/> <code>yyyy-MM-dd--HH-mm-ss</code>.</returns>
    [Pure]
    public static string ToFileName(this System.DateTime dateTime)
    {
        if (DateTimeFormatInfo.CurrentInfo.Calendar.GetType() != typeof(GregorianCalendar))
            return dateTime.ToString("yyyy-MM-dd--HH-mm-ss");

        Span<char> buffer = stackalloc char[28];
        if (!System.DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified).TryFormat(buffer[1..], out _, "O", CultureInfo.InvariantCulture))
            throw new InvalidOperationException("Unexpected round-trip timestamp length.");

        buffer.Slice(1, 10).CopyTo(buffer);
        buffer[10] = buffer[11] = buffer[14] = buffer[17] = '-';
        return new string(buffer[..20]);
    }

    /// <summary>
    /// Formats the DateTime object to a string in the format "MMM dd, yyyy".
    /// </summary>
    /// <param name="dateTime">The DateTime object to format.</param>
    /// <returns>A string representing the formatted DateTime in the "MMM dd, yyyy" format.</returns>
    /// <example>
    /// <code>
    /// DateTime date = new DateTime(2017, 1, 5);
    /// string formattedDate = date.ToDisplayFormat();
    /// // formattedDate will be "Jan 05, 2017"
    /// </code>
    /// </example>
    [Pure]
    public static string ToShortMonthDayYearString(this System.DateTime dateTime)
    {
        return dateTime.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Formats the DateTime object to a string in the format "MMMM d, yyyy".
    /// </summary>
    /// <param name="dateTime">The DateTime object to format.</param>
    /// <returns>A string representing the formatted DateTime in the "MMMM d, yyyy" format.</returns>
    /// <example>
    /// <code>
    /// DateTime date = new DateTime(2017, 1, 5);
    /// string formattedDate = date.ToLongMonthDayYearString();
    /// // formattedDate will be "January 5, 2017"
    /// </code>
    /// </example>
    [Pure]
    public static string ToLongMonthDayYearString(this System.DateTime dateTime)
    {
        return dateTime.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
    }
}
