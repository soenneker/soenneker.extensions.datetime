using Soenneker.Enums.UnitOfTime;
using Soenneker.Extensions.CultureInfos;
using System;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Soenneker.Extensions.DateTime;

/// <summary>
/// A collection of helpful DateTime extension methods
/// </summary>
public static class DateTimeExtension
{
    private const double _nanosecondsPerTick = 100.0;
    private const double _ticksPerMicrosecond = 10.0;

    /// <summary>
    /// Converts a UTC <see cref="DateTime"/> to the specified time zone and then adjusts the result to UTC.
    /// </summary>
    /// <param name="utcTime">The UTC date and time to convert. Ensure this is correctly specified as UTC to avoid unintended results.</param>
    /// <param name="tzInfo">The target <see cref="TimeZoneInfo"/> representing the time zone to convert <paramref name="utcTime"/> into.</param>
    /// <returns>A <see cref="System.DateTime"/> instance representing the converted time, with the <see cref="System.DateTime.Kind"/> property set to <see cref="DateTimeKind.Utc"/>. 
    /// The time represented is the equivalent time in the specified time zone, but marked as UTC.</returns>
    /// <remarks>
    /// This method is intended for scenarios where a UTC time needs to be converted to a specific time zone and then treated as if the converted time is in UTC.
    /// This could be useful for displaying times in a uniform format while accounting for different time zones.
    /// Note that the returned <see cref="DateTime"/> does not represent the original UTC time but its equivalent in the specified time zone, marked as UTC.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="tzInfo"/> is null.</exception>
    [Pure]
    public static System.DateTime ToTz(this System.DateTime utcTime, TimeZoneInfo tzInfo)
    {
        System.DateTime converted = TimeZoneInfo.ConvertTimeFromUtc(utcTime, tzInfo);

        return converted.ToUtcKind();
    }

    /// <summary>
    /// Converts a <see cref="System.DateTime"/> value to Coordinated Universal Time (UTC) from a specified time zone, treating the original DateTime's kind as Unspecified.
    /// </summary>
    /// <param name="tzTime">The <see cref="System.DateTime"/> to convert to UTC. If <see cref="DateTimeKind"/> is not Unspecified, it will be forcibly changed to Unspecified before conversion, ignoring the original time zone indication.</param>
    /// <param name="tzInfo">The <see cref="System.TimeZoneInfo"/> representing the time zone of <paramref name="tzTime"/>. This is used to correctly calculate the UTC time, assuming <paramref name="tzTime"/> is in this specified time zone.</param>
    /// <returns>A <see cref="System.DateTime"/> value that represents the same point in time as <paramref name="tzTime"/>, expressed in UTC. The <see cref="DateTimeKind"/> of the returned DateTime is always Utc.</returns>
    /// <remarks>
    /// This method is useful when you have a DateTime value with a specific time zone and need to convert it to UTC, but the source DateTime's kind property is not Unspecified. The method first forces the kind to Unspecified to avoid double conversions by the .NET runtime, ensuring the conversion uses the specified <paramref name="tzInfo"/> accurately.
    /// Note: If the original <paramref name="tzTime"/> kind is Unspecified, it's directly used for conversion. It's recommended to explicitly manage DateTime kinds to prevent unintended behavior.
    /// <example>
    /// <code>
    /// var localTime = new DateTime(2023, 1, 1, 12, 0, 0, DateTimeKind.Local);
    /// var timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    /// var utcTime = localTime.ToUtc(timeZoneInfo);
    /// Console.WriteLine(utcTime.Kind); // Outputs "Utc"
    /// Console.WriteLine(utcTime); // Outputs the UTC equivalent of the Eastern Standard Time provided date and time
    /// </code>
    /// </example>
    /// </remarks>
    [Pure]
    public static System.DateTime ToUtc(this System.DateTime tzTime, TimeZoneInfo tzInfo)
    {
        tzTime = tzTime.ToUnspecifiedKind();

        return TimeZoneInfo.ConvertTimeToUtc(tzTime, tzInfo);
    }

