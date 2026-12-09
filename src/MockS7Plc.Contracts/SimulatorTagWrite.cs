// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Updates a live symbolic value.</summary>
/// <param name="Path">The symbolic path.</param>
/// <param name="Value">The new value in invariant-culture text.</param>
[DebuggerDisplay("{Path,nq}")]
public sealed record SimulatorTagWrite(string Path, string Value);
