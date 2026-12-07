// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the WriteMultipleRegistersResponseFixture behavior.</summary>
public class WriteMultipleRegistersResponseFixture
{
    /// <summary>Creates the write multiple registers response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleRegistersResponse()
    {
        var response = new WriteMultipleRegistersResponse(Num.Value12, Num.Value39, Num.Value2);
        await Assert.Equal(Modbus.WriteMultipleRegisters, response.FunctionCode);
        await Assert.Equal(Num.Value12, response.SlaveAddress);
        await Assert.Equal(Num.Value39, response.StartAddress);
        await Assert.Equal(Num.Value2, response.NumberOfPoints);
    }

    /// <summary>Creates the write multiple registers response too much data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleRegistersResponseTooMuchData() =>
        await Assert.Throws<ArgumentOutOfRangeException>(
        static () => _ = new WriteMultipleRegistersResponse(1, Num.Value2, Modbus.MaximumRegisterRequestResponseSize + 1));

    /// <summary>Creates the maximum size of the write multiple registers response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateWriteMultipleRegistersResponseMaxSize()
    {
        var response = new WriteMultipleRegistersResponse(1, Num.Value2, Modbus.MaximumRegisterRequestResponseSize);
        await Assert.Equal(Modbus.MaximumRegisterRequestResponseSize, response.NumberOfPoints);
    }

    /// <summary>Converts to string_test.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_Test()
    {
        var response = new WriteMultipleRegistersResponse(1, Num.Value2, Num.Value3);
        await Assert.Equal("Wrote 3 holding registers starting at address 2.", response.ToString());
    }
}