    /// <summary>
    /// Calculates the signed difference from the specified date to a reference UTC time in the requested unit.
    /// </summary>
    /// <param name="fromDateTime">The specified date and time.</param>
    /// <param name="unitOfTime">The unit used for the result.</param>
    /// <param name="utcNow">The current date and time in UTC. If not provided, the current UTC date and time will be used.</param>
    /// <returns>A positive value for a past date and a negative value for a future date.</returns>
    /// <exception cref="NotSupportedException">The requested unit is not supported.</exception>
    [Pure]
    public static double ToAge(this System.DateTime fromDateTime, UnitOfTime unitOfTime, System.DateTime? utcNow = null)
    {
        utcNow ??= System.DateTime.UtcNow;
        TimeSpan timeSpan = (utcNow - fromDateTime).Value;
        int calendarDirection = timeSpan < TimeSpan.Zero ? -1 : 1;

        return unitOfTime.Value switch
        {
            UnitOfTime.TickValue => timeSpan.Ticks,
            UnitOfTime.NanosecondValue => timeSpan.Ticks * _nanosecondsPerTick,
            UnitOfTime.MicrosecondValue => timeSpan.Ticks / _ticksPerMicrosecond,
            UnitOfTime.MillisecondValue => timeSpan.TotalMilliseconds,
            UnitOfTime.SecondValue => timeSpan.TotalSeconds,
            UnitOfTime.MinuteValue => timeSpan.TotalMinutes,
            UnitOfTime.HourValue => timeSpan.TotalHours,
            UnitOfTime.DayValue => timeSpan.TotalDays,
            UnitOfTime.WeekValue => timeSpan.TotalDays / 7D,

            // calendar-exact (whole + fractional based on actual next interval length)
            UnitOfTime.MonthValue => calendarDirection * MonthsBetween(fromDateTime, utcNow.Value),
            UnitOfTime.QuarterValue => calendarDirection * QuartersBetween(fromDateTime, utcNow.Value),
            UnitOfTime.YearValue => calendarDirection * YearsBetween(fromDateTime, utcNow.Value),

            _ => throw new NotSupportedException("UnitOfTime is not supported for this method")
        };
    }

    /// <summary>
    /// Calculates the absolute number of quarters between two instants, including the fractional part of the final three-month interval.
    /// </summary>
    /// <param name="from">One endpoint of the interval.</param>
    /// <param name="to">The other endpoint of the interval.</param>
    /// <returns>The non-negative quarter count, including a fractional remainder.</returns>
    [Pure]
    public static double QuartersBetween(System.DateTime from, System.DateTime to)
    {
        if (to < from)
            (from, to) = (to, from);

        return FractionalPeriods(from, to, 3);
    }

    /// <summary>
    /// Calculates the absolute number of years between two instants, including the fractional part of the final calendar year.
    /// </summary>
    /// <param name="from">One endpoint of the interval.</param>
    /// <param name="to">The other endpoint of the interval.</param>
    /// <returns>The non-negative year count, including a fractional remainder.</returns>
    [Pure]
    public static double YearsBetween(System.DateTime from, System.DateTime to)
    {
        if (to < from)
            (from, to) = (to, from);

        return FractionalPeriods(from, to, 12);
    }

    /// <summary>
    /// Calculates the absolute number of months between two instants, including the fractional part of the final calendar month.
    /// </summary>
    /// <param name="from">One endpoint of the interval.</param>
    /// <param name="to">The other endpoint of the interval.</param>
    /// <returns>The non-negative month count, including a fractional remainder.</returns>
    [Pure]
    public static double MonthsBetween(System.DateTime from, System.DateTime to)
    {
        if (to < from)
            (from, to) = (to, from);

        return FractionalPeriods(from, to, 1);
    }

    /// <summary>
    /// Counts complete calendar-month intervals between two instants, regardless of argument order.
    /// </summary>
    /// <param name="from">One endpoint of the interval.</param>
    /// <param name="to">The other endpoint of the interval.</param>
    /// <returns>The number of complete calendar months.</returns>
    [Pure]
    public static int WholeMonthsBetween(System.DateTime from, System.DateTime to)
    {
        if (to < from)
            (from, to) = (to, from);

        int periods = PeriodDelta(from, to, 1);
        return from.AddMonths(periods * 1) > to ? periods - 1 : periods;
    }

    /// <summary>
    /// Counts complete calendar-year intervals between two instants, regardless of argument order.
    /// </summary>
    /// <param name="from">One endpoint of the interval.</param>
    /// <param name="to">The other endpoint of the interval.</param>
    /// <returns>The number of complete calendar years.</returns>
    [Pure]
    public static int WholeYearsBetween(System.DateTime from, System.DateTime to)
    {
        if (to < from)
            (from, to) = (to, from);

        int years = to.Year - from.Year;
        System.DateTime candidate = from.AddYears(years);
        if (candidate > to)
            years--;

        return years;
    }

