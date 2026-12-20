// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

using System.Collections.Concurrent;
using System.Globalization;

namespace Touki;

/// <summary>
///  Per-type cache of enum metadata used by the .NET Standard target.
/// </summary>
internal static partial class EnumDataCache
{
    private static readonly ConcurrentDictionary<Type, EnumData> s_enumData = new();

    /// <summary>
    ///  Gets the values and names for the specified enum <paramref name="type"/>.
    /// </summary>
    /// <remarks>
    ///  <para>
    ///   Uses public <see cref="Enum"/> APIs because the private enum cache differs between CoreCLR and .NET Framework.
    ///   Returned arrays are owned by this cache - callers must not mutate them.
    ///  </para>
    /// </remarks>
    /// <param name="type">The enum type whose values and names to retrieve.</param>
    /// <returns>The cached values and corresponding names for <paramref name="type"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="type"/> is not an enum type.</exception>
    public static (ulong[] Values, string[] Names) GetEnumValuesAndNames(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!type.IsEnum)
        {
            throw new ArgumentException("Type must be an enum.", nameof(type));
        }

        Array enumValues = Enum.GetValues(type);
        string[] names = Enum.GetNames(type);
        ulong[] values = new ulong[enumValues.Length];
        bool isSigned = Type.GetTypeCode(Enum.GetUnderlyingType(type)) is TypeCode.SByte
            or TypeCode.Int16
            or TypeCode.Int32
            or TypeCode.Int64;

        for (int i = 0; i < values.Length; i++)
        {
            object value = enumValues.GetValue(i) ?? throw new InvalidOperationException();
            values[i] = isSigned
                ? unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture))
                : Convert.ToUInt64(value, CultureInfo.InvariantCulture);
        }

        return (values, names);
    }

    /// <summary>
    ///  Gets cached data for an enum type, including its values, names, and whether it is a flags enum.
    /// </summary>
    /// <param name="type">The enum type whose metadata to retrieve.</param>
    /// <returns>The cached metadata for <paramref name="type"/>.</returns>
    public static EnumData GetEnumData(Type type) => s_enumData.GetOrAdd(type, t => new EnumData(t));
}
