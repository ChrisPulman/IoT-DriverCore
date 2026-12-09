// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Security.Authentication;
using IoT.Driver.S7PlcRx.Symbolic;
using IoT.Driver.S7PlcRx.Symbolic.Protocol;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Encodes simulator messages and symbolic declarations.</summary>
public sealed partial class S7PlusSimulatorServer
{
    /// <summary>The maximum assembled request body size.</summary>
    private const int MaximumMessageBytes = 1024 * 1024;

    /// <summary>The maximum S7Plus fragment payload.</summary>
    private const int MaximumFragmentBytes = 986;

    /// <summary>Identifies client-local errors that terminate a single session.</summary>
    /// <param name="exception">The failed session operation.</param>
    /// <returns>Whether the failure is isolated from the accept loop.</returns>
    private static bool IsSessionFailure(Exception exception) =>
        exception is IOException or SocketException or AuthenticationException or OperationCanceledException
        or ObjectDisposedException or ArgumentException or InvalidOperationException;

    /// <summary>Normalizes quoted scalar path components.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <returns>The canonical quoted scalar path.</returns>
    /// <exception cref="ArgumentException">The symbolic path is invalid.</exception>
    private static string Canonical(string path)
    {
        var parts = S7SymbolPath.Parse(path);
        var names = new string[parts.Length];
        for (var index = 0; index < parts.Length; index++)
        {
            names[index] = QuoteName(parts[index].Name) + (parts[index].Indices.Length == 0 ? string.Empty : $"[{string.Join(',', parts[index].Indices)}]");
        }

        return string.Join('.', names);
    }