    /// <summary>
    /// Counts complete three-month intervals between two instants, regardless of argument order.
    /// </summary>
    /// <param name="from">One endpoint of the interval.</param>
    /// <param name="to">The other endpoint of the interval.</param>
    /// <returns>The number of complete three-month intervals.</returns>
    [Pure]
    public static int WholeQuartersBetween(System.DateTime from, System.DateTime to)
    {
        if (to < from)
            (from, to) = (to, from);

        int periods = PeriodDelta(from, to, 3);
        return from.AddMonths(periods * 3) > to ? periods - 1 : periods;
    }

    /// <summary>
    /// Returns the next business date, strictly after the supplied value, skipping weekend days defined by the supplied culture.
    /// </summary>
    /// <param name="dateTime">The starting date and time.</param>
    /// <param name="culture">
    /// The culture used to determine weekend days. If <see langword="null"/>, <see cref="CultureInfo.CurrentCulture"/> is used.
    /// </param>
    /// <returns>The next business date, with the original time and <see cref="DateTimeKind"/> preserved.</returns>
    [Pure]
    public static System.DateTime ToNextBusinessDate(this System.DateTime dateTime, CultureInfo? culture = null)
    {
        CultureInfo resolvedCulture = culture ?? CultureInfo.CurrentCulture;
        return dateTime.AddDays(GetBusinessDateDelta(dateTime.DayOfWeek, next: true, resolvedCulture));
    }

    /// <summary>
    /// Returns the previous business date, strictly before the supplied value, skipping weekend days defined by the supplied culture.
    /// </summary>
    /// <param name="dateTime">The starting date and time.</param>
    /// <param name="culture">
    /// The culture used to determine weekend days. If <see langword="null"/>, <see cref="CultureInfo.CurrentCulture"/> is used.
    /// </param>
    /// <returns>The previous business date, with the original time and <see cref="DateTimeKind"/> preserved.</returns>
    [Pure]
    public static System.DateTime ToPreviousBusinessDate(this System.DateTime dateTime, CultureInfo? culture = null)
    {
        CultureInfo resolvedCulture = culture ?? CultureInfo.CurrentCulture;
        return dateTime.AddDays(GetBusinessDateDelta(dateTime.DayOfWeek, next: false, resolvedCulture));
    }

    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetBusinessDateDelta(DayOfWeek day, bool next, CultureInfo culture)
    {
        bool usesFriSatWeekend = culture.UsesFriSatWeekend();

        if (next)
        {
            if (usesFriSatWeekend)
                return day switch
                {
                    DayOfWeek.Thursday => 3,
                    DayOfWeek.Friday => 2,
                    _ => 1
                };

            return day switch
            {
                DayOfWeek.Friday => 3,
                DayOfWeek.Saturday => 2,
                _ => 1
            };
        }

        if (usesFriSatWeekend)
            return day switch
            {
                DayOfWeek.Sunday => -3,
                DayOfWeek.Saturday => -2,
                _ => -1
            };

        return day switch
        {
            DayOfWeek.Monday => -3,
            DayOfWeek.Sunday => -2,
            _ => -1
        };
    }

