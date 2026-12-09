// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Defines the PLC listeners, memory areas, and initial symbolic values.</summary>
/// <param name="Address">The PLC bind IP address.</param>
/// <param name="ClassicPort">The S7comm TCP port, or zero to allocate a port.</param>
/// <param name="SymbolicPort">The S7CommPlus TCP port, or zero to allocate a port.</param>
/// <param name="PduLength">The maximum S7comm PDU length, or zero to use the PLC profile default.</param>
/// <param name="Areas">The areas allocated for absolute addressing.</param>
/// <param name="Tags">The symbolic tag definitions.</param>
[DebuggerDisplay("{Address,nq} Classic {ClassicPort}, S7CommPlus {SymbolicPort}")]
public sealed record SimulatorConfiguration(
    string Address,
    int ClassicPort,
    int SymbolicPort,
    ushort PduLength,
    SimulatorArea[] Areas,
    SimulatorTag[] Tags)
{
    /// <summary>Gets the selected PLC profile and connection overrides.</summary>
    public SimulatorConnectionSettings Connection { get; init; } = new();

    /// <summary>Gets the source used for mapped symbolic values.</summary>
    public SimulatorDataSourceSettings DataSource { get; init; } = new();
}
