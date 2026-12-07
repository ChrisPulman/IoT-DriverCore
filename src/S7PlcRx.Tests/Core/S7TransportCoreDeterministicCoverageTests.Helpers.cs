// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

using System.Runtime.CompilerServices;
using IoT.Driver.S7PlcRx.Core;
using IoT.Driver.S7PlcRx.Enterprise;
using IoT.Driver.S7PlcRx.Enums;
using TUnitAssert = TUnit.Assertions.Assert;

namespace IoT.Driver.S7PlcRx.Tests.Core;

/// <summary>Provides deterministic coverage for the S7 connection pool, metrics, and socket transport.</summary>
public sealed partial class S7TransportCoreDeterministicCoverageTests
{
    /// <summary>Invokes a typed transport operation for deterministic fault coverage.</summary>
    /// <param name="transport">The transport argument.</param>
    /// <param name="methodName">The methodName argument.</param>
    /// <param name="arguments">The arguments argument.</param>
    /// <exception cref="InvalidOperationException">The deterministic test fixture cannot complete the requested operation.</exception>
    private static void InvokePrivate(S7SocketRx transport, string methodName, params object?[] arguments)
    {
        var access = new S7SocketRx.TestAccess(transport);
        switch (methodName)
        {
            case "ReportMetrics":
                {
                    access.ReportMetrics();
                    break;
                }

            case "RestartConnection":
                {
                    access.Restart();
                    break;
                }

            case "ProbeAvailabilityAndNotify":
                {
                    access.Probe((IObserver<bool>)arguments[0]!);
                    break;
                }

            case "UpdateNegotiatedPduLength":
                {
                    access.Negotiate((byte[])arguments[0]!, (int)arguments[1]!);
                    break;
                }

            default:
                {
                    throw new InvalidOperationException(methodName);
                }
        }
    }

    /// <summary>Evaluates a typed transport operation.</summary>
    /// <typeparam name="T">The expected result type.</typeparam>
    /// <param name="transport">The transport argument.</param>
    /// <param name="methodName">The methodName argument.</param>
    /// <param name="arguments">The arguments argument.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">The deterministic test fixture cannot complete the requested operation.</exception>
    private static T InvokePrivate<T>(S7SocketRx transport, string methodName, params object?[] arguments)
    {
        var access = new S7SocketRx.TestAccess(transport);
        return (T)(object)(methodName switch
        {
            "PerformLightweightConnectionCheck" => access.CheckLightweight(),
            "CheckConnectionStatusOptimized" => access.CheckConnection(),
            "EvaluateConnectionStateWithHysteresis" => access.EvaluateConnection(),
            _ => throw new InvalidOperationException(methodName),
        });
    }

    /// <summary>Runs a typed asynchronous transport operation.</summary>
    /// <param name="transport">The transport argument.</param>
    /// <param name="methodName">The methodName argument.</param>
    /// <param name="arguments">The arguments argument.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">The deterministic test fixture cannot complete the requested operation.</exception>
    private static Task InvokePrivateTaskAsync(S7SocketRx transport, string methodName, params object?[] arguments)
    {
        var access = new S7SocketRx.TestAccess(transport);
        return methodName switch
        {
            "ProbeAvailabilityAndNotifyAsync" => access.ProbeAsync((IObserver<bool>)arguments[0]!),
            "ObserveAvailabilityAsync" => access.ObserveAsync((IObserver<bool>)arguments[0]!),
            _ => throw new InvalidOperationException(methodName),
        };
    }

