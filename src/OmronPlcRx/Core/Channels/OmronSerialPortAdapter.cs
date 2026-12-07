// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading.Tasks;
#if REACTIVE_SHIM
using IoT.Driver.OmronPlcRx.Reactive.Core;
using SerialPortRx = IoT.Driver.Serial.Reactive.SerialPortRx;
#else
using IoT.Driver.OmronPlcRx.Core;
using SerialPortRx = IoT.Driver.Serial.SerialPortRx;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.OmronPlcRx.Reactive.Core.Channels;
#else
namespace IoT.Driver.OmronPlcRx.Core.Channels;
#endif

/// <summary>Adapts the production serial implementation to the Omron serial channel contract.</summary>
internal sealed class OmronSerialPortAdapter : IOmronSerialPort
{
    /// <summary>Stores the wrapped production serial port.</summary>
    private readonly SerialPortRx _port;

    /// <summary>Initializes a new instance of the <see cref="OmronSerialPortAdapter"/> class.</summary>
    /// <param name="options">Serial connection options.</param>
    /// <param name="timeout">Read and write timeout in milliseconds.</param>
    internal OmronSerialPortAdapter(OmronSerialOptions options, int timeout)
    {
        OmronArgumentGuards.ThrowIfNull(options, nameof(options));

        _port = new(
            options.PortName,
            options.BaudRate,
            options.DataBits,
            options.Parity,
            options.StopBits,
            options.Handshake)
        {
            EnableAutoDataReceive = false,
            ReadTimeout = timeout,
            WriteTimeout = timeout,
            ReceivedBytesThreshold = 1,
            NewLine = "\r",
            RtsEnable = options.RtsEnable,
            DtrEnable = options.DtrEnable,
        };
    }

    /// <summary>Initializes a new instance of the <see cref="OmronSerialPortAdapter"/> class.</summary>
    /// <param name="port">Production serial port to compose.</param>
    /// <exception cref="ArgumentNullException">Thrown when <c>port</c> is <see langword="null"/>.</exception>
    internal OmronSerialPortAdapter(SerialPortRx port) =>
        _port = port ?? throw new ArgumentNullException(nameof(port));

    /// <inheritdoc />
    public int BytesToRead => _port.BytesToRead;

    /// <inheritdoc />
    public bool RtsEnable
    {
        get => _port.RtsEnable;
        set => _port.RtsEnable = value;
    }

    /// <inheritdoc />
    public bool DtrEnable
    {
        get => _port.DtrEnable;
        set => _port.DtrEnable = value;
    }

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task OpenAsync() => _port.OpenAsync();

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Close() => _port.Close();

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void DiscardInBuffer() => _port.DiscardInBuffer();

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Write(byte[] buffer, int offset, int count) => _port.Write(buffer, offset, count);

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int Read(byte[] buffer, int offset, int count) => _port.Read(buffer, offset, count);

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _port.Dispose();
}
