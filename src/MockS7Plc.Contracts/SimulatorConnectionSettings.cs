// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Defines protocol availability, classic addressing, and CPU identity overrides.</summary>
[DebuggerDisplay("{PlcType}, rack {Rack}, slot {Slot}")]
public sealed record SimulatorConnectionSettings
{
    /// <summary>Gets the simulated PLC family.</summary>
    public SimulatorPlcType PlcType { get; init; } = SimulatorPlcType.S71500;

    /// <summary>Gets whether the classic S7comm listener is enabled.</summary>
    public bool EnableClassic { get; init; } = true;

    /// <summary>Gets the S7CommPlus preference, or null to follow the family profile.</summary>
    public bool? EnableSymbolic { get; init; }

    /// <summary>Gets exact remote source IP literals admitted to S7CommPlus. Null preserves unrestricted access; an empty list permits only loopback. Admitted sessions can read and write.</summary>
    public string[]? SymbolicAllowedRemoteAddresses { get; init; }

    /// <summary>Gets whether to answer local IPv4 subnet discovery requests for the symbolic listener.</summary>
    public bool EnableSymbolicDiscovery { get; init; }

    /// <summary>Gets an optional classic rack number from zero through seven.</summary>
    public byte? Rack { get; init; }

    /// <summary>Gets an optional classic slot number from zero through 31.</summary>
    public byte? Slot { get; init; }

    /// <summary>Gets an exact classic destination TSAP as four hexadecimal digits.</summary>
    public string? ClassicTsap { get; init; }

    /// <summary>Gets an optional CPU module name reported in classic SZL responses.</summary>
    public string? CpuName { get; init; }

    /// <summary>Gets an optional CPU order code reported in classic SZL responses.</summary>
    public string? OrderCode { get; init; }
}
