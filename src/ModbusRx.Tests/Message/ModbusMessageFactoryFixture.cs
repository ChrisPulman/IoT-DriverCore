// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ModbusMessageFactoryFixture behavior.</summary>
public class ModbusMessageFactoryFixture
{
    /// <summary>Creates the modbus message read coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadCoilsRequest()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new ReadCoilsInputsRequest(),
            [Num.Value11, Modbus.ReadCoils, 0, Num.Value19, 0, Num.Value37,]);
        var expectedRequest = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value11, Num.Value19, Num.Value37);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(request, expectedRequest);
        await Assert.Equal(expectedRequest.StartAddress, request.StartAddress);
        await Assert.Equal(expectedRequest.NumberOfPoints, request.NumberOfPoints);
    }

    /// <summary>Creates the size of the modbus message read coils request with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadCoilsRequestWithInvalidFrameSize()
    {
        byte[] frame =
        {
            11,
            Modbus.ReadCoils,
            4,
            1,
            2,
        };
        _ = await Assert.Throws<FormatException>(
            () => ModbusMessageFactory.CreateModbusMessage(new ReadCoilsInputsRequest(), frame));
    }

    /// <summary>Creates the modbus message read coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadCoilsResponse()
    {
        var response = ModbusMessageFactory.CreateModbusMessage(new ReadCoilsInputsResponse(), [Num.Value11, Modbus.ReadCoils, 1, 1,]);
        var expectedResponse = new ReadCoilsInputsResponse(
            Modbus.ReadCoils,
            Num.Value11,
            1,
            new DiscreteCollection(true, false, false, false));
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.Data.ToNetworkBytes(), response.Data.ToNetworkBytes());
    }

    /// <summary>Creates the modbus message read coils response with no byte count.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadCoilsResponseWithNoByteCount()
    {
        byte[] frame =
        {
            11,
            Modbus.ReadCoils,
        };
        _ = await Assert.Throws<FormatException>(
            () => ModbusMessageFactory.CreateModbusMessage(new ReadCoilsInputsResponse(), frame));
    }

    /// <summary>Creates the size of the modbus message read coils response with invalid data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadCoilsResponseWithInvalidDataSize()
    {
        byte[] frame =
        {
            11,
            Modbus.ReadCoils,
            4,
            1,
            2,
            3,
        };
        _ = await Assert.Throws<FormatException>(
            () => ModbusMessageFactory.CreateModbusMessage(new ReadCoilsInputsResponse(), frame));
    }

    /// <summary>Creates the modbus message read holding registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadHoldingRegistersRequest()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new ReadHoldingInputRegistersRequest(),
            [Num.Value17, Modbus.ReadHoldingRegisters, 0, Num.Value107, 0, Num.Value3,]);
        var expectedRequest = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, Num.Value17, Num.Value107, Num.Value3);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedRequest, request);
        await Assert.Equal(expectedRequest.StartAddress, request.StartAddress);
        await Assert.Equal(expectedRequest.NumberOfPoints, request.NumberOfPoints);
    }

    /// <summary>Creates the size of the modbus message read holding registers request with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadHoldingRegistersRequestWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new ReadHoldingInputRegistersRequest(),
        [Num.Value11, Modbus.ReadHoldingRegisters, 0, 0, Num.Value5]));

    /// <summary>Creates the modbus message read holding registers response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadHoldingRegistersResponse()
    {
        var response = ModbusMessageFactory.CreateModbusMessage(
            new ReadHoldingInputRegistersResponse(),
            [Num.Value11, Modbus.ReadHoldingRegisters, Num.Value4, 0, Num.Value3, 0, Num.Value4,]);
        var expectedResponse = new ReadHoldingInputRegistersResponse(
            Modbus.ReadHoldingRegisters,
            Num.Value11,
            new RegisterCollection(Num.Value3, Num.Value4));
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
    }

    /// <summary>Creates the size of the modbus message read holding registers response with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadHoldingRegistersResponseWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new ReadHoldingInputRegistersResponse(),
        [Num.Value11, Modbus.ReadHoldingRegisters]));

    /// <summary>Creates the modbus message slave exception response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageSlaveExceptionResponse()
    {
        var response = ModbusMessageFactory.CreateModbusMessage(new SlaveExceptionResponse(), [Num.Value11, Num.Value129, Num.Value2]);
        var expectedException = new SlaveExceptionResponse(Num.Value11, Modbus.ReadCoils + Modbus.ExceptionOffset, Num.Value2);
        await Assert.Equal(expectedException.FunctionCode, response.FunctionCode);
        await Assert.Equal(expectedException.SlaveAddress, response.SlaveAddress);
        await Assert.Equal(expectedException.ToMessageFrame(), response.ToMessageFrame());
        await Assert.Equal(expectedException.ToProtocolDataUnit(), response.ToProtocolDataUnit());
    }

    /// <summary>Creates the modbus message slave exception response with invalid function code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageSlaveExceptionResponseWithInvalidFunctionCode() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(new SlaveExceptionResponse(), [Num.Value11, Num.Value128, Num.Value2]));

    /// <summary>Creates the size of the modbus message slave exception response with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageSlaveExceptionResponseWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(new SlaveExceptionResponse(), [Num.Value11, Num.Value128]));

    /// <summary>Creates the modbus message write single coil request response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteSingleCoilRequestResponse()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new WriteSingleCoilRequestResponse(),
            [Num.Value17, Modbus.WriteSingleCoil, 0, Num.Value172, byte.MaxValue, 0,]);
        var expectedRequest = new WriteSingleCoilRequestResponse(Num.Value17, Num.Value172, true);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedRequest, request);
        await Assert.Equal(expectedRequest.StartAddress, request.StartAddress);
        await Assert.Equal(expectedRequest.Data.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Creates the size of the modbus message write single coil request response with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteSingleCoilRequestResponseWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new WriteSingleCoilRequestResponse(),
        [Num.Value11, Modbus.WriteSingleCoil, 0, Num.Value105, byte.MaxValue]));

    /// <summary>Creates the modbus message write single register request response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteSingleRegisterRequestResponse()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new WriteSingleRegisterRequestResponse(),
            [Num.Value17, Modbus.WriteSingleRegister, 0, 1, 0, Num.Value3,]);
        var expectedRequest = new WriteSingleRegisterRequestResponse(Num.Value17, 1, Num.Value3);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedRequest, request);
        await Assert.Equal(expectedRequest.StartAddress, request.StartAddress);
        await Assert.Equal(expectedRequest.Data.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Creates an invalid write single register response frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteSingleRegisterRequestResponseWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new WriteSingleRegisterRequestResponse(),
        [Num.Value11, Modbus.WriteSingleRegister, 0, 1, 0]));

    /// <summary>Creates the modbus message write multiple registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleRegistersRequest()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new WriteMultipleRegistersRequest(),
            [Num.Value11, Modbus.WriteMultipleRegisters, 0, Num.Value5, 0, 1, Num.Value2, Num.Value255, Num.Value255,]);
        var expectedRequest = new WriteMultipleRegistersRequest(Num.Value11, Num.Value5, new RegisterCollection(ushort.MaxValue));
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedRequest, request);
        await Assert.Equal(expectedRequest.StartAddress, request.StartAddress);
        await Assert.Equal(expectedRequest.NumberOfPoints, request.NumberOfPoints);
        await Assert.Equal(expectedRequest.ByteCount, request.ByteCount);
        await Assert.Equal(expectedRequest.Data.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Creates the size of the modbus message write multiple registers request with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleRegistersRequestWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new WriteMultipleRegistersRequest(),
        [Num.Value11, Modbus.WriteMultipleRegisters, 0, Num.Value5, 0, 1, Num.Value2]));

    /// <summary>Creates the modbus message write multiple registers response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleRegistersResponse()
    {
        var response = ModbusMessageFactory.CreateModbusMessage(
            new WriteMultipleRegistersResponse(),
            [Num.Value17, Modbus.WriteMultipleRegisters, 0, 1, 0, Num.Value2,]);
        var expectedResponse = new WriteMultipleRegistersResponse(Num.Value17, 1, Num.Value2);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.StartAddress, response.StartAddress);
        await Assert.Equal(expectedResponse.NumberOfPoints, response.NumberOfPoints);
    }

    /// <summary>Creates the modbus message write multiple coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleCoilsRequest()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new WriteMultipleCoilsRequest(),
            [Num.Value17, Modbus.WriteMultipleCoils, 0, Num.Value19, 0, Num.Value10, Num.Value2, Num.Value205, 1,]);
        var expectedRequest = new WriteMultipleCoilsRequest(
            Num.Value17,
            Num.Value19,
            new DiscreteCollection(true, false, true, true, false, false, true, true, true, false));
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedRequest, request);
        await Assert.Equal(expectedRequest.StartAddress, request.StartAddress);
        await Assert.Equal(expectedRequest.NumberOfPoints, request.NumberOfPoints);
        await Assert.Equal(expectedRequest.ByteCount, request.ByteCount);
        await Assert.Equal(expectedRequest.Data.ToNetworkBytes(), request.Data.ToNetworkBytes());
    }

    /// <summary>Creates the size of the modbus message write multiple coils request with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleCoilsRequestWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new WriteMultipleCoilsRequest(),
        [Num.Value17, Modbus.WriteMultipleCoils, 0, Num.Value19, 0, Num.Value10, Num.Value2]));

    /// <summary>Creates the modbus message write multiple coils response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleCoilsResponse()
    {
        var response = ModbusMessageFactory.CreateModbusMessage(
            new WriteMultipleCoilsResponse(),
            [Num.Value17, Modbus.WriteMultipleCoils, 0, Num.Value19, 0, Num.Value10,]);
        var expectedResponse = new WriteMultipleCoilsResponse(Num.Value17, Num.Value19, Num.Value10);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.StartAddress, response.StartAddress);
        await Assert.Equal(expectedResponse.NumberOfPoints, response.NumberOfPoints);
    }

    /// <summary>Creates the size of the modbus message write multiple coils response with invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusMessageWriteMultipleCoilsResponseWithInvalidFrameSize() =>
        await Assert.Throws<FormatException>(
        static () => ModbusMessageFactory.CreateModbusMessage(
        new WriteMultipleCoilsResponse(),
        [Num.Value17, Modbus.WriteMultipleCoils, 0, Num.Value19, 0]));

    /// <summary>Creates the modbus message read write multiple registers request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadWriteMultipleRegistersRequest()
    {
        var request = ModbusMessageFactory.CreateModbusMessage(
            new ReadWriteMultipleRegistersRequest(),
            [0x05, 0x17, 0x00, 0x03, 0x00, 0x06, 0x00, 0x0e, 0x00, 0x03, 0x06, 0x00, 0xff, 0x00, 0xff, 0x00, 0xff,]);
        var writeCollection = new RegisterCollection(Num.Value255, Num.Value255, Num.Value255);
        var expectedRequest = new ReadWriteMultipleRegistersRequest(Num.Value5, Num.Value3, Num.Value6, Num.Value14, writeCollection);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedRequest, request);
    }

    /// <summary>Creates an invalid read-write multiple-register request frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReadWriteMultipleRegistersRequestWithInvalidFrameSize()
    {
        byte[] frame =
        {
            17,
            Modbus.ReadWriteMultipleRegisters,
            1,
            2,
            3,
        };
        _ = await Assert.Throws<FormatException>(
            () => ModbusMessageFactory.CreateModbusMessage(new ReadWriteMultipleRegistersRequest(), frame));
    }

    /// <summary>Creates the modbus message return query data request response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReturnQueryDataRequestResponse()
    {
        const byte slaveAddress = 5;
        var data = new RegisterCollection(Num.Value50);
        var networkBytes = data.ToNetworkBytes();
        var frame = new byte[networkBytes.Length + Num.Value4];
        frame[0] = slaveAddress;
        frame[1] = Num.Value8;
        frame[2] = 0;
        frame[3] = 0;
        Array.Copy(networkBytes, 0, frame, Num.Value4, networkBytes.Length);
        var message = ModbusMessageFactory.CreateModbusMessage(new DiagnosticsRequestResponse(), frame);
        var expectedMessage = new DiagnosticsRequestResponse(Modbus.DiagnosticsReturnQueryData, slaveAddress, data);
        await Assert.Equal(expectedMessage.SubFunctionCode, message.SubFunctionCode);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedMessage, message);
    }

    /// <summary>Creates the modbus message return query data request response too small.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusMessageReturnQueryDataRequestResponseTooSmall()
    {
        var frame = new byte[]
        {
            5,
            8,
            0,
            0,
            5,
        };
        _ = await Assert.Throws<FormatException>(
            () => ModbusMessageFactory.CreateModbusMessage(new DiagnosticsRequestResponse(), frame));
    }

    /// <summary>Creates the modbus request with invalid message frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusRequestWithInvalidMessageFrame() =>
        await Assert.Throws<FormatException>(static () => ModbusMessageFactory.CreateModbusRequest([0, 1]));

    /// <summary>Creates the modbus request with invalid function code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateModbusRequestWithInvalidFunctionCode() =>
        await Assert.Throws<ArgumentException>(
        static () => ModbusMessageFactory.CreateModbusRequest([1, Num.Value99, 0, 0, 0, 1, Num.Value23]));

    /// <summary>Creates the modbus request for read coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusRequestForReadCoils()
    {
        var req = new ReadCoilsInputsRequest(1, Num.Value2, 1, Num.Value10);
        var request = ModbusMessageFactory.CreateModbusRequest(req.ToMessageFrame());
        await Assert.Equal(typeof(ReadCoilsInputsRequest), request.GetType());
    }

    /// <summary>Creates the modbus request for diagnostics.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateModbusRequestForDiagnostics()
    {
        var diagnosticsRequest = new DiagnosticsRequestResponse(0, Num.Value2, new RegisterCollection(Num.Value45));
        var request = ModbusMessageFactory.CreateModbusRequest(diagnosticsRequest.ToMessageFrame());
        await Assert.Equal(typeof(DiagnosticsRequestResponse), request.GetType());
    }
}
