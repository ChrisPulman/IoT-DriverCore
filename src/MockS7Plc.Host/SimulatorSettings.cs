// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Stores the startup configuration independently of live PLC values.</summary>
/// <param name="filePath">The simulator configuration file path.</param>
[DebuggerDisplay("{FilePath,nq}")]
internal sealed class SimulatorSettings(string filePath)
{
    /// <summary>Gets the absolute configuration file path.</summary>
    internal string FilePath { get; } = filePath;

    /// <summary>Loads saved settings or defaults for a missing file.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The configured areas and tags.</returns>
    internal async Task<SimulatorConfiguration> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SimulatorConfigurationFiles.ReadAsync(FilePath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return SimulatorPlcProfiles.CreateConfiguration(SimulatorPlcType.S71500);
        }
    }

    /// <summary>Atomically replaces the saved configuration.</summary>
    /// <param name="configuration">The settings to persist.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The write operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task SaveAsync(SimulatorConfiguration configuration, CancellationToken cancellationToken) =>
        SimulatorConfigurationFiles.WriteAsync(FilePath, configuration, cancellationToken);
}
