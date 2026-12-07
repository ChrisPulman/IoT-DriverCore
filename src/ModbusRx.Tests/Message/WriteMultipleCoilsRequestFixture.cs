// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the WriteMultipleCoilsRequestFixture behavior.</summary>
public class WriteMultipleCoilsRequestFixture
{
    /// <summary>Creates the write multiple coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleCoilsRequest()
    {
        var col = new DiscreteCollection(true, false, true, false, true, true, true, false, false);
        var request = new WriteMultipleCoilsRequest(Num.Value34, Num.Value45, col);
        await Assert.Equal(Modbus.WriteMultipleCoils, request.FunctionCode);
        await Assert.Equal(Num.Value34, request.SlaveAddress);
        await Assert.Equal(Num.Value45, request.StartAddress);
        await Assert.Equal(Num.Value9, request.NumberOfPoints);
        await Assert.Equal(Num.Value2, request.ByteCount);
        await Assert.Equal(col.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Creates the write multiple coils request too much data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleCoilsRequestTooMuchData() =>
        await Assert.Throws<ArgumentOutOfRangeException>(
        static () => _ = new WriteMultipleCoilsRequest(
        1,
        Num.Value2,
        MessageUtility.CreateDefaultCollection(new DiscreteCollection(), true, Modbus.MaximumDiscreteRequestResponseSize + 1)));

    /// <summary>Creates the maximum size of the write multiple coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleCoilsRequestMaxSize()
    {
        var request = new WriteMultipleCoilsRequest(
            1,
            Num.Value2,
            MessageUtility.CreateDefaultCollection(new DiscreteCollection(), true, Modbus.MaximumDiscreteRequestResponseSize));
        await Assert.Equal(Modbus.MaximumDiscreteRequestResponseSize, request.Data.Count);
    }

    /// <summary>Converts to string_writemultiplecoilsrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_WriteMultipleCoilsRequest()
    {
        var col = new DiscreteCollection(true, false, true, false, true, true, true, false, false);
        var request = new WriteMultipleCoilsRequest(Num.Value34, Num.Value45, col);
        await Assert.Equal("Write 9 coils starting at address 45.", request.ToString());
    }
}
