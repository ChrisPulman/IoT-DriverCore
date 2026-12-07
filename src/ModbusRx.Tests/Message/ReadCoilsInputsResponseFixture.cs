// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ReadCoilsInputsResponseFixture behavior.</summary>
public class ReadCoilsInputsResponseFixture
{
    /// <summary>Creates the read coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadCoilsResponse()
    {
        var response = new ReadCoilsInputsResponse(
            Modbus.ReadCoils,
            Num.Value5,
            Num.Value2,
            new DiscreteCollection(true, true, true, true, true, true, false, false, true, true, false));
        await Assert.Equal(Modbus.ReadCoils, response.FunctionCode);
        await Assert.Equal(Num.Value5, response.SlaveAddress);
        await Assert.Equal(Num.Value2, response.ByteCount);
        var col = new DiscreteCollection(true, true, true, true, true, true, false, false, true, true, false);
        await Assert.Equal(col.ToNetworkBytes(), response.Data.ToNetworkBytes());
    }

    /// <summary>Creates the read inputs response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadInputsResponse()
    {
        var response = new ReadCoilsInputsResponse(
            Modbus.ReadInputs,
            Num.Value5,
            Num.Value2,
            new DiscreteCollection(true, true, true, true, true, true, false, false, true, true, false));
        await Assert.Equal(Modbus.ReadInputs, response.FunctionCode);
        await Assert.Equal(Num.Value5, response.SlaveAddress);
        await Assert.Equal(Num.Value2, response.ByteCount);
        var col = new DiscreteCollection(true, true, true, true, true, true, false, false, true, true, false);
        await Assert.Equal(col.ToNetworkBytes(), response.Data.ToNetworkBytes());
    }

    /// <summary>Converts to string_coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_Coils()
    {
        var response = new ReadCoilsInputsResponse(
            Modbus.ReadCoils,
            Num.Value5,
            Num.Value2,
            new DiscreteCollection(true, true, true, true, true, true, false, false, true, true, false));
        await Assert.Equal("Read 11 coils - {1, 1, 1, 1, 1, 1, 0, 0, 1, 1, 0}.", response.ToString());
    }

    /// <summary>Converts to string_inputs.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_Inputs()
    {
        var response = new ReadCoilsInputsResponse(
            Modbus.ReadInputs,
            Num.Value5,
            Num.Value2,
            new DiscreteCollection(true, true, true, true, true, true, false, false, true, true, false));
        await Assert.Equal("Read 11 inputs - {1, 1, 1, 1, 1, 1, 0, 0, 1, 1, 0}.", response.ToString());
    }
}
