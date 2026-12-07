// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using IoT.Driver.Core;

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.LogicalTags;
#else
namespace IoT.Driver.ModbusRx.LogicalTags;
#endif

/// <summary>Provides Modbus-specific CRUD over the common SQLite logical-tag store.</summary>
[System.Diagnostics.DebuggerDisplay("ModbusTagSqliteStore: {CoreStore}")]
public sealed class ModbusTagSqliteStore
{
    /// <summary>Initializes a new instance of the <see cref="ModbusTagSqliteStore"/> class.</summary>
    /// <param name="connectionString">The SQLite connection string.</param>
    public ModbusTagSqliteStore(string connectionString) =>
        CoreStore = new(connectionString);

    /// <summary>Gets the composed common store.</summary>
    public LogicalTagSqliteStore CoreStore { get; }

    /// <summary>Creates or upgrades the common schema.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task InitializeAsync(CancellationToken cancellationToken) =>
        CoreStore.InitializeAsync(cancellationToken);

    /// <summary>Gets a Modbus tag by logical name.</summary>
    /// <param name="name">The logical name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The stored definition, or null.</returns>
    public async Task<ModbusLogicalTag?> GetAsync(string name, CancellationToken cancellationToken)
    {
        var tag = await CoreStore.GetTagAsync(name, cancellationToken).ConfigureAwait(false);
        return tag is null ? null : ModbusLogicalTag.FromLogicalTag(tag);
    }

    /// <summary>Lists all stored Modbus tags.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The stored definitions.</returns>
    public async Task<IReadOnlyList<ModbusLogicalTag>> ListAsync(CancellationToken cancellationToken) =>
        CreateTagList(await CoreStore.ListTagsAsync(cancellationToken).ConfigureAwait(false));

    /// <summary>Creates or replaces a stored Modbus tag.</summary>
    /// <param name="tag">The definition to persist.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tag"/> is null.</exception>
    public Task UpsertAsync(ModbusLogicalTag tag, CancellationToken cancellationToken)
    {
#if NET8_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(tag);
#else
        if (tag is null)
        {
            throw new ArgumentNullException(nameof(tag));
        }
#endif

        return CoreStore.UpsertTagAsync(tag.ToLogicalTag(), cancellationToken);
    }

    /// <summary>Updates an existing stored Modbus tag.</summary>
    /// <param name="tag">The definition to update.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True when the definition existed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tag"/> is null.</exception>
    public Task<bool> UpdateAsync(ModbusLogicalTag tag, CancellationToken cancellationToken)
    {
#if NET8_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(tag);
#else
        if (tag is null)
        {
            throw new ArgumentNullException(nameof(tag));
        }
#endif

        return CoreStore.UpdateTagAsync(tag.ToLogicalTag(), cancellationToken);
    }

    /// <summary>Deletes a stored Modbus tag.</summary>
    /// <param name="name">The logical name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True when the definition existed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<bool> DeleteAsync(string name, CancellationToken cancellationToken) =>
        CoreStore.DeleteTagAsync(name, cancellationToken);

    /// <summary>Loads a new in-memory Modbus catalog from SQLite.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The loaded catalog.</returns>
    public async Task<ModbusTagCatalog> LoadCatalogAsync(CancellationToken cancellationToken)
    {
        var catalog = new ModbusTagCatalog();
        _ = await catalog.LoadFromSqliteAsync(CoreStore, cancellationToken).ConfigureAwait(false);
        return catalog;
    }

    /// <summary>Converts common definitions to a Modbus-specific immutable snapshot.</summary>
    /// <param name="tags">The common definitions.</param>
    /// <returns>The converted definitions.</returns>
    private static ModbusLogicalTag[] CreateTagList(IReadOnlyList<LogicalTag> tags)
    {
        var result = new ModbusLogicalTag[tags.Count];
        for (var index = 0; index < tags.Count; index++)
        {
            result[index] = ModbusLogicalTag.FromLogicalTag(tags[index]);
        }

        return result;
    }
}
