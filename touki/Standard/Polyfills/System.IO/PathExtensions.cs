// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

// Some code is from .NET Runtime (PathInternal.Windows.cs, PathInternal.Unix.cs, Path.cs).
//
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO;

/// <summary>
///  Polyfills <see cref="Path"/> APIs that .NET Standard 2.0 lacks.
/// </summary>
/// <remarks>
///  <para>
///   .NET Framework gets these from Microsoft.IO.Redist. .NET Standard can run on Windows or Unix, so the platform
///   rules are selected from <see cref="Path.DirectorySeparatorChar"/> at run time.
///  </para>
/// </remarks>
internal static class PathExtensions
{
    private const int DevicePrefixLength = 4;
    private const int UncPrefixLength = 2;
    private const int UncExtendedPrefixLength = 8;

    extension(Path)
    {
        /// <summary>
        ///  Concatenates two paths into a single path.
        /// </summary>
        /// <param name="path1">The first path to join.</param>
        /// <param name="path2">The second path to join.</param>
        /// <returns>The concatenated path.</returns>
        public static string Join(string? path1, string? path2)
        {
            if (path1 is null or { Length: 0 })
            {
                return path2 ?? string.Empty;
            }

            if (path2 is null or { Length: 0 })
            {
                return path1;
            }

            return NeedsSeparator(path1, path2)
                ? string.Concat(path1, DirectorySeparatorString, path2)
                : string.Concat(path1, path2);
        }

        /// <summary>
        ///  Concatenates three paths into a single path.
        /// </summary>
        /// <param name="path1">The first path to join.</param>
        /// <param name="path2">The second path to join.</param>
        /// <param name="path3">The third path to join.</param>
        /// <returns>The concatenated path.</returns>
        public static string Join(string? path1, string? path2, string? path3)
        {
            if (path1 is null or { Length: 0 })
            {
                return Path.Join(path2, path3);
            }

            if (path2 is null or { Length: 0 })
            {
                return Path.Join(path1, path3);
            }

            if (path3 is null or { Length: 0 })
            {
                return Path.Join(path1, path2);
            }

            return string.Concat(
                NeedsSeparator(path1, path2) ? path1 + DirectorySeparatorString : path1,
                path2,
                NeedsSeparator(path2, path3) ? DirectorySeparatorString : string.Empty,
                path3);
        }

        /// <summary>
        ///  Returns a value that indicates whether the path ends in a directory separator.
        /// </summary>
        /// <param name="path">The path to analyze.</param>
        /// <returns>
        ///  <see langword="true"/> if the path ends in a directory separator; otherwise <see langword="false"/>.
        /// </returns>
        public static bool EndsInDirectorySeparator(ReadOnlySpan<char> path) =>
            path.Length > 0 && IsDirectorySeparator(path[^1]);

        /// <summary>
        ///  Gets the root directory information from the path contained in the specified character span.
        /// </summary>
        /// <param name="path">The path from which to obtain root directory information.</param>
        /// <returns>The root directory of <paramref name="path"/>, or an empty span if it has no root.</returns>
        public static ReadOnlySpan<char> GetPathRoot(ReadOnlySpan<char> path)
        {
            if (IsEffectivelyEmpty(path))
            {
                return [];
            }

            int rootLength = GetRootLength(path);
            return rootLength <= 0 ? [] : path[..rootLength];
        }

        /// <summary>
        ///  Returns a value that indicates whether the file path represented by the specified character span is fixed
        ///  to a specific drive or UNC path.
        /// </summary>
        /// <param name="path">A file path.</param>
        /// <returns>
        ///  <see langword="true"/> if the path is fixed to a specific drive or UNC path; <see langword="false"/> if
        ///  the path is relative to the current drive or working directory.
        /// </returns>
        public static bool IsPathFullyQualified(ReadOnlySpan<char> path) =>
            IsWindowsPath ? !IsPartiallyQualifiedWindows(path) : path.Length > 0 && path[0] == '/';
    }

    private static bool IsWindowsPath => Path.DirectorySeparatorChar == '\\';

    private static string DirectorySeparatorString => IsWindowsPath ? "\\" : "/";

    private static bool IsDirectorySeparator(char c) =>
        c == Path.DirectorySeparatorChar || (IsWindowsPath && c == Path.AltDirectorySeparatorChar);

