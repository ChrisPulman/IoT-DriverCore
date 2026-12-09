// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Simulator.Symbolic;
using IoT.Driver.S7PlcRx.Symbolic;
using TwinCAT.Ads;
using TwinCAT.TypeSystem;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Reads and writes explicitly mapped tags using a lazily opened ADS connection.</summary>
/// <param name="settings">The configured ADS target and subscription root.</param>
/// <param name="timeProvider">The clock for subscription freshness.</param>
[System.Diagnostics.DebuggerDisplay("{_settings.AmsNetId,nq}:{_settings.Port}")]
internal sealed partial class BeckhoffAdsSymbolSource(SimulatorDataSourceSettings settings, TimeProvider? timeProvider = null) : ISimulatorSymbolSource, IAsyncDisposable
{
    /// <summary>Bounds each native ADS request.</summary>
    private const int RequestTimeoutMilliseconds = 2000;

    /// <summary>Maximum native S7 STRING capacity.</summary>
    private const int MaximumNarrowStringLength = 254;

    /// <summary>Maximum configured wide text capacity.</summary>
    private const int MaximumWideStringLength = 4096;

    /// <summary>The configured ADS endpoint.</summary>
    private readonly SimulatorDataSourceSettings _settings = settings;

    /// <summary>The clock used to age notifications.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    /// <summary>Serializes native operations and disposal.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>The current lazy connection.</summary>
    private AdsClient? _client;

    /// <summary>Whether the source has been disposed.</summary>
    private int _disposed;

    /// <inheritdoc/>
    public async ValueTask<S7SymbolicValue> ReadAsync(SimulatorSymbol symbol, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var client = GetClient();
            await EnsureSubscriptionAsync(client, symbol, cancellationToken).ConfigureAwait(false);
            var native = await ResolveAsync(client, symbol, cancellationToken).ConfigureAwait(false);
            if (TryReadStructureMember(native, symbol, out var cachedValue))
            {
                ValidateValue(symbol, native, cachedValue);
                return new(symbol.Value.DataType, cachedValue);
            }

            var result = await client.ReadValueAsync(native, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            result.ThrowOnError();
            ValidateValue(symbol, native, result.Value);
            return new(symbol.Value.DataType, result.Value);
        }
        catch (Exception exception) when (exception is not OperationCanceledException and not ObjectDisposedException)
        {
            throw Failure(symbol, "read", await RetireAfterFailureAsync(exception).ConfigureAwait(false));
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask WriteAsync(SimulatorSymbol symbol, S7SymbolicValue value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(value);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var client = GetClient();
            await EnsureSubscriptionAsync(client, symbol, cancellationToken).ConfigureAwait(false);
            var native = await ResolveAsync(client, symbol, cancellationToken).ConfigureAwait(false);
            if (symbol.IsReadOnly || native.IsReadOnly || value.DataType != symbol.Value.DataType || value.Flags != 0)
            {
                throw new InvalidDataException("The mapped tag is read-only or the value does not match its declared scalar type.");
            }

            ValidateValue(symbol, native, value.Value);
            cancellationToken.ThrowIfCancellationRequested();
            InvalidateSnapshot();
            var result = await client.WriteValueAsync(native, value.Value!, cancellationToken).ConfigureAwait(false);
            InvalidateSnapshot();
            cancellationToken.ThrowIfCancellationRequested();
            result.ThrowOnError();
        }
        catch (Exception exception) when (exception is not OperationCanceledException and not ObjectDisposedException)
        {
            throw Failure(symbol, "write (the write is not retried; its outcome may be unknown)", await RetireAfterFailureAsync(exception).ConfigureAwait(false));
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await ResetClientAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
            _gate.Dispose();
        }
    }

    /// <summary>Resolves and validates current symbol metadata.</summary>
    /// <param name="client">The active client.</param>
    /// <param name="symbol">The mapped tag.</param>
    /// <param name="cancellationToken">The operation cancellation.</param>
    /// <returns>The compatible native symbol.</returns>
    /// <exception cref="InvalidDataException">The mapping is missing or native metadata is unavailable.</exception>
    private static async Task<ISymbol> ResolveAsync(AdsClient client, SimulatorSymbol symbol, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol.AdsSymbol))
        {
            throw new InvalidDataException("The tag has no ADS symbol mapping.");
        }

        var result = await client.ReadSymbolAsync(symbol.AdsSymbol, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        result.ThrowOnError();
        var native = result.Value ?? throw new InvalidDataException("ADS returned no symbol metadata.");
        ValidateType(symbol, native);
        return native;
    }

    /// <summary>Creates a bounded client on first use.</summary>
    /// <returns>The active native client.</returns>
    private AdsClient GetClient()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_client is null)
        {
            var client = new AdsClient { Timeout = RequestTimeoutMilliseconds };
            try
            {
                client.Connect(_settings.AmsNetId, _settings.Port);
                _client = client;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        return _client;
    }

    /// <summary>Releases the notification and client for subsequent recovery.</summary>
    /// <returns>The cleanup operation.</returns>
    private async ValueTask ResetClientAsync()
    {
        var client = _client;
        _client = null;
        InvalidateSnapshot();
        if (client is not null)
        {
            try
            {
                if (_notificationHandle is uint handle)
                {
                    var result = await client.DeleteDeviceNotificationAsync(handle, CancellationToken.None).ConfigureAwait(false);
                    result.ThrowOnError();
                }
            }
            finally
            {
                _notificationHandle = null;
                client.AdsNotification -= OnRootNotification;
                client.Dispose();
            }
        }
    }

    /// <summary>Adds actionable per-tag failure context.</summary>
    /// <param name="symbol">The mapped tag.</param>
    /// <param name="operation">The attempted operation.</param>
    /// <param name="exception">The original failure.</param>
    /// <returns>The contextual transport failure.</returns>
    private IOException Failure(SimulatorSymbol symbol, string operation, Exception exception) =>
        new(
            $"ADS {operation} failed for simulator tag '{symbol.Path}', mapped to '{symbol.AdsSymbol}' at {_settings.AmsNetId}:{_settings.Port}. "
            + $"Check the ADS route, runtime, symbol name and compatible PLC datatype. {exception.Message}",
            exception);

    /// <summary>Preserves both operation and cleanup errors.</summary>
    /// <param name="failure">The original operation failure.</param>
    /// <returns>The complete failure details.</returns>
    private async ValueTask<Exception> RetireAfterFailureAsync(Exception failure)
    {
        try
        {
            await ResetClientAsync().ConfigureAwait(false);
            return failure;
        }
        catch (Exception cleanupFailure)
        {
            return new AggregateException("ADS operation and notification cleanup both failed.", failure, cleanupFailure);
        }
    }
}
