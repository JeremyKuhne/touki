// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

namespace System.Globalization;

/// <summary>
///  Provides date-format data using public .NET Standard APIs.
/// </summary>
internal static class InternalDateTimeFormatInfoExtensions
{
    private const int UseGenitiveMonth = 1;
    private const string DefaultDateTimeOffsetPattern = "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFzzz";

    /// <summary>
    ///  Gets the default date-time offset format pattern.
    /// </summary>
    /// <param name="formatInfo">The date-time format information.</param>
    /// <returns>The default date-time offset pattern.</returns>
    internal static string DateTimeOffsetPattern(this DateTimeFormatInfo formatInfo)
    {
        _ = formatInfo;
        return DefaultDateTimeOffsetPattern;
    }

    /// <summary>
    ///  Gets the requested month name.
    /// </summary>
    /// <param name="formatInfo">The date-time format information.</param>
    /// <param name="month">The month number, starting at 1.</param>
    /// <param name="style">The month-name style.</param>
    /// <param name="abbreviated">Whether to return an abbreviated name.</param>
    /// <returns>The requested month name.</returns>
    internal static string GetMonthName(
        this DateTimeFormatInfo formatInfo,
        int month,
        MonthNameStyles style,
        bool abbreviated)
    {
        string[] monthNames = style switch
        {
            MonthNameStyles.Genitive => abbreviated
                ? formatInfo.AbbreviatedMonthGenitiveNames
                : formatInfo.MonthGenitiveNames,
            MonthNameStyles.LeapYear => throw new InvalidOperationException(
                "Leap-year month names require the date being formatted."),
            _ => abbreviated
                ? formatInfo.AbbreviatedMonthNames
                : formatInfo.MonthNames,
        };

        return month < 1 || month > monthNames.Length
            ? throw new ArgumentOutOfRangeException(nameof(month))
            : monthNames[month - 1];
    }

    /// <summary>
    ///  Gets the leap-year month name for the specified date.
    /// </summary>
    /// <param name="formatInfo">The date-time format information.</param>
    /// <param name="date">The date whose leap-year month name to retrieve.</param>
    /// <param name="abbreviated">Whether to return an abbreviated name.</param>
    /// <returns>The leap-year month name.</returns>
    internal static string GetLeapYearMonthName(
        this DateTimeFormatInfo formatInfo,
        DateTime date,
        bool abbreviated)
    {
        return date.ToString(abbreviated ? "MMM" : "MMMM", formatInfo);
    }

    /// <summary>
    ///  Gets the date-format flags supported by the Standard formatter.
    /// </summary>
    /// <param name="formatInfo">The date-time format information.</param>
    /// <returns>The date-format flags.</returns>
    internal static int FormatFlags(this DateTimeFormatInfo formatInfo)
    {
        string[] monthNames = formatInfo.MonthNames;
        string[] genitiveMonthNames = formatInfo.MonthGenitiveNames;
        int count = Math.Min(monthNames.Length, genitiveMonthNames.Length);

        for (int i = 0; i < count; i++)
        {
            if (!string.Equals(monthNames[i], genitiveMonthNames[i], StringComparison.Ordinal))
            {
                return UseGenitiveMonth;
            }
        }

        return 0;
    }
}
