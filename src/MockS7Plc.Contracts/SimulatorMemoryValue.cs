// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Contains a copy of the requested classic S7 bytes.</summary>
/// <param name="Hex">The bytes encoded as a hexadecimal string.</param>
[DebuggerDisplay("{Hex,nq}")]
public sealed record SimulatorMemoryValue(string Hex);
