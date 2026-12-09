// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Produces browse metadata for simulated scalar and nested declarations.</summary>
public sealed partial class S7PlusSimulatorServer
{
    /// <summary>The native member header and extended scalar detail size.</summary>
    private const int MemberHeaderBytes = 12;

    /// <summary>The native member soft datatype byte offset.</summary>
    private const int MemberTypeOffset = 8;

    /// <summary>The native member flags offset.</summary>
    private const int MemberFlagsOffset = 9;

    /// <summary>The opaque tail of a nested type relation.</summary>
    private const int RelationTailBytes = 16;

    /// <summary>Appends one member's declaration to a type metadata stream.</summary>
    /// <param name="child">The member declaration.</param>
    /// <param name="relation">The nested type relation, or zero for a scalar.</param>
    /// <param name="local">The local member identifier.</param>
    /// <param name="metadata">The growing native type description.</param>
    private static void AppendMemberMetadata(Node child, uint relation, uint local, List<byte> metadata)
    {
        var array = child.Elements.Count != 0;
        var scalar = child.ElementShape?.Entry ?? child.Entry;
        var header = new byte[MemberHeaderBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(header, local);
        header[MemberTypeOffset] = (byte)(scalar is { } leaf ? SoftType(leaf) : (uint)PlcSoftType.Struct);
        var stringLength = scalar?.StringLength ?? 0;
        var kind = MemberKind(array, relation, stringLength);

        var flags = MemberFlags(kind, scalar);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(MemberFlagsOffset), flags);
        metadata.AddRange(header);
        if (array)
        {
            AppendArrayMetadata(child, relation, stringLength, metadata);
            return;
        }

        if (relation != 0)
        {
            metadata.AddRange(new byte[MemberHeaderBytes]);
            var link = new byte[WireDWordBytes];
            BinaryPrimitives.WriteUInt32LittleEndian(link, relation);
            metadata.AddRange(link);
            metadata.AddRange(new byte[RelationTailBytes]);
            return;
        }

        if (stringLength != 0)
        {
            var details = new byte[MemberHeaderBytes];
            BinaryPrimitives.WriteUInt16LittleEndian(details, (ushort)stringLength);
            metadata.AddRange(details);
            return;
        }

        metadata.AddRange(new byte[WireDWordBytes]);
    }

    /// <summary>Combines descriptor and access flags.</summary>
    /// <param name="kind">The descriptor flags.</param>
    /// <param name="entry">The optional scalar declaration.</param>
    /// <returns>The member flags.</returns>
    private static ushort MemberFlags(int kind, Entry? entry) => (ushort)(kind | 0x280 | (entry?.Symbol.IsReadOnly == true ? 0x400 : 0));

    /// <summary>Selects the native descriptor kind.</summary>
    /// <param name="array">Whether the member is indexed.</param>
    /// <param name="relation">The optional structure relation.</param>
    /// <param name="stringLength">The string capacity.</param>
    /// <returns>The descriptor kind flags.</returns>
    private static int MemberKind(bool array, uint relation, int stringLength)
    {
        if (array)
        {
            return relation == 0 ? 0xa000 : 0xd000;
        }

        if (relation != 0)
        {
            return 0xc000;
        }

        return stringLength != 0 ? 0x2000 : 0x8000;
    }

    /// <summary>Appends bounds and the optional shared structure relation.</summary>
    /// <param name="child">The array declaration.</param>
    /// <param name="relation">The optional structure relation.</param>
    /// <param name="stringLength">The element string capacity.</param>
    /// <param name="metadata">The output stream.</param>
    private static void AppendArrayMetadata(Node child, uint relation, int stringLength, List<byte> metadata)
    {
        var details = new byte[MemberHeaderBytes + sizeof(ulong)];
        BinaryPrimitives.WriteUInt16LittleEndian(details, (ushort)stringLength);
        BinaryPrimitives.WriteInt32LittleEndian(details.AsSpan(MemberHeaderBytes), child.LowerBound);
        BinaryPrimitives.WriteUInt32LittleEndian(details.AsSpan(MemberHeaderBytes + WireDWordBytes), child.ArrayLength);
        metadata.AddRange(details);
        if (relation == 0)
        {
            return;
        }

        metadata.AddRange(new byte[sizeof(ulong)]);
        var link = new byte[WireDWordBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(link, relation);
        metadata.AddRange(link);
        metadata.AddRange(new byte[RelationTailBytes]);
    }
}
