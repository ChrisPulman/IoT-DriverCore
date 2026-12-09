// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Defines simulator capabilities and suggested connection settings for a PLC family.</summary>
/// <param name="PlcType">The selected PLC family.</param>
/// <param name="Name">The display name and default CPU module identity.</param>
/// <param name="SupportsSymbolic">Whether this profile can start an S7CommPlus listener.</param>
/// <param name="DefaultRack">The suggested classic rack number.</param>
/// <param name="DefaultSlot">The suggested classic slot number.</param>
/// <param name="DefaultPduLength">The default classic PDU size for the simulator.</param>
/// <param name="DefaultOrderCode">The representative order code sent in classic SZL responses.</param>
[DebuggerDisplay("{Name,nq}")]
public sealed record SimulatorPlcProfile(
    SimulatorPlcType PlcType,
    string Name,
    bool SupportsSymbolic,
    byte DefaultRack,
    byte DefaultSlot,
    ushort DefaultPduLength,
    string DefaultOrderCode);
