// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the WriteSingleCoilRequestResponseFixture behavior.</summary>
public class WriteSingleCoilRequestResponseFixture
{
    /// <summary>Creates new writesinglecoilrequestresponse.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task NewWriteSingleCoilRequestResponse()
    {
        var request = new WriteSingleCoilRequestResponse(Num.Value11, Num.Value5, true);
        await Assert.Equal(Num.Value11, request.SlaveAddress);
        await Assert.Equal(Num.Value5, request.StartAddress);
        _ = await Assert.Single(request.Data);
        await Assert.Equal(Modbus.CoilOn, request.Data[0]);
    }

    /// <summary>Converts to string_true.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_True()
    {
        var request = new WriteSingleCoilRequestResponse(Num.Value11, Num.Value5, true);
        await Assert.Equal("Write single coil 1 at address 5.", request.ToString());
    }

    /// <summary>Converts to string_false.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_False()
    {
        var request = new WriteSingleCoilRequestResponse(Num.Value11, Num.Value5, false);
        await Assert.Equal("Write single coil 0 at address 5.", request.ToString());
    }
}
