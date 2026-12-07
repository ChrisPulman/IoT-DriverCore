// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ReadWriteMultipleRegistersRequestFixture behavior.</summary>
public class ReadWriteMultipleRegistersRequestFixture
{
    /// <summary>Reads the write multiple registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadWriteMultipleRegistersRequest()
    {
        var writeCollection = new RegisterCollection(Num.Value255, Num.Value255, Num.Value255);
        var request = new ReadWriteMultipleRegistersRequest(Num.Value5, Num.Value3, Num.Value6, Num.Value14, writeCollection);
        await Assert.Equal(Modbus.ReadWriteMultipleRegisters, request.FunctionCode);
        await Assert.Equal(Num.Value5, request.SlaveAddress);

        // test read
        _ = await Assert.NotNull(request.ReadRequest);
        await Assert.Equal(request.SlaveAddress, request.ReadRequest!.SlaveAddress);
        await Assert.Equal(Num.Value3, request.ReadRequest.StartAddress);
        await Assert.Equal(Num.Value6, request.ReadRequest.NumberOfPoints);

        // test write
        _ = await Assert.NotNull(request.WriteRequest);
        await Assert.Equal(request.SlaveAddress, request.WriteRequest!.SlaveAddress);
        await Assert.Equal(Num.Value14, request.WriteRequest.StartAddress);
        await Assert.Equal(writeCollection.ToNetworkBytes(), request.WriteRequest.Data.ToNetworkBytes());
    }

    /// <summary>Protocols the data unit.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ProtocolDataUnit()
    {
        var writeCollection = new RegisterCollection(Num.Value255, Num.Value255, Num.Value255);
        var request = new ReadWriteMultipleRegistersRequest(Num.Value5, Num.Value3, Num.Value6, Num.Value14, writeCollection);
        byte[] pdu =
        {
            0x17,
            0x00,
            0x03,
            0x00,
            0x06,
            0x00,
            0x0e,
            0x00,
            0x03,
            0x06,
            0x00,
            0xff,
            0x00,
            0xff,
            0x00,
            0xff,
        };
        await Assert.Equal(pdu, request.ToProtocolDataUnit());
    }

    /// <summary>Converts to string_readwritemultipleregistersrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadWriteMultipleRegistersRequest()
    {
        var writeCollection = new RegisterCollection(Num.Value255, Num.Value255, Num.Value255);
        var request = new ReadWriteMultipleRegistersRequest(Num.Value5, Num.Value3, Num.Value6, Num.Value14, writeCollection);
        await Assert.Equal(
            "Write 3 holding registers starting at address 14, and read 6 registers starting at address 3.",
            request.ToString());
    }
}
