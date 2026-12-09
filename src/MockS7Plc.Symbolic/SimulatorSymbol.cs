// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Symbolic;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>A scalar symbol hosted in a simulated data block.</summary>
/// <param name="Path">The data block and member path.</param>
/// <param name="Value">The initial value.</param>
/// <param name="IsReadOnly">Whether writes are prohibited.</param>
[System.Diagnostics.DebuggerDisplay("{Path}: {Value.DataType}")]
public sealed record SimulatorSymbol(string Path, S7SymbolicValue Value, bool IsReadOnly = false)
{
    /// <summary>Gets the optional backend ADS symbol path.</summary>
    public string? AdsSymbol { get; init; }

    /// <summary>Gets whether a configured text value uses the native PLC STRING representation.</summary>
    public bool IsNarrowString { get; init; }

    /// <summary>Gets the declared STRING or WSTRING capacity, or null for the default.</summary>
    public int? StringLength { get; init; }
}
