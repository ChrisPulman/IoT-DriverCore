// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the WriteSingleRegisterRequestResponseFixture behavior.</summary>
public class WriteSingleRegisterRequestResponseFixture
{
    /// <summary>Creates new writesingleregisterrequestresponse.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task NewWriteSingleRegisterRequestResponse()
    {
        var message = new WriteSingleRegisterRequestResponse(Num.Value12, Num.Value5, Num.Value1200);
        await Assert.Equal(Num.Value12, message.SlaveAddress);
        await Assert.Equal(Num.Value5, message.StartAddress);
        _ = await Assert.Single(message.Data);
        await Assert.Equal(Num.Value1200, message.Data[0]);
    }

    /// <summary>Converts to stringoverride.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToStringOverride()
    {
        var message = new WriteSingleRegisterRequestResponse(Num.Value12, Num.Value5, Num.Value1200);
        await Assert.Equal("Write single holding register 1200 at address 5.", message.ToString());
    }
}
