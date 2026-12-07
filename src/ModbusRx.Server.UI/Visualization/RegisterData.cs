// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI;

namespace IoT.Driver.ModbusRx.Server.UI.Visualization;

/// <summary>Data model for register display using ReactiveUI.</summary>
[System.Diagnostics.DebuggerDisplay("RegisterData: {Address}")]
public partial class RegisterData : ReactiveObject
{
    /// <summary>The current register value.</summary>
    [global::ReactiveUI.SourceGenerators.Reactive]
    private ushort _value;

    /// <summary>Gets or sets the register address.</summary>
    public ushort Address { get; set; }

    /// <summary>Gets the hexadecimal representation of the value.</summary>
    public string HexValue => $"0x{Value:X4}";

    /// <summary>Gets or sets a value indicating whether this register can be edited.</summary>
    public bool IsEditable { get; set; } = true;
}
