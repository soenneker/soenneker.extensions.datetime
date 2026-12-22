using System;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Runtime.CompilerServices;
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WritePair(Span<char> destination, int value)
    {
        destination[0] = (char)('0' + value / 10);
        destination[1] = (char)('0' + value % 10);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static string FormatDate(System.DateTime date, char separator)
    {
        Span<char> buffer = stackalloc char[10];
        WriteDate(buffer, date, separator);
        return new string(buffer);
    }

    private static void WriteDate(Span<char> buffer, System.DateTime date, char separator)
    {
        (int year, int month, int day) = date;
        WritePair(buffer, month);
        buffer[2] = buffer[5] = separator;
        WritePair(buffer[3..], day);
        WritePair(buffer[6..], year / 100);
        WritePair(buffer[8..], year % 100);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static string FormatClock(System.DateTime date, string zone, bool includeDate, bool seconds)
    {
        DateTimeFormatInfo format = DateTimeFormatInfo.CurrentInfo;
        if (format.Calendar.GetType() != typeof(GregorianCalendar) ||
            (includeDate && format.DateSeparator.Length != 1) || (seconds && format.TimeSeparator.Length != 1))
        {
            if (seconds)
                return zone == "UTC" ? date.ToString("MM/dd/yyyy hh:mm:ss tt UTC") :
                    string.Create(CultureInfo.CurrentCulture, $"{date:MM/dd/yyyy hh:mm:ss tt} {zone}");
            return includeDate ? string.Create(CultureInfo.CurrentCulture, $"{date:MM/dd/yyyy h tt} {zone}") :
                string.Create(CultureInfo.CurrentCulture, $"{date:hh tt} {zone}");
        }

        Span<char> buffer = stackalloc char[20];
        int pos = 0;
        if (includeDate)
        {
            WriteDate(buffer, date, format.DateSeparator[0]);
            buffer[10] = ' ';
            pos = 11;
        }

        int hour = date.Hour % 12;
        if (hour == 0) hour = 12;
        if (seconds || !includeDate || hour >= 10)
            buffer[pos++] = (char)('0' + hour / 10);
        buffer[pos++] = (char)('0' + hour % 10);
        if (seconds)
        {
            buffer[pos] = buffer[pos + 3] = format.TimeSeparator[0];
            WritePair(buffer[(pos + 1)..], date.Minute);
            WritePair(buffer[(pos + 4)..], date.Second);
            pos += 6;
        }
        buffer[pos++] = ' ';
        string designator = date.Hour < 12 ? format.AMDesignator : format.PMDesignator;
        return string.Concat(buffer[..pos], designator, " ", zone);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static string FormatMonth(System.DateTime date, bool abbreviated)
    {
        (int year, int month, int day) = date;
        string name = abbreviated ? DateTimeFormatInfo.InvariantInfo.GetAbbreviatedMonthName(month) : DateTimeFormatInfo.InvariantInfo.GetMonthName(month);
        Span<char> buffer = stackalloc char[18];
        name.CopyTo(buffer);
        int pos = name.Length;
        buffer[pos++] = ' ';
        if (abbreviated || day >= 10)
            buffer[pos++] = (char)('0' + day / 10);
        buffer[pos++] = (char)('0' + day % 10);
        buffer[pos++] = ',';
        buffer[pos++] = ' ';
        WritePair(buffer[pos..], year / 100);
        WritePair(buffer[(pos + 2)..], year % 100);
        return new string(buffer[..(pos + 4)]);
    }

    /// <summary><code>hh tt {timezone}</code></summary>
    /// <returns><code>hh tt {timezone}</code>.</returns>
    [Pure]
    public static string ToHourFormat(this System.DateTime dateTime, TimeZoneInfo timeZoneInfo)
    {
        string abbreviation = timeZoneInfo.ToSimpleAbbreviation();
        return FormatClock(dateTime, abbreviation, includeDate: false, seconds: false);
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
        return DateTimeFormatInfo.CurrentInfo.Calendar.GetType() == typeof(GregorianCalendar)
            ? FormatDate(dateTime, '-')
            : dateTime.ToString("MM-dd-yyyy");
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
        System.DateTime converted = utcTime.ToTz(tzInfo);
        DateTimeFormatInfo format = DateTimeFormatInfo.CurrentInfo;
        return format.Calendar.GetType() == typeof(GregorianCalendar) && format.DateSeparator.Length == 1
            ? FormatDate(converted, format.DateSeparator[0])
            : converted.ToString("MM/dd/yyyy");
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
        return FormatClock(converted, abbreviation, includeDate: true, seconds: false);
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
        return FormatClock(tzTime, abbreviation, includeDate: true, seconds: true);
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
        return FormatClock(utc, "UTC", includeDate: true, seconds: true);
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
        return FormatMonth(dateTime, abbreviated: true);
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
        return FormatMonth(dateTime, abbreviated: false);
    }
}
