// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

using Touki.Io;
using Touki.Text;

CheckPathPolyfill();
CheckStringSegmentHashing();
CheckFormatting();
CheckHebrewLeapYear();

Console.WriteLine($"The netstandard2.0 asset passed on {Environment.OSVersion}.");

static void CheckPathPolyfill()
{
    ReadOnlySpan<char> empty = [];
    Check(PathExtensions.GetPathRoot(empty).IsEmpty, "Empty path has a root.");
    Check(!PathExtensions.IsPathFullyQualified(empty), "Empty path is fully qualified.");
    Check(!PathExtensions.EndsInDirectorySeparator(empty), "Empty path ends in a separator.");

    Check(PathExtensions.Join(path1: null, path2: null) == string.Empty, "Null path join should be empty.");
    Check(PathExtensions.Join(path1: string.Empty, path2: "child") == "child", "Empty first path should be ignored.");
    string expectedJoin = Path.Join(path1: "root", path2: "leaf");
    string actualJoin = PathExtensions.Join(path1: "root", path2: null, path3: "leaf");
    Check(actualJoin == expectedJoin, "Null middle path was not ignored.");

    expectedJoin = Path.Join(path1: "root", path2: "middle", path3: "leaf");
    actualJoin = PathExtensions.Join(path1: "root", path2: "middle", path3: "leaf");
    Check(actualJoin == expectedJoin, "Three-part join differs.");

    expectedJoin = Path.Join(path1: null, path2: "middle", path3: "leaf");
    actualJoin = PathExtensions.Join(path1: null, path2: "middle", path3: "leaf");
    Check(actualJoin == expectedJoin, "Null first path was not ignored.");

    expectedJoin = Path.Join(path1: "root", path2: "middle", path3: null);
    actualJoin = PathExtensions.Join(path1: "root", path2: "middle", path3: null);
    Check(actualJoin == expectedJoin, "Null final path was not ignored.");

    if (OperatingSystem.IsWindows())
    {
        Check(
            PathExtensions.GetPathRoot(@"\\server\share").SequenceEqual(@"\\server\share"),
            "Bare UNC root differs.");

        Check(
            PathExtensions.GetPathRoot(@"\\?\UNC\server\share").SequenceEqual(@"\\?\UNC\server\share"),
            "Extended UNC root differs.");

        Check(
            PathExtensions.GetPathRoot(@"\\.\UNC\server\share").SequenceEqual(@"\\.\UNC\server\share"),
            "Device UNC root differs.");

        Check(
            PathExtensions.GetPathRoot(@"\\?\C:\folder").SequenceEqual(@"\\?\C:\"),
            "Extended drive root differs.");

        Check(
            PathExtensions.GetPathRoot(@"C:relative").SequenceEqual("C:"),
            "Drive-relative root differs.");

        Check(
            !PathExtensions.IsPathFullyQualified(@"C:relative"),
            "Drive-relative path is fully qualified.");

        Check(
            PathExtensions.IsPathFullyQualified(@"C:\absolute"),
            "Drive-absolute path is not fully qualified.");

        Check(
            PathExtensions.IsPathFullyQualified(@"\\?\C:\absolute"),
            "Extended drive path is not fully qualified.");

        Check(
            Paths.RemoveRelativeSegments(path: @"\\server\share").ToString() == @"\\server\share",
            "Bare UNC root normalization changed the path.");

        Check(
            Paths.RemoveRelativeSegments(path: @"\\?\UNC\server\share\dir\..\file").ToString()
                == @"\\?\UNC\server\share\file",
            "Extended UNC path normalization differs.");

        Check(
            Paths.RemoveRelativeSegments(path: @"\\.\UNC\server\share\dir\..\file").ToString()
                == @"\\.\UNC\server\share\file",
            "Device UNC path normalization differs.");
    }
    else
    {
        Check(
            PathExtensions.GetPathRoot("/root").SequenceEqual("/"),
            "Unix root differs.");

        Check(
            PathExtensions.IsPathFullyQualified("/root"),
            "Unix absolute path is not fully qualified.");

        Check(
            !PathExtensions.IsPathFullyQualified("root"),
            "Unix relative path is fully qualified.");

        Check(
            PathExtensions.EndsInDirectorySeparator("root/"),
            "Unix separator was not recognized.");

        Check(
            Paths.RemoveRelativeSegments(path: "/root/dir/../file").ToString() == "/root/file",
            "Unix path normalization differs.");
    }
}

static void CheckStringSegmentHashing()
{
    StringSegment segment = new("prefix-value-suffix", 7, 5);
    string value = "value";

    Check(segment.GetHashCode() == value.GetHashCode(), "Segment hash differs from the string hash.");

    Dictionary<object, int> values = new()
    {
        [segment] = 1
    };

    Check(
        values.TryGetValue(value, out int result) && result == 1,
        "String lookup did not match a StringSegment key.");
}

static void CheckFormatting()
{
    System.Globalization.CultureInfo culture = System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
    System.Globalization.DateTimeFormatInfo dateFormatInfo = culture.DateTimeFormat;
    DateTime date = new(2024, 1, 2);
    DateTimeOffset dateTimeOffset = new(date, TimeSpan.FromHours(5.5));

    Check(
        (System.Globalization.InternalDateTimeFormatInfoExtensions.FormatFlags(dateFormatInfo) & 1) != 0,
        "Russian date format did not report genitive month names.");

    Check(
        System.Globalization.InternalDateTimeFormatInfoExtensions.GetMonthName(
            dateFormatInfo,
            month: 1,
            style: global::System.Globalization.MonthNameStyles.Genitive,
            abbreviated: false) == dateFormatInfo.MonthGenitiveNames[0],
        "Russian genitive month name differs.");

    using ValueStringBuilder builder = new(initialBuffer: stackalloc char[128], provider: culture);
    global::Touki.Value[] values =
    [
        Touki.Value.Create(1234567),
        Touki.Value.Create(1234.5m),
        Touki.Value.Create(0.25),
        Touki.Value.Create(date),
        Touki.Value.Create(DayOfWeek.Monday),
        Touki.Value.Create(Touki.SignedEnum.Negative),
        Touki.Value.Create(dateTimeOffset)
    ];

    builder.AppendFormat(
        "{0:N0}|{1:C0}|{2:P0}|{3:dd MMMM yyyy}|{4}|{5}|{6}".AsSpan(),
        values);

    string expected = string.Join(
        "|",
        1234567.ToString("N0", culture),
        1234.5m.ToString("C0", culture),
        0.25.ToString("P0", culture),
        date.ToString("dd MMMM yyyy", culture),
        DayOfWeek.Monday.ToString(),
        Touki.SignedEnum.Negative.ToString(),
        dateTimeOffset.ToString(culture));

    Check(builder.ToString() == expected, "Numeric, date, or enum formatting differs from the runtime.");
}

static void CheckHebrewLeapYear()
{
    System.Globalization.CultureInfo culture = System.Globalization.CultureInfo.GetCultureInfo("he-IL");
    System.Globalization.DateTimeFormatInfo formatInfo =
        (System.Globalization.DateTimeFormatInfo)culture.DateTimeFormat.Clone();

    formatInfo.Calendar = new System.Globalization.HebrewCalendar();

    DateTime date = formatInfo.Calendar.ToDateTime(
        year: 5784,
        month: 6,
        day: 1,
        hour: 0,
        minute: 0,
        second: 0,
        millisecond: 0);

    ValueStringBuilder fullName = new(stackalloc char[32], formatInfo);
    try
    {
        System.Globalization.DateTimeFormat.Format(date, "MMMM".AsSpan(), formatInfo, ref fullName);
        Check(
            fullName.ToString() == date.ToString("MMMM", formatInfo),
            "Hebrew leap-year month name differs from the runtime.");
    }
    finally
    {
        fullName.Dispose();
    }

    ValueStringBuilder abbreviatedName = new(stackalloc char[32], formatInfo);
    try
    {
        System.Globalization.DateTimeFormat.Format(date, "MMM".AsSpan(), formatInfo, ref abbreviatedName);
        Check(
            abbreviatedName.ToString() == date.ToString("MMM", formatInfo),
            "Hebrew abbreviated leap-year month name differs from the runtime.");
    }
    finally
    {
        abbreviatedName.Dispose();
    }
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
