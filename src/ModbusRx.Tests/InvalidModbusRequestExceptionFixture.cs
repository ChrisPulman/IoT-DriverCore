// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace IoT.Driver.ModbusRx.UnitTests;

/// <summary>Tests the InvalidModbusRequestExceptionFixture behavior.</summary>
public class InvalidModbusRequestExceptionFixture
{
    /// <summary>A reusable exception message.</summary>
    private const string HelloWorld = "Hello World";

    /// <summary>Constructors the with exception code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithExceptionCode()
    {
        var e = new InvalidModbusRequestException(Modbus.SlaveDeviceBusy);
        await Assert.Equal($"Modbus exception code {Modbus.SlaveDeviceBusy}.", e.Message);
        await Assert.Equal(Modbus.SlaveDeviceBusy, e.ExceptionCode);
        await Assert.Null(e.InnerException);
    }

    /// <summary>Constructors the with exception code and inner exception.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithExceptionCodeAndInnerException()
    {
        var inner = new IOException("Bar");
        var e = new InvalidModbusRequestException(Num.Value42, inner);
        await Assert.Equal("Modbus exception code 42.", e.Message);
        await Assert.Equal(Num.Value42, e.ExceptionCode);
        await Assert.Same(inner, e.InnerException);
    }

    /// <summary>Constructors the with message and exception code.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithMessageAndExceptionCode()
    {
        var e = new InvalidModbusRequestException(HelloWorld, Modbus.IllegalFunction);
        await Assert.Equal(HelloWorld, e.Message);
        await Assert.Equal(Modbus.IllegalFunction, e.ExceptionCode);
        await Assert.Null(e.InnerException);
    }

    /// <summary>Constructors the with custom message and slave exception response.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ConstructorWithCustomMessageAndSlaveExceptionResponse()
    {
        var inner = new IOException("Bar");
        var e = new InvalidModbusRequestException(HelloWorld, Modbus.IllegalDataAddress, inner);
        await Assert.Equal(HelloWorld, e.Message);
        await Assert.Equal(Modbus.IllegalDataAddress, e.ExceptionCode);
        await Assert.Same(inner, e.InnerException);
    }
}
