// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Symbolic;
using IoT.Driver.S7PlcRx.Symbolic.Protocol;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Implements scalar simulator request and response operations.</summary>
public sealed partial class S7PlusSimulatorServer
{
    /// <summary>The two-byte wire field width.</summary>
    private const int WireWordBytes = 2;

    /// <summary>The four-byte wire field width.</summary>
    private const int WireDWordBytes = 4;

    /// <summary>The attribute descriptor width and program object identifier.</summary>
    private const int WireDescriptorBytes = 3;

    /// <summary>The session identifier and flag width.</summary>
    private const int WireSessionHeaderBytes = 5;

    /// <summary>The maximum simulator batch length.</summary>
    private const int WireMaximumBatch = 1024;

    /// <summary>The maximum symbolic address field count.</summary>
    private const int WireMaximumAddressFields = 65;

    /// <summary>The request qualifier identifier.</summary>
    private const uint WireQualifierId = 1256;

    /// <summary>The controller session object class.</summary>
    private const uint WireSessionClass = 287;

    /// <summary>The session version attribute identifier.</summary>
    private const uint WireSessionVersion = 306;

    /// <summary>The effective access protection attribute.</summary>
    private const uint WireProtectionAttribute = 1842;

    /// <summary>The root object identifier.</summary>
    private const uint WireRootObject = 201;

    /// <summary>The system resource-limit subarea.</summary>
    private const uint WireLimitsSubArea = 1037;

    /// <summary>The advertised read and write batch limit.</summary>
    private const uint WireBatchLimit = 20;

    /// <summary>The data block actual-value subarea.</summary>
    private const uint WireDbSubArea = 2550;

    /// <summary>The maximum declared STRING capacity.</summary>
    private const int WireMaximumNarrowString = 254;

    /// <summary>The maximum declared WSTRING capacity.</summary>
    private const int WireMaximumWideString = 4096;

    /// <summary>Decodes a bounded set of native symbolic addresses.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <returns>The native access addresses.</returns>
    /// <exception cref="InvalidDataException">A request bound is invalid.</exception>
    private static S7SymbolicAddress[] ReadAddresses(PlusReader reader)
    {
        var count = reader.VarUInt32();
        if (count > WireMaximumBatch)
        {
            throw new InvalidDataException("Simulator batch limit exceeded.");
        }

        _ = reader.VarUInt32();
        var addresses = new S7SymbolicAddress[count];
        for (var i = 0; i < addresses.Length; i++)
        {
            var crc = reader.VarUInt32();
            var area = reader.VarUInt32();
            var fields = reader.VarUInt32();
            if (fields is 0 or > WireMaximumAddressFields)
            {
                throw new InvalidDataException("Invalid symbolic address length.");
            }

            var sub = reader.VarUInt32();
            var ids = new uint[fields - 1];
            for (var id = 0; id < ids.Length; id++)
            {
                ids[id] = reader.VarUInt32();
            }

            addresses[i] = new(area, sub, ids, crc);
        }

        return addresses;
    }

    /// <summary>Validates and skips the fixed request qualifier.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <exception cref="InvalidDataException">The qualifier is malformed.</exception>
    private static void SkipQualifier(PlusReader reader)
    {
        if (reader.UInt32() != WireQualifierId)
        {
            throw new InvalidDataException("Invalid qualifier.");
        }

        for (var i = 0; i < WireDescriptorBytes; i++)
        {
            _ = reader.VarUInt32();
            _ = S7SymbolicValue.ReadFrom(reader);
        }

        if (reader.Byte() != 0)
        {
            throw new InvalidDataException("Invalid qualifier terminator.");
        }
    }

    /// <summary>Builds the two-container session allocation response.</summary>
    /// <param name="body">The response body writer.</param>
    private static void RespondAllocate(PlusWriter body)
    {
        body.Byte(0);
        body.Byte(WireWordBytes);
        body.VarUInt32(0x100001);
        body.VarUInt32(0x100002);
        var session = new PlusObject(0x100001, WireSessionClass);
        session.Attributes.Add(WireSessionVersion, new(S7SymbolicDataType.UDInt, 1U));
        session.WriteTo(body);
        body.UInt32(0);
    }

