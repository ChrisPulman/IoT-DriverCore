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
using IoT.Driver.ModbusRx.Utility;
using Moq;

namespace IoT.Driver.ModbusRx.UnitTests.IO;

/// <summary>Tests the ModbusRtuTransportFixture behavior.</summary>
public class ModbusRtuTransportFixture
{
    /// <summary>Gets the stream resource.</summary>
    /// <value>
    /// The stream resource.
    /// </value>
    private static IStreamResource StreamResource => new Mock<IStreamResource>().Object;

    /// <summary>Builds the message frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task BuildMessageFrame()
    {
        byte[] message =
        {
            17,
            Modbus.ReadCoils,
            0,
            19,
            0,
            37,
            14,
            132,
        };
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value17, Num.Value19, Num.Value37);
        using var transport = new ModbusRtuTransport(StreamResource);
        await Assert.Equal(message, transport.BuildMessageFrame(request));
    }

    /// <summary>Responses the bytes to read coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ResponseBytesToReadCoils()
    {
        byte[] frameStart =
        {
            0x11,
            0x01,
            0x05,
            0xCD,
            0x6B,
            0xB2,
            0x0E,
            0x1B,
        };
        await Assert.Equal(Num.Value6, ModbusRtuTransport.ResponseBytesToRead(frameStart));
    }

    /// <summary>Responses the bytes to read coils no data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ResponseBytesToReadCoilsNoData()
    {
        byte[] frameStart =
        {
            0x11,
            0x01,
            0x00,
            0x00,
            0x00,
        };
        await Assert.Equal(1, ModbusRtuTransport.ResponseBytesToRead(frameStart));
    }

    /// <summary>Responses the bytes to read write coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ResponseBytesToReadWriteCoilsResponse()
    {
        byte[] frameStart =
        {
            0x11,
            0x0F,
            0x00,
            0x13,
            0x00,
            0x0A,
            0,
            0,
        };
        await Assert.Equal(Num.Value4, ModbusRtuTransport.ResponseBytesToRead(frameStart));
    }

    /// <summary>Responses the bytes to read diagnostics.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ResponseBytesToReadDiagnostics()
    {
        byte[] frameStart =
        {
            0x01,
            0x08,
            0x00,
            0x00,
        };
        await Assert.Equal(Num.Value4, ModbusRtuTransport.ResponseBytesToRead(frameStart));
    }

    /// <summary>Responses the bytes to read slave exception.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ResponseBytesToReadSlaveException()
    {
        byte[] frameStart =
        {
            0x01,
            Modbus.ExceptionOffset + 1,
            0x01,
        };
        await Assert.Equal(1, ModbusRtuTransport.ResponseBytesToRead(frameStart));
    }

    /// <summary>Responses the bytes to read invalid function code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ResponseBytesToReadInvalidFunctionCode()
    {
        byte[] frame =
        {
            0x11,
            0x16,
            0x00,
            0x01,
            0x00,
            0x02,
            0x04,
        };
        _ = await Assert.Throws<NotSupportedException>(() => ModbusRtuTransport.ResponseBytesToRead(frame));
    }

    /// <summary>Requests the bytes to read diagnostics.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RequestBytesToReadDiagnostics()
    {
        byte[] frame =
        {
            0x01,
            0x08,
            0x00,
            0x00,
            0xA5,
            0x37,
            0,
            0,
        };
        await Assert.Equal(1, ModbusRtuTransport.RequestBytesToRead(frame));
    }

    /// <summary>Requests the bytes to read coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RequestBytesToReadCoils()
    {
        byte[] frameStart =
        {
            0x11,
            0x01,
            0x00,
            0x13,
            0x00,
            0x25,
        };
        await Assert.Equal(1, ModbusRtuTransport.RequestBytesToRead(frameStart));
    }

    /// <summary>Requests the bytes to read write coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RequestBytesToReadWriteCoilsRequest()
    {
        byte[] frameStart =
        {
            0x11,
            0x0F,
            0x00,
            0x13,
            0x00,
            0x0A,
            0x02,
            0xCD,
            0x01,
        };
        await Assert.Equal(Num.Value4, ModbusRtuTransport.RequestBytesToRead(frameStart));
    }

    /// <summary>Requests the bytes to read write multiple holding registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RequestBytesToReadWriteMultipleHoldingRegisters()
    {
        byte[] frameStart =
        {
            0x11,
            0x10,
            0x00,
            0x01,
            0x00,
            0x02,
            0x04,
        };
        await Assert.Equal(Num.Value6, ModbusRtuTransport.RequestBytesToRead(frameStart));
    }

    /// <summary>Requests the bytes to read invalid function code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RequestBytesToReadInvalidFunctionCode()
    {
        byte[] frame =
        {
            0x11,
            0xFF,
            0x00,
            0x01,
            0x00,
            0x02,
            0x04,
        };
        _ = await Assert.Throws<NotSupportedException>(() => ModbusRtuTransport.RequestBytesToRead(frame));
    }

    /// <summary>Checksumses the match succeed.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ChecksumsMatchSucceed()
    {
        using var transport = new ModbusRtuTransport(StreamResource);
        var message = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value17, Num.Value19, Num.Value37);
        byte[] frame =
        {
            17,
            Modbus.ReadCoils,
            0,
            19,
            0,
            37,
            14,
            132,
        };
        await Assert.True(transport.ChecksumsMatch(message, frame));
    }

    /// <summary>Checksumses the match fail.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ChecksumsMatchFail()
    {
        using var transport = new ModbusRtuTransport(StreamResource);
        var message = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value17, Num.Value19, Num.Value38);
        byte[] frame =
        {
            17,
            Modbus.ReadCoils,
            0,
            19,
            0,
            37,
            14,
            132,
        };
        await Assert.False(transport.ChecksumsMatch(message, frame));
    }

    /// <summary>Verifies a function-23 request retains an identical CRC after parsing.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadWriteMultipleRegistersRequest_RoundTripsCrc()
    {
        var request = new ReadWriteMultipleRegistersRequest(
            Num.Value5,
            Num.Value3,
            Num.Value6,
            Num.Value14,
            new RegisterCollection(Num.Value255, Num.Value255, Num.Value255));
        using var transport = new ModbusRtuTransport(StreamResource);
        var frame = transport.BuildMessageFrame(request);
        var parsed = ModbusMessageFactory.CreateModbusRequest(frame);
        await Assert.Equal(request.ToMessageFrame(), parsed.ToMessageFrame());
        await Assert.True(transport.ChecksumsMatch(parsed, frame));
    }

    /// <summary>Reads the response.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task ReadResponseAsync()
    {
        var mock = CreateReadStreamResource([1, 1, 1, 0, Num.Value81, Num.Value136]);
        using var transport = new ModbusRtuTransport(mock.Object);
        var response = await transport.ReadResponseAsync(static () => new ReadCoilsInputsResponse());
        _ = await Assert.IsType<ReadCoilsInputsResponse>(response);
        var expectedResponse = new ReadCoilsInputsResponse(Modbus.ReadCoils, 1, 1, new DiscreteCollection(false));
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>Reads the response slave exception.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task ReadResponseSlaveExceptionAsync()
    {
        byte[] messageFrame =
        {
            0x01,
            0x81,
            0x02,
        };
        var crc = ModbusUtility.CalculateCrc(messageFrame);
        var responseStart = new byte[messageFrame.Length + 1];
        Array.Copy(messageFrame, responseStart, messageFrame.Length);
        responseStart[messageFrame.Length] = crc[0];
        var mock = CreateReadStreamResource(CombineBytes(responseStart, crc[1]));
        using var transport = new ModbusRtuTransport(mock.Object);
        var response = await transport.ReadResponseAsync(static () => new ReadCoilsInputsResponse());
        _ = await Assert.IsType<SlaveExceptionResponse>(response);
        var expectedResponse = new SlaveExceptionResponse(0x01, 0x81, 0x02);
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>
    /// We want to throw an IOException for any message w/ an invalid checksum,
    /// this must preceed throwing a SlaveException based on function code &gt; 127.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task ReadResponseSlaveExceptionWithErroneousLrcAsync()
    {
        byte[] messageFrame =
        {
            0x01,
            0x81,
            0x02,
        };

        // invalid crc
        byte[] crc =
        {
            0x9,
            0x9,
        };
        var responseStart = new byte[messageFrame.Length + 1];
        Array.Copy(messageFrame, responseStart, messageFrame.Length);
        responseStart[messageFrame.Length] = crc[0];
        var mock = CreateReadStreamResource(CombineBytes(responseStart, crc[1]));
        using var transport = new ModbusRtuTransport(mock.Object);
        await Assert.ThrowsAsync<IOException>(() => transport.ReadResponseAsync(static () => new ReadCoilsInputsResponse()));
        mock.VerifyAll();
    }

    /// <summary>Reads the request.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task ReadRequestAsync()
    {
        var mock = CreateReadStreamResource([1, 1, 1, 0, 1, 0, 0, Num.Value5]);
        using var transport = new ModbusRtuTransport(mock.Object);
        await Assert.Equal([1, 1, 1, 0, 1, 0, 0, Num.Value5], await transport.ReadRequestAsync());
        mock.VerifyAll();
    }

    /// <summary>Reads this instance.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Read()
    {
        var mock = new Mock<IStreamResource>();
        var bytes = new Queue<byte>([Num.Value2, Num.Value2, Num.Value2, Num.Value3, Num.Value3]);
        _ = mock.Setup(s => s.ReadAsync(It.Is<byte[]>(x => x.Length == 5), It.IsAny<int>(), 1))
            .Returns((byte[] buf, int offset, int count) =>
        {
            buf[offset] = bytes.Dequeue();
            return Task.FromResult(1);
        });
        using var transport = new ModbusRtuTransport(mock.Object);
        await Assert.Equal(
            [Num.Value2, Num.Value2, Num.Value2, Num.Value3, Num.Value3],
            transport.Read(Num.Value5));
        mock.VerifyAll();
    }

    /// <summary>Combines bytes with a trailing byte.</summary>
    /// <param name="bytes">The bytes to copy.</param>
    /// <param name="trailingByte">The trailing byte.</param>
    /// <returns>The combined bytes.</returns>
    private static byte[] CombineBytes(byte[] bytes, byte trailingByte)
    {
        var combined = new byte[bytes.Length + 1];
        Array.Copy(bytes, combined, bytes.Length);
        combined[^1] = trailingByte;
        return combined;
    }

    /// <summary>Creates a stream resource that returns the provided bytes one byte at a time.</summary>
    /// <param name="bytes">The bytes to return.</param>
    /// <returns>The configured stream resource mock.</returns>
    private static Mock<IStreamResource> CreateReadStreamResource(byte[] bytes)
    {
        var mock = new Mock<IStreamResource>();
        var queue = new Queue<byte>(bytes);
        _ = mock.Setup(s => s.ReadAsync(It.IsAny<byte[]>(), It.IsAny<int>(), 1)).Returns((byte[] buffer, int offset, int count) =>
        {
            buffer[offset] = queue.Dequeue();
            return Task.FromResult(1);
        });
        return mock;
    }
}
