// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Defines a symbolic tag and its value.</summary>
/// <param name="Path">The dot-separated symbolic path.</param>
/// <param name="DataType">The S7CommPlus scalar type name.</param>
/// <param name="Value">The invariant-culture text representation.</param>
[DebuggerDisplay("{Path,nq} ({DataType,nq})")]
public sealed record SimulatorTag(string Path, string DataType, string Value)
{
    /// <summary>Gets the declared STRING or WSTRING capacity, or null for the default.</summary>
    public int? StringLength { get; init; }

    /// <summary>Gets the exact Beckhoff ADS symbol path for this tag, if it is mapped.</summary>
    public string? AdsSymbol { get; init; }
}