    /// <summary>Returns the unprotected simulator session attribute.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <param name="sequence">The correlation sequence.</param>
    /// <param name="body">The response body writer.</param>
    private static void RespondAttribute(PlusReader reader, ushort sequence, PlusWriter body)
    {
        reader.Skip(WireDWordBytes + WireDescriptorBytes);
        var attribute = reader.VarUInt32();
        SkipQualifier(reader);
        reader.Skip(WireWordBytes);
        var integrity = reader.VarUInt32();
        body.Byte(0);
        body.Byte(1);
        new S7SymbolicValue(S7SymbolicDataType.UDInt, attribute == WireProtectionAttribute ? 1U : 0U).WriteTo(body);
        body.VarUInt32(sequence + integrity);
        body.UInt32(0);
    }

    /// <summary>Acknowledges session deletion with its correlation integrity.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <param name="sequence">The correlation sequence.</param>
    /// <param name="body">The response body writer.</param>
    private static void RespondDelete(PlusReader reader, ushort sequence, PlusWriter body)
    {
        var deleted = reader.UInt32();
        reader.Skip(1);
        SkipQualifier(reader);
        var integrity = reader.VarUInt32();
        body.Byte(0);
        body.UInt32(deleted);
        body.VarUInt32(sequence + integrity);
        body.UInt32(0);
    }

    /// <summary>Dispatches and correlates one ordinary session request.</summary>
    /// <param name="stream">The encrypted application stream.</param>
    /// <param name="message">The decoded request message.</param>
    /// <param name="token">Cancellation for the response send.</param>
    /// <returns>The response send operation.</returns>
    /// <exception cref="InvalidDataException">The request marker is invalid.</exception>
    private async Task RespondAsync(Stream stream, PlusMessage message, CancellationToken token)
    {
        var reader = new PlusReader(message.Payload);
        if (reader.Byte() != 0x31)
        {
            throw new InvalidDataException("Expected S7Plus request.");
        }

        reader.Skip(WireWordBytes);
        var function = reader.UInt16();
        reader.Skip(WireWordBytes);
        var sequence = reader.UInt16();
        reader.Skip(WireSessionHeaderBytes);
        var body = new PlusWriter();
        switch (function)
        {
            case 0x04ca when message.Version == 1:
            {
                RespondAllocate(body);
                break;
            }

            case 0x0542:
            {
                await RespondWriteAsync(reader, sequence, body, token).ConfigureAwait(false);
                break;
            }

            case 0x054c:
            {
                await RespondReadAsync(reader, sequence, body, token).ConfigureAwait(false);
                break;
            }

            case 0x0586:
            {
                RespondAttribute(reader, sequence, body);
                break;
            }

            case 0x04bb:
            {
                RespondExplore(reader, sequence, body);
                break;
            }

            case 0x04d4:
            {
                RespondDelete(reader, sequence, body);
                break;
            }

            default:
            {
                body.VarUInt64(0x100000004UL);
                body.UInt32(0);
                break;
            }
        }

        await SendResponseAsync(stream, message.Version, function, sequence, body, token).ConfigureAwait(false);
    }

    /// <summary>Builds an indexed value and error response for a read batch.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <param name="sequence">The correlation sequence.</param>
    /// <param name="body">The response body writer.</param>
    /// <param name="token">Cancellation for backend operations.</param>
    /// <returns>The read response operation.</returns>
    private async Task RespondReadAsync(PlusReader reader, ushort sequence, PlusWriter body, CancellationToken token)
    {
        reader.Skip(WireDWordBytes);
        var addresses = ReadAddresses(reader);
        SkipQualifier(reader);
        var integrity = reader.VarUInt32();
        body.Byte(0);
        var failures = new List<uint>();
        for (var i = 0; i < addresses.Length; i++)
        {
            S7SymbolicValue? value;
            try
            {
                value = await ReadWireValueAsync(addresses[i], token).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is IOException or ArgumentException or InvalidOperationException or InvalidCastException)
            {
                value = null;
            }

            if (value is null)
            {
                failures.Add((uint)i + 1);
            }
            else
            {
                body.VarUInt32((uint)i + 1);
                value.WriteTo(body);
            }
        }

        body.Byte(0);
        foreach (var failure in failures)
        {
            body.VarUInt32(failure);
            body.VarUInt64(0x100000005UL);
        }

        body.Byte(0);
        body.VarUInt32(sequence + integrity);
        body.UInt32(0);
    }

