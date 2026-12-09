// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Requests a contiguous write in a classic S7 memory area.</summary>
/// <param name="Area">The area name.</param>
/// <param name="DbNumber">The DB number, or zero for a non-DB area.</param>
/// <param name="Offset">The starting byte offset.</param>
/// <param name="Hex">The bytes encoded as a hexadecimal string.</param>
[DebuggerDisplay("{Area,nq} {DbNumber}, offset {Offset}")]
public sealed record SimulatorMemoryWrite(string Area, ushort DbNumber, int Offset, string Hex);
