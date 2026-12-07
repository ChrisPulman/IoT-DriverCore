// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the DiscreteCollectionFixture behavior.</summary>
public class DiscreteCollectionFixture
{
    /// <summary>Bytes the count.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ByteCount()
    {
        var col = new DiscreteCollection(true, true, false, false, false, false, false, false, false);
        await Assert.Equal(Num.Value2, col.ByteCount);
    }

    /// <summary>Bytes the count even.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ByteCountEven()
    {
        var col = new DiscreteCollection(true, true, false, false, false, false, false, false);
        await Assert.Equal(1, col.ByteCount);
    }

    /// <summary>Networks the bytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task NetworkBytes()
    {
        var col = new DiscreteCollection(true, true);
        await Assert.Equal([Num.Value3], col.ToNetworkBytes());
    }

    /// <summary>Creates the new discrete collection initialize.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionInitialize()
    {
        var col = new DiscreteCollection(true, true, true);
        await Assert.Equal(Num.Value3, col.Count);
        await Assert.DoesNotContain(false, col);
    }

    /// <summary>Creates the new discrete collection from bool parameters.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromBoolParams()
    {
        var col = new DiscreteCollection(true, false, true);
        await Assert.Equal(Num.Value3, col.Count);
    }

    /// <summary>Creates the new discrete collection from bytes parameters.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromBytesParams()
    {
        var col = new DiscreteCollection(1, Num.Value2, Num.Value3);
        await Assert.Equal(Num.Value24, col.Count);
        var expected = new[]
        {
            true,
            false,
            false,
            false,
            false,
            false,
            false,
            false,
            false,
            true,
            false,
            false,
            false,
            false,
            false,
            false,
            true,
            true,
            false,
            false,
            false,
            false,
            false,
            false,
        };
        await Assert.Equal(expected, col);
    }

    /// <summary>Creates the new discrete collection from bytes parameters zero length array.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromBytesParams_ZeroLengthArray()
    {
        byte[] bytes = [];
        var col = new DiscreteCollection(bytes);
        await Assert.Empty(col);
    }

    /// <summary>Creates the new discrete collection from bytes parameters null array.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromBytesParams_NullArray() =>
        await Assert.Throws<ArgumentNullException>(static () => _ = new DiscreteCollection((byte[])null!));

    /// <summary>Rejects a null list supplied to the internal storage constructor.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromList_NullList() =>
        await Assert.Throws<ArgumentNullException>(static () => _ = new DiscreteCollection((List<bool>)null!));

    /// <summary>Creates the new discrete collection from bytes parameters order.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromBytesParamsOrder()
    {
        var col = new DiscreteCollection(Num.Value194);
        await Assert.Equal<IEnumerable<bool>>([false, true, false, false, false, false, true, true], col);
    }

    /// <summary>Creates the new discrete collection from bytes parameters order2.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateNewDiscreteCollectionFromBytesParamsOrder2()
    {
        var col = new DiscreteCollection(Num.Value157, Num.Value7);
        await Assert.Equal(
            [true, false, true, true, true, false, false, true, true, true, true, false, false, false, false, false,],
            col);
    }

    /// <summary>Resizes this instance.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Resize()
    {
        var col = new DiscreteCollection(byte.MaxValue, byte.MaxValue);
        await Assert.Equal(Num.Value16, col.Count);
        col.RemoveAt(Num.Value3);
        await Assert.Equal(Num.Value15, col.Count);
    }

    /// <summary>Byteses the persistence.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task BytesPersistence()
    {
        var col = new DiscreteCollection(byte.MaxValue, byte.MaxValue);
        await Assert.Equal(Num.Value16, col.Count);
        var originalBytes = col.ToNetworkBytes();
        col.RemoveAt(Num.Value3);
        await Assert.Equal(Num.Value15, col.Count);
        await Assert.NotEqual(originalBytes, col.ToNetworkBytes());
    }

    /// <summary>Adds the coil.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task AddCoil()
    {
        var col = new DiscreteCollection();
        await Assert.Empty(col);
        col.Add(true);
        _ = await Assert.Single(col);
    }
}