    /// <summary>Applies scalar writes and records individual item failures.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <param name="sequence">The correlation sequence.</param>
    /// <param name="body">The response body writer.</param>
    /// <param name="token">Cancellation for backend operations.</param>
    /// <returns>The write response operation.</returns>
    /// <exception cref="InvalidDataException">A write item index is invalid.</exception>
    private async Task RespondWriteAsync(PlusReader reader, ushort sequence, PlusWriter body, CancellationToken token)
    {
        var target = reader.UInt32();
        if (target != 0)
        {
            // The initial session-version echo is intentionally outside integrity sequencing.
            body.Byte(0);
            body.Byte(0);
            body.UInt32(0);
            return;
        }

        var addresses = ReadAddresses(reader);
        var values = new Dictionary<uint, S7SymbolicValue>();
        uint index;
        while ((index = reader.VarUInt32()) != 0)
        {
            if (index > addresses.Length || !values.TryAdd(index, S7SymbolicValue.ReadFrom(reader)))
            {
                throw new InvalidDataException("Invalid write index.");
            }
        }

        SkipQualifier(reader);
        var integrity = reader.VarUInt32();
        body.Byte(0);
        for (var i = 0; i < addresses.Length; i++)
        {
            var error = await WriteWireValueAsync(addresses[i], values.GetValueOrDefault((uint)i + 1), token).ConfigureAwait(false);
            if (error == 0)
            {
                continue;
            }

            body.VarUInt32((uint)i + 1);
            body.VarUInt64(error);
        }

        body.Byte(0);
        body.VarUInt32(sequence + integrity);
        body.UInt32(0);
    }

    /// <summary>Reads native metadata or a configured scalar from its value source.</summary>
    /// <param name="address">The native symbolic address.</param>
    /// <param name="token">Cancellation for backend operations.</param>
    /// <returns>The encoded value, or null for an unknown address.</returns>
    private async ValueTask<S7SymbolicValue?> ReadWireValueAsync(S7SymbolicAddress address, CancellationToken token)
    {
        if (address.AccessArea == WireRootObject && address.SubArea == WireLimitsSubArea)
        {
            return new(S7SymbolicDataType.UDInt, WireBatchLimit);
        }

        if (address.SubArea == WireDbSubArea && address.LocalIds is [1] && _rootTypes.TryGetValue(address.AccessArea, out var typeId))
        {
            return new(S7SymbolicDataType.RID, typeId);
        }

        if (!_addresses.TryGetValue(AddressKey(address), out var entry))
        {
            return null;
        }

        var symbol = await ReadSymbolAsync(entry.Symbol.Path, token).ConfigureAwait(false);
        return entry.StringLength != 0
            ? S7SymbolicTypeConversion.FromClr((string)symbol.Value.Value!, SoftType(entry), entry.StringLength)
            : symbol.Value;
    }

    /// <summary>Applies one native write while preserving per-item error results.</summary>
    /// <param name="address">The native symbolic address.</param>
    /// <param name="value">The incoming wire value.</param>
    /// <param name="token">Cancellation for backend operations.</param>
    /// <returns>Zero on success, or an unsupported-address or invalid-value code.</returns>
    private async ValueTask<ulong> WriteWireValueAsync(S7SymbolicAddress address, S7SymbolicValue? value, CancellationToken token)
    {
        if (!_addresses.TryGetValue(AddressKey(address), out var entry) || value is null)
        {
            return 0x100000005UL;
        }

        try
        {
            var type = entry.Symbol.Value.DataType;
            if (entry.StringLength != 0 && (value.Flags != 0 || value.DataType != type))
            {
                value = new(type, S7SymbolicTypeConversion.ToClr<string>(value, SoftType(entry)));
            }

            await WriteAsync(entry.Symbol.Path, value, token).ConfigureAwait(false);
            return 0;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or InvalidCastException or IOException)
        {
            return 0x100000006UL;
        }
    }

    /// <summary>Returns configured data-block roots or scalar type metadata.</summary>
    /// <param name="reader">The request body reader.</param>
    /// <param name="sequence">The correlation sequence.</param>
    /// <param name="body">The response body writer.</param>
    /// <exception cref="InvalidDataException">Too many attributes were requested.</exception>
    private void RespondExplore(PlusReader reader, ushort sequence, PlusWriter body)
    {
        var id = reader.UInt32();
        _ = reader.VarUInt32();
        reader.Skip(WireDWordBytes);
        var count = reader.VarUInt32();
        if (count > WireMaximumBatch)
        {
            throw new InvalidDataException("Too many explore attributes.");
        }

        for (var i = 0; i < count; i++)
        {
            _ = reader.VarUInt32();
        }

        var integrity = reader.VarUInt32();
        body.Byte(0);
        body.UInt32(id);
        body.VarUInt32(sequence + integrity);
        if (id == WireDescriptorBytes)
        {
            foreach (var root in _roots)
            {
                root.WriteTo(body);
            }
        }
        else if (_types.TryGetValue(id, out var type))
        {
            type.WriteTo(body);
        }

        body.UInt32(0);
    }
}
