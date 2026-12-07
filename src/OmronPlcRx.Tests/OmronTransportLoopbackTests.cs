// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using IoT.Driver.OmronPlcRx.Core;
using IoT.Driver.OmronPlcRx.Core.Channels;
using IoT.Driver.OmronPlcRx.Core.Requests;
using IoT.Driver.OmronPlcRx.Enums;
using TUnit.Core;
using NetUdpClient = System.Net.Sockets.UdpClient;

namespace IoT.Driver.OmronPlcRx.Tests;

/// <summary>Exercises FINS TCP and UDP channels against deterministic loopback PLC peers.</summary>
public sealed class OmronTransportLoopbackTests
{
    /// <summary>Gets the TCP FINS header length.</summary>
    private const int TcpHeaderLength = 16;

    /// <summary>Gets the TCP envelope length-field offset.</summary>
    private const int TcpLengthOffset = 4;

    /// <summary>Gets the TCP envelope command-field offset.</summary>
    private const int TcpCommandOffset = 11;

    /// <summary>Gets the TCP envelope bytes following the length field.</summary>
    private const int TcpLengthOverhead = 8;

    /// <summary>Gets the FINS response length without payload data.</summary>
    private const int EmptyFinsResponseLength = 14;

    /// <summary>Gets the FINS service identifier offset.</summary>
    private const int FinsServiceIdOffset = 9;

    /// <summary>Gets the FINS command-code offset.</summary>
    private const int FinsCommandCodeOffset = 10;

    /// <summary>Gets the FINS subcommand-code offset.</summary>
    private const int FinsSubcommandCodeOffset = 11;

    /// <summary>Gets the deterministic transport timeout.</summary>
    private const int TimeoutMilliseconds = 2000;

    /// <summary>Gets the deterministic transport error timeout.</summary>
    private const int ErrorTimeoutMilliseconds = 30;

    /// <summary>Gets the deterministic peer hold duration.</summary>
    private const int PeerHoldMilliseconds = 100;

    /// <summary>Gets the local FINS node identifier.</summary>
    private const byte LocalNode = 1;

    /// <summary>Gets the remote FINS node identifier.</summary>
    private const byte RemoteNode = 2;

    /// <summary>Gets the TCP node-address response command.</summary>
    private const byte NodeAddressResponseCommand = 1;

    /// <summary>Gets the TCP FINS-frame command.</summary>
    private const byte FinsFrameCommand = 2;

    /// <summary>Gets the number of deterministic TCP error codes.</summary>
    private const int TcpErrorCodeCount = 10;

    /// <summary>Gets the first reserved TCP error code.</summary>
    private const byte ReservedErrorCode = 3;

    /// <summary>Gets the TCP unsupported-command error code.</summary>
    private const byte UnsupportedCommandErrorCode = 20;

    /// <summary>Gets the TCP request-too-long error code.</summary>
    private const byte RequestTooLongErrorCode = 21;

    /// <summary>Gets the TCP request-too-short error code.</summary>
    private const byte RequestTooShortErrorCode = 22;

    /// <summary>Gets the TCP request-format error code.</summary>
    private const byte RequestFormatErrorCode = 23;

    /// <summary>Gets the TCP unsupported-protocol error code.</summary>
    private const byte UnsupportedProtocolErrorCode = 24;

    /// <summary>Gets the TCP connection-limit error code.</summary>
    private const byte ConnectionLimitErrorCode = 25;

    /// <summary>Gets the shift for the most significant byte of a 32-bit integer.</summary>
    private const int MostSignificantByteShift = 24;

    /// <summary>Gets the shift for the second byte of a 32-bit integer.</summary>
    private const int SecondByteShift = 16;

    /// <summary>Gets the shift for the third byte of a 32-bit integer.</summary>
    private const int ThirdByteShift = 8;

    /// <summary>Gets the surplus TCP bytes appended after a valid FINS response.</summary>
    private static readonly byte[] SurplusTcpBytes = [LocalNode, RemoteNode, ReservedErrorCode];

