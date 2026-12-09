// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Configures the optional Beckhoff data source for symbolic tags.</summary>
[System.Diagnostics.DebuggerDisplay("{Mode}, {AmsNetId,nq}:{Port}")]
public sealed record SimulatorDataSourceSettings
{
    /// <summary>The default ADS port for the first TwinCAT 3 PLC runtime.</summary>
    public static readonly int DefaultPort = 851;

    /// <summary>Gets the source used for mapped symbolic values.</summary>
    public SimulatorDataSourceMode Mode { get; init; }

    /// <summary>Gets the target PLC AMS Net ID.</summary>
    public string AmsNetId { get; init; } = string.Empty;

    /// <summary>Gets the target ADS runtime port.</summary>
    public int Port { get; init; } = DefaultPort;

    /// <summary>Gets the ADS structure to subscribe to for its mapped descendants.</summary>
    public string SubscriptionRoot { get; init; } = string.Empty;
}
