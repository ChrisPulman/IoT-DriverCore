// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Simulator.Symbolic;
using TwinCAT.Ads;
using TwinCAT.TypeSystem;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Maintains a bounded ADS STRUCT change subscription.</summary>
internal sealed partial class BeckhoffAdsSymbolSource
{
    /// <summary>Maximum notification payload accepted from a root.</summary>
    private const int MaximumSubscriptionBytes = 1_048_576;

    /// <summary>Sampling period and maximum delivery delay.</summary>
    private const int NotificationIntervalMilliseconds = 100;

    /// <summary>Protects immutable snapshot publication.</summary>
    private readonly object _snapshotGate = new();

    /// <summary>The native notification resource handle.</summary>
    private uint? _notificationHandle;

    /// <summary>The native root layout.</summary>
    private ISymbol? _subscriptionSymbol;

    /// <summary>The most recent notification bytes.</summary>
    private byte[]? _subscriptionSnapshot;

    /// <summary>The reception time of the most recent notification.</summary>
    private DateTimeOffset _subscriptionReceivedAt;

    /// <summary>Prevents queued notifications from hiding writes.</summary>
    private DateTimeOffset _snapshotBlockedUntil;

    /// <summary>Counts delivered root notifications.</summary>
    private long _notificationCount;

    /// <summary>Gets the number of root structure notifications received.</summary>
    internal long NotificationCount => Interlocked.Read(ref _notificationCount);

    /// <summary>Gets a copy of the most recent raw root structure notification.</summary>
    /// <returns>The immutable root metadata and copied payload, or null when unavailable.</returns>
    internal (ISymbol Symbol, byte[] Data, DateTimeOffset ReceivedAt)? GetStructureSnapshot()
    {
        lock (_snapshotGate)
        {
            return _timeProvider.GetUtcNow() >= _snapshotBlockedUntil && _subscriptionSymbol is ISymbol symbol && _subscriptionSnapshot is byte[] data
                ? (symbol, (byte[])data.Clone(), _subscriptionReceivedAt)
                : null;
        }
    }

    /// <summary>Subscribes only for mappings under the configured root.</summary>
    /// <param name="client">The active native client.</param>
    /// <param name="symbol">The requested mapped leaf.</param>
    /// <param name="cancellationToken">The operation cancellation.</param>
    /// <returns>The registration operation.</returns>
    /// <exception cref="InvalidDataException">The root is not a supported bounded structure.</exception>
    private async Task EnsureSubscriptionAsync(AdsClient client, SimulatorSymbol symbol, CancellationToken cancellationToken)
    {
        var root = _settings.SubscriptionRoot;
        if (_notificationHandle.HasValue || string.IsNullOrWhiteSpace(root)
            || symbol.AdsSymbol is not string path || !path.StartsWith($"{root}.", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var metadata = await client.ReadSymbolAsync(root, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        metadata.ThrowOnError();
        var native = metadata.Value;
        if (native is null || native.Category != DataTypeCategory.Struct || native.ByteSize is <= 0 or > MaximumSubscriptionBytes)
        {
            throw new InvalidDataException($"ADS subscription root '{root}' must resolve to a STRUCT of at most 1 MiB.");
        }

        client.AdsNotification -= OnRootNotification;
        client.AdsNotification += OnRootNotification;
        lock (_snapshotGate)
        {
            _subscriptionSymbol = native;
        }

        var result = await client.AddDeviceNotificationAsync(
            root,
            native.ByteSize,
            new(AdsTransMode.OnChange, NotificationIntervalMilliseconds, NotificationIntervalMilliseconds),
            root,
            cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            _notificationHandle = result.Handle;
        }

        cancellationToken.ThrowIfCancellationRequested();
        result.ThrowOnError();
    }

    /// <summary>Publishes raw immutable bytes without assuming the STRUCT layout.</summary>
    /// <param name="sender">The publishing client.</param>
    /// <param name="args">The native notification payload.</param>
    private void OnRootNotification(object? sender, AdsNotificationEventArgs args)
    {
        if (!ReferenceEquals(sender, _client) || !string.Equals(args.UserData as string, _settings.SubscriptionRoot, StringComparison.Ordinal))
        {
            return;
        }

        lock (_snapshotGate)
        {
            if (!ReferenceEquals(sender, _client))
            {
                return;
            }

            _subscriptionSnapshot = args.Data.ToArray();
            _subscriptionReceivedAt = _timeProvider.GetUtcNow();
        }

        _ = Interlocked.Increment(ref _notificationCount);
    }

    /// <summary>Invalidates cached data around writes and connection transitions.</summary>
    private void InvalidateSnapshot()
    {
        lock (_snapshotGate)
        {
            _subscriptionSnapshot = null;
            _subscriptionReceivedAt = default;
            _snapshotBlockedUntil = _timeProvider.GetUtcNow().AddSeconds(1);
        }
    }
}