    /// <summary>Verifies TCP negotiation and FINS request framing over a real loopback socket.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TcpChannel_NegotiatesAndProcessesFinsFrameOverLoopbackAsync()
    {
        var portSource = CreatePortSource();
        var peer = RunTcpPeerAsync(portSource);
        var port = await portSource.Task;
        using var channel = new TCPChannel(IPAddress.Loopback.ToString(), port);
        using var requestConnection = CreateRequestConnection();
        try
        {
            await channel.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
            var request = ReadClockRequest.CreateNew(requestConnection);
            var result = await channel.ProcessRequestAsync(
                request,
                TimeoutMilliseconds,
                0,
                CancellationToken.None);
            var peerResult = await peer;

            await Assert.That(channel.LocalNodeID).IsEqualTo(LocalNode);
            await Assert.That(channel.RemoteNodeID).IsEqualTo(RemoteNode);
            await Assert.That(result.Response.ServiceID).IsEqualTo(request.ServiceID);
            await Assert.That(result.BytesSent > 0).IsTrue();
            await Assert.That(result.BytesReceived > 0).IsTrue();
            await Assert.That(peerResult.NegotiationCommand).IsEqualTo((byte)0);
            await Assert.That(peerResult.FinsCommand).IsEqualTo(FinsFrameCommand);
        }
        finally
        {
            await peer;
        }
    }

    /// <summary>Verifies UDP FINS request and response framing over a real loopback datagram socket.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task UdpChannel_ProcessesFinsFrameOverLoopbackAsync()
    {
        var portSource = CreatePortSource();
        var peer = RunUdpPeerAsync(portSource);
        var port = await portSource.Task;
        using var channel = new UDPChannel(IPAddress.Loopback.ToString(), port);
        using var requestConnection = CreateRequestConnection();
        try
        {
            await channel.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
            var request = ReadClockRequest.CreateNew(requestConnection);
            var result = await channel.ProcessRequestAsync(
                request,
                TimeoutMilliseconds,
                0,
                CancellationToken.None);
            var receivedLength = await peer;

            await Assert.That(receivedLength > 0).IsTrue();
            await Assert.That(result.Response.ServiceID).IsEqualTo(request.ServiceID);
            await Assert.That(result.PacketsSent).IsEqualTo(1);
            await Assert.That(result.PacketsReceived).IsEqualTo(1);
        }
        finally
        {
            await peer;
        }
    }

