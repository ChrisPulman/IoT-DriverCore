// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the WriteMultipleCoilsResponseFixture behavior.</summary>
public class WriteMultipleCoilsResponseFixture
{
    /// <summary>Creates the write multiple coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleCoilsResponse()
    {
        var response = new WriteMultipleCoilsResponse(Num.Value17, Num.Value19, Num.Value45);
        await Assert.Equal(Modbus.WriteMultipleCoils, response.FunctionCode);
        await Assert.Equal(Num.Value17, response.SlaveAddress);
        await Assert.Equal(Num.Value19, response.StartAddress);
        await Assert.Equal(Num.Value45, response.NumberOfPoints);
    }

    /// <summary>Creates the write multiple coils response too much data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleCoilsResponseTooMuchData() =>
        await Assert.Throws<ArgumentOutOfRangeException>(
        static () => _ = new WriteMultipleCoilsResponse(1, Num.Value2, Modbus.MaximumDiscreteRequestResponseSize + 1));

    /// <summary>Creates the maximum size of the write multiple coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleCoilsResponseMaxSize()
    {
        var response = new WriteMultipleCoilsResponse(1, Num.Value2, Modbus.MaximumDiscreteRequestResponseSize);
        await Assert.Equal(Modbus.MaximumDiscreteRequestResponseSize, response.NumberOfPoints);
    }

    /// <summary>Converts to string_test.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_Test()
    {
        var response = new WriteMultipleCoilsResponse(1, Num.Value2, Num.Value3);
        await Assert.Equal("Wrote 3 coils starting at address 2.", response.ToString());
    }
}
