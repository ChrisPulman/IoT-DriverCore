// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the DataStoreEventArgsFixture behavior.</summary>
public class DataStoreEventArgsFixture
{
    /// <summary>Creates the data store event arguments.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateDataStoreEventArgs()
    {
        var eventArgs = DataStoreEventArgs.CreateDataStoreEventArgs(
            Num.Value5,
            ModbusDataType.HoldingRegister,
            [(ushort)1, Num.UShortValue2, Num.UShortValue3]);
        await Assert.Equal(ModbusDataType.HoldingRegister, eventArgs.ModbusDataType);
        await Assert.Equal(Num.Value5, eventArgs.StartAddress);
        await Assert.Equal<IEnumerable<ushort>>(
            [(ushort)1, Num.UShortValue2, Num.UShortValue3],
            await Assert.NotNull(eventArgs.Data!.B));
    }

    /// <summary>Creates the type of the data store event arguments invalid.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateDataStoreEventArgs_InvalidType() =>
        await Assert.Throws<ArgumentException>(
        static () => DataStoreEventArgs.CreateDataStoreEventArgs(Num.Value5, ModbusDataType.HoldingRegister, [1, Num.Value2, Num.Value3]));

    /// <summary>Creates the data store event arguments data null.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateDataStoreEventArgs_DataNull() =>
        await Assert.Throws<ArgumentNullException>(
        static () => DataStoreEventArgs.CreateDataStoreEventArgs(Num.Value5, ModbusDataType.HoldingRegister, default(ushort[])!));
}