    /// <summary>Verifies uninitialized channels and TCP parser validation errors.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Channels_RejectUninitializedAndMalformedFramesAsync()
    {
        using var requestConnection = CreateRequestConnection();
        var request = ReadClockRequest.CreateNew(requestConnection);
        using var tcp = new TCPChannel(IPAddress.Loopback.ToString(), TimeoutMilliseconds);
        using var udp = new UDPChannel(IPAddress.Loopback.ToString(), TimeoutMilliseconds);

        await AssertThrowsAsync<OmronPLCException>(
            () => tcp.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None));
        await AssertThrowsAsync<OmronPLCException>(
            () => udp.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None));

        await Assert.That(() => tcp.ValidateTcpHeader([])).Throws<OmronPLCException>();
        await Assert.That(() => tcp.ValidateTcpHeader(new(new byte[TcpLengthOverhead])))
            .Throws<OmronPLCException>();
    }

    /// <summary>Verifies malformed TCP lengths, commands, and payloads are rejected.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TcpChannel_RejectsMalformedPayloadsAsync()
    {
        using var tcp = new TCPChannel(IPAddress.Loopback.ToString(), TimeoutMilliseconds);
        await Assert.That(() => tcp.ValidateTcpPayload([], TcpCommandCode.FINSFrame, EmptyFinsResponseLength))
            .Throws<OmronPLCException>();
        await Assert.That(() => tcp.ValidateTcpPayload(
            new(new byte[EmptyFinsResponseLength - 1]),
            TcpCommandCode.FINSFrame,
            EmptyFinsResponseLength)).Throws<OmronPLCException>();

        await AssertTcpErrorMessagesAsync(tcp);
    }

    /// <summary>Verifies malformed TCP responses are rejected through the channel's request path.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TcpChannel_RejectsMalformedLoopbackResponsesAsync()
    {
        var invalidHeader = CreateTcpFrame(FinsFrameCommand, new byte[EmptyFinsResponseLength]);
        invalidHeader[0] = 0;
        var invalidLength = CreateTcpFrame(FinsFrameCommand, []);
        invalidLength[TcpLengthOffset + ReservedErrorCode] = TcpLengthOverhead;
        var wrongCommand = CreateTcpFrame(NodeAddressResponseCommand, CreateNodeAddressPayload());
        var shortFrame = CreateTcpFrame(FinsFrameCommand, [0xC0]);
        var invalidPayload = CreateTcpFrame(FinsFrameCommand, new byte[EmptyFinsResponseLength]);

        foreach (var response in new[] { invalidHeader, invalidLength, wrongCommand, shortFrame, invalidPayload })
        {
            await AssertMalformedTcpResponseAsync(response);
        }
    }

    /// <summary>Verifies TCP negotiation rejects short and invalid node assignments.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TcpChannel_RejectsInvalidNegotiationAssignmentsAsync()
    {
        await AssertTcpNegotiationFailureAsync([]);
        await AssertTcpNegotiationFailureAsync(
            [0, 0, 0, 0, 0, 0, 0, RemoteNode]);
        await AssertTcpNegotiationFailureAsync(
            [0, 0, 0, LocalNode, 0, 0, 0, 0]);
    }

    /// <summary>Verifies TCP and UDP receive timeouts are translated to Omron errors.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Channels_TranslateLoopbackReceiveTimeoutsAsync()
    {
        using var connection = CreateRequestConnection();
        var request = ReadClockRequest.CreateNew(connection);
        var tcpPortSource = CreatePortSource();
        var tcpPeer = RunTcpTimeoutPeerAsync(tcpPortSource);
        using var tcp = new TCPChannel(
            IPAddress.Loopback.ToString(),
            await tcpPortSource.Task);
        await tcp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await AssertThrowsAsync<OmronPLCException>(
            () => tcp.ProcessRequestAsync(
                request,
                ErrorTimeoutMilliseconds,
                0,
                CancellationToken.None));
        await tcpPeer;

        var udpPortSource = CreatePortSource();
        var udpPeer = RunUdpTimeoutPeerAsync(udpPortSource);
        using var udp = new UDPChannel(
            IPAddress.Loopback.ToString(),
            await udpPortSource.Task);
        await udp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await AssertThrowsAsync<OmronPLCException>(
            () => udp.ProcessRequestAsync(
                request,
                ErrorTimeoutMilliseconds,
                0,
                CancellationToken.None));
        await udpPeer;
    }

    /// <summary>Verifies mismatched responses trigger cleanup of surplus loopback packets.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Channels_PurgeSurplusLoopbackPacketsAsync()
    {
        using var connection = CreateRequestConnection();
        var request = ReadClockRequest.CreateNew(connection);
        var tcpPortSource = CreatePortSource();
        var tcpPeer = RunTcpSurplusPeerAsync(tcpPortSource);
        using var tcp = new TCPChannel(IPAddress.Loopback.ToString(), await tcpPortSource.Task);
        await tcp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await AssertThrowsAsync<OmronPLCException>(
            () => tcp.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None));
        await tcpPeer;

        var udpPortSource = CreatePortSource();
        var udpPeer = RunUdpSurplusPeerAsync(udpPortSource);
        using var udp = new UDPChannel(IPAddress.Loopback.ToString(), await udpPortSource.Task);
        await udp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await AssertThrowsAsync<OmronPLCException>(
            () => udp.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None));
        await udpPeer;
    }

    /// <summary>Verifies channel initialization replaces live transport clients.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Channels_ReinitializeLiveLoopbackClientsAsync()
    {
        var tcpPortSource = CreatePortSource();
        var tcpPeer = RunTcpReinitializePeerAsync(tcpPortSource);
        using var tcp = new TCPChannel(IPAddress.Loopback.ToString(), await tcpPortSource.Task);
        await tcp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await tcp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await tcpPeer;

        using var udp = new UDPChannel(IPAddress.Loopback.ToString(), TimeoutMilliseconds);
        await udp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await udp.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
        await Assert.That(tcp.RemoteNodeID).IsEqualTo(RemoteNode);
    }

    /// <summary>Verifies UDP purge classification and payload validation diagnostics.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task UdpChannel_ClassifiesPurgeAndPayloadFailuresAsync()
    {
        using var udp = new UDPChannel(
            IPAddress.Loopback.ToString(),
            TimeoutMilliseconds);
        foreach (var exception in new Exception[]
        {
            new TimeoutException(),
            new ObjectDisposedException(nameof(udp)),
            new SocketException((int)SocketError.ConnectionReset),
        })
        {
            await Assert.That(UDPChannel.IsPurgeException(exception)).IsTrue();
        }

        await Assert.That(UDPChannel.IsPurgeException(new InvalidOperationException())).IsFalse();
        await Assert.That(() => udp.ValidateReceivedData(new(new byte[EmptyFinsResponseLength - 1])))
            .Throws<OmronPLCException>();
        await Assert.That(() => udp.ValidateReceivedData(new(new byte[EmptyFinsResponseLength])))
            .Throws<OmronPLCException>();
    }

    /// <summary>Asserts one invalid TCP node negotiation fails deterministically.</summary>
    /// <param name="payload">Node response payload.</param>
    /// <returns>A task that represents the assertion.</returns>
    private static async Task AssertTcpNegotiationFailureAsync(byte[] payload)
    {
        var portSource = CreatePortSource();
        var peer = RunTcpNegotiationPeerAsync(portSource, payload);
        using var channel = new TCPChannel(
            IPAddress.Loopback.ToString(),
            await portSource.Task);
        await AssertThrowsAsync<OmronPLCException>(
            () => channel.InitializeAsync(
                TimeoutMilliseconds,
                CancellationToken.None));
        await peer;
    }

    /// <summary>Asserts that a loopback TCP response is rejected by a request.</summary>
    /// <param name="response">The malformed TCP response.</param>
    /// <returns>A task representing the assertion and peer lifetime.</returns>
    private static async Task AssertMalformedTcpResponseAsync(byte[] response)
    {
        var portSource = CreatePortSource();
        var peer = RunMalformedTcpResponsePeerAsync(portSource, response);
        using var channel = new TCPChannel(IPAddress.Loopback.ToString(), await portSource.Task);
        using var connection = CreateRequestConnection();
        try
        {
            await channel.InitializeAsync(TimeoutMilliseconds, CancellationToken.None);
            var request = ReadClockRequest.CreateNew(connection);
            await Assert.That(async () => await channel.ProcessRequestAsync(
                request,
                TimeoutMilliseconds,
                0,
                CancellationToken.None)).Throws<OmronPLCException>();
        }
        finally
        {
            await peer;
        }
    }

    /// <summary>Negotiates a TCP connection and sends a selected malformed response.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <param name="response">The malformed TCP response.</param>
    /// <returns>A task representing the peer lifetime.</returns>
    private static async Task RunMalformedTcpResponsePeerAsync(TaskCompletionSource<int> portSource, byte[] response)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        portSource.SetResult(((IPEndPoint)listener.LocalEndpoint).Port);
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        _ = await ReadTcpFrameAsync(stream);
        await WriteSplitAsync(stream, CreateTcpFrame(NodeAddressResponseCommand, CreateNodeAddressPayload()));
        _ = await ReadTcpFrameAsync(stream);
        await stream.WriteAsync(response, CancellationToken.None);
        await stream.FlushAsync(CancellationToken.None);
    }

    /// <summary>Runs one TCP peer that returns a selected node-negotiation payload.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <param name="payload">Negotiation response payload.</param>
    /// <returns>A task that represents the peer lifetime.</returns>
    private static async Task RunTcpNegotiationPeerAsync(
        TaskCompletionSource<int> portSource,
        byte[] payload)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        portSource.SetResult(((IPEndPoint)listener.LocalEndpoint).Port);
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        _ = await ReadTcpFrameAsync(stream);
        await WriteSplitAsync(
            stream,
            CreateTcpFrame(NodeAddressResponseCommand, payload));
    }

    /// <summary>Runs one TCP peer that negotiates then withholds its FINS response.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>A task that represents the peer lifetime.</returns>
    private static async Task RunTcpTimeoutPeerAsync(TaskCompletionSource<int> portSource)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        portSource.SetResult(((IPEndPoint)listener.LocalEndpoint).Port);
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        _ = await ReadTcpFrameAsync(stream);
        await WriteSplitAsync(
            stream,
            CreateTcpFrame(
                NodeAddressResponseCommand,
                CreateNodeAddressPayload()));
        _ = await ReadTcpFrameAsync(stream);
        await Task.Delay(PeerHoldMilliseconds);
    }

    /// <summary>Runs one UDP peer that receives then withholds its FINS response.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>A task that represents the peer lifetime.</returns>
    private static async Task RunUdpTimeoutPeerAsync(TaskCompletionSource<int> portSource)
    {
        using var socket = new NetUdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        portSource.SetResult(((IPEndPoint)socket.Client.LocalEndPoint!).Port);
        _ = await socket.ReceiveAsync(CancellationToken.None);
        await Task.Delay(PeerHoldMilliseconds);
    }

    /// <summary>Runs a TCP peer that appends surplus bytes after a valid response.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>A task that represents the peer lifetime.</returns>
    private static async Task RunTcpSurplusPeerAsync(TaskCompletionSource<int> portSource)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        portSource.SetResult(((IPEndPoint)listener.LocalEndpoint).Port);
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        _ = await ReadTcpFrameAsync(stream);
        await WriteSplitAsync(
            stream,
            CreateTcpFrame(
                NodeAddressResponseCommand,
                CreateNodeAddressPayload()));
        var fins = await ReadTcpFrameAsync(stream);
        var response = CreateFinsResponse(fins.Payload);
        response[FinsServiceIdOffset] ^= byte.MaxValue;
        await WriteSplitAsync(
            stream,
            CreateTcpFrame(
                FinsFrameCommand,
                response));
        await stream.WriteAsync(
            SurplusTcpBytes,
            CancellationToken.None);
        await stream.FlushAsync(CancellationToken.None);
        await Task.Delay(PeerHoldMilliseconds);
    }

    /// <summary>Runs a UDP peer that appends a surplus datagram after a valid response.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>A task that represents the peer lifetime.</returns>
    private static async Task RunUdpSurplusPeerAsync(TaskCompletionSource<int> portSource)
    {
        using var socket = new NetUdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        portSource.SetResult(((IPEndPoint)socket.Client.LocalEndPoint!).Port);
        var request = await socket.ReceiveAsync(CancellationToken.None);
        var response = CreateFinsResponse(request.Buffer);
        response[FinsServiceIdOffset] ^= byte.MaxValue;
        _ = await socket.SendAsync(response, response.Length, request.RemoteEndPoint);
        _ = await socket.SendAsync(
            [LocalNode, RemoteNode, ReservedErrorCode],
            ReservedErrorCode,
            request.RemoteEndPoint);
        await Task.Delay(PeerHoldMilliseconds);
    }

    /// <summary>Runs a TCP peer that negotiates two successive client connections.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>A task that represents the peer lifetime.</returns>
    private static async Task RunTcpReinitializePeerAsync(TaskCompletionSource<int> portSource)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        portSource.SetResult(((IPEndPoint)listener.LocalEndpoint).Port);
        for (var index = 0; index < RemoteNode; index++)
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            _ = await ReadTcpFrameAsync(stream);
            await WriteSplitAsync(
                stream,
                CreateTcpFrame(
                    NodeAddressResponseCommand,
                    CreateNodeAddressPayload()));
        }
    }

    /// <summary>Verifies every TCP error mapping produces a distinct exception message.</summary>
    /// <param name="channel">Channel instance.</param>
    /// <returns>A task that represents the assertion.</returns>
    private static async Task AssertTcpErrorMessagesAsync(TCPChannel channel)
    {
        var errors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var errorCode in new byte[]
        {
            NodeAddressResponseCommand,
            FinsFrameCommand,
            ReservedErrorCode,
            UnsupportedCommandErrorCode,
            RequestTooLongErrorCode,
            RequestTooShortErrorCode,
            RequestFormatErrorCode,
            UnsupportedProtocolErrorCode,
            ConnectionLimitErrorCode,
            byte.MaxValue,
        })
        {
            var exception = channel.CreateTcpErrorException(errorCode);
            _ = errors.Add(exception.Message);
        }

        await Assert.That(errors.Count).IsEqualTo(TcpErrorCodeCount);
    }

    /// <summary>Runs one deterministic TCP FINS peer.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>Observed TCP command values.</returns>
    private static async Task<TcpPeerResult> RunTcpPeerAsync(
        TaskCompletionSource<int> portSource)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        portSource.SetResult(((IPEndPoint)listener.LocalEndpoint).Port);
        try
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var negotiation = await ReadTcpFrameAsync(stream);
            var negotiationResponse = CreateTcpFrame(
                NodeAddressResponseCommand,
                CreateNodeAddressPayload());
            await WriteSplitAsync(stream, negotiationResponse);

            var fins = await ReadTcpFrameAsync(stream);
            var response = CreateTcpFrame(
                FinsFrameCommand,
                CreateFinsResponse(fins.Payload));
            await WriteSplitAsync(stream, response);
            return new(negotiation.Command, fins.Command);
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>Runs one deterministic UDP FINS peer.</summary>
    /// <param name="portSource">Receives the bound loopback port.</param>
    /// <returns>The received request length.</returns>
    private static async Task<int> RunUdpPeerAsync(TaskCompletionSource<int> portSource)
    {
        using var socket = new NetUdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        portSource.SetResult(((IPEndPoint)socket.Client.LocalEndPoint!).Port);
        var request = await socket.ReceiveAsync(CancellationToken.None);
        var response = CreateFinsResponse(request.Buffer);
        _ = await socket.SendAsync(
            response,
            response.Length,
            request.RemoteEndPoint);
        return request.Buffer.Length;
    }

    /// <summary>Creates a continuation-safe port publication source.</summary>
    /// <returns>The source used by a loopback peer.</returns>
    private static TaskCompletionSource<int> CreatePortSource() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Reads one complete FINS TCP frame.</summary>
    /// <param name="stream">Connected TCP stream.</param>
    /// <returns>The decoded command and payload.</returns>
    private static async Task<TcpFrame> ReadTcpFrameAsync(NetworkStream stream)
    {
        var header = new byte[TcpHeaderLength];
        await ReadExactlyAsync(stream, header);
        var bodyLength = ReadBigEndianInt32(header, TcpLengthOffset);
        var payload = new byte[(bodyLength - TcpLengthOverhead)];
        await ReadExactlyAsync(stream, payload);
        return new(header[TcpCommandOffset], payload);
    }

    /// <summary>Reads an exact buffer length from a network stream.</summary>
    /// <param name="stream">Connected network stream.</param>
    /// <param name="buffer">Destination buffer.</param>
    /// <returns>A task that represents the operation.</returns>
    /// <exception cref="EndOfStreamException">Thrown when <c>read == 0</c>.</exception>
    private static async Task ReadExactlyAsync(NetworkStream stream, byte[] buffer)
    {
        int read;
        for (var offset = 0; offset < buffer.Length; offset += read)
        {
            read = await stream.ReadAsync(buffer.AsMemory(offset), CancellationToken.None);
            if (read == 0)
            {
                throw new EndOfStreamException();
            }
        }
    }

    /// <summary>Writes a frame in two packets to exercise incremental receive framing.</summary>
    /// <param name="stream">Connected network stream.</param>
    /// <param name="frame">Frame bytes.</param>
    /// <returns>A task that represents the operation.</returns>
    private static async Task WriteSplitAsync(NetworkStream stream, byte[] frame)
    {
        await stream.WriteAsync(frame.AsMemory(0, TcpHeaderLength), CancellationToken.None);
        await stream.FlushAsync(CancellationToken.None);
        await stream.WriteAsync(frame.AsMemory(TcpHeaderLength), CancellationToken.None);
        await stream.FlushAsync(CancellationToken.None);
    }

    /// <summary>Creates an initialized connection used only to construct FINS requests.</summary>
    /// <returns>The request connection.</returns>
    private static OmronPLCConnection CreateRequestConnection() =>
        new(
            new OmronConnectionOptions(
                LocalNode,
                RemoteNode,
                ConnectionMethod.UDP,
                IPAddress.Loopback.ToString()) { Timeout = TimeoutMilliseconds, Retries = 0, },
            new CoreProtocolCoverageTests.TestChannel().Channel,
            PlcType.CJ2,
            "CJ2M",
            "1.0",
            true);

    /// <summary>Creates a FINS TCP envelope.</summary>
    /// <param name="command">TCP command.</param>
    /// <param name="payload">Command payload.</param>
    /// <returns>The encoded envelope.</returns>
    private static byte[] CreateTcpFrame(byte command, byte[] payload)
    {
        var frame = new byte[TcpHeaderLength + payload.Length];
        frame[0] = (byte)'F';
        frame[1] = (byte)'I';
        frame[2] = (byte)'N';
        frame[3] = (byte)'S';
        WriteBigEndianInt32(frame, TcpLengthOffset, payload.Length + TcpLengthOverhead);
        frame[TcpCommandOffset] = command;
        Array.Copy(payload, 0, frame, TcpHeaderLength, payload.Length);
        return frame;
    }

    /// <summary>Creates the TCP node-address negotiation payload.</summary>
    /// <returns>The node-address payload.</returns>
    private static byte[] CreateNodeAddressPayload() =>
        [0, 0, 0, LocalNode, 0, 0, 0, RemoteNode];

    /// <summary>Creates a successful empty FINS response from a received request.</summary>
    /// <param name="request">Binary FINS request.</param>
    /// <returns>The binary FINS response.</returns>
    private static byte[] CreateFinsResponse(byte[] request)
    {
        var response = new byte[EmptyFinsResponseLength];
        response[0] = 0xC0;
        response[FinsServiceIdOffset] = request[FinsServiceIdOffset];
        response[FinsCommandCodeOffset] = request[FinsCommandCodeOffset];
        response[FinsSubcommandCodeOffset] = request[FinsSubcommandCodeOffset];
        return response;
    }

    /// <summary>Reads a big-endian 32-bit integer.</summary>
    /// <param name="buffer">Source buffer.</param>
    /// <param name="offset">Source offset.</param>
    /// <returns>The decoded value.</returns>
    private static int ReadBigEndianInt32(byte[] buffer, int offset) =>
        (buffer[offset] << MostSignificantByteShift)
        | (buffer[offset + 1] << SecondByteShift)
        | (buffer[offset + FinsFrameCommand] << ThirdByteShift)
        | buffer[offset + ReservedErrorCode];

    /// <summary>Writes a big-endian 32-bit integer.</summary>
    /// <param name="buffer">Destination buffer.</param>
    /// <param name="offset">Destination offset.</param>
    /// <param name="value">Value to encode.</param>
    private static void WriteBigEndianInt32(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> MostSignificantByteShift);
        buffer[offset + 1] = (byte)(value >> SecondByteShift);
        buffer[offset + FinsFrameCommand] = (byte)(value >> ThirdByteShift);
        buffer[offset + ReservedErrorCode] = (byte)value;
    }

    /// <summary>Captures and verifies an asynchronous exception.</summary>
    /// <typeparam name="TException">Expected exception type.</typeparam>
    /// <param name="action">Action to invoke.</param>
    /// <returns>A task that represents the assertion.</returns>
    private static async Task AssertThrowsAsync<TException>(Func<Task> action)
        where TException : Exception =>
        await Assert.That(action).Throws<TException>();

    /// <summary>Stores observed TCP command values.</summary>
    /// <param name="NegotiationCommand">Node negotiation command.</param>
    /// <param name="FinsCommand">FINS frame command.</param>
    private sealed record TcpPeerResult(byte NegotiationCommand, byte FinsCommand);

    /// <summary>Stores a decoded TCP frame.</summary>
    /// <param name="Command">TCP command.</param>
    /// <param name="Payload">Command payload.</param>
    private sealed record TcpFrame(byte Command, byte[] Payload);
}