    /// <summary>Runs a typed asynchronous transport operation returning a result.</summary>
    /// <typeparam name="T">The expected result type.</typeparam>
    /// <param name="transport">The transport argument.</param>
    /// <param name="methodName">The methodName argument.</param>
    /// <param name="arguments">The arguments argument.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">The deterministic test fixture cannot complete the requested operation.</exception>
    private static Task<T> InvokePrivateTaskAsync<T>(S7SocketRx transport, string methodName, params object?[] arguments)
    {
        var access = new S7SocketRx.TestAccess(transport);
        object result = methodName switch
        {
            "CheckPortAvailabilityAsync" => access.CheckPortAsync(),
            "InitializeSiemensConnectionOptimizedAsync" => access.InitializeAsync(),
            "ConnectWithProfileAsync" => access.ConnectAsync(),
            "PerformOptimizedHandshakeNetStandardAsync" or "PerformOptimizedHandshakeModernAsync" =>
                access.HandshakeAsync((Socket)arguments[0]!, (byte[])arguments[1]!, arguments.Length > 3 ? (CancellationToken)arguments[3]! : CancellationToken.None),
            "ReceiveTpktExactNetStandardAsync" or "ReceiveTpktExactModernAsync" =>
                access.ReceiveTpktAsync((Socket)arguments[0]!, (byte[])arguments[1]!, (int)arguments[2]!, arguments.Length > 3 ? (CancellationToken)arguments[3]! : CancellationToken.None),
            _ => throw new InvalidOperationException(methodName),
        };
        return (Task<T>)result;
    }

    /// <summary>Reads typed transport lifecycle state.</summary>
    /// <typeparam name="T">The expected result type.</typeparam>
    /// <param name="transport">The transport argument.</param>
    /// <param name="fieldName">The fieldName argument.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">The deterministic test fixture cannot complete the requested operation.</exception>
    private static T GetPrivateField<T>(S7SocketRx transport, string fieldName)
    {
        var access = new S7SocketRx.TestAccess(transport);
        object value = fieldName switch
        {
            "_metricsSubject" => access.Metrics,
            "_socketExceptionSubject" => typeof(T) == typeof(IDisposable) ? access.Exceptions : access,
            "_consecutiveConnectionFailures" => access.ConnectionFailures,
            "_availabilityProbeTask" => access.ProbeTask,
            "_lifetimeCancellation" => access.Lifetime,
            _ => throw new InvalidOperationException(fieldName),
        };
        return (T)value;
    }

    /// <summary>Configures typed transport fault state.</summary>
    /// <typeparam name="T">The field value type.</typeparam>
    /// <param name="transport">The transport argument.</param>
    /// <param name="fieldName">The fieldName argument.</param>
    /// <param name="value">The value argument.</param>
    /// <exception cref="InvalidOperationException">The deterministic test fixture cannot complete the requested operation.</exception>
    private static void SetPrivateField<T>(S7SocketRx transport, string fieldName, T value)
    {
        var access = new S7SocketRx.TestAccess(transport);
        switch (fieldName)
        {
            case "_initComplete":
                {
                    access.Initialized = (bool)(object)value!;
                    break;
                }

            case "_isConnected":
                {
                    access.Connected = (bool?)(object?)value;
                    break;
                }

            case "_isAvailable":
                {
                    access.Available = (bool?)(object?)value;
                    break;
                }

            case "_disposedValue":
                {
                    access.Disposed = (bool)(object)value!;
                    break;
                }

            case "_consecutiveConnectionFailures":
                {
                    access.ConnectionFailures = (int)(object)value!;
                    break;
                }

            case "_socket":
                {
                    access.Socket = (Socket?)(object?)value;
                    break;
                }

            case "_disposable":
                {
                    access.Subscription = (IDisposable)(object)value!;
                    break;
                }

            default:
                {
                    throw new InvalidOperationException(fieldName);
                }
        }
    }

    /// <summary>Publishes through the typed exception signal access.</summary>
    /// <param name="instance">The instance argument.</param>
    /// <param name="argument">The published value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void InvokeObjectMethod(object instance, object? argument) =>
            ((S7SocketRx.TestAccess)instance).NotifyException((Exception?)argument);

    /// <summary>Identifies the programming TSAP profile used by these tests.</summary>
    /// <param name="profileName">The profileName argument.</param>
    /// <returns>The operation result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetPrivateTsapProfile(string profileName) => profileName;