    /// <summary>
    /// Trims a <see cref="System.DateTime"/> object to a specified level of precision.
    /// </summary>
    /// <remarks>
    /// This method adjusts a <see cref="System.DateTime"/> object to the nearest lower value of the specified precision. For example, trimming to <see cref="UnitOfTime.Minute"/> 
    /// will result in a <see cref="System.DateTime"/> object set to the beginning of the minute, with seconds and milliseconds set to zero.
    /// The method supports various levels of precision, such as Year, Month, Day, Hour, Minute, and Second. Any time components finer than the specified precision are set to zero.
    /// The resulting <see cref="System.DateTime"/> preserves the input kind unless <paramref name="dateTimeKind"/> is supplied.
    /// </remarks>
    /// <param name="dateTime">The <see cref="System.DateTime"/> to trim.</param>
    /// <param name="unitOfTime">The precision to which the <paramref name="dateTime"/> should be trimmed. This should be one of the values defined in <see cref="UnitOfTime"/>.</param>
    /// <param name="dateTimeKind">The kind to assign to the result; null preserves the input kind.</param>
    /// <returns>A new <see cref="System.DateTime"/> object trimmed to the specified <paramref name="unitOfTime"/>.</returns>
    [Pure]
    public static System.DateTime Trim(this System.DateTime dateTime, UnitOfTime unitOfTime, DateTimeKind? dateTimeKind = null)
    {
        System.DateTime trimmed;

        dateTimeKind ??= dateTime.Kind;

        switch (unitOfTime.Value)
        {
            case UnitOfTime.MicrosecondValue:
            {
                long ticks = dateTime.Ticks;
                long truncatedTicks = ticks - ticks % (long)_ticksPerMicrosecond;
                trimmed = new System.DateTime(truncatedTicks, dateTime.Kind);
                break;
            }
            case UnitOfTime.MillisecondValue:
            {
                long ticks = dateTime.Ticks;
                long truncatedTicks = ticks - ticks % 10000;
                trimmed = new System.DateTime(truncatedTicks, dateTime.Kind);
                break;
            }
            case UnitOfTime.SecondValue:
                trimmed = new System.DateTime(dateTime.Ticks - dateTime.Ticks % TimeSpan.TicksPerSecond, dateTimeKind.Value);
                break;
            case UnitOfTime.MinuteValue:
                trimmed = new System.DateTime(dateTime.Ticks - dateTime.Ticks % TimeSpan.TicksPerMinute, dateTimeKind.Value);
                break;
            case UnitOfTime.HourValue:
                trimmed = new System.DateTime(dateTime.Ticks - dateTime.Ticks % TimeSpan.TicksPerHour, dateTimeKind.Value);
                break;
            case UnitOfTime.DayValue:
                trimmed = new System.DateTime(dateTime.Ticks - dateTime.Ticks % TimeSpan.TicksPerDay, dateTimeKind.Value);
                break;
            case UnitOfTime.WeekValue: // Considering Monday is the first day - ISO 8601
            {
                int daysToSubtract = (int)dateTime.DayOfWeek - (int)DayOfWeek.Monday;
                if (daysToSubtract < 0)
                {
                    daysToSubtract += 7;
                }

                trimmed = new System.DateTime(dateTime.Ticks - dateTime.Ticks % TimeSpan.TicksPerDay, dateTimeKind.Value).AddDays(-daysToSubtract);
                break;
            }
            case UnitOfTime.MonthValue:
                trimmed = new System.DateTime(dateTime.Year, dateTime.Month, 1, 0, 0, 0, 0, dateTimeKind.Value);
                break;
            case UnitOfTime.QuarterValue:
                // Determine the start month of the quarter
                int quarterNumber = (dateTime.Month - 1) / 3;
                int startMonthOfQuarter = quarterNumber * 3 + 1;
                trimmed = new System.DateTime(dateTime.Year, startMonthOfQuarter, 1, 0, 0, 0, 0, dateTimeKind.Value);
                break;
            case UnitOfTime.YearValue:
                trimmed = new System.DateTime(dateTime.Year, 1, 1, 0, 0, 0, 0, dateTimeKind.Value);
                break;
            case UnitOfTime.DecadeValue:
                // Calculate the start year of the decade
                int startYearOfDecade = dateTime.Year - dateTime.Year % 10;
                trimmed = new System.DateTime(startYearOfDecade, 1, 1, 0, 0, 0, 0, dateTimeKind.Value);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(unitOfTime), $"Unsupported UnitOfTime: {unitOfTime.Name}");
        }

