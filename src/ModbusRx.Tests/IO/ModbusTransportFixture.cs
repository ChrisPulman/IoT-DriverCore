// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.IO;
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.IO;
using IoT.Driver.ModbusRx.Message;
using IoT.Driver.ModbusRx.Utility;
using Moq;

namespace IoT.Driver.ModbusRx.UnitTests.IO;

/// <summary>Tests the ModbusTransportFixture behavior.</summary>
public class ModbusTransportFixture
{
    /// <summary>Disposes the multiple times should not throw.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Dispose_MultipleTimes_ShouldNotThrow()
    {
        var streamMock = new Mock<IStreamResource>(MockBehavior.Strict);
        _ = streamMock.Setup(s => s.Dispose());
        var mock = new Mock<ModbusTransport>(streamMock.Object) { CallBase = true };
        var transport = mock.Object;
        _ = await Assert.NotNull(transport.StreamResource);
        transport.Dispose();
        transport.Dispose();
        streamMock.Verify(stream => stream.Dispose(), Times.Once);
    }

    /// <summary>Reads the write timeouts.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadWriteTimeouts()
    {
        const int expectedReadTimeout = 42;
        const int expectedWriteTimeout = 33;
        var mock = new Mock<IStreamResource>(MockBehavior.Strict);
        _ = mock.SetupProperty(s => s.ReadTimeout, expectedReadTimeout).SetupProperty(s => s.WriteTimeout, expectedWriteTimeout);
        var transport = new Mock<ModbusTransport>(MockBehavior.Strict, mock.Object) { CallBase = true }.Object;
        await Assert.Equal(expectedReadTimeout, transport.ReadTimeout);
        await Assert.Equal(expectedWriteTimeout, transport.WriteTimeout);

        // Swapping
        transport.ReadTimeout = expectedWriteTimeout;
        transport.WriteTimeout = expectedReadTimeout;
        await Assert.Equal(expectedWriteTimeout, transport.ReadTimeout);
        await Assert.Equal(expectedReadTimeout, transport.WriteTimeout);
        mock.VerifyAll();
    }

    /// <summary>Waits to retry milliseconds.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WaitToRetryMilliseconds()
    {
        var mock = new Mock<ModbusTransport>(MockBehavior.Strict) { CallBase = true };
        var transport = mock.Object;
        await Assert.Equal(Modbus.DefaultWaitToRetryMilliseconds, transport.WaitToRetryMilliseconds);
        _ = await Assert.Throws<ArgumentException>(() => transport.WaitToRetryMilliseconds = -1);
        const int expectedWaitToRetryMilliseconds = 42;
        transport.WaitToRetryMilliseconds = expectedWaitToRetryMilliseconds;
        await Assert.Equal(expectedWaitToRetryMilliseconds, transport.WaitToRetryMilliseconds);
    }

