// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using IoT.Driver.S7PlcRx.Simulator.Symbolic;
using IoT.Driver.S7PlcRx.Symbolic;
using TwinCAT.Ads.TypeSystem;
using TwinCAT.TypeSystem;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Reads compatible scalar members from fresh ADS structure notifications.</summary>
internal sealed partial class BeckhoffAdsSymbolSource
{
    /// <summary>Bounds how long an unchanged notification can serve subsequent reads.</summary>
    private static readonly TimeSpan StructureSnapshotMaxAge = TimeSpan.FromSeconds(1);

    /// <summary>Decodes fixed-width Beckhoff values using the ADS byte order.</summary>
    /// <param name="type">The declared S7 value type.</param>
    /// <param name="bytes">The validated ADS member buffer.</param>
    /// <returns>The decoded scalar, or null when a typed ADS read is needed.</returns>
    internal static object? DecodeSnapshotScalar(S7SymbolicDataType type, ReadOnlySpan<byte> bytes) => bytes.Length <= sizeof(ushort)
        ? DecodeShortSnapshotScalar(type, bytes)
        : DecodeWideSnapshotScalar(type, bytes);

    /// <summary>Locates a member using the actual ADS index group, offset and size.</summary>
    /// <param name="structure">The subscribed ADS structure.</param>
    /// <param name="member">The ADS leaf.</param>
    /// <param name="snapshot">The raw bytes received for the structure.</param>
    /// <param name="bytes">The part of the snapshot occupied by the member.</param>
    /// <returns>Whether both addresses describe the same contiguous memory region.</returns>
    private static bool TryGetMemberBytes(ISymbol structure, ISymbol member, byte[] snapshot, out ReadOnlySpan<byte> bytes)
    {
        bytes = default;
        if (structure is not IAdsSymbol parentAddress || member is not IAdsSymbol memberAddress
            || parentAddress.IndexGroup != memberAddress.IndexGroup || structure.ByteSize != snapshot.Length)
        {
            return false;
        }

        var offset = (long)memberAddress.IndexOffset - parentAddress.IndexOffset;
        var size = member.ByteSize;
        if (offset < 0 || size <= 0 || offset > snapshot.Length - size)
        {
            return false;
        }

        bytes = snapshot.AsSpan((int)offset, size);
        return true;
    }

    /// <summary>Decodes single-byte and two-byte Beckhoff values.</summary>
    /// <param name="type">The declared S7 value type.</param>
    /// <param name="bytes">The validated ADS member buffer.</param>
    /// <returns>The decoded scalar, or null when a typed ADS read is needed.</returns>
    private static object? DecodeShortSnapshotScalar(S7SymbolicDataType type, ReadOnlySpan<byte> bytes) => (type, bytes.Length) switch
    {
        (S7SymbolicDataType.Bool, sizeof(byte)) when bytes[0] <= 1 => bytes[0] == 1,
        (S7SymbolicDataType.Byte or S7SymbolicDataType.USInt, sizeof(byte)) => bytes[0],
        (S7SymbolicDataType.SInt, sizeof(sbyte)) => unchecked((sbyte)bytes[0]),
        (S7SymbolicDataType.Int, sizeof(short)) => BinaryPrimitives.ReadInt16LittleEndian(bytes),
        (S7SymbolicDataType.Word or S7SymbolicDataType.UInt, sizeof(ushort)) => BinaryPrimitives.ReadUInt16LittleEndian(bytes),
        _ => null,
    };

    /// <summary>Decodes wide fixed-width Beckhoff values.</summary>
    /// <param name="type">The declared S7 value type.</param>
    /// <param name="bytes">The validated ADS member buffer.</param>
    /// <returns>The decoded scalar, or null for an incompatible size or type.</returns>
    private static object? DecodeWideSnapshotScalar(S7SymbolicDataType type, ReadOnlySpan<byte> bytes) => (type, bytes.Length) switch
    {
        (S7SymbolicDataType.DInt, sizeof(int)) => BinaryPrimitives.ReadInt32LittleEndian(bytes),
        (S7SymbolicDataType.DWord or S7SymbolicDataType.UDInt, sizeof(uint)) => BinaryPrimitives.ReadUInt32LittleEndian(bytes),
        (S7SymbolicDataType.Real, sizeof(float)) => BinaryPrimitives.ReadSingleLittleEndian(bytes),
        (S7SymbolicDataType.LInt, sizeof(long)) => BinaryPrimitives.ReadInt64LittleEndian(bytes),
        (S7SymbolicDataType.LWord or S7SymbolicDataType.ULInt, sizeof(ulong)) => BinaryPrimitives.ReadUInt64LittleEndian(bytes),
        (S7SymbolicDataType.LReal, sizeof(double)) => BinaryPrimitives.ReadDoubleLittleEndian(bytes),
        _ => null,
    };

    /// <summary>Reads a scalar member when the structure snapshot and ADS layout can be verified.</summary>
    /// <param name="native">The current ADS metadata for the leaf.</param>
    /// <param name="symbol">The configured simulator symbol.</param>
    /// <param name="value">The value decoded from the notification.</param>
    /// <returns>Whether to use the notification instead of reading the leaf directly.</returns>
    private bool TryReadStructureMember(ISymbol native, SimulatorSymbol symbol, [NotNullWhen(true)] out S7SymbolicValue? value)
    {
        value = null;
        if (!SimulatorDataSources.IsDescendant(symbol.AdsSymbol, _settings.SubscriptionRoot) || GetStructureSnapshot() is not { } snapshot)
        {
            return false;
        }

        var age = _timeProvider.GetUtcNow() - snapshot.ReceivedAt;
        if (age < TimeSpan.Zero || age > StructureSnapshotMaxAge || !TryGetMemberBytes(snapshot.Symbol, native, snapshot.Data, out var bytes))
        {
            return false;
        }

        var dataType = symbol.Value.DataType;
        var scalar = DecodeSnapshotScalar(dataType, bytes);
        if (scalar is null)
        {
            return false;
        }

        value = new(dataType, scalar);
        return true;
    }
}
