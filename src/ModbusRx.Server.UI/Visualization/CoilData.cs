// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI;

namespace IoT.Driver.ModbusRx.Server.UI.Visualization;

/// <summary>Data model for coil display using ReactiveUI.</summary>
[System.Diagnostics.DebuggerDisplay("CoilData: {Address}")]
public partial class CoilData : ReactiveObject
{
    /// <summary>The current coil value.</summary>
    [global::ReactiveUI.SourceGenerators.Reactive]
    private bool _value;

    /// <summary>Gets or sets a value indicating whether this coil can be edited.</summary>
    [global::ReactiveUI.SourceGenerators.Reactive]
    private bool _isEditable = true;

    /// <summary>Gets or sets the coil address.</summary>
    public ushort Address { get; set; }

    /// <summary>Gets the display representation of the value.</summary>
    public string DisplayValue => Value ? "TRUE" : "FALSE";
}
