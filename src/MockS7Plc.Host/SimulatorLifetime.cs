// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Starts and stops the PLC listeners with the hosting lifetime.</summary>
/// <param name="runtime">The active simulator runtime.</param>
[DebuggerDisplay("Simulator lifetime")]
internal sealed class SimulatorLifetime(SimulatorRuntime runtime) : IHostedService
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StartAsync(CancellationToken cancellationToken) => runtime.StartAsync(cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StopAsync(CancellationToken cancellationToken) => runtime.StopAsync(cancellationToken);
}
