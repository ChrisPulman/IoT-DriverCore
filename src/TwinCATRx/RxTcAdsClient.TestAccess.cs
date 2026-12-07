// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.TwinCATRx.Reactive;
#else
namespace IoT.Driver.TwinCATRx;
#endif

/// <summary>Provides typed access to deterministic connection lifetimes.</summary>
public partial class RxTcAdsClient
{
    /// <summary>Gets the resources for the active deterministic connection.</summary>
    internal CompositeDisposable? ConnectionResources => _cleanup;

    /// <summary>Gets or sets the initialization subscription for the deterministic connection.</summary>
    internal IDisposable? InitializationSubscription { get => _plcCleanup; set => _plcCleanup = value; }

    /// <summary>Gets the generated assembly owner identifier.</summary>
    internal string GeneratedAssemblyIdentifier => _generatedAssemblyIdentifier;

    /// <summary>Activates the initial local connection without opening native ADS resources.</summary>
    internal void ActivateLocalConnection()
    {
        _connection = _lastConnection;
        _cleanup = _connection.Resources;
    }

    /// <summary>Runs a deterministic callback using the active connection context.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The callback result.</returns>
    internal T ExecuteInConnectionContext<T>(Func<T> callback)
    {
        if (_connection is null)
        {
            ActivateLocalConnection();
        }

        var previous = _executingConnection.Value;
        _executingConnection.Value = _connection;
        try
        {
            return callback();
        }
        finally
        {
            _executingConnection.Value = previous;
        }
    }
}
