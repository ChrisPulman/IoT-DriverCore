// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Message;
#else
using IoT.Driver.ModbusRx.Message;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive;
#else
namespace IoT.Driver.ModbusRx;
#endif

/// <summary>Represents slave errors that occur during communication.</summary>
[System.Diagnostics.DebuggerDisplay("SlaveException: {Message}")]
public class SlaveException : Exception
{
    /// <summary>Stores the slave Exception Response value.</summary>
    private readonly SlaveExceptionResponse? _slaveExceptionResponse;

    /// <summary>Initializes a new instance of the <see cref="SlaveException" /> class.</summary>
    public SlaveException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SlaveException" /> class.</summary>
    /// <param name="message">The message.</param>
    public SlaveException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SlaveException" /> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public SlaveException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the Slave Exception class.</summary>
    /// <param name="slaveExceptionResponse">The slave Exception Response value.</param>
    internal SlaveException(SlaveExceptionResponse slaveExceptionResponse) =>
        _slaveExceptionResponse = slaveExceptionResponse;

    /// <summary>Initializes a new instance of the Slave Exception class.</summary>
    /// <param name="message">The message value.</param>
    /// <param name="slaveExceptionResponse">The slave Exception Response value.</param>
    internal SlaveException(string message, SlaveExceptionResponse slaveExceptionResponse)
        : base(message) => _slaveExceptionResponse = slaveExceptionResponse;

    /// <summary>Gets a message that describes the current exception.</summary>
/// <value>The error message that explains the reason for the exception, or an empty string.</value>
    public override string Message
    {
        get
        {
            var responseString = _slaveExceptionResponse is not null
                ? string.Concat(Environment.NewLine, _slaveExceptionResponse)
                : string.Empty;
            return string.Concat(base.Message, responseString);
        }
    }

    /// <summary>Gets the response function code that caused the exception to occur, or 0.</summary>
    /// <value>The function code.</value>
    public byte FunctionCode =>
        _slaveExceptionResponse?.FunctionCode ?? 0;

    /// <summary>Gets the slave exception code, or 0.</summary>
    /// <value>The slave exception code.</value>
    public byte SlaveExceptionCode =>
        _slaveExceptionResponse?.SlaveExceptionCode ?? 0;

    /// <summary>Gets the slave address, or 0.</summary>
    /// <value>The slave address.</value>
    public byte SlaveAddress =>
        _slaveExceptionResponse?.SlaveAddress ?? 0;
}
