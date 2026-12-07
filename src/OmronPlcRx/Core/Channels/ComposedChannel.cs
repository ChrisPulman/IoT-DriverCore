// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading;
using System.Threading.Tasks;
#if REACTIVE_SHIM
using IoT.Driver.OmronPlcRx.Reactive.Core.Results;

namespace IoT.Driver.OmronPlcRx.Reactive.Core.Channels;
#else
using IoT.Driver.OmronPlcRx.Core.Results;

namespace IoT.Driver.OmronPlcRx.Core.Channels;
#endif

/// <summary>Composes channel operations while retaining the shared request orchestration.</summary>
internal sealed class ComposedChannel : BaseChannel
{
    /// <summary>Stores the initialization operation.</summary>
    private readonly Func<int, CancellationToken, Task> _initialize;

    /// <summary>Stores the reconnection operation.</summary>
    private readonly Func<int, CancellationToken, Task> _reinitialize;

    /// <summary>Stores the send operation.</summary>
    private readonly Func<ReadOnlyMemory<byte>, int, CancellationToken, Task<SendMessageResult>> _send;

    /// <summary>Stores the receive operation.</summary>
    private readonly Func<int, CancellationToken, Task<ReceiveMessageResult>> _receive;

    /// <summary>Stores the purge operation.</summary>
    private readonly Func<int, CancellationToken, Task> _purge;

    /// <summary>Initializes a new instance of the <see cref="ComposedChannel"/> class.</summary>
    /// <param name="remoteHost">The remote host.</param>
    /// <param name="port">The remote port.</param>
    /// <param name="initialize">The initialization operation.</param>
    /// <param name="reinitialize">The reconnection operation.</param>
    /// <param name="send">The send operation.</param>
    /// <param name="receive">The receive operation.</param>
    /// <param name="purge">The receive buffer purge operation.</param>
    internal ComposedChannel(
        string remoteHost,
        int port,
        Func<int, CancellationToken, Task> initialize,
        Func<int, CancellationToken, Task> reinitialize,
        Func<ReadOnlyMemory<byte>, int, CancellationToken, Task<SendMessageResult>> send,
        Func<int, CancellationToken, Task<ReceiveMessageResult>> receive,
        Func<int, CancellationToken, Task> purge)
        : base(remoteHost, port)
    {
        _initialize = initialize;
        _reinitialize = reinitialize;
        _send = send;
        _receive = receive;
        _purge = purge;
    }

    /// <inheritdoc />
    internal override Task InitializeAsync(int timeout, CancellationToken cancellationToken) => _initialize(timeout, cancellationToken);

    /// <inheritdoc />
    protected override Task DestroyAndInitializeClientAsync(int timeout, CancellationToken cancellationToken) => _reinitialize(timeout, cancellationToken);

    /// <inheritdoc />
    protected override Task<SendMessageResult> SendMessageAsync(ReadOnlyMemory<byte> message, int timeout, CancellationToken cancellationToken) => _send(message, timeout, cancellationToken);

    /// <inheritdoc />
    protected override Task<ReceiveMessageResult> ReceiveMessageAsync(int timeout, CancellationToken cancellationToken) => _receive(timeout, cancellationToken);

    /// <inheritdoc />
    protected override Task PurgeReceiveBufferAsync(int timeout, CancellationToken cancellationToken) => _purge(timeout, cancellationToken);
}
