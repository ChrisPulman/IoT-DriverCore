// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ReadHoldingInputRegistersResponseFixture behavior.</summary>
public class ReadHoldingInputRegistersResponseFixture
{
    /// <summary>Reads the holding input registers response null data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task ReadHoldingInputRegistersResponse_NullData() =>
        await Assert.Throws<ArgumentNullException>(static () => _ = new ReadHoldingInputRegistersResponse(0, 0, null!));

    /// <summary>Reads the holding registers response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadHoldingRegistersResponse()
    {
        var response = new ReadHoldingInputRegistersResponse(
            Modbus.ReadHoldingRegisters,
            Num.Value5,
            new RegisterCollection(1, Num.Value2));
        await Assert.Equal(Modbus.ReadHoldingRegisters, response.FunctionCode);
        await Assert.Equal(Num.Value5, response.SlaveAddress);
        await Assert.Equal(Num.Value4, response.ByteCount);
        var col = new RegisterCollection(1, Num.Value2);
        await Assert.Equal(col.ToNetworkBytes(), response.Data.ToNetworkBytes());
    }

    /// <summary>Converts to string_readholdingregistersresponse.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadHoldingRegistersResponse()
    {
        var response = new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1));
        await Assert.Equal("Read 1 holding registers.", response.ToString());
    }

    /// <summary>Reads the input registers response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadInputRegistersResponse()
    {
        var response = new ReadHoldingInputRegistersResponse(Modbus.ReadInputRegisters, Num.Value5, new RegisterCollection(1, Num.Value2));
        await Assert.Equal(Modbus.ReadInputRegisters, response.FunctionCode);
        await Assert.Equal(Num.Value5, response.SlaveAddress);
        await Assert.Equal(Num.Value4, response.ByteCount);
        var col = new RegisterCollection(1, Num.Value2);
        await Assert.Equal(col.ToNetworkBytes(), response.Data.ToNetworkBytes());
    }

    /// <summary>Converts to string_readinputregistersresponse.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadInputRegistersResponse()
    {
        var response = new ReadHoldingInputRegistersResponse(Modbus.ReadInputRegisters, 1, new RegisterCollection(1));
        await Assert.Equal("Read 1 input registers.", response.ToString());
    }
}