    /// <summary>Sends one frame and invokes the private modern TPKT receiver.</summary>
    /// <param name="frame">The frame bytes.</param>
    /// <param name="expectedMinimum">The expected minimum packet length.</param>
    /// <returns>The private receive result.</returns>
    private static async Task<int> ReceivePrivateTpktAsync(byte[] frame, int expectedMinimum)
    {
        var (transportSocket, peerSocket) = await CreateConnectedSocketPairAsync();
#if NETFRAMEWORK
        const string receiveMethodName = "ReceiveTpktExactNetStandardAsync";
        object?[] receiveArguments = [transportSocket, new byte[HandshakeReceiveBufferLength], expectedMinimum];
#else
        const string receiveMethodName = "ReceiveTpktExactModernAsync";
        object?[] receiveArguments =
        [
            transportSocket,
            new byte[HandshakeReceiveBufferLength],
            expectedMinimum,
            CancellationToken.None,
        ];
#endif
        using var peer = peerSocket;
        using var transport = new S7SocketRx(
            IPAddress.Loopback.ToString(),
            CpuType.S71500,
            RackNumber,
            SlotNumber,
            transportSocket,
            TimeProvider.System);
        SendAll(peer, frame);
        peer.Shutdown(SocketShutdown.Send);
        return await InvokePrivateTaskAsync<int>(
            transport,
            receiveMethodName,
            receiveArguments);
    }

    /// <summary>Rejects one connection handshake for every supported TSAP profile.</summary>
    /// <param name="listener">The loopback listener.</param>
    private static void RejectHandshakeProfiles(TcpListener listener)
    {
        for (var profile = 0; profile < TsapProfileCount; profile++)
        {
            using var peer = listener.AcceptSocket();
            _ = ReceiveExact(peer, new byte[ConnectionRequestLength]);
            SendAll(peer, [TpktVersion, 0, 0, TpktHeaderLength]);
        }
    }

    /// <summary>Creates a disposable that throws from its analyzer-owned callback.</summary>
    /// <returns>The throwing disposable.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable CreateThrowingDisposable() =>
        ReactiveUI.Primitives.Disposables.Scope.Create(
            static () => throw new InvalidOperationException("Scripted disposal failure."));

    /// <summary>Creates a response whose parameter section begins outside the supplied frame.</summary>
    /// <returns>The malformed response.</returns>
    private static byte[] CreateResponseWithDataOutsideFrame()
    {
        var response = new byte[MultiVarResponseDataOffset];
        response[MultiVarParameterLengthHighOffset] = byte.MaxValue;
        response[MultiVarParameterLengthLowOffset] = byte.MaxValue;
        return response;
    }

    /// <summary>Creates a result that declares two payload bytes but supplies only one.</summary>
    /// <returns>The truncated response.</returns>
    private static byte[] CreateResponseWithTruncatedItemData()
    {
        var response = new byte[MultiVarResponseDataOffset + MultiVarItemHeaderLength + 1];
        response[MultiVarResponseDataOffset] = S7Success;
        response[MultiVarResponseDataOffset + MultiVarBitLengthLowOffset] = MultiVarTwoBytePayloadBitLength;
        return response;
    }

