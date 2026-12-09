// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Simulator.Symbolic;
using IoT.Driver.S7PlcRx.Symbolic;
using TwinCAT.TypeSystem;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Validates compatible PLC scalar layouts and values.</summary>
internal sealed partial class BeckhoffAdsSymbolSource
{
    /// <summary>Gets the required native scalar layout.</summary>
    /// <param name="symbol">The configured tag.</param>
    /// <returns>The PLC name, CLR type and byte size.</returns>
    /// <exception cref="InvalidDataException">The configured scalar datatype is unsupported.</exception>
    private static (string Name, Type Type, int Size) Layout(SimulatorSymbol symbol) => symbol.Value.DataType switch
    {
        S7SymbolicDataType.Bool => ("BOOL", typeof(bool), sizeof(bool)),
        S7SymbolicDataType.USInt => ("USINT", typeof(byte), sizeof(byte)),
        S7SymbolicDataType.Byte => ("BYTE", typeof(byte), sizeof(byte)),
        S7SymbolicDataType.SInt => ("SINT", typeof(sbyte), sizeof(sbyte)),
        S7SymbolicDataType.UInt => ("UINT", typeof(ushort), sizeof(ushort)),
        S7SymbolicDataType.Word => ("WORD", typeof(ushort), sizeof(ushort)),
        S7SymbolicDataType.Int => ("INT", typeof(short), sizeof(short)),
        S7SymbolicDataType.UDInt => ("UDINT", typeof(uint), sizeof(uint)),
        S7SymbolicDataType.DWord => ("DWORD", typeof(uint), sizeof(uint)),
        S7SymbolicDataType.DInt => ("DINT", typeof(int), sizeof(int)),
        S7SymbolicDataType.ULInt => ("ULINT", typeof(ulong), sizeof(ulong)),
        S7SymbolicDataType.LWord => ("LWORD", typeof(ulong), sizeof(ulong)),
        S7SymbolicDataType.LInt => ("LINT", typeof(long), sizeof(long)),
        S7SymbolicDataType.Real => ("REAL", typeof(float), sizeof(float)),
        S7SymbolicDataType.LReal => ("LREAL", typeof(double), sizeof(double)),
        S7SymbolicDataType.WString => (symbol.IsNarrowString ? "STRING" : "WSTRING", typeof(string), 0),
        _ => throw new InvalidDataException($"ADS mapping does not support '{symbol.Value.DataType}'."),
    };

    /// <summary>Checks native metadata before accessing a mapped tag.</summary>
    /// <param name="symbol">The configured tag.</param>
    /// <param name="native">The native PLC metadata.</param>
    /// <exception cref="InvalidDataException">The PLC scalar type or size is incompatible.</exception>
    private static void ValidateType(SimulatorSymbol symbol, ISymbol native)
    {
        var layout = Layout(symbol);
        var name = native.TypeName.Split('(')[0].Trim();
        if (symbol.Value.Flags != 0 || native.IsBitType || !string.Equals(name, layout.Name, StringComparison.OrdinalIgnoreCase)
            || (layout.Size != 0 && native.ByteSize != layout.Size))
        {
            throw new InvalidDataException($"ADS type '{native.TypeName}' ({native.ByteSize} bytes) is incompatible with configured '{layout.Name}'. Map a scalar of the same PLC datatype.");
        }

        if (layout.Size == 0 && native.DataType is not IStringType)
        {
            throw new InvalidDataException("ADS string metadata could not be resolved; the string capacity and encoding are required.");
        }
    }

    /// <summary>Checks exact CLR representation and string capacity.</summary>
    /// <param name="symbol">The configured tag.</param>
    /// <param name="native">The native PLC metadata.</param>
    /// <param name="value">The transferred value.</param>
    /// <exception cref="InvalidDataException">The value cannot be represented without loss.</exception>
    private static void ValidateValue(SimulatorSymbol symbol, ISymbol native, object? value)
    {
        if (value is null || value.GetType() != Layout(symbol).Type)
        {
            throw new InvalidDataException("The ADS value does not match the configured CLR scalar representation.");
        }

        if (value is not string text)
        {
            return;
        }

        var stringType = (IStringType)native.DataType!;
        var encoding = stringType.Encoding;
        var encoded = encoding.GetBytes(text);
        var maximum = symbol.StringLength ?? (symbol.IsNarrowString ? MaximumNarrowStringLength : MaximumWideStringLength);
        if (text.Contains('\0', StringComparison.Ordinal) || text.Length > maximum
            || encoded.Length + encoding.GetByteCount("\0") > native.ByteSize
            || !string.Equals(encoding.GetString(encoded), text, StringComparison.Ordinal))
        {
            throw new InvalidDataException("The text exceeds the configured or ADS string capacity, contains a null character, or cannot be represented in the PLC encoding.");
        }
    }
}