    /// <summary>Unicasts the message.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage()
    {
        var data = new DiscreteCollection(true, false, true, false, false, false, false, false);
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>()));
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).ReturnsAsync(new ReadCoilsInputsResponse(Modbus.ReadCoils, Num.Value2, 1, data));
        _ = mock.Setup(
            t => t.OnValidateResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()));
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value2, Num.Value3, Num.Value4);
        var expectedResponse = new ReadCoilsInputsResponse(Modbus.ReadCoils, Num.Value2, 1, data);
        var response = transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse());
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message wrong response function code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_WrongResponseFunctionCode()
    {
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, Num.Value2, Num.Value3, Num.Value4);
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).ReturnsAsync(
            new ReadCoilsInputsResponse(Modbus.ReadCoils, Num.Value2, 0, new DiscreteCollection()))
            .Callback(() => ++readResponseCallsCount);
        _ = await Assert.Throws<IOException>(
            () => transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse()));
        await Assert.Equal(Modbus.DefaultRetries + 1, writeCallsCount);
        await Assert.Equal(Modbus.DefaultRetries + 1, readResponseCallsCount);
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message error slave exception.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_ErrorSlaveException()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, Num.Value2, Num.Value3, Num.Value4);
        var transport = mock.Object;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>()));
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).Throws<SlaveException>();
        _ = await Assert.Throws<SlaveException>(
            () => transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse()));
        mock.VerifyAll();
    }

    /// <summary>We should reread the response w/o retransmitting the request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_AcknowlegeSlaveException()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var callsCount = 0;

        // Shorten retry waits so the test completes quickly.
        transport.WaitToRetryMilliseconds = Num.Value5;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>()));

        // Configure repeated slave exceptions to verify retry handling.
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadHoldingInputRegistersResponse>>()))
            .Returns(() =>
        {
            if (callsCount < transport.Retries + 1)
            {
                ++callsCount;
                return Task.FromResult<IModbusMessage>(
                    new SlaveExceptionResponse(1, Modbus.ReadHoldingRegisters + Modbus.ExceptionOffset, Modbus.Acknowledge));
            }

            return Task.FromResult<IModbusMessage>(
                new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1)));
        });
        _ = mock.Setup(
            t => t.OnValidateResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()));
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, 1, 1, 1);
        var expectedResponse = new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1));
        var response = transport.UnicastMessage(request, static () => new ReadHoldingInputRegistersResponse());
        await Assert.Equal(transport.Retries + 1, callsCount);
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>We should retransmit the request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_SlaveDeviceBusySlaveException()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;

        // Shorten retry waits so the test completes quickly.
        transport.WaitToRetryMilliseconds = Num.Value5;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);

        // Configure repeated slave exceptions to verify retry handling.
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadHoldingInputRegistersResponse>>()))
            .Returns(
            () => Task.FromResult<IModbusMessage>(
            readResponseCallsCount == 0
                ? new SlaveExceptionResponse(
            1,
            Modbus.ReadHoldingRegisters + Modbus.ExceptionOffset,
            Modbus.SlaveDeviceBusy)
                : new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1))))
            .Callback(() => ++readResponseCallsCount);
        _ = mock.Setup(
            t => t.OnValidateResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()));
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, 1, 1, 1);
        var expectedResponse = new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1));
        var response = transport.UnicastMessage(request, static () => new ReadHoldingInputRegistersResponse());
        await Assert.Equal(Num.Value2, writeCallsCount);
        await Assert.Equal(Num.Value2, readResponseCallsCount);
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>We should retransmit the request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_SlaveDeviceBusySlaveExceptionDoesNotFailAfterExceedingRetries()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;

        // Shorten retry waits so the test completes quickly.
        transport.WaitToRetryMilliseconds = Num.Value5;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);

        // Configure repeated slave exceptions to verify retry handling.
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadHoldingInputRegistersResponse>>()))
            .Returns(
            () => Task.FromResult<IModbusMessage>(
            readResponseCallsCount < transport.Retries
                ? new SlaveExceptionResponse(
            1,
            Modbus.ReadHoldingRegisters + Modbus.ExceptionOffset,
            Modbus.SlaveDeviceBusy)
                : new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1))))
            .Callback(() => ++readResponseCallsCount);
        _ = mock.Setup(
            t => t.OnValidateResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()));
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, 1, 1, 1);
        var expectedResponse = new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1));
        var response = transport.UnicastMessage(request, static () => new ReadHoldingInputRegistersResponse());
        await Assert.Equal(transport.Retries + 1, writeCallsCount);
        await Assert.Equal(transport.Retries + 1, readResponseCallsCount);
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message too many failing exceptions.</summary>
    /// <param name="exceptionType">Type of the exception.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <c>exceptionType</c> is <see langword="null"/>.</exception>
    [TUnit.Core.Test]
    [TUnit.Core.Arguments(typeof(TimeoutException))]
    [TUnit.Core.Arguments(typeof(IOException))]
    [TUnit.Core.Arguments(typeof(NotSupportedException))]
    [TUnit.Core.Arguments(typeof(FormatException))]
    public async Task UnicastMessage_TooManyFailingExceptions(Type exceptionType)
    {
        var checkedExceptionType = exceptionType ?? throw new ArgumentNullException(nameof(exceptionType));
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).Callback(() => ++readResponseCallsCount)
            .Throws(CreateException(checkedExceptionType));
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value2, Num.Value3, Num.Value4);
        _ = await Assert.Throws(
            exceptionType,
            () => transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse()));
        await Assert.Equal(transport.Retries + 1, writeCallsCount);
        await Assert.Equal(transport.Retries + 1, readResponseCallsCount);
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message with a non-retryable exception.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_NonRetryableExceptionDoesNotRetry()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).Callback(() => ++readResponseCallsCount)
            .Throws<NotImplementedException>();
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value2, Num.Value3, Num.Value4);
        _ = await Assert.Throws<NotImplementedException>(
            () => transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse()));
        await Assert.Equal(1, writeCallsCount);
        await Assert.Equal(1, readResponseCallsCount);
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message timeout exception.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_TimeoutException()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).Callback(() => ++readResponseCallsCount)
            .Throws<TimeoutException>();
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, Num.Value2, Num.Value3, Num.Value4);
        _ = await Assert.Throws<TimeoutException>(
            () => transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse()));
        await Assert.Equal(Modbus.DefaultRetries + 1, writeCallsCount);
        await Assert.Equal(Modbus.DefaultRetries + 1, readResponseCallsCount);
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message retries.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_Retries()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var writeCallsCount = 0;
        var readResponseCallsCount = 0;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>())).Callback(() => ++writeCallsCount);
        transport.Retries = Num.Value5;
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadCoilsInputsResponse>>())).Callback(() => ++readResponseCallsCount)
            .Throws<TimeoutException>();
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, Num.Value2, Num.Value3, Num.Value4);
        _ = await Assert.Throws<TimeoutException>(
            () => transport.UnicastMessage(request, static () => new ReadCoilsInputsResponse()));
        await Assert.Equal(transport.Retries + 1, writeCallsCount);
        await Assert.Equal(transport.Retries + 1, readResponseCallsCount);
        mock.VerifyAll();
    }

    /// <summary>Unicasts the message re reads if should retry return true.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UnicastMessage_ReReads_IfShouldRetryReturnTrue()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        var expectedResponse = new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection(1));
        var readResponseCallsCount = 0;
        var onShouldRetryResponseCallsCount = 0;
        bool[] expectedReturn =
        {
            true,
            false,
        };
        transport.RetryOnOldResponseThreshold = Num.Value3;
        _ = mock.Setup(t => t.Write(It.IsNotNull<IModbusMessage>()));
        _ = mock.Setup(
            t => t.OnValidateResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()));
        _ = mock.Setup(
            t => t.OnShouldRetryResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()))
            .Returns(() =>
        {
            var result = expectedReturn[onShouldRetryResponseCallsCount];
            onShouldRetryResponseCallsCount++;
            return result;
        });
        _ = mock.Setup(t => t.ReadResponseAsync(It.IsAny<Func<ReadHoldingInputRegistersResponse>>()))
            .ReturnsAsync(expectedResponse)
            .Callback(() => ++readResponseCallsCount);
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, 1, 1, 1);
        var response = transport.UnicastMessage(request, static () => new ReadHoldingInputRegistersResponse());
        await Assert.Equal(Num.Value2, readResponseCallsCount);
        await Assert.Equal(Num.Value2, onShouldRetryResponseCallsCount);
        await Assert.Equal(expectedResponse.ToMessageFrame(), response.ToMessageFrame());
        mock.VerifyAll();
    }

    /// <summary>Creates the response slave exception.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task CreateResponse_SlaveExceptionAsync()
    {
        var mock = new Mock<ModbusTransport> { CallBase = true };
        var transport = mock.Object;
        byte[] frame =
        {
            2,
            129,
            2,
        };
        var lrc = ModbusUtility.CalculateLrc(frame);
        var responseFrame = new byte[frame.Length + 1];
        Array.Copy(frame, responseFrame, frame.Length);
        responseFrame[frame.Length] = lrc;
        var message = await transport.CreateResponseAsync(Task.FromResult(responseFrame), static () => new ReadCoilsInputsResponse());
        _ = await Assert.IsType<SlaveExceptionResponse>(message);
    }

    /// <summary>Shoulds the retry response returns false if different message.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ShouldRetryResponse_ReturnsFalse_IfDifferentMessage()
    {
        var mock = new Mock<ModbusTransport>(MockBehavior.Strict) { CallBase = true };
        var transport = mock.Object;
        IModbusMessage request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value2, 1, 1);
        IModbusMessage response = new ReadCoilsInputsResponse(Modbus.ReadCoils, 1, 1, null!);
        await Assert.False(transport.ShouldRetryResponse(request, response));
    }

    /// <summary>Validates the response mismatching function codes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ValidateResponse_MismatchingFunctionCodes()
    {
        var mock = new Mock<ModbusTransport>(MockBehavior.Strict) { CallBase = true };
        var transport = mock.Object;
        IModbusMessage request = new ReadCoilsInputsRequest(Modbus.ReadCoils, 1, 1, 1);
        IModbusMessage response = new ReadHoldingInputRegistersResponse(Modbus.ReadHoldingRegisters, 1, new RegisterCollection());
        _ = await Assert.Throws<IOException>(() => transport.ValidateResponse(request, response));
    }

    /// <summary>Validates the response mismatching slave address.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ValidateResponse_MismatchingSlaveAddress()
    {
        var mock = new Mock<ModbusTransport>(MockBehavior.Strict) { CallBase = true };
        var transport = mock.Object;
        IModbusMessage request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value42, 1, 1);
        IModbusMessage response = new ReadHoldingInputRegistersResponse(Modbus.ReadCoils, Num.Value33, new RegisterCollection());
        _ = await Assert.Throws<IOException>(() => transport.ValidateResponse(request, response));
    }

    /// <summary>Validates the response calls on validate response.</summary>
    [TUnit.Core.Test]
    public void ValidateResponse_CallsOnValidateResponse()
    {
        var mock = new Mock<ModbusTransport>(MockBehavior.Strict) { CallBase = true };
        var transport = mock.Object;
        _ = mock.Setup(
            t => t.OnValidateResponse(It.IsNotNull<IModbusMessage>(), It.IsNotNull<IModbusMessage>()));
        IModbusMessage request = new ReadCoilsInputsRequest(Modbus.ReadCoils, 1, 1, 1);
        IModbusMessage response = new ReadCoilsInputsResponse(Modbus.ReadCoils, 1, 1, new DiscreteCollection());
        transport.ValidateResponse(request, response);
        mock.VerifyAll();
    }

    /// <summary>Creates an exception instance for the supplied exception type.</summary>
    /// <param name="exceptionType">The exception type to instantiate.</param>
    /// <returns>The created exception.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>Activator.CreateInstance(exceptionType) as Exception</c> is <see langword="null"/>.</exception>
    private static Exception CreateException(Type exceptionType) =>
        Activator.CreateInstance(exceptionType) as Exception ?? throw new InvalidOperationException($"Unable to create {exceptionType.FullName}.");
}
