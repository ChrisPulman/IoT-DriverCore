// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Data;
#else
using IoT.Driver.ModbusRx.Data;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Message;
#else
namespace IoT.Driver.ModbusRx.Message;
#endif

/// <summary>Write Multiple Coils request.</summary>
[System.Diagnostics.DebuggerDisplay("WriteMultipleCoilsRequest: {ByteCount}")]
public class WriteMultipleCoilsRequest : AbstractModbusMessageWithData<DiscreteCollection>, IModbusRequest
{
    /// <summary>Initializes a new instance of the <see cref="WriteMultipleCoilsRequest"/> class.</summary>
    public WriteMultipleCoilsRequest()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WriteMultipleCoilsRequest"/> class.</summary>
    /// <param name="slaveAddress">The slave address.</param>
    /// <param name="startAddress">The start address.</param>
    /// <param name="data">The data.</param>
    public WriteMultipleCoilsRequest(byte slaveAddress, ushort startAddress, DiscreteCollection data)
        : base(slaveAddress, Modbus.WriteMultipleCoils)
    {
        data = ArgumentGuard.NotNull(data, nameof(data));

        StartAddress = startAddress;
        NumberOfPoints = (ushort)data.Count;
        ByteCount = (byte)((data.Count + Seven) / Eight);
        Data = data;
    }

    /// <summary>Gets or sets the byte count.</summary>
/// <value>The byte count.</value>
    public byte ByteCount
    {
        get => MessageImpl.ByteCount!.Value;
        set => MessageImpl.ByteCount = value;
    }

    /// <summary>Gets or sets the number of points.</summary>
    /// <exception cref="System.ArgumentOutOfRangeException">NumberOfPoints.</exception>
    /// The number of points.
    public ushort NumberOfPoints
    {
        get => MessageImpl.NumberOfPoints!.Value;

        set
        {
            if (value > Modbus.MaximumDiscreteRequestResponseSize)
            {
                var msg = $"Maximum amount of data {Modbus.MaximumDiscreteRequestResponseSize} coils.";
                throw new ArgumentOutOfRangeException(nameof(NumberOfPoints), msg);
            }

            MessageImpl.NumberOfPoints = value;
        }
    }

    /// <summary>Gets or sets the start address.</summary>
/// <value>The start address.</value>
    public ushort StartAddress
    {
        get => MessageImpl.StartAddress!.Value;
        set => MessageImpl.StartAddress = value;
    }

    /// <inheritdoc/>
    public override int MinimumFrameSize => Seven;

    /// <inheritdoc/>
    public override string ToString() =>
        $"Write {NumberOfPoints} coils starting at address {StartAddress}.";

    /// <inheritdoc/>
    public void ValidateResponse(IModbusMessage response)
    {
        var typedResponse = (WriteMultipleCoilsResponse)response;

        if (StartAddress != typedResponse?.StartAddress)
        {
            var msg = $"Unexpected start address in response. Expected {StartAddress}, "
                + $"received {typedResponse?.StartAddress}.";
            throw new IOException(msg);
        }

        if (NumberOfPoints != typedResponse.NumberOfPoints)
        {
            var msg = $"Unexpected number of points in response. Expected {NumberOfPoints}, "
                + $"received {typedResponse.NumberOfPoints}.";
            throw new IOException(msg);
        }
    }

    /// <inheritdoc/>
    protected override void InitializeUnique(byte[] frame)
    {
        if (frame is null || frame.Length < MinimumFrameSize + frame[6])
        {
            throw new FormatException("Message frame does not contain enough bytes.");
        }

        StartAddress = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(frame, Two));
        NumberOfPoints = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(frame, Four));
        ByteCount = frame[6];
        var data = new byte[ByteCount];
        Array.Copy(frame, Seven, data, 0, data.Length);
        Data = new(data);
    }
}
