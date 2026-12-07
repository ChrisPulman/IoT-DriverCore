// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the WriteMultipleRegistersRequestFixture behavior.</summary>
public class WriteMultipleRegistersRequestFixture
{
    /// <summary>Creates the write multiple registers request fixture.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleRegistersRequestFixture()
    {
        var col = new RegisterCollection(Num.Value10, Num.Value20, Num.Value30, Num.Value40, Num.Value50);
        var request = new WriteMultipleRegistersRequest(Num.Value11, Num.Value34, col);
        await Assert.Equal(Modbus.WriteMultipleRegisters, request.FunctionCode);
        await Assert.Equal(Num.Value11, request.SlaveAddress);
        await Assert.Equal(Num.Value34, request.StartAddress);
        await Assert.Equal(Num.Value10, request.ByteCount);
        await Assert.Equal(col.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Creates the write multiple registers request too much data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleRegistersRequestTooMuchData() =>
        await Assert.Throws<ArgumentOutOfRangeException>(
        static () => _ = new WriteMultipleRegistersRequest(
        1,
        Num.Value2,
        MessageUtility.CreateDefaultCollection(
        new RegisterCollection(),
        (ushort)Num.Value3,
        Modbus.MaximumRegisterRequestResponseSize + 1)));

    /// <summary>Creates the maximum size of the write multiple registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleRegistersRequestMaxSize()
    {
        var request = new WriteMultipleRegistersRequest(
            1,
            Num.Value2,
            MessageUtility.CreateDefaultCollection(
            new RegisterCollection(),
            (ushort)Num.Value3,
            Modbus.MaximumRegisterRequestResponseSize));
        await Assert.Equal(Modbus.MaximumRegisterRequestResponseSize, request.NumberOfPoints);
    }

    /// <summary>Converts to string_writemultipleregistersrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_WriteMultipleRegistersRequest()
    {
        var col = new RegisterCollection(Num.Value10, Num.Value20, Num.Value30, Num.Value40, Num.Value50);
        var request = new WriteMultipleRegistersRequest(Num.Value11, Num.Value34, col);
        await Assert.Equal("Write 5 holding registers starting at address 34.", request.ToString());
    }
}
