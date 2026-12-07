// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ReadHoldingInputRegistersRequestFixture behavior.</summary>
public class ReadHoldingInputRegistersRequestFixture
{
    /// <summary>Creates the read holding registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadHoldingRegistersRequest()
    {
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, Num.Value5, 1, Num.Value10);
        await Assert.Equal(Modbus.ReadHoldingRegisters, request.FunctionCode);
        await Assert.Equal(Num.Value5, request.SlaveAddress);
        await Assert.Equal(1, request.StartAddress);
        await Assert.Equal(Num.Value10, request.NumberOfPoints);
    }

    /// <summary>Creates the read input registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadInputRegistersRequest()
    {
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadInputRegisters, Num.Value5, 1, Num.Value10);
        await Assert.Equal(Modbus.ReadInputRegisters, request.FunctionCode);
        await Assert.Equal(Num.Value5, request.SlaveAddress);
        await Assert.Equal(1, request.StartAddress);
        await Assert.Equal(Num.Value10, request.NumberOfPoints);
    }

    /// <summary>Creates the read holding input registers request too much data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateReadHoldingInputRegistersRequestTooMuchData() =>
        await Assert.Throws<ArgumentOutOfRangeException>(
        static () => _ = new ReadHoldingInputRegistersRequest(
        Modbus.ReadHoldingRegisters,
        1,
        Num.Value2,
        Modbus.MaximumRegisterRequestResponseSize + 1));

    /// <summary>Creates the maximum size of the read holding input registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadHoldingInputRegistersRequestMaxSize()
    {
        var response = new ReadHoldingInputRegistersRequest(
            Modbus.ReadHoldingRegisters,
            1,
            Num.Value2,
            Modbus.MaximumRegisterRequestResponseSize);
        await Assert.Equal(Modbus.MaximumRegisterRequestResponseSize, response.NumberOfPoints);
    }

    /// <summary>Converts to string_readholdingregistersrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadHoldingRegistersRequest()
    {
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, Num.Value5, 1, Num.Value10);
        await Assert.Equal("Read 10 holding registers starting at address 1.", request.ToString());
    }

    /// <summary>Converts to string_readinputregistersrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadInputRegistersRequest()
    {
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadInputRegisters, Num.Value5, 1, Num.Value10);
        await Assert.Equal("Read 10 input registers starting at address 1.", request.ToString());
    }
}
