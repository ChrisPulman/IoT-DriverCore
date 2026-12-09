// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Reads and writes portable simulator configuration files.</summary>
public static class SimulatorConfigurationFiles
{
    /// <summary>The buffer size for writing a configuration file.</summary>
    private const int BufferSize = 4096;

    /// <summary>The JSON settings shared by the host and editor.</summary>
    private static readonly JsonSerializerOptions FileJson = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Reads a saved configuration without applying it.</summary>
    /// <param name="filePath">The JSON file to open.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The saved simulation settings.</returns>
    /// <exception cref="InvalidDataException">The file contains a null configuration.</exception>
    public static async Task<SimulatorConfiguration> ReadAsync(string filePath, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(filePath);
        return await JsonSerializer.DeserializeAsync<SimulatorConfiguration>(stream, FileJson, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException($"The simulation file '{filePath}' does not contain a configuration.");
    }

    /// <summary>Writes a complete configuration before replacing the destination file.</summary>
    /// <param name="filePath">The JSON destination.</param>
    /// <param name="configuration">The simulation settings.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The file write operation.</returns>
    public static async Task WriteAsync(string filePath, SimulatorConfiguration configuration, CancellationToken cancellationToken)
    {
        var destination = Path.GetFullPath(filePath);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temporaryPath = $"{destination}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous))
            {
                await JsonSerializer.SerializeAsync(stream, configuration, FileJson, cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
