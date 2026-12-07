// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Provides the ReactiveSerialMitsubishiTransport type.</summary>
internal sealed class ReactiveSerialMitsubishiTransport : IMitsubishiTransport
{
    /// <summary>Creates serial adapters for connection attempts.</summary>
    private readonly Func<MitsubishiSerialOptions, ReactiveSerialPortAdapter> _adapterFactory;

    /// <summary>Stores the gate field.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Stores the serialPort field.</summary>
    private ReactiveSerialPortAdapter? _serialPort;

    /// <summary>Stores the options field.</summary>
    private MitsubishiClientOptions? _options;

    /// <summary>Initializes a new instance of the <see cref="ReactiveSerialMitsubishiTransport"/> class using the production serial adapter.</summary>
    public ReactiveSerialMitsubishiTransport()
        : this(static options => new ReactiveSerialPortAdapter(options))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReactiveSerialMitsubishiTransport"/> class using an injected serial adapter factory.</summary>
    /// <param name="adapterFactory">Creates a fresh adapter for each connection attempt.</param>
    internal ReactiveSerialMitsubishiTransport(
        Func<MitsubishiSerialOptions, ReactiveSerialPortAdapter> adapterFactory)
    {
        ArgumentNullException.ThrowIfNull(adapterFactory);
        _adapterFactory = adapterFactory;
    }

    /// <summary>Gets or sets the IsConnected property.</summary>
    public bool IsConnected => _serialPort?.IsOpen ?? false;

    /// <summary>Executes the ConnectAsync operation.</summary>
    /// <param name="options">The options parameter.</param>
    /// <param name="cancellationToken">The cancellationToken parameter.</param>
    /// <returns>The ConnectAsync operation result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>options.TransportKind != MitsubishiTransportKind.Serial</c>.</exception>
    public async ValueTask ConnectAsync(
        MitsubishiClientOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.TransportKind != MitsubishiTransportKind.Serial)
        {
            throw new InvalidOperationException(
                "Reactive serial transport requires TransportKind.Serial.");
        }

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
            ClosePort();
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
            if (_serialPort is null)
            {
                throw new InvalidOperationException("Serial transport is not connected.");
            }

            _serialPort.DiscardInBuffer();
            _serialPort.DiscardOutBuffer();
            var timeout = _options.ResolvedTimeout;
            var received = new List<byte>();
            var responseTask = _serialPort
                .ReceivedBytes.Select(chunk =>
                {
                    received.AddRange(chunk);
                    return received.ToArray();
                })
                .Where(buffer =>
                    MitsubishiSerialProtocolEncoding.IsExpectedFrameComplete(_options, buffer))
                .Timeout(timeout)
                .FirstAsync(cancellationToken)
                .ToTask(cancellationToken);
            _serialPort.Write(request.Payload);
            return await responseTask.ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>Executes the Dispose operation.</summary>
    public void Dispose()
    {
        ClosePort();
        _gate.Dispose();
    }

    /// <summary>Executes the DisposeAsync operation.</summary>
    /// <returns>The DisposeAsync operation result.</returns>
    public ValueTask DisposeAsync()
    {
        ClosePort();
        _gate.Dispose();
        return ValueTask.CompletedTask;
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

        ClosePort();
        _serialPort = _adapterFactory(_options.ResolvedSerial);
        await _serialPort.OpenAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Executes the ClosePort operation.</summary>
    private void ClosePort()
    {
        try
        {
            _serialPort?.Dispose();
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
        finally
        {
            _serialPort = null;
        }
    }
}
