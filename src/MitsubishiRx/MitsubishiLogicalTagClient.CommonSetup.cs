// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using IoT.Driver.Core;

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Composes common logical-tag operations with Mitsubishi protocol transports.</summary>
public sealed partial class MitsubishiLogicalTagClient
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<IReadOnlyList<LogicalTag>> ListTagsAsync(
        CancellationToken cancellationToken) =>
        GetStore().ListTagsAsync(cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<LogicalTagGroup?> GetGroupAsync(
        string name,
        CancellationToken cancellationToken) =>
        GetStore().GetGroupAsync(name, cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<IReadOnlyList<LogicalTagGroup>> ListGroupsAsync(
        CancellationToken cancellationToken) =>
        GetStore().ListGroupsAsync(cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task UpsertGroupAsync(
        LogicalTagGroup group,
        CancellationToken cancellationToken) =>
        GetStore().UpsertGroupAsync(group, cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<bool> DeleteGroupAsync(
        string name,
        CancellationToken cancellationToken) =>
        GetStore().DeleteGroupAsync(name, cancellationToken);
}
