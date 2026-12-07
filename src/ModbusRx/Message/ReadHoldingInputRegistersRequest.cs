// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Message;
#else
namespace IoT.Driver.ModbusRx.Message;
#endif

/// <summary>Provides ReadHoldingInputRegistersRequest functionality.</summary>
/// <seealso cref="AbstractModbusMessage" />
/// <seealso cref="IModbusRequest" />
[System.Diagnostics.DebuggerDisplay("ReadHoldingInputRegistersRequest: {StartAddress}")]
public class ReadHoldingInputRegistersRequest : AbstractModbusMessage, IModbusRequest
{
    /// <summary>Initializes a new instance of the <see cref="ReadHoldingInputRegistersRequest"/> class.</summary>
    public ReadHoldingInputRegistersRequest()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReadHoldingInputRegistersRequest"/> class.</summary>
    /// <param name="functionCode">The function code.</param>
    /// <param name="slaveAddress">The slave address.</param>
    /// <param name="startAddress">The start address.</param>
    /// <param name="numberOfPoints">The number of points.</param>
    public ReadHoldingInputRegistersRequest(
        byte functionCode,
        byte slaveAddress,
        ushort startAddress,
        ushort numberOfPoints)
        : base(slaveAddress, functionCode)
    {
        StartAddress = startAddress;
        NumberOfPoints = numberOfPoints;
    }

    /// <summary>Gets or sets the start address.</summary>
/// <value>The start address.</value>
    public ushort StartAddress
    {
        get => MessageImpl.StartAddress!.Value;
        set => MessageImpl.StartAddress = value;
    }

    /// <inheritdoc/>
    public override int MinimumFrameSize => Six;

    /// <summary>Gets or sets the number of points.</summary>
    /// <exception cref="System.ArgumentOutOfRangeException">NumberOfPoints.</exception>
    /// The number of points.
    public ushort NumberOfPoints
    {
        get => MessageImpl.NumberOfPoints!.Value;
        set
        {
            if (value > Modbus.MaximumRegisterRequestResponseSize)
            {
                var msg = $"Maximum amount of data {Modbus.MaximumRegisterRequestResponseSize} registers.";
                throw new ArgumentOutOfRangeException(nameof(NumberOfPoints), msg);
            }

            MessageImpl.NumberOfPoints = value;
        }
    }

    /// <inheritdoc/>
    public override string ToString() =>
        $"Read {NumberOfPoints} "
            + $"{(FunctionCode == Modbus.ReadHoldingRegisters ? "holding" : "input")} "
            + $"registers starting at address {StartAddress}.";

    /// <inheritdoc/>
    public void ValidateResponse(IModbusMessage response)
    {
        if (response is not ReadHoldingInputRegistersResponse typedResponse)
        {
            throw new IOException("Unexpected response type. Expected ReadHoldingInputRegistersResponse.");
        }

        var expectedByteCount = NumberOfPoints * Two;

        if (expectedByteCount == typedResponse.ByteCount)
        {
            return;
        }

        var msg = $"Unexpected byte count. Expected {expectedByteCount}, received {typedResponse.ByteCount}.";
        throw new IOException(msg);
    }

    /// <inheritdoc/>
    protected override void InitializeUnique(byte[] frame)
    {
        StartAddress = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(frame, Two));
        NumberOfPoints = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(frame, Four));
    }
}
