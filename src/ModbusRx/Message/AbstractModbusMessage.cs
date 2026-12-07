// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Message;
#else
namespace IoT.Driver.ModbusRx.Message;
#endif

/// <summary>Abstract Modbus message.</summary>
[System.Diagnostics.DebuggerDisplay("AbstractModbusMessage: {TransactionId}")]
public abstract class AbstractModbusMessage
{
    /// <summary>Initializes a new instance of the <see cref="AbstractModbusMessage"/> class.</summary>
    internal AbstractModbusMessage() =>
        MessageImpl = new();

    /// <summary>Initializes a new instance of the <see cref="AbstractModbusMessage"/> class.</summary>
    /// <param name="slaveAddress">The slave Address value.</param>
    /// <param name="functionCode">The function Code value.</param>
    internal AbstractModbusMessage(byte slaveAddress, byte functionCode) =>
        MessageImpl = new(slaveAddress, functionCode);

    /// <summary>Gets or sets the transaction identifier.</summary>
    /// <value>The transaction identifier.</value>
    public ushort TransactionId
    {
        get => MessageImpl.TransactionId;
        set => MessageImpl.TransactionId = value;
    }

    /// <summary>Gets or sets the function code.</summary>
    /// <value>The function code.</value>
    public byte FunctionCode
    {
        get => MessageImpl.FunctionCode;
        set => MessageImpl.FunctionCode = value;
    }

    /// <summary>Gets or sets the slave address.</summary>
    /// <value>The slave address.</value>
    public byte SlaveAddress
    {
        get => MessageImpl.SlaveAddress;
        set => MessageImpl.SlaveAddress = value;
    }

    /// <summary>Gets the minimum size of the frame.</summary>
    /// <value>The minimum size of the frame.</value>
    public abstract int MinimumFrameSize { get; }

    /// <summary>Gets or sets the Message Impl value.</summary>
    internal ModbusMessageImpl MessageImpl { get; }

    /// <summary>Creates the message frame.</summary>
    /// <returns>A newly allocated message frame.</returns>
    public byte[] ToMessageFrame()
    {
        var pdu = ToProtocolDataUnit();
        using var frame = new MemoryStream(1 + pdu.Length);
        frame.WriteByte(SlaveAddress);
        frame.Write(pdu, 0, pdu.Length);
        return frame.ToArray();
    }

    /// <summary>Creates the protocol data unit.</summary>
    /// <returns>A newly allocated protocol data unit.</returns>
    public virtual byte[] ToProtocolDataUnit() =>
        MessageImpl.ToProtocolDataUnit();

    /// <summary>Initializes the specified frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <exception cref="FormatException">Thrown when <c>frame is null || frame.Length &lt; MinimumFrameSize</c>.</exception>
    public void Initialize(byte[] frame)
    {
        if (frame is null || frame.Length < MinimumFrameSize)
        {
            var msg = $"Message frame must contain at least {MinimumFrameSize} bytes of data.";
            throw new FormatException(msg);
        }

        MessageImpl.Initialize(frame);
        InitializeUnique(frame);
    }

    /// <summary>Initializes the unique.</summary>
    /// <param name="frame">The frame.</param>
    protected abstract void InitializeUnique(byte[] frame);
}
