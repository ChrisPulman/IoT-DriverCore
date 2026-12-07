// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Core;
#else
namespace IoT.Driver.S7PlcRx.Core;
#endif

/// <summary>Provides typed access to socket transport internals.</summary>
internal partial class S7SocketRx
{
    /// <summary>Provides typed access for deterministic transport fault and lifecycle tests.</summary>
    /// <param name="owner">The transport under test.</param>
    internal sealed class TestAccess(S7SocketRx owner)
    {
        /// <summary>Gets or sets initialization completion.</summary>
        internal bool Initialized { get => owner._initComplete; set => owner._initComplete = value; }

        /// <summary>Gets or sets connection state.</summary>
        internal bool? Connected { get => owner._isConnected; set => owner._isConnected = value; }

        /// <summary>Gets or sets availability state.</summary>
        internal bool? Available { get => owner._isAvailable; set => owner._isAvailable = value; }

        /// <summary>Gets or sets disposal state.</summary>
        internal bool Disposed { get => owner._disposedValue; set => owner._disposedValue = value; }

        /// <summary>Gets or sets connection failures.</summary>
        internal int ConnectionFailures { get => owner._consecutiveConnectionFailures; set => owner._consecutiveConnectionFailures = value; }

        /// <summary>Gets or sets the active socket.</summary>
        internal Socket? Socket { get => owner._socket; set => owner._socket = value; }

        /// <summary>Gets or sets the connection subscription.</summary>
        internal IDisposable Subscription { get => owner._disposable; set => owner._disposable = value; }

        /// <summary>Gets the metric signal lifetime.</summary>
        internal IDisposable Metrics => owner._metricsSubject;

        /// <summary>Gets the exception signal.</summary>
        internal IDisposable Exceptions => owner._socketExceptionSubject;

        /// <summary>Gets the pending availability probe.</summary>
        internal Task ProbeTask => owner._availabilityProbeTask;

        /// <summary>Gets the lifetime cancellation source.</summary>
        internal CancellationTokenSource Lifetime => owner._lifetimeCancellation;

        /// <summary>Publishes a scripted exception notification.</summary>
        /// <param name="error">The error argument.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void NotifyException(Exception? error) => owner._socketExceptionSubject.OnNext(error!);

        /// <summary>Reports current metrics.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void ReportMetrics() => owner.ReportMetrics();

        /// <summary>Requests connection restart.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void Restart() => owner.RestartConnection();

        /// <summary>Checks the socket connection.</summary>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal bool CheckLightweight() => owner.PerformLightweightConnectionCheck();

        /// <summary>Checks optimized connection state.</summary>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal bool CheckConnection() => owner.CheckConnectionStatusOptimized();

        /// <summary>Evaluates connection hysteresis.</summary>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal bool EvaluateConnection() => owner.EvaluateConnectionStateWithHysteresis();

        /// <summary>Probes availability synchronously.</summary>
        /// <param name="observer">The observer argument.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void Probe(IObserver<bool> observer) => owner.ProbeAvailabilityAndNotify(observer);

        /// <summary>Probes availability asynchronously.</summary>
        /// <param name="observer">The observer argument.</param>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal Task ProbeAsync(IObserver<bool> observer) => owner.ProbeAvailabilityAndNotifyAsync(observer);

        /// <summary>Observes availability asynchronously.</summary>
        /// <param name="observer">The observer argument.</param>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal Task ObserveAsync(IObserver<bool> observer) => owner.ObserveAvailabilityAsync(observer);

        /// <summary>Applies negotiated PDU limits.</summary>
        /// <param name="response">The response argument.</param>
        /// <param name="length">The length argument.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void Negotiate(byte[] response, int length) => owner.UpdateNegotiatedPduLength(response, length);

        /// <summary>Checks TCP port availability.</summary>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal Task<bool> CheckPortAsync() => owner.CheckPortAvailabilityAsync();

        /// <summary>Initializes a Siemens connection.</summary>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal Task<bool> InitializeAsync() => owner.InitializeSiemensConnectionOptimizedAsync();

        /// <summary>Connects using the programming profile.</summary>
        /// <returns>The operation result.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal Task<Socket?> ConnectAsync() => owner.ConnectWithProfileAsync(TsapProfile.PG);

        /// <summary>Runs a programming-profile handshake with an explicit receive buffer.</summary>
        /// <param name="socket">The socket argument.</param>
        /// <param name="buffer">The buffer argument.</param>
        /// <param name="cancellationToken">The cancellationToken argument.</param>
        /// <returns>The operation result.</returns>
        internal Task<bool> HandshakeAsync(Socket socket, byte[] buffer, CancellationToken cancellationToken)
        {
#if NETFRAMEWORK
            cancellationToken.ThrowIfCancellationRequested();
            return owner.PerformOptimizedHandshakeNetStandardAsync(socket, buffer, TsapProfile.PG);
#else
            return owner.PerformOptimizedHandshakeModernAsync(socket, buffer, TsapProfile.PG, cancellationToken);
#endif
        }

        /// <summary>Receives an exact TPKT packet.</summary>
        /// <param name="socket">The socket argument.</param>
        /// <param name="buffer">The buffer argument.</param>
        /// <param name="minimum">The minimum argument.</param>
        /// <param name="cancellationToken">The cancellationToken argument.</param>
        /// <returns>The operation result.</returns>
        internal Task<int> ReceiveTpktAsync(Socket socket, byte[] buffer, int minimum, CancellationToken cancellationToken)
        {
#if NETFRAMEWORK
            cancellationToken.ThrowIfCancellationRequested();
            return owner.ReceiveTpktExactNetStandardAsync(socket, buffer, minimum);
#else
            return owner.ReceiveTpktExactModernAsync(socket, buffer, minimum, cancellationToken);
#endif
        }
    }
}
