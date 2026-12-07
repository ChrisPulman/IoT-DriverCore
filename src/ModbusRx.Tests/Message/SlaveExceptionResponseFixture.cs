// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the SlaveExceptionResponseFixture behavior.</summary>
public class SlaveExceptionResponseFixture
{
    /// <summary>Creates the slave exception response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateSlaveExceptionResponse()
    {
        var response = new SlaveExceptionResponse(Num.Value11, Modbus.ReadCoils + Modbus.ExceptionOffset, Num.Value2);
        await Assert.Equal(Num.Value11, response.SlaveAddress);
        await Assert.Equal(Modbus.ReadCoils + Modbus.ExceptionOffset, response.FunctionCode);
        await Assert.Equal(Num.Value2, response.SlaveExceptionCode);
    }

    /// <summary>Slaves the exception response pdu.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task SlaveExceptionResponsePDU()
    {
        var response = new SlaveExceptionResponse(Num.Value11, Modbus.ReadCoils + Modbus.ExceptionOffset, Num.Value2);
        await Assert.Equal(
            [response.FunctionCode, response.SlaveExceptionCode],
            response.ToProtocolDataUnit());
    }
}
