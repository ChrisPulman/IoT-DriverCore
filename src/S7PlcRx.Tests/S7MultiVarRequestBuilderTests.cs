// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using IoT.Driver.S7PlcRx.Core;
using IoT.Driver.S7PlcRx.Enums;

namespace IoT.Driver.S7PlcRx.Tests;

/// <summary>Tests for internal S7MultiVar request building.</summary>
[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
public class S7MultiVarRequestBuilderTests
{
    /// <summary>Maximum number of items that a single S7 request can contain.</summary>
    private const int MaximumRequestItemCount = 255;

    /// <summary>Address increment between successive test items.</summary>
    private const int ItemAddressStride = 2;

    /// <summary>Minimum encoded length of a read-variable request.</summary>
    private const int MinimumReadRequestLength = 31;

    /// <summary>Minimum encoded length of a write-variable request.</summary>
    private const int MinimumWriteRequestLength = 35;

    /// <summary>Gets the compact representation displayed by the debugger.</summary>
    [System.Diagnostics.DebuggerBrowsable(System.Diagnostics.DebuggerBrowsableState.Never)]
    private string DebuggerDisplay
    {
        get => ToString() ?? GetType().Name;
    }

    /// <summary>Ensures a read-var request is built with a valid TPKT header and correct item count.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BuildReadVarRequest_WithSingleItem_ShouldBuildPacket()
    {
        await Assert.That(DebuggerDisplay, Is.Not.Null);
        S7MultiVar.ReadItem[] items = [new(DataType.DataBlock, 1, 0, 1, "T0")];
        var bytes = S7MultiVar.BuildReadVarRequest(items);

        await Assert.That(bytes, Is.Not.Null);
        await Assert.That(bytes.Length, Is.GreaterThanOrEqualTo(MinimumReadRequestLength));

        // TPKT
        await Assert.That(bytes[0], Is.EqualTo(0x03));
        await Assert.That(bytes[1], Is.EqualTo(0x00));
        await Assert.That(bytes[2], Is.EqualTo(0x00));

        // function = Read Var (0x04) and item count
        await Assert.That(bytes[17], Is.EqualTo(0x04));
        await Assert.That(bytes[18], Is.EqualTo(0x01));
    }

    /// <summary>Ensures a write-var request includes a non-zero data section and correct item count.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BuildWriteVarRequest_WithSingleItem_ShouldBuildPacket()
    {
        await Assert.That(DebuggerDisplay, Is.Not.Null);
        S7MultiVar.WriteItem[] items = [new(DataType.DataBlock, 1, 0, 1, 0x02, [0x12, 0x34], "W0")];
        var bytes = S7MultiVar.BuildWriteVarRequest(items);

        await Assert.That(bytes, Is.Not.Null);
        await Assert.That(bytes.Length, Is.GreaterThanOrEqualTo(MinimumWriteRequestLength));

        // TPKT
        await Assert.That(bytes[0], Is.EqualTo(0x03));
        await Assert.That(bytes[1], Is.EqualTo(0x00));
        await Assert.That(bytes[2], Is.EqualTo(0x00));

        // function = Write Var (0x05) and item count
        await Assert.That(bytes[17], Is.EqualTo(0x05));
        await Assert.That(bytes[18], Is.EqualTo(0x01));

        // data length should be non-zero for write
        var dataLen = (bytes[15] << 8) | bytes[16];
        await Assert.That(dataLen, Is.GreaterThan(0));
    }

    /// <summary>Ensures item count constraint is enforced for read requests.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BuildReadVarRequest_WhenMoreThan255Items_ShouldThrow()
    {
        await Assert.That(DebuggerDisplay, Is.Not.Null);
        var items = new List<S7MultiVar.ReadItem>();
        for (var i = 0; i <= MaximumRequestItemCount; i++)
        {
            items.Add(new(DataType.DataBlock, 1, i * ItemAddressStride, 1, $"T{i}"));
        }

        await TUnit.Assertions.Assert.That(() => S7MultiVar.BuildReadVarRequest(items))
            .Throws<ArgumentOutOfRangeException>();
    }
}
