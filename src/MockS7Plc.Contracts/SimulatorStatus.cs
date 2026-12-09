// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Reports active listeners, client connections, and request counts.</summary>
/// <param name="Configuration">The saved simulator configuration.</param>
/// <param name="ClassicPort">The actual S7comm TCP port.</param>
/// <param name="SymbolicPort">The actual S7CommPlus TCP port.</param>
/// <param name="ClassicClients">The number of connected S7comm clients.</param>
/// <param name="SymbolicClients">The number of connected S7CommPlus clients.</param>
/// <param name="ClassicReads">The number of S7comm read requests.</param>
/// <param name="ClassicWrites">The number of S7comm write requests.</param>
/// <param name="SymbolicReads">The number of S7CommPlus read requests.</param>
/// <param name="SymbolicWrites">The number of S7CommPlus write requests.</param>
/// <param name="CertificateSha256">The active S7CommPlus TLS certificate pin.</param>
[DebuggerDisplay("Classic {ClassicPort}, S7CommPlus {SymbolicPort}")]
public sealed record SimulatorStatus(
    SimulatorConfiguration Configuration,
    int ClassicPort,
    int SymbolicPort,
    int ClassicClients,
    int SymbolicClients,
    long ClassicReads,
    long ClassicWrites,
    long SymbolicReads,
    long SymbolicWrites,
    string CertificateSha256)
{
    /// <summary>Gets the recovery message when the host cannot start its PLC listeners.</summary>
    public string? StartupError { get; init; }

    /// <summary>Gets the configuration path used by the attached host.</summary>
    public string? ConfigurationPath { get; init; }

    /// <summary>Gets the console or Windows Service hosting mode.</summary>
    public string? HostMode { get; init; }
}