        return trimmed;
    }

    /// <summary>
    /// Adjusts the provided <see cref="System.DateTime"/> object to the end of the specified period, minus one tick.
    /// </summary>
    /// <param name="dateTime">The date and time value to adjust.</param>
    /// <param name="unitOfTime">The precision level to which the date and time should be adjusted. This determines the period (e.g., Year, Month, Day, etc.) to which the <paramref name="dateTime"/> will be trimmed.</param>
    /// <param name="dateTimeKind">Optional. Specifies the kind of date and time adjustment. If not provided, the kind of <paramref name="dateTime"/> will be used. This can influence the handling of time zones.</param>
    /// <returns>
    /// A new <see cref="System.DateTime"/> object representing the last moment of the specified period, just before it transitions to the next period, according to the specified <paramref name="unitOfTime"/>.
    /// </returns>
    /// <remarks>
    /// This method first calculates the start of the next period based on the specified <paramref name="unitOfTime"/> and <paramref name="dateTimeKind"/>, if provided. It then subtracts one tick from this calculated start time to get the precise end of the current period.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if an unsupported <paramref name="unitOfTime"/> is provided.</exception>
    [Pure]
    public static System.DateTime TrimEnd(this System.DateTime dateTime, UnitOfTime unitOfTime, DateTimeKind? dateTimeKind = null)
    {
        System.DateTime startOfPeriod = dateTime.Trim(unitOfTime, dateTimeKind);

        startOfPeriod = unitOfTime.Value switch
        {
            UnitOfTime.MicrosecondValue => startOfPeriod.AddTicks((long)_ticksPerMicrosecond), // Add 10 ticks to move to the start of the next microsecond
            UnitOfTime.MillisecondValue => startOfPeriod.AddMilliseconds(1),
            UnitOfTime.SecondValue => startOfPeriod.AddSeconds(1),
            UnitOfTime.MinuteValue => startOfPeriod.AddMinutes(1),
            UnitOfTime.HourValue => startOfPeriod.AddHours(1),
            UnitOfTime.DayValue => startOfPeriod.AddDays(1),
            UnitOfTime.WeekValue => startOfPeriod.AddDays(7),
            UnitOfTime.MonthValue => startOfPeriod.AddMonths(1),
            UnitOfTime.QuarterValue => startOfPeriod.AddMonths(3), // Quarters consist of 3 months
            UnitOfTime.YearValue => startOfPeriod.AddYears(1),
            UnitOfTime.DecadeValue => startOfPeriod.AddYears(10),
            _ => throw new ArgumentOutOfRangeException(nameof(unitOfTime), $"Unsupported UnitOfTime: {unitOfTime.Name}")
        };

        // Subtract one tick to get the last moment of the current period
        return startOfPeriod.AddTicks(-1);
    }

    /// <summary>
    /// Adds a specified amount of time to the given <see cref="System.DateTime"/> object based on the provided <see cref="UnitOfTime"/>.
    /// </summary>
    /// <param name="dateTime">The original <see cref="System.DateTime"/> object to which time will be added.</param>
    /// <param name="value">The amount of time to add. Can be a fractional value for finer granularity.</param>
    /// <param name="unitOfTime">The unit of time to add, specified as a <see cref="UnitOfTime"/>.</param>
    /// <returns>A new <see cref="System.DateTime"/> object that is the result of adding the specified amount of time to the original date and time.</returns>
    [Pure]
    public static System.DateTime Add(this System.DateTime dateTime, double value, UnitOfTime unitOfTime)
    {
        switch (unitOfTime.Value)
        {
            case UnitOfTime.TickValue:
                return dateTime.AddTicks((long)value);
            case UnitOfTime.NanosecondValue:
                return dateTime.AddTicks((long)(value / _nanosecondsPerTick));
            case UnitOfTime.MicrosecondValue:
                return dateTime.AddTicks((long)(value * _ticksPerMicrosecond));
            case UnitOfTime.MillisecondValue:
                return dateTime.AddMilliseconds(value);
            case UnitOfTime.SecondValue:
                return dateTime.AddSeconds(value);
            case UnitOfTime.MinuteValue:
                return dateTime.AddMinutes(value);
            case UnitOfTime.HourValue:
                return dateTime.AddHours(value);
            case UnitOfTime.DayValue:
                return dateTime.AddDays(value);
            case UnitOfTime.WeekValue:
                return dateTime.AddDays(value * 7);
            case UnitOfTime.MonthValue:
                var wholeMonths = (int)value;
                double fractionalMonths = value - wholeMonths;
                dateTime = dateTime.AddMonths(wholeMonths);
                return dateTime.AddDays(fractionalMonths * System.DateTime.DaysInMonth(dateTime.Year, dateTime.Month));
            case UnitOfTime.QuarterValue:
                return dateTime.Add(value * 3, UnitOfTime.Month);
            case UnitOfTime.YearValue:
                var wholeYears = (int)value;
                double fractionalYears = value - wholeYears;
                dateTime = dateTime.AddYears(wholeYears);
                return dateTime.AddDays(fractionalYears * (System.DateTime.IsLeapYear(dateTime.Year) ? 366 : 365));
            case UnitOfTime.DecadeValue:
                return dateTime.Add(value * 10, UnitOfTime.Year);
            default:
                throw new ArgumentOutOfRangeException(nameof(unitOfTime), $"Unsupported UnitOfTime: {unitOfTime.Name}");
        }
    }

    /// <summary>
    /// Subtracts a quantity expressed in the requested unit of time from a date and time.
    /// </summary>
    /// <param name="dateTime">The date and time to adjust.</param>
    /// <param name="value">The quantity to subtract.</param>
    /// <param name="unitOfTime">The calendar or clock unit that controls the adjustment.</param>
    /// <returns>A new date and time with the quantity subtracted.</returns>
    [Pure]
    public static System.DateTime Subtract(this System.DateTime dateTime, double value, UnitOfTime unitOfTime)
    {
        return dateTime.Add(-value, unitOfTime);
    }

    /// <summary>
    /// Truncates a date and time to the beginning of the requested unit.
    /// </summary>
    /// <param name="dateTime">The date and time to adjust.</param>
    /// <param name="unitOfTime">The calendar or clock unit that controls the adjustment.</param>
    /// <param name="dateTimeKind">The kind to assign to the returned value; null preserves the input kind.</param>
    /// <returns>The truncated date and time.</returns>
    [Pure]
    public static System.DateTime ToStartOf(this System.DateTime dateTime, UnitOfTime unitOfTime, DateTimeKind? dateTimeKind = null)
    {
        return Trim(dateTime, unitOfTime, dateTimeKind);
    }

    /// <summary>
    /// Moves a date and time to the final representable tick of the requested unit.
    /// </summary>
    /// <param name="dateTime">The date and time to adjust.</param>
    /// <param name="unitOfTime">The calendar or clock unit that controls the adjustment.</param>
    /// <param name="dateTimeKind">The kind to assign to the returned value; null preserves the input kind.</param>
    /// <returns>The final tick in the selected unit.</returns>
    [Pure]
    public static System.DateTime ToEndOf(this System.DateTime dateTime, UnitOfTime unitOfTime, DateTimeKind? dateTimeKind = null)
    {
        return TrimEnd(dateTime, unitOfTime, dateTimeKind);
    }

    /// <summary>
    /// Essentially wraps <see cref="System.DateTime.SpecifyKind"/> in extension method
    /// </summary>
    /// <returns>Essentially wraps <see cref="System.DateTime.SpecifyKind"/> in extension method.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static System.DateTime ToUtcKind(this System.DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Utc)
            return dateTime;

        return System.DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
    }

    /// <summary>
    /// Essentially wraps <see cref="System.DateTime.SpecifyKind"/> in extension method
    /// </summary>
    /// <returns>Essentially wraps <see cref="System.DateTime.SpecifyKind"/> in extension method.</returns>
    [Pure]
    public static System.DateTime ToUnspecifiedKind(this System.DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Unspecified)
            return dateTime;

        return System.DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);
    }

    /// <summary>
    /// Converts a <see cref="System.DateTime"/> object to a <see cref="System.DateTimeOffset"/> object.
    /// </summary>
    /// <remarks>
    /// This method creates a <see cref="System.DateTimeOffset"/> object from the provided <see cref="System.DateTime"/>.
    /// The <see cref="System.DateTime"/> object is assumed to be in the local time zone if it is unspecified or specified as local.
    /// If the <see cref="System.DateTime"/> object is specified as UTC, the resulting <see cref="DateTimeOffset"/>
    /// will have an offset of zero.
    /// </remarks>
    /// <param name="dateTime">The <see cref="System.DateTime"/> object to convert.</param>
    /// <returns>A <see cref="System.DateTimeOffset"/> object that represents the same point in time as the <paramref name="dateTime"/> parameter.</returns>
    [Pure]
    public static DateTimeOffset ToDateTimeOffset(this System.DateTime dateTime)
    {
        return new DateTimeOffset(dateTime);
    }

    /// <summary>
    /// Converts a <see cref="System.DateTime"/> object to the number of seconds that have elapsed since the Unix epoch (1970-01-01T00:00:00Z).
    /// </summary>
    /// <remarks>
    /// This method first converts the <see cref="System.DateTime"/> object to a <see cref="DateTimeOffset"/> to accurately account for time zone differences
    /// before calculating the Unix time. The input <see cref="System.DateTime"/> should be in UTC to ensure an accurate conversion to Unix time seconds.
    /// </remarks>
    /// <param name="utc">The UTC <see cref="System.DateTime"/> to convert to Unix time seconds.</param>
    /// <returns>The number of seconds that have elapsed since 1970-01-01T00:00:00Z, represented as a long.</returns>
    [Pure]
    public static long ToUnixTimeSeconds(this System.DateTime utc)
    {
        if (utc.Kind == DateTimeKind.Utc)
            return utc.Ticks / TimeSpan.TicksPerSecond - System.DateTime.UnixEpoch.Ticks / TimeSpan.TicksPerSecond;

        return utc.ToDateTimeOffset().ToUnixTimeSeconds();
    }

    /// <summary>
    /// Determines whether the specified <see cref="System.DateTime"/> value falls within a given date range, inclusive of the start and end dates.
    /// </summary>
    /// <param name="dateTime">The <see cref="System.DateTime"/> instance to check.</param>
    /// <param name="startAt">The start date of the range. The check is inclusive, meaning this date is considered part of the range.</param>
    /// <param name="endAt">The end date of the range. The check is inclusive, meaning this date is considered part of the range.</param>
    /// <returns><c>true</c> if <paramref name="dateTime"/> is equal to or falls between <paramref name="startAt"/> and <paramref name="endAt"/>; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// This method extends <see cref="System.DateTime"/> and can be used to easily determine if a date occurs within a specified range, including the boundaries.
    /// <example>
    /// <code>
    /// var dateToCheck = new DateTime(2023, 3, 15);
    /// var startDate = new DateTime(2023, 3, 1);
    /// var endDate = new DateTime(2023, 3, 31);
    /// bool isInMarch = dateToCheck.IsBetween(startDate, endDate);
    /// Console.WriteLine(isInMarch); // Outputs "True"
    /// </code>
    /// </example>
    /// </remarks>
    [Pure]
    public static bool IsBetween(this System.DateTime dateTime, System.DateTime startAt, System.DateTime endAt)
    {
        return dateTime >= startAt && dateTime <= endAt;
    }

    /// <summary>
    /// Converts a <see cref="System.DateTime"/> instance to an integer in the format yyyyMMdd.
    /// </summary>
    /// <param name="dateTime">The <see cref="System.DateTime"/> instance to convert.</param>
    /// <returns>An integer representing the <paramref name="dateTime"/> in the format yyyyMMdd.</returns>
    /// <exception cref="FormatException">Thrown when the conversion to the integer format fails, which should not occur with valid dates.</exception>
    /// <remarks>
    /// This method extends <see cref="System.DateTime"/> and allows for a compact representation of a date as an integer. This can be useful for comparisons, sorting, or storing dates in a condensed format.
    /// <example>
    /// <code>
    /// var date = new DateTime(2023, 3, 15);
    /// int dateInt = date.ToDateInteger();
    /// Console.WriteLine(dateInt); // Outputs "20230315"
    /// </code>
    /// </example>
    /// </remarks>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int ToDateAsInteger(this System.DateTime dateTime)
    {
        dateTime.Deconstruct(out int year, out int month, out int day);
        return year * 10000 + month * 100 + day;
    }

    /// <summary>
    /// Calculates the whole hour part of the time zone offset for a given UTC date and time and a specified time zone.
    /// </summary>
    /// <remarks>
    /// This method provides the time zone offset in hours for the specified UTC date and time, accounting for any applicable daylight saving time changes.
    /// The offset is determined by first converting the UTC time to the target time zone and then calculating the offset from UTC.
    /// It is designed to be timezone-aware, adjusting the result based on the time zone's rules for daylight saving time.
    /// </remarks>
    /// <param name="utcNow">The UTC date and time to calculate the offset for. If null, the current UTC time is used.</param>
    /// <param name="timeZoneInfo">The time zone to calculate the offset against.</param>
    /// <returns>The time zone offset in hours from UTC. Time zones west of UTC return negative values. i.e. Eastern returns a negative value (-4, or -5)</returns>
    [Pure]
    public static int ToTzOffsetHours(this System.DateTime utcNow, TimeZoneInfo timeZoneInfo)
    {
        return utcNow.ToTzOffset(timeZoneInfo)
                     .Hours;
    }

    /// <summary>
    /// Determines the time zone offset as a TimeSpan for a given UTC date and time in the specified time zone, considering daylight saving time.
    /// </summary>
    /// <remarks>
    /// This method calculates the exact time zone offset, including minutes and seconds, for the specified UTC date and time.
    /// It accounts for the time zone's daylight saving rules, which can cause the offset to vary throughout the year.
    /// The method uses the provided <paramref name="timeZoneInfo"/> to convert the <paramref name="utcNow"/> to local time and then calculates the offset from UTC.
    /// If <paramref name="utcNow"/> is null, the current UTC time is used for the calculation.
    /// This is useful for applications needing precise time zone offset information, including minute adjustments for DST.
    /// </remarks>
    /// <param name="utcNow">The UTC date and time to calculate the offset for, or null to use the current UTC time.</param>
    /// <param name="timeZoneInfo">The time zone to calculate the offset for.</param>
    /// <returns>Determines the time zone offset as a TimeSpan for a given UTC date and time in the specified time zone, considering daylight saving time.</returns>
    [Pure]
    public static TimeSpan ToTzOffset(this System.DateTime utcNow, TimeZoneInfo timeZoneInfo)
    {
        return timeZoneInfo.GetUtcOffset(utcNow.ToUtcKind());
    }

    /// <summary>
    /// Converts a specific hour in a given time zone to its corresponding hour in UTC.
    /// </summary>
    /// <remarks>
    /// This method calculates the UTC equivalent of a specified hour in a given time zone, considering the time zone's offset from UTC, including any daylight saving time adjustments.
    /// It is designed to handle time zone differences and daylight saving time, ensuring that the conversion always produces a valid hour in the 24-hour format.
    /// </remarks>
    /// <param name="utcNow">The current UTC date and time, used to determine the time zone's current offset, including daylight saving time.</param>
    /// <param name="tzHour">The hour in the specified time zone to be converted to UTC. Must be in 24-hour format.</param>
    /// <param name="timeZoneInfo">The time zone of the original hour.</param>
    /// <returns>The UTC hour in the range 0 through 23.</returns>
    [Pure]
    public static int ToUtcHoursFromTz(this System.DateTime utcNow, int tzHour, TimeZoneInfo timeZoneInfo)
    {
        int utcHoursOffset = utcNow.ToTzOffsetHours(timeZoneInfo);

        int v = tzHour - utcHoursOffset;
        v %= 24;

        if (v < 0)
            v += 24;
        return v;
    }


    /// <summary>
    /// Subtracts an amount (delay) of time (endAt), and then adds subtracts another amount (subtraction) of time (startAt).
    /// </summary>
    /// <returns>Subtracts an amount (delay) of time (endAt), and then adds subtracts another amount (subtraction) of time (startAt).</returns>
    [Pure]
    public static (System.DateTime startAt, System.DateTime endAt) ToWindow(this System.DateTime dateTime, int delay, int subtraction, UnitOfTime unitOfTime)
    {
        System.DateTime endAt = dateTime.Subtract(delay, unitOfTime);
        System.DateTime startAt = endAt.Subtract(subtraction, unitOfTime);

        return (startAt, endAt);
    }

    /// <summary>
    /// Converts a <see cref="System.DateTime"/> to a <see cref="DateOnly"/> by stripping the time component.
    /// </summary>
    /// <param name="dateTime">The <see cref="System.DateTime"/> to convert.</param>
    /// <returns>A <see cref="DateOnly"/> representing the date portion of the input.</returns>
    [Pure]
    public static DateOnly ToDateOnly(this System.DateTime dateTime)
    {
        return DateOnly.FromDateTime(dateTime);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int PeriodDelta(System.DateTime from, System.DateTime to, int monthsPerPeriod)
    {
        if (monthsPerPeriod == 12)
            return to.Year - from.Year;

        (int fromYear, int fromMonth, _) = from;
        (int toYear, int toMonth, _) = to;
        return (toYear - fromYear) * (12 / monthsPerPeriod) + (toMonth - 1) / monthsPerPeriod - (fromMonth - 1) / monthsPerPeriod;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double FractionalPeriods(System.DateTime from, System.DateTime to, int monthsPerPeriod)
    {
        int whole = PeriodDelta(from, to, monthsPerPeriod);
        System.DateTime start = monthsPerPeriod == 12 ? from.AddYears(whole) : from.AddMonths(whole * monthsPerPeriod);
        if (start == to)
            return whole;

        // Both boundaries must be anchored at the original date to preserve end-of-month clamping.
        System.DateTime end;
        if (start > to)
        {
            end = start;
            whole--;
            start = monthsPerPeriod == 12 ? from.AddYears(whole) : from.AddMonths(whole * monthsPerPeriod);
        }
        else
        {
            end = monthsPerPeriod == 12 ? from.AddYears(whole + 1) : from.AddMonths((whole + 1) * monthsPerPeriod);
        }

        return whole + (to - start).Ticks / (double)(end - start).Ticks;
    }
}
