// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

using System.Globalization;

namespace Touki.Globalization;

/// <summary>
///  Provides number-format group sizes using public .NET Standard APIs.
/// </summary>
internal static class NumberFormatInfoExtensions
{
    /// <summary>
    ///  Gets the number group sizes.
    /// </summary>
    /// <param name="info">The number format information to inspect.</param>
    /// <returns>The number group sizes.</returns>
    internal static int[] GetNumberGroupSizes(this NumberFormatInfo info) => info.NumberGroupSizes;

    /// <summary>
    ///  Gets the currency group sizes.
    /// </summary>
    /// <param name="info">The number format information to inspect.</param>
    /// <returns>The currency group sizes.</returns>
    internal static int[] GetCurrencyGroupSizes(this NumberFormatInfo info) => info.CurrencyGroupSizes;

    /// <summary>
    ///  Gets the percent group sizes.
    /// </summary>
    /// <param name="info">The number format information to inspect.</param>
    /// <returns>The percent group sizes.</returns>
    internal static int[] GetPercentGroupSizes(this NumberFormatInfo info) => info.PercentGroupSizes;
}
