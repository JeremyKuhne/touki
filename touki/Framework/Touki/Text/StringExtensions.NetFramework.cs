// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

using static Microsoft.IO.StringExtensions;

namespace Touki.Text;

// .NET Framework only: SpanAction comes from Microsoft.IO.Redist (no .NET Standard assets), and
// DefaultInterpolatedStringHandler is internal in the .NET Standard build so it can't appear in a public signature.
public static partial class StringExtensions
{
    extension(string)
    {
        /// <summary>
        ///  Creates a new <see langword="string"/> with a specific length and initializes it after creation by
        ///  using the specified callback.
        /// </summary>
        /// <typeparam name="TState">Type of the state object to pass to <paramref name="action"/>.</typeparam>
        /// <param name="length">The length of the string to create.</param>
        /// <param name="state">The state object to pass to <paramref name="action"/>.</param>
        /// <param name="action">A callback to initialize the string.</param>
        /// <returns>The newly created <see langword="string"/>.</returns>
        public static unsafe string Create<TState>(int length, TState state, SpanAction<char, TState> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentOutOfRangeException.ThrowIfNegative(length);

            if (length == 0)
            {
                return string.Empty;
            }

            string result = FastAllocateString(length);

            fixed (char* ptr = result)
            {
                action(new Span<char>(ptr, length), state);
            }

            return result;
        }

        /// <summary>
        ///  Creates a new string by using the specified provider to control the formatting of the specified interpolated string.
        /// </summary>
        /// <param name="provider">An object that supplies culture-specific formatting information.</param>
        /// <param name="handler">The interpolated string.</param>
        /// <returns>
        ///  The string that results for formatting the interpolated string using the specified format provider.
        /// </returns>
        public static string Create(
            IFormatProvider? provider,
            [InterpolatedStringHandlerArgument("provider")] ref DefaultInterpolatedStringHandler handler) =>
                handler.ToStringAndClear();

        /// <summary>
        ///  Creates a new string by using the specified provider to control the formatting of the specified interpolated string.
        /// </summary>
        /// <param name="provider">An object that supplies culture-specific formatting information.</param>
        /// <param name="initialBuffer">
        ///  The initial buffer that may be used as temporary space as part of the formatting operation.
        ///  The contents of this buffer may be overwritten.
        /// </param>
        /// <param name="handler">The interpolated string.</param>
        /// <returns>
        ///  The string that results for formatting the interpolated string using the specified format provider.
        /// </returns>
        public static string Create(
            IFormatProvider? provider,
            Span<char> initialBuffer,
            [InterpolatedStringHandlerArgument("provider", "initialBuffer")] ref DefaultInterpolatedStringHandler handler) =>
                handler.ToStringAndClear();
    }
}
