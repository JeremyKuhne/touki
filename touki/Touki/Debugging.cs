// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

namespace Touki;

/// <summary>
///  Helper methods that mirror <see cref="Debug"/>.
/// </summary>
// All members are [Conditional("DEBUG")] and unreachable in Release coverage runs.
[ExcludeFromCodeCoverage]
public static class Debugging
{
    /// <inheritdoc cref="Debug.Assert(bool)"/>
    [Conditional("DEBUG")]
    public static void Assert([DoesNotReturnIf(parameterValue: false)] bool condition) => Debug.Assert(condition);

    /// <inheritdoc cref="Debug.Assert(bool,string?)"/>
    [Conditional("DEBUG")]
    public static void Assert([DoesNotReturnIf(parameterValue: false)] bool condition, string? message) =>
        Debug.Assert(condition, message);

#if NET9_0_OR_GREATER
    /// <inheritdoc cref="Debug.Assert(bool, ref Debug.AssertInterpolatedStringHandler)"/>
    [Conditional("DEBUG")]
    public static void Assert(
        [DoesNotReturnIf(parameterValue: false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref Debug.AssertInterpolatedStringHandler message) =>
            Debug.Assert(condition, ref message);
#elif NETFRAMEWORK
    /// <inheritdoc cref="Debug.Assert(bool,string?)"/>
    [Conditional("DEBUG")]
    public static void Assert(
        [DoesNotReturnIf(parameterValue: false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref AssertInterpolatedStringHandler message)
    {
        if (!condition)
        {
            Debug.Fail(message.ToStringAndClear());
        }
    }
#endif

    /// <inheritdoc cref="Debug.Assert(bool,string?,string?)"/>
    [Conditional("DEBUG")]
    public static void Assert([DoesNotReturnIf(parameterValue: false)] bool condition, string? message, string? detailMessage) =>
        Debug.Assert(condition, message, detailMessage);

#if NET9_0_OR_GREATER
    /// <inheritdoc cref="Debug.Assert(bool,ref Debug.AssertInterpolatedStringHandler,ref Debug.AssertInterpolatedStringHandler)"/>
    [Conditional("DEBUG")]
    public static void Assert(
        [DoesNotReturnIf(parameterValue: false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref Debug.AssertInterpolatedStringHandler message,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref Debug.AssertInterpolatedStringHandler detailMessage) =>
            Debug.Assert(condition, ref message, ref detailMessage);
#elif NETFRAMEWORK
    /// <inheritdoc cref="Debug.Assert(bool,string?,string?)"/>
    [Conditional("DEBUG")]
    public static void Assert(
        [DoesNotReturnIf(parameterValue: false)] bool condition,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref AssertInterpolatedStringHandler message,
        [InterpolatedStringHandlerArgument(nameof(condition))] ref AssertInterpolatedStringHandler detailMessage)
    {
        if (!condition)
        {
            Debug.Fail(message.ToStringAndClear(), detailMessage.ToStringAndClear());
        }
    }
#endif

    /// <inheritdoc cref="Debug.Assert(bool,string?,string,object[])"/>
    [Conditional("DEBUG")]
    public static void Assert(
        [DoesNotReturnIf(parameterValue: false)] bool condition,
        string? message,
        [StringSyntax(StringSyntaxAttribute.CompositeFormat)] string detailMessageFormat,
        params object?[] args) =>
            Debug.Assert(condition, message, detailMessageFormat, args);

    /// <inheritdoc cref="Debug.Fail(string?)"/>
    [Conditional("DEBUG")]
    public static void Fail(string? message) => Debug.Fail(message);

    /// <inheritdoc cref="Debug.Fail(string?,string?)"/>
    [Conditional("DEBUG")]
    public static void Fail(string? message, string? detailMessage) => Debug.Fail(message, detailMessage);
}
