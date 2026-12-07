// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.IO;
using IoT.Driver.ModbusRx.Message;
using IoT.Driver.ModbusRx.UnitTests.Message;
using IoT.Driver.ModbusRx.Utility;
using Moq;

namespace IoT.Driver.ModbusRx.UnitTests.IO;

/// <summary>Tests the ModbusSerialTransportFixture behavior.</summary>
public class ModbusSerialTransportFixture
{
    /// <summary>Gets the stream resource.</summary>
    /// <value>
    /// The stream resource.
    /// </value>
    private static IStreamResource StreamResource => new Mock<IStreamResource>().Object;

    /// <summary>Creates the response.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task CreateResponseAsync()
    {
        using var transport = new ModbusAsciiTransport(StreamResource);
        var expectedResponse = new ReadCoilsInputsResponse(
            Modbus.ReadCoils,
            Num.Value2,
            1,
            new DiscreteCollection(true, false, false, false, false, false, false, true));
        var expectedResponseFrame = expectedResponse.ToMessageFrame();
        var lrc = ModbusUtility.CalculateLrc(expectedResponseFrame);
        var frame = Task.FromResult<byte[]>([Num.Value2, Modbus.ReadCoils, 1, Num.Value129, lrc]);
        var response = await transport.CreateResponseAsync(frame, static () => new ReadCoilsInputsResponse());
        _ = await Assert.IsType<ReadCoilsInputsResponse>(response);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
    }

    /// <summary>Creates the response erroneous LRC.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task CreateResponseErroneousLrcAsync()
    {
        using var transport = new ModbusAsciiTransport(StreamResource) { CheckFrame = true };
        var frame = Task.FromResult<byte[]>([Num.Value19, Modbus.ReadCoils, 0, 0, 0, Num.Value2, Num.Value115]);
        await Assert.ThrowsAsync<IOException>(
            () => transport.CreateResponseAsync(frame, static () => new ReadCoilsInputsResponse()));
    }

    /// <summary>Creates the response erroneous LRC do not check frame.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task CreateResponseErroneousLrcDoNotCheckFrameAsync()
    {
        using var transport = new ModbusAsciiTransport(StreamResource) { CheckFrame = false };
        var frame = Task.FromResult<byte[]>([Num.Value19, Modbus.ReadCoils, 0, 0, 0, Num.Value2, Num.Value115]);
        await transport.CreateResponseAsync(frame, static () => new ReadCoilsInputsResponse());
    }

    /// <summary>
    /// When using the serial RTU protocol, the beginning of the message can get mangled,
    /// leading to an unsupported message type.
    /// We want to be sure to try the message again so clear the RX buffer and try again.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_PurgeReceiveBuffer()
    {
        var mock = new Mock<IStreamResource>();
        var serialResource = mock.Object;
        using var transport = new ModbusRtuTransport(serialResource);
        _ = mock.Setup(s => s.DiscardInBuffer());
        _ = mock.Setup(s => s.Write(It.IsAny<byte[]>(), 0, 0));
        serialResource.DiscardInBuffer();
        serialResource.Write(null!, 0, 0);
        serialResource.DiscardInBuffer();
        serialResource.Write(null!, 0, 0);

        // normal response
        var response = new ReadCoilsInputsResponse(
            Modbus.ReadCoils,
            Num.Value2,
            1,
            new DiscreteCollection(true, false, true, false, false, false, false, false));
        var messageFrame = response.ToMessageFrame();
        var crc = ModbusUtility.CalculateCrc(messageFrame);
        var responseFrame = new byte[messageFrame.Length + crc.Length];
        Array.Copy(messageFrame, responseFrame, messageFrame.Length);
        Array.Copy(crc, 0, responseFrame, messageFrame.Length, crc.Length);
        var responseBytes = new Queue<byte>(responseFrame);

        // write request
        _ = mock.Setup(s => s.Write(It.Is<byte[]>(x => x.Length == 8), 0, Num.Value8));

        // read response
        _ = mock.Setup(s => s.ReadAsync(It.IsAny<byte[]>(), It.IsAny<int>(), 1)).Returns((byte[] buf, int offset, int count) =>
        {
            buf[offset] = responseBytes.Dequeue();
            return Task.FromResult(1);
        });
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value2, Num.Value3, Num.Value4);
        var actualResponse = transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse());
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(response, actualResponse);
        mock.VerifyAll();
    }
}
