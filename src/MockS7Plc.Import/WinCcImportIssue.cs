// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace IoT.Driver.S7PlcRx.Simulator.Import;

/// <summary>Explains why a workbook row could not be imported.</summary>
/// <param name="Row">The one-based worksheet row.</param>
/// <param name="Message">The reason and corrective action.</param>
[DebuggerDisplay("Row {Row}: {Message,nq}")]
public sealed record WinCcImportIssue(int Row, string Message);
