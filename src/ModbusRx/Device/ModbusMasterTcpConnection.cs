// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net;
#if REACTIVE_SHIM
using IoT.Driver.Serial.Reactive;
#else
using IoT.Driver.Serial;
#endif
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.IO;
#else
using IoT.Driver.ModbusRx.IO;
#endif
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Message;
#else
using IoT.Driver.ModbusRx.Message;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Device;
#else
namespace IoT.Driver.ModbusRx.Device;
#endif

/// <summary>Represents an incoming Modbus-master connection and its request-processing logic.</summary>
internal sealed class ModbusMasterTcpConnection : ModbusDevice
{
    /// <summary>Stores the slave value.</summary>
    private readonly ModbusTcpSlave _slave;

    /// <summary>Stores the mbap Header value.</summary>
    private readonly byte[] _mbapHeader = new byte[6];

    /// <summary>Stores the message Frame value.</summary>
    private byte[]? _messageFrame;

    /// <summary>Indicates that connection disposal has started.</summary>
    private int _disposeStarted;

    /// <summary>Initializes a new instance of the Modbus Master Tcp Connection class.</summary>
    /// <param name="client">The client value.</param>
    /// <param name="slave">The slave value.</param>
    /// <exception cref="InvalidOperationException">Thrown when <c>client.Client.RemoteEndPoint?.ToString()</c> is <see langword="null"/>.</exception>
    public ModbusMasterTcpConnection(TcpClientRx client, ModbusTcpSlave slave)
        : base(new ModbusIpTransport(new TcpClientAdapter(client)))
    {
        TcpClient = client;
        _slave = slave;

        EndPoint = client.Client.RemoteEndPoint?.ToString()
            ?? throw new InvalidOperationException("The TCP client does not have a remote endpoint.");
        Stream = client.Stream;
    }

    /// <summary>Occurs when a Modbus master TCP connection is closed.</summary>
    internal event EventHandler<TcpConnectionEventArgs>? ModbusMasterTcpConnectionClosed;

    /// <summary>Gets or sets the End Point value.</summary>
    internal string EndPoint { get; }

    /// <summary>Gets or sets the Stream value.</summary>
    internal Stream Stream { get; }

    /// <summary>Gets or sets the Tcp Client value.</summary>
    internal TcpClientRx TcpClient { get; }

    /// <summary>Starts processing requests after the slave registers the connection.</summary>
    internal void Start() => _ = Task.Run(HandleRequestAsync);

    protected override void Dispose(bool disposing)
    {
        if (!disposing || Interlocked.Exchange(ref _disposeStarted, 1) != 0)
        {
            return;
        }

        try
        {
            Stream.Dispose();
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>Processes requests and releases the connection when its read loop ends.</summary>
    /// <returns>A task that represents the connection lifetime.</returns>
    private async Task HandleRequestAsync()
    {
        try
        {
            await ProcessRequestsAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (Volatile.Read(ref _disposeStarted) != 0
            && exception is IOException or ObjectDisposedException)
        {
            // Disposing the stream interrupts a pending socket read or write.
        }
        catch (Exception exception)
        {
            Trace.TraceError($"Modbus master connection {EndPoint} failed: {exception}");
        }
        finally
        {
            Dispose();
            ModbusMasterTcpConnectionClosed?.Invoke(this, new TcpConnectionEventArgs(EndPoint));
        }
    }

    /// <summary>Reads and responds to requests until the peer closes the stream.</summary>
    /// <returns>A task that represents the read loop.</returns>
    private async Task ProcessRequestsAsync()
    {
        while (true)
        {
            Debug.WriteLine($"Begin reading header from Master at IP: {EndPoint}");
#if NET8_0_OR_GREATER
            var readBytes = await Stream.ReadAsync(
                _mbapHeader.AsMemory(0, Six),
                CancellationToken.None).ConfigureAwait(false);
#else
            var readBytes = await Stream.ReadAsync(
                _mbapHeader,
                0,
                Six,
                CancellationToken.None).ConfigureAwait(false);
#endif
            if (readBytes == 0)
            {
                Debug.WriteLine($"0 bytes read, Master at {EndPoint} has closed Socket connection.");
                return;
            }

            var frameLength = (ushort)IPAddress.HostToNetworkOrder(BitConverter.ToInt16(_mbapHeader, Four));
            Debug.WriteLine(
                $"Master at {EndPoint} sent header: \"{string.Join(", ", _mbapHeader)}\" "
                + $"with {frameLength} bytes in PDU");

            _messageFrame = new byte[frameLength];
#if NET8_0_OR_GREATER
            readBytes = await Stream.ReadAsync(
                _messageFrame.AsMemory(0, frameLength),
                CancellationToken.None).ConfigureAwait(false);
#else
            readBytes = await Stream.ReadAsync(
                _messageFrame,
                0,
                frameLength,
                CancellationToken.None).ConfigureAwait(false);
#endif
            if (readBytes == 0)
            {
                Debug.WriteLine($"0 bytes read, Master at {EndPoint} has closed Socket connection.");
                return;
            }

            Debug.WriteLine($"Read frame from Master at {EndPoint} completed {readBytes} bytes");
            var frame = new byte[_mbapHeader.Length + _messageFrame.Length];
            Array.Copy(_mbapHeader, 0, frame, 0, _mbapHeader.Length);
            Array.Copy(_messageFrame, 0, frame, _mbapHeader.Length, _messageFrame.Length);
            Debug.WriteLine($"RX from Master at {EndPoint}: {string.Join(", ", frame)}");

            var request = ModbusMessageFactory.CreateModbusRequest(_messageFrame);
            request.TransactionId = (ushort)IPAddress.NetworkToHostOrder(BitConverter.ToInt16(frame, 0));

            // perform action and build response
            var response = _slave.ApplyRequest(request);
            response.TransactionId = request.TransactionId;

            // write response
            var responseFrame = Transport?.BuildMessageFrame(response);
            Debug.WriteLine($"TX to Master at {EndPoint}: {string.Join(", ", responseFrame!)}");
#if NET8_0_OR_GREATER
            await Stream.WriteAsync(
                responseFrame.AsMemory(0, responseFrame!.Length),
                CancellationToken.None).ConfigureAwait(false);
#else
            await Stream.WriteAsync(
                responseFrame!,
                0,
                responseFrame!.Length,
                CancellationToken.None).ConfigureAwait(false);
#endif
        }
    }
}
