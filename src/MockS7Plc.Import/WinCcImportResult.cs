// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator.Import;

/// <summary>Contains imported symbolic tags and skipped-row diagnostics.</summary>
/// <param name="Tags">Unique supported PLC symbolic tags.</param>
/// <param name="HmiOnlyCount">Rows without a PLC connection.</param>
/// <param name="DuplicateCount">Repeated PLC symbolic paths.</param>
/// <param name="Issues">Invalid or unsupported rows.</param>
[DebuggerDisplay("{Tags.Length} tags, {Issues.Length} issues")]
public sealed record WinCcImportResult(SimulatorTag[] Tags, int HmiOnlyCount, int DuplicateCount, WinCcImportIssue[] Issues);
