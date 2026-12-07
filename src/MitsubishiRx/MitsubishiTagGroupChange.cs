// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Provides the MitsubishiTagGroupChange record.</summary>
/// <param name="Name">The Name parameter.</param>
/// <param name="Previous">The Previous parameter.</param>
/// <param name="Current">The Current parameter.</param>
[System.Diagnostics.DebuggerDisplay("MitsubishiTagGroupChange: {ChangeKinds}")]
public sealed record MitsubishiTagGroupChange(
    string Name,
    MitsubishiTagGroupDefinition? Previous,
    MitsubishiTagGroupDefinition? Current)
{
    /// <summary>Gets or sets the ChangeKinds property.</summary>
    public MitsubishiSchemaChangeKind ChangeKinds =>
        Previous is null || Current is null
            ? MitsubishiSchemaChangeKind.StructureChange
            : MitsubishiSchemaChangeKind.GroupMembershipChange;
}
