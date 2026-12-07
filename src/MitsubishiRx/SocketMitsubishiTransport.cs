// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Provides the SocketMitsubishiTransport type.</summary>
internal sealed class SocketMitsubishiTransport : IMitsubishiTransport
{
    /// <summary>Stores the gate field.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Stores the socket field.</summary>
    private Socket? _socket;

    /// <summary>Stores the options field.</summary>
    private MitsubishiClientOptions? _options;

    /// <summary>Gets or sets the IsConnected property.</summary>
    public bool IsConnected => Volatile.Read(ref _socket)?.Connected ?? false;

    /// <summary>Executes the ConnectAsync operation.</summary>
    /// <param name="options">The options parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ConnectAsync operation result.</returns>
    public async ValueTask ConnectAsync(
        MitsubishiClientOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _options = options;
            await EnsureConnectedCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>Executes the DisconnectAsync operation.</summary>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The DisconnectAsync operation result.</returns>
    public async ValueTask DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await CloseSocketAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>Executes the ExchangeAsync operation.</summary>
    /// <param name="request">The request parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ExchangeAsync operation result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>_options is null</c>.</exception>
    public async ValueTask<byte[]> ExchangeAsync(
        MitsubishiTransportRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_options is null)
        {
            throw new InvalidOperationException(MitsubishiMessages.TransportNotConfigured);
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureConnectedCoreAsync(cancellationToken).ConfigureAwait(false);
            var socket = Volatile.Read(ref _socket)
                ?? throw new InvalidOperationException("Socket transport is not connected.");

            await socket
                .SendAsync(request.Payload, SocketFlags.None, cancellationToken)
                .ConfigureAwait(false);
            return _options.TransportKind == MitsubishiTransportKind.Udp
                ? await ReceiveUdpAsync(socket, cancellationToken).ConfigureAwait(false)
                : await ReceiveTcpAsync(socket, request.ExpectedResponseLength, cancellationToken)
                    .ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>Executes the Dispose operation.</summary>
    public void Dispose()
    {
        Interlocked.Exchange(ref _socket, null)?.Dispose();
        _gate.Dispose();
    }

    /// <summary>Executes the DisposeAsync operation.</summary>
    /// <returns>The DisposeAsync operation result.</returns>
    public async ValueTask DisposeAsync()
    {
        await CloseSocketAsync().ConfigureAwait(false);
        _gate.Dispose();
    }

    /// <summary>Executes the ReceiveUdpAsync operation.</summary>
    /// <param name="socket">The socket parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ReceiveUdpAsync operation result.</returns>
    private static async ValueTask<byte[]> ReceiveUdpAsync(
        Socket socket,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        var received = await socket
            .ReceiveAsync(buffer, SocketFlags.None, cancellationToken)
            .ConfigureAwait(false);
        return buffer[..received];
    }

    /// <summary>Executes the ReceiveAsciiTcpAsync operation.</summary>
    /// <param name="socket">The socket parameter.</param>
    /// <param name="frameType">The frameType parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ReceiveAsciiTcpAsync operation result.</returns>
    private static async ValueTask<byte[]> ReceiveAsciiTcpAsync(
        Socket socket,
        MitsubishiFrameType frameType,
        CancellationToken cancellationToken)
    {
        var prefixLength = frameType == MitsubishiFrameType.FourE
            ? MitsubishiNumericConstants.Thirty
            : MitsubishiNumericConstants.TwentyTwo;
        var prefix = await ReceiveExactlyAsync(socket, prefixLength, cancellationToken)
            .ConfigureAwait(false);
        var prefixText = System.Text.Encoding.ASCII.GetString(prefix);
        var lengthOffset = frameType == MitsubishiFrameType.FourE
            ? MitsubishiNumericConstants.TwentyTwo
            : MitsubishiNumericConstants.Fourteen;
        var responseDataLength = Convert.ToInt32(
            prefixText[lengthOffset..(lengthOffset + MitsubishiNumericConstants.Four)],
            MitsubishiNumericConstants.Sixteen);
        var remainingAsciiChars = Math.Max(0, responseDataLength - MitsubishiNumericConstants.Two)
            * MitsubishiNumericConstants.Two;
        if (remainingAsciiChars == 0)
        {
            return prefix;
        }

        var payload = await ReceiveExactlyAsync(socket, remainingAsciiChars, cancellationToken)
            .ConfigureAwait(false);
        return TransportHelpers.Combine(prefix, payload);
    }

    /// <summary>Executes the ReceiveExactlyAsync operation.</summary>
    /// <param name="socket">The socket parameter.</param>
    /// <param name="count">The count parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ReceiveExactlyAsync operation result.</returns>
    /// <exception cref="IOException">Thrown when <c>received == 0</c>.</exception>
    private static async ValueTask<byte[]> ReceiveExactlyAsync(
        Socket socket,
        int count,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        int received;
        for (var read = 0; read < count; read += received)
        {
            received = await socket
                .ReceiveAsync(
                    buffer.AsMemory(read, count - read),
                    SocketFlags.None,
                    cancellationToken)
                .ConfigureAwait(false);
            if (received == 0)
            {
                throw new IOException(
                    "The PLC connection dropped while waiting for response data.");
            }
        }

        return buffer;
    }

    /// <summary>Executes the ReceiveTcpAsync operation.</summary>
    /// <param name="socket">The socket parameter.</param>
    /// <param name="expectedResponseLength">The expectedResponseLength parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ReceiveTcpAsync operation result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>_options is null</c>.</exception>
    private async ValueTask<byte[]> ReceiveTcpAsync(
        Socket socket,
        int? expectedResponseLength,
        CancellationToken cancellationToken)
    {
        if (_options is null)
        {
            throw new InvalidOperationException(MitsubishiMessages.TransportNotConfigured);
        }

        if (expectedResponseLength.HasValue)
        {
            return await ReceiveExactlyAsync(
                    socket,
                    expectedResponseLength.Value,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (_options.DataCode == CommunicationDataCode.Ascii)
        {
            return await ReceiveAsciiTcpAsync(socket, _options.FrameType, cancellationToken)
                .ConfigureAwait(false);
        }

        var prefixLength = _options.FrameType == MitsubishiFrameType.FourE
            ? MitsubishiNumericConstants.Fifteen
            : MitsubishiNumericConstants.Eleven;
        var prefix = await ReceiveExactlyAsync(socket, prefixLength, cancellationToken)
            .ConfigureAwait(false);
        var responseDataLength = _options.FrameType switch
        {
            MitsubishiFrameType.ThreeE =>
                BitConverter.ToUInt16(prefix, MitsubishiNumericConstants.Seven),
            MitsubishiFrameType.FourE =>
                BitConverter.ToUInt16(prefix, MitsubishiNumericConstants.Eleven),
            _ => MitsubishiNumericConstants.Two,
        };
        var remaining = responseDataLength - MitsubishiNumericConstants.Two;
        if (remaining <= 0)
        {
            return prefix;
        }

        var payload = await ReceiveExactlyAsync(socket, remaining, cancellationToken)
            .ConfigureAwait(false);
        return TransportHelpers.Combine(prefix, payload);
    }

    /// <summary>Executes the EnsureConnectedCoreAsync operation.</summary>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The EnsureConnectedCoreAsync operation result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>_options is null</c>.</exception>
    private async ValueTask EnsureConnectedCoreAsync(CancellationToken cancellationToken)
    {
        if (IsConnected)
        {
            return;
        }

        if (_options is null)
        {
            throw new InvalidOperationException(MitsubishiMessages.TransportNotConfigured);
        }

        await CloseSocketAsync().ConfigureAwait(false);
        var protocolType =
            _options.TransportKind == MitsubishiTransportKind.Tcp
                ? ProtocolType.Tcp
                : ProtocolType.Udp;
        var socketType =
            _options.TransportKind == MitsubishiTransportKind.Tcp
                ? SocketType.Stream
                : SocketType.Dgram;
        var socket = new Socket(AddressFamily.InterNetwork, socketType, protocolType)
        {
            SendTimeout = (int)_options.ResolvedTimeout.TotalMilliseconds,
            ReceiveTimeout = (int)_options.ResolvedTimeout.TotalMilliseconds,
        };
        Volatile.Write(ref _socket, socket);
        var addresses = await Dns.GetHostAddressesAsync(_options.Host, cancellationToken)
            .ConfigureAwait(false);
        var address = TransportHelpers.FindIpv4Address(addresses) ?? IPAddress.Parse(_options.Host);
        await socket
            .ConnectAsync(new IPEndPoint(address, _options.Port), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Executes the CloseSocketAsync operation.</summary>
    /// <returns>The CloseSocketAsync operation result.</returns>
    private ValueTask CloseSocketAsync()
    {
        var socket = Interlocked.Exchange(ref _socket, null);
        try
        {
            socket?.Dispose();
        }
        catch (SocketException) { }
        catch (ObjectDisposedException) { }

        return ValueTask.CompletedTask;
    }

    /// <summary>Provides stateless socket transport helpers.</summary>
    private static class TransportHelpers
    {
        /// <summary>Combines response sections into a contiguous buffer.</summary>
        /// <param name="prefix">The response prefix.</param>
        /// <param name="payload">The response payload.</param>
        /// <returns>A buffer containing the prefix followed by the payload.</returns>
        internal static byte[] Combine(byte[] prefix, byte[] payload)
        {
            var result = new byte[prefix.Length + payload.Length];
            Buffer.BlockCopy(prefix, 0, result, 0, prefix.Length);
            Buffer.BlockCopy(payload, 0, result, prefix.Length, payload.Length);
            return result;
        }

        /// <summary>Finds the first IPv4 address in a resolved address collection.</summary>
        /// <param name="addresses">The resolved addresses.</param>
        /// <returns>The first IPv4 address, or <see langword="null"/> when none exists.</returns>
        internal static IPAddress? FindIpv4Address(IReadOnlyList<IPAddress> addresses)
        {
            foreach (var address in addresses)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    return address;
                }
            }

            return null;
        }
    }
}
