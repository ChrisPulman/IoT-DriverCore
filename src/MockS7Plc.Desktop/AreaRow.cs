// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>An editable memory area.</summary>
[System.Diagnostics.DebuggerDisplay("AreaRow: {Area}")]
public sealed class AreaRow
{
    /// <summary>Gets or sets the memory area name.</summary>
    public string Area { get; set; } = "DataBlock";

    /// <summary>Gets or sets the data block number.</summary>
    public ushort DbNumber { get; set; } = 1;

    /// <summary>Gets or sets the area size.</summary>
    public int Size { get; set; } = 1024;
}