    /// <summary>Quotes one symbolic name with escaped embedded quotes.</summary>
    /// <param name="name">The unquoted member name.</param>
    /// <returns>The quoted symbolic name.</returns>
    private static string QuoteName(string name) => $"\"{name.Replace("\"", "\"\"")}\"";

    /// <summary>Clones and validates a value through the shared wire codec.</summary>
    /// <param name="value">The source value.</param>
    /// <returns>A detached value snapshot.</returns>
    private static S7SymbolicValue Clone(S7SymbolicValue value)
    {
        var writer = new PlusWriter();
        value.WriteTo(writer);
        return S7SymbolicValue.ReadFrom(new(writer.ToArray()));
    }

    /// <summary>Maps a supported wire scalar to its PLC declaration type.</summary>
    /// <param name="type">The wire datatype.</param>
    /// <returns>The PLC soft datatype identifier.</returns>
    /// <exception cref="NotSupportedException">The scalar type is unsupported.</exception>
    private static uint SoftType(S7SymbolicDataType type) => type switch
    {
        S7SymbolicDataType.Bool => (uint)PlcSoftType.Bool,
        S7SymbolicDataType.Byte => (uint)PlcSoftType.Byte,
        S7SymbolicDataType.Word => (uint)PlcSoftType.Word,
        S7SymbolicDataType.Int => (uint)PlcSoftType.Int,
        S7SymbolicDataType.DWord => (uint)PlcSoftType.DWord,
        S7SymbolicDataType.DInt => (uint)PlcSoftType.DInt,
        S7SymbolicDataType.Real => (uint)PlcSoftType.Real,
        S7SymbolicDataType.LReal => (uint)PlcSoftType.LReal,
        S7SymbolicDataType.ULInt => (uint)PlcSoftType.ULInt,
        S7SymbolicDataType.LInt => (uint)PlcSoftType.LInt,
        S7SymbolicDataType.LWord => (uint)PlcSoftType.LWord,
        S7SymbolicDataType.USInt => (uint)PlcSoftType.USInt,
        S7SymbolicDataType.UInt => (uint)PlcSoftType.UInt,
        S7SymbolicDataType.UDInt => (uint)PlcSoftType.UDInt,
        S7SymbolicDataType.SInt => (uint)PlcSoftType.SInt,
        S7SymbolicDataType.WString => (uint)PlcSoftType.WString,
        _ => throw new NotSupportedException($"The simulator does not support scalar datatype {type}."),
    };

    /// <summary>Maps a configured value to its PLC declaration type.</summary>
    /// <param name="entry">The configured store entry.</param>
    /// <returns>The PLC soft datatype identifier.</returns>
    private static uint SoftType(Entry entry) => entry.Symbol.IsNarrowString ? (uint)PlcSoftType.String : SoftType(entry.Value.DataType);

    /// <summary>Gets the string capacity declared for a scalar.</summary>
    /// <param name="symbol">The symbol declaration.</param>
    /// <returns>The string capacity, or zero for a non-string.</returns>
    /// <exception cref="ArgumentException">The type cannot use the requested capacity.</exception>
    private static int GetStringLength(SimulatorSymbol symbol)
    {
        var stringLimit = symbol.IsNarrowString ? WireMaximumNarrowString : WireMaximumWideString;
        var maximum = symbol.Value.DataType == S7SymbolicDataType.WString ? stringLimit : 0;
        if (maximum == 0 && symbol.IsNarrowString)
        {
            throw new ArgumentException("The native STRING representation requires a text scalar.", nameof(symbol));
        }

        if (symbol.StringLength is int size && (size <= 0 || size > maximum))
        {
            throw new ArgumentException($"Invalid string capacity for symbol '{symbol.Path}'.", nameof(symbol));
        }

        return symbol.StringLength ?? maximum;
    }

    /// <summary>Validates a text scalar before adding it to the store.</summary>
    /// <param name="value">The requested scalar.</param>
    /// <param name="capacity">The declared string capacity, or zero for a non-string.</param>
    /// <param name="narrow">Whether the declaration uses the PLC STRING representation.</param>
    /// <exception cref="ArgumentException">The text exceeds the capacity or character range.</exception>
    private static void ValidateStringValue(S7SymbolicValue value, int capacity, bool narrow)
    {
        if (capacity == 0)
        {
            return;
        }

        if (value.Value is not string text || text.Length > capacity)
        {
            throw new ArgumentException($"The string value must fit within {capacity} characters.", nameof(value));
        }

        if (narrow && text.AsSpan().IndexOfAnyExceptInRange(char.MinValue, (char)byte.MaxValue) >= 0)
        {
            throw new ArgumentException("A PLC STRING can contain only Latin-1 characters.", nameof(value));
        }
    }

    /// <summary>Constructs the store key for a native symbolic address.</summary>
    /// <param name="address">The native access address.</param>
    /// <returns>The canonical address key.</returns>
    private static string AddressKey(S7SymbolicAddress address) => $"{address.AccessArea}:{address.SubArea}:{string.Join(',', address.LocalIds)}";

    /// <summary>Reassembles a bounded S7Plus message from framed fragments.</summary>
    /// <param name="stream">The plaintext application stream.</param>
    /// <param name="token">Cancellation for message input.</param>
    /// <returns>The reassembled protocol message.</returns>
    /// <exception cref="InvalidDataException">The frame or size is invalid.</exception>
    private static async Task<PlusMessage> ReadMessageAsync(Stream stream, CancellationToken token)
    {
        await using var payload = new MemoryStream();
        byte? version = null;
        while (true)
        {
            var header = new byte[WireDWordBytes];
            await stream.ReadExactlyAsync(header, token).ConfigureAwait(false);
            version ??= header[1];
            if (header[0] != 0x72 || header[1] != version)
            {
                throw new InvalidDataException("Invalid S7Plus fragment.");
            }

            var count = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(WireWordBytes));
            if (count == 0)
            {
                if (payload.Length == 0)
                {
                    throw new InvalidDataException("Empty S7Plus message.");
                }

                return new(version.Value, payload.ToArray());
            }

            if (payload.Length + count > MaximumMessageBytes)
            {
                throw new InvalidDataException("Simulator message limit exceeded.");
            }

            var chunk = new byte[count];
            await stream.ReadExactlyAsync(chunk, token).ConfigureAwait(false);
            payload.Write(chunk);
        }
    }

    /// <summary>Encodes and sends a correlated response using bounded fragments.</summary>
    /// <param name="stream">The plaintext application stream.</param>
    /// <param name="version">The protocol version.</param>
    /// <param name="function">The operation function.</param>
    /// <param name="sequence">The correlation sequence.</param>
    /// <param name="body">The encoded response body.</param>
    /// <param name="token">Cancellation for output.</param>
    /// <returns>The message send operation.</returns>
    private static async Task SendResponseAsync(Stream stream, byte version, ushort function, ushort sequence, PlusWriter body, CancellationToken token)
    {
        var writer = new PlusWriter();
        writer.Byte(0x32);
        writer.UInt16(0);
        writer.UInt16(function);
        writer.UInt16(0);
        writer.UInt16(sequence);
        writer.Byte(0x34);
        writer.Bytes(body.ToArray());
        var payload = writer.ToArray();
        for (var offset = 0; offset < payload.Length;)
        {
            var count = Math.Min(MaximumFragmentBytes, payload.Length - offset);
            var fragment = new byte[count + WireDWordBytes];
            fragment[0] = 0x72;
            fragment[1] = version;
            BinaryPrimitives.WriteUInt16BigEndian(fragment.AsSpan(WireWordBytes), (ushort)count);
            payload.AsSpan(offset, count).CopyTo(fragment.AsSpan(WireDWordBytes));
            await stream.WriteAsync(fragment, token).ConfigureAwait(false);
            offset += count;
        }

        await stream.WriteAsync(new byte[] { 0x72, version, 0, 0 }, token).ConfigureAwait(false);
    }
}
