// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.IO;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests;

/// <summary>Tests the SlaveExceptionFixture behavior.</summary>
public class SlaveExceptionFixture
{
    /// <summary>Empties the constructor.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task EmptyConstructor()
    {
        var e = new SlaveException();
        await Assert.Equal(
            $"Exception of type '{typeof(SlaveException).FullName}' was thrown.",
            e.Message);
        await Assert.Equal(0, e.SlaveAddress);
        await Assert.Equal(0, e.FunctionCode);
        await Assert.Equal(0, e.SlaveExceptionCode);
        await Assert.Null(e.InnerException);
    }

    /// <summary>Constructors the with message.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithMessage()
    {
        var e = new SlaveException("Hello World");
        await Assert.Equal("Hello World", e.Message);
        await Assert.Equal(0, e.SlaveAddress);
        await Assert.Equal(0, e.FunctionCode);
        await Assert.Equal(0, e.SlaveExceptionCode);
        await Assert.Null(e.InnerException);
    }

    /// <summary>Constructors the with message and inner exception.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithMessageAndInnerException()
    {
        var inner = new IOException("Bar");
        var e = new SlaveException("Foo", inner);
        await Assert.Equal("Foo", e.Message);
        await Assert.Same(inner, e.InnerException);
        await Assert.Equal(0, e.SlaveAddress);
        await Assert.Equal(0, e.FunctionCode);
        await Assert.Equal(0, e.SlaveExceptionCode);
    }

    /// <summary>Constructors the with slave exception response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithSlaveExceptionResponse()
    {
        var response = new SlaveExceptionResponse(Num.Value12, Modbus.ReadCoils, 1);
        var e = new SlaveException(response);
        await Assert.Equal(Num.Value12, e.SlaveAddress);
        await Assert.Equal(Modbus.ReadCoils, e.FunctionCode);
        await Assert.Equal(1, e.SlaveExceptionCode);
        await Assert.Null(e.InnerException);
        var expectedMessage = $"Exception of type '{typeof(SlaveException).FullName}' was thrown."
            + $"{Environment.NewLine}Function Code: {response.FunctionCode}"
            + $"{Environment.NewLine}Exception Code: {response.SlaveExceptionCode} - {Resources.IllegalFunction}";
        await Assert.Equal(expectedMessage, e.Message);
    }

    /// <summary>Constructors the with custom message and slave exception response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithCustomMessageAndSlaveExceptionResponse()
    {
        var response = new SlaveExceptionResponse(Num.Value12, Modbus.ReadCoils, Num.Value2);
        const string customMessage = "custom message";
        var e = new SlaveException(customMessage, response);
        await Assert.Equal(Num.Value12, e.SlaveAddress);
        await Assert.Equal(Modbus.ReadCoils, e.FunctionCode);
        await Assert.Equal(Num.Value2, e.SlaveExceptionCode);
        await Assert.Null(e.InnerException);
        var expectedMessage = $"{customMessage}{Environment.NewLine}Function Code: {response.FunctionCode}"
            + $"{Environment.NewLine}Exception Code: {response.SlaveExceptionCode} - {Resources.IllegalDataAddress}";
        await Assert.Equal(expectedMessage, e.Message);
    }
}
