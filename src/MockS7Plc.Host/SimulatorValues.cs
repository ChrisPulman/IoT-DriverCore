// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using IoT.Driver.S7PlcRx.Mock;
using IoT.Driver.S7PlcRx.Symbolic;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Converts management text to the protocol's address and scalar types.</summary>
internal static class SimulatorValues
{
    /// <summary>The maximum length of a symbolic text value.</summary>
    private const int MaximumTextLength = 4096;

    /// <summary>Resolves a named classic memory area.</summary>
    /// <param name="name">The area name.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <returns>The wire area.</returns>
    /// <exception cref="ArgumentException">The area name or DB number is invalid.</exception>
    internal static S7MemoryArea ParseArea(string name, ushort dbNumber)
    {
        if (string.IsNullOrWhiteSpace(name)
            || !Enum.TryParse<S7MemoryArea>(name, ignoreCase: true, out var area)
            || !string.Equals(name, area.ToString(), StringComparison.OrdinalIgnoreCase)
            || area == S7MemoryArea.None)
        {
            throw new ArgumentException($"Unknown memory area '{name}'.", nameof(name));
        }

        if (area != S7MemoryArea.DataBlock && dbNumber != 0)
        {
            throw new ArgumentException("Only a data-block area can specify a DB number.", nameof(dbNumber));
        }

        return area;
    }

    /// <summary>Parses a configured or live symbolic value.</summary>
    /// <param name="type">The S7CommPlus scalar type name.</param>
    /// <param name="text">The text to convert.</param>
    /// <returns>The typed wire value.</returns>
    /// <exception cref="ArgumentException">The type is unsupported or the text is too long.</exception>
    internal static S7SymbolicValue ParseTag(string type, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.Equals(type, "String", StringComparison.OrdinalIgnoreCase))
        {
            return new(S7SymbolicDataType.WString, text);
        }

        if (!Enum.TryParse<S7SymbolicDataType>(type, ignoreCase: true, out var dataType)
            || !string.Equals(type, dataType.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Unknown symbolic type '{type}'.", nameof(type));
        }

        var culture = CultureInfo.InvariantCulture;
        object value = dataType switch
        {
            S7SymbolicDataType.Bool => bool.Parse(text),
            S7SymbolicDataType.USInt or S7SymbolicDataType.Byte => byte.Parse(text, culture),
            S7SymbolicDataType.SInt => sbyte.Parse(text, culture),
            S7SymbolicDataType.UInt or S7SymbolicDataType.Word => ushort.Parse(text, culture),
            S7SymbolicDataType.Int => short.Parse(text, culture),
            S7SymbolicDataType.UDInt or S7SymbolicDataType.DWord => uint.Parse(text, culture),
            S7SymbolicDataType.DInt => int.Parse(text, culture),
            S7SymbolicDataType.ULInt or S7SymbolicDataType.LWord => ulong.Parse(text, culture),
            S7SymbolicDataType.LInt => long.Parse(text, culture),
            S7SymbolicDataType.Real => float.Parse(text, culture),
            S7SymbolicDataType.LReal => double.Parse(text, culture),
            S7SymbolicDataType.WString when text.Length <= MaximumTextLength => text,
            S7SymbolicDataType.WString => throw new ArgumentException("The symbolic string is too long.", nameof(text)),
            _ => throw new ArgumentException($"The simulator does not support the symbolic type '{type}'.", nameof(type)),
        };

        return new(dataType, value);
    }
}
