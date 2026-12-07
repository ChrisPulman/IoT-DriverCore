// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Server.UI.Data;
using Microsoft.EntityFrameworkCore;

namespace IoT.Driver.ModbusRx.Server.UI.Services;

/// <summary>Service for managing Modbus client configurations.</summary>
/// <param name="context">The database context.</param>
/// <param name="timeProvider">The clock used to timestamp configuration changes.</param>
/// <remarks>
/// Initializes a new instance of the <see cref="ConfigurationService"/> class.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("ConfigurationService: {_timeProvider}")]
public class ConfigurationService(ModbusServerContext context, TimeProvider timeProvider)
{
    /// <summary>The clock used to timestamp configuration changes.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <summary>Gets all client configurations.</summary>
    /// <returns>A list of client configurations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<List<ModbusClientConfiguration>> GetClientConfigurationsAsync() => context.ClientConfigurations
        .OrderBy(c => c.Name)
        .ToListAsync();

    /// <summary>Gets a client configuration by ID.</summary>
    /// <param name="id">The configuration ID.</param>
    /// <returns>The client configuration or null if not found.</returns>
    public async Task<ModbusClientConfiguration?> GetClientConfigurationAsync(int id) =>
        await context.ClientConfigurations.FindAsync(id);

    /// <summary>Saves a client configuration.</summary>
    /// <param name="configuration">The configuration to save.</param>
    /// <returns>The saved configuration.</returns>
    public async Task<ModbusClientConfiguration> SaveClientConfigurationAsync(ModbusClientConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var timestamp = _timeProvider.GetUtcNow();
        configuration.ModifiedAt = timestamp;

        if (configuration.Id == 0)
        {
            configuration.CreatedAt = timestamp;
            _ = await context.ClientConfigurations.AddAsync(configuration);
        }
        else
        {
            _ = context.ClientConfigurations.Update(configuration);
        }

        await context.SaveChangesAsync();
        return configuration;
    }

    /// <summary>Deletes a client configuration.</summary>
    /// <param name="id">The configuration ID to delete.</param>
    /// <returns>True if deleted, false if not found.</returns>
    public async Task<bool> DeleteClientConfigurationAsync(int id)
    {
        var configuration = await context.ClientConfigurations.FindAsync(id);
        if (configuration is null)
        {
            return false;
        }

        _ = context.ClientConfigurations.Remove(configuration);
        await context.SaveChangesAsync();
        return true;
    }

    /// <summary>Gets the server configuration.</summary>
    /// <returns>The server configuration.</returns>
    public async Task<ServerConfiguration> GetServerConfigurationAsync()
    {
        var config = await context.ServerConfigurations.FirstOrDefaultAsync();
        if (config is null)
        {
            config = new ServerConfiguration { Id = 1 };
            _ = await context.ServerConfigurations.AddAsync(config);
            await context.SaveChangesAsync();
        }

        return config;
    }

    /// <summary>Saves the server configuration.</summary>
    /// <param name="configuration">The configuration to save.</param>
    /// <returns>The saved configuration.</returns>
    public async Task<ServerConfiguration> SaveServerConfigurationAsync(ServerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        configuration.ModifiedAt = _timeProvider.GetUtcNow();
        _ = context.ServerConfigurations.Update(configuration);
        await context.SaveChangesAsync();
        return configuration;
    }

    /// <summary>Gets enabled client configurations.</summary>
    /// <returns>A list of enabled client configurations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<List<ModbusClientConfiguration>> GetEnabledClientConfigurationsAsync() => context.ClientConfigurations
        .Where(c => c.IsEnabled)
        .OrderBy(c => c.Name)
        .ToListAsync();

    /// <summary>Updates the enabled status of a client configuration.</summary>
    /// <param name="id">The configuration ID.</param>
    /// <param name="enabled">The enabled status.</param>
    /// <returns>True if updated, false if not found.</returns>
    public async Task<bool> UpdateClientEnabledStatusAsync(int id, bool enabled)
    {
        var configuration = await context.ClientConfigurations.FindAsync(id);
        if (configuration is null)
        {
            return false;
        }

        configuration.IsEnabled = enabled;
        configuration.ModifiedAt = _timeProvider.GetUtcNow();
        await context.SaveChangesAsync();
        return true;
    }
}
