// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ReturnQueryDataRequestResponseFixture behavior.</summary>
public class ReturnQueryDataRequestResponseFixture
{
    /// <summary>Returns the query data request response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReturnQueryDataRequestResponse()
    {
        var data = new RegisterCollection(1, Num.Value2, Num.Value3, Num.Value4);
        var request = new DiagnosticsRequestResponse(Modbus.DiagnosticsReturnQueryData, Num.Value5, data);
        await Assert.Equal(Modbus.Diagnostics, request.FunctionCode);
        await Assert.Equal(Modbus.DiagnosticsReturnQueryData, request.SubFunctionCode);
        await Assert.Equal(Num.Value5, request.SlaveAddress);
        await Assert.Equal(data.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Protocols the data unit.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ProtocolDataUnit()
    {
        var data = new RegisterCollection(1, Num.Value2, Num.Value3, Num.Value4);
        var request = new DiagnosticsRequestResponse(Modbus.DiagnosticsReturnQueryData, Num.Value5, data);
        await Assert.Equal(
            [Num.Value8, 0, 0, 0, 1, 0, Num.Value2, 0, Num.Value3, 0, Num.Value4],
            request.ToProtocolDataUnit());
    }
}
