// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ModbusMessageWithDataFixture behavior.</summary>
public class ModbusMessageWithDataFixture
{
    /// <summary>Modbuses the message with data fixture ctor initializes properties.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ModbusMessageWithDataFixtureCtorInitializesProperties()
    {
        AbstractModbusMessageWithData<DiscreteCollection> message = new ReadCoilsInputsResponse(Modbus.ReadCoils, Num.Value10, 1, new DiscreteCollection(true, false, true));
        await Assert.Equal(Modbus.ReadCoils, message.FunctionCode);
        await Assert.Equal(Num.Value10, message.SlaveAddress);
    }

    /// <summary>Protocols the data unit read coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ProtocolDataUnitReadCoilsResponse()
    {
        AbstractModbusMessageWithData<DiscreteCollection> message = new ReadCoilsInputsResponse(Modbus.ReadCoils, 1, Num.Value2, new DiscreteCollection(true));
        byte[] expectedResult =
        {
            1,
            2,
            1,
        };
        await Assert.Equal(expectedResult, message.ToProtocolDataUnit());
    }

    /// <summary>Datas the read coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DataReadCoilsResponse()
    {
        var col = new DiscreteCollection(false, true, false, true, false, true, false, false, false, false);
        AbstractModbusMessageWithData<DiscreteCollection> message = new ReadCoilsInputsResponse(Modbus.ReadCoils, Num.Value11, 1, col);
        await Assert.Equal(col.Count, message.Data.Count);
        await Assert.Equal(col.ToNetworkBytes(), message.Data.ToNetworkBytes());
    }
}