    private static bool NeedsSeparator(string first, string second) =>
        !IsDirectorySeparator(first[^1]) && !IsDirectorySeparator(second[0]);

    private static bool IsEffectivelyEmpty(ReadOnlySpan<char> path)
    {
        if (!IsWindowsPath || path.IsEmpty)
        {
            return path.IsEmpty;
        }

        foreach (char c in path)
        {
            if (c != ' ')
            {
                return false;
            }
        }

        return true;
    }

    private static int GetRootLength(ReadOnlySpan<char> path)
    {
        if (!IsWindowsPath)
        {
            return path.Length > 0 && path[0] == '/' ? 1 : 0;
        }

        int pathLength = path.Length;
        int i = 0;

        bool deviceSyntax = IsDevice(path);
        bool deviceUnc = deviceSyntax && IsDeviceUnc(path);

        if ((!deviceSyntax || deviceUnc) && pathLength > 0 && IsDirectorySeparator(path[0]))
        {
            // UNC or simple rooted path (e.g. "\foo", NOT "\\?\C:\foo").
            if (deviceUnc || (pathLength > 1 && IsDirectorySeparator(path[1])))
            {
                // UNC ("\\?\UNC\" or "\\"), scan past server\share.
                i = deviceUnc ? UncExtendedPrefixLength : UncPrefixLength;

                // Skip two separators at most.
                int n = 2;
                while (i < pathLength && (!IsDirectorySeparator(path[i]) || --n > 0))
                {
                    i++;
                }
            }
            else
            {
                // Current drive rooted (e.g. "\foo").
                i = 1;
            }
        }
        else if (deviceSyntax)
        {
            // Device path (e.g. "\\?\.", "\\.\"). Skip any characters following the prefix that aren't a separator.
            i = DevicePrefixLength;
            while (i < pathLength && !IsDirectorySeparator(path[i]))
            {
                i++;
            }

            // Take another separator as long as there was at least one non-separator after the prefix
            // (e.g. don't take "\\?\\", but take "\\?\a\").
            if (i < pathLength && i > DevicePrefixLength && IsDirectorySeparator(path[i]))
            {
                i++;
            }
        }
        else if (pathLength >= 2 && path[1] == ':' && IsValidDriveChar(path[0]))
        {
            // Valid drive specified path ("C:", "D:", etc.).
            i = 2;

            // If the colon is followed by a directory separator, move past it (e.g "C:\").
            if (pathLength > 2 && IsDirectorySeparator(path[2]))
            {
                i++;
            }
        }

        return i;
    }

    private static bool IsPartiallyQualifiedWindows(ReadOnlySpan<char> path)
    {
        if (path.Length < 2)
        {
            // There is no way to specify a fixed path with one character (or less).
            return true;
        }

        if (IsDirectorySeparator(path[0]))
        {
            // There is no valid way to specify a relative path with two initial slashes or \? as ? isn't valid for
            // drive relative paths and \??\ is equivalent to \\?\.
            return !(path[1] == '?' || IsDirectorySeparator(path[1]));
        }

        // The only way to specify a fixed path that doesn't begin with two slashes is the drive, colon, slash
        // format - i.e. C:\. The drive character is checked for validity as "=:\" is the "=" file's default data
        // stream.
        return !(path.Length >= 3
            && path[1] == ':'
            && IsDirectorySeparator(path[2])
            && IsValidDriveChar(path[0]));
    }

    private static bool IsDevice(ReadOnlySpan<char> path) =>
        IsExtended(path)
            || (path.Length >= DevicePrefixLength
                && IsDirectorySeparator(path[0])
                && IsDirectorySeparator(path[1])
                && (path[2] == '.' || path[2] == '?')
                && IsDirectorySeparator(path[3]));

    private static bool IsDeviceUnc(ReadOnlySpan<char> path) =>
        path.Length >= UncExtendedPrefixLength
            && IsDevice(path)
            && IsDirectorySeparator(path[7])
            && path[4] == 'U'
            && path[5] == 'N'
            && path[6] == 'C';

    private static bool IsExtended(ReadOnlySpan<char> path) =>
        path.Length >= DevicePrefixLength
            && path[0] == '\\'
            && (path[1] == '\\' || path[1] == '?')
            && path[2] == '?'
            && path[3] == '\\';

    private static bool IsValidDriveChar(char value) => (uint)((value | 0x20) - 'a') <= (uint)('z' - 'a');
}