    /// <summary>Verifies the injected-socket constructor rejects null dependencies.</summary>
    /// <returns>A task that represents the asynchronous assertions.</returns>
    private static async Task VerifySocketConstructorGuardsAsync()
    {
        using var nullIpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var nullTimeProviderSocket = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp);
        await TUnitAssert.That(
            () => new S7SocketRx(
                null!,
                CpuType.S71500,
                RackNumber,
                SlotNumber,
                nullIpSocket,
                TimeProvider.System))
            .Throws<ArgumentNullException>();
        await TUnitAssert.That(
            static () => new S7SocketRx(
                IPAddress.Loopback.ToString(),
                CpuType.S71500,
                RackNumber,
                SlotNumber,
                null!,
                TimeProvider.System))
            .Throws<ArgumentNullException>();
        await TUnitAssert.That(
            () => new S7SocketRx(
                IPAddress.Loopback.ToString(),
                CpuType.S71500,
                RackNumber,
                SlotNumber,
                nullTimeProviderSocket,
                null!))
            .Throws<ArgumentNullException>();
    }

    /// <summary>Sends one malformed frame over loopback and returns the ISO receive result.</summary>
    /// <param name="frame">The malformed frame.</param>
    /// <returns>The ISO receive result.</returns>
    private static async Task<int> ReceiveMalformedIsoFrameAsync(byte[] frame)
    {
        var (transportSocket, peerSocket) = await CreateConnectedSocketPairAsync();
        using var peer = peerSocket;
        using var transport = new S7SocketRx(
            IPAddress.Loopback.ToString(),
            CpuType.S71500,
            RackNumber,
            SlotNumber,
            transportSocket,
            TimeProvider.System);
        SendAll(peer, frame);
        peer.Shutdown(SocketShutdown.Send);
        var buffer = new byte[StandardPduLength];
        return transport.ReceiveIsoData(new(), ref buffer);
    }

    /// <summary>Creates a connected IPv4 loopback socket pair.</summary>
    /// <returns>The transport and peer sockets.</returns>
    private static async Task<(Socket Transport, Socket Peer)> CreateConnectedSocketPairAsync()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var endpoint = (IPEndPoint)listener.LocalEndpoint;
            var acceptTask = Task.Run(() => listener.AcceptSocket());
            var transport = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            await transport.ConnectAsync(endpoint);
            return (transport, await acceptTask);
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>Reads exactly one complete buffer from a socket.</summary>
    /// <param name="socket">The source socket.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <returns>The number of bytes received.</returns>
    private static int ReceiveExact(Socket socket, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var received = socket.Receive(buffer, total, buffer.Length - total, SocketFlags.None);
            if (received <= 0)
            {
                break;
            }

            total += received;
        }

        return total;
    }

    /// <summary>Sends a complete buffer to a socket.</summary>
    /// <param name="socket">The destination socket.</param>
    /// <param name="buffer">The source buffer.</param>
    private static void SendAll(Socket socket, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            total += socket.Send(buffer, total, buffer.Length - total, SocketFlags.None);
        }
    }

    /// <summary>Responds to the first and continuation SZL requests.</summary>
    /// <param name="peer">The loopback peer socket.</param>
    private static void RespondToSzlRequests(Socket peer)
    {
        _ = ReceiveExact(peer, new byte[SzlRequestLength]);
        SendAll(peer, CreateSzlResponse(true, false, 1, [0x11, 0x22]));
        _ = ReceiveExact(peer, new byte[SzlRequestLength]);
        SendAll(peer, CreateSzlResponse(false, true, SecondSzlSequence, [0x33, 0x44]));
    }

    /// <summary>Responds to one SZL request with a failing protocol return code.</summary>
    /// <param name="peer">The loopback peer socket.</param>
    private static void RespondWithSzlProtocolError(Socket peer)
    {
        _ = ReceiveExact(peer, new byte[SzlRequestLength]);
        var response = CreateSzlResponse(true, true, 1, [0x11, 0x22]);
        response[SzlReturnCodeOffset] = S7Failure;
        SendAll(peer, response);
    }

    /// <summary>Creates one protocol-valid SZL response packet.</summary>
    /// <param name="first">Whether the response is the first data unit.</param>
    /// <param name="last">Whether the response is the final data unit.</param>
    /// <param name="sequence">The response sequence number.</param>
    /// <param name="payload">The response payload.</param>
    /// <returns>The encoded SZL response.</returns>
    private static byte[] CreateSzlResponse(bool first, bool last, byte sequence, byte[] payload)
    {
        var payloadOffset = first ? FirstSzlPayloadOffset : ContinuationSzlPayloadOffset;
        var response = new byte[payloadOffset + payload.Length];
        response[0] = 0x03;
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(TpktLengthOffset), (ushort)response.Length);
        response[SzlSequenceOffset] = sequence;
        response[SzlLastDataUnitOffset] = last ? (byte)0 : (byte)1;
        response[SzlReturnCodeOffset] = S7Success;
        var encodedDataLength = payload.Length + (first ? FirstSzlMetadataLength : 0);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(SzlDataLengthOffset), (ushort)encodedDataLength);
        if (first)
        {
            BinaryPrimitives.WriteUInt16BigEndian(
                response.AsSpan(SzlTotalLengthOffset),
                FirstSzlPayloadLength);
        }

        payload.CopyTo(response, payloadOffset);
        return response;
    }

    /// <summary>Records observer notifications for deterministic private-path assertions.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    private sealed class RecordingObserver<T> : IObserver<T>
    {
        /// <summary>Gets the recorded values.</summary>
        public List<T> Values { get; } = [];

        /// <summary>Gets the recorded errors.</summary>
        public List<Exception> Errors { get; } = [];

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => Errors.Add(error);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(T value) => Values.Add(value);
    }
}
