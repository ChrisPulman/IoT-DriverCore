// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Defines a classic S7 memory area.</summary>
/// <param name="Area">The area name, such as DataBlock or Memory.</param>
/// <param name="DbNumber">The DB number, or zero for a non-DB area.</param>
/// <param name="Size">The capacity in bytes.</param>
[DebuggerDisplay("{Area,nq} {DbNumber}, {Size} bytes")]
public sealed record SimulatorArea(string Area, ushort DbNumber, int Size);
