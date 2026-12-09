// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>An editable symbolic definition.</summary>
[System.Diagnostics.DebuggerDisplay("TagRow: {Path}")]
public sealed class TagRow
{
    /// <summary>Gets or sets the symbol path.</summary>
    public string Path { get; set; } = "Main.Value";

    /// <summary>Gets or sets the type.</summary>
    public string DataType { get; set; } = "Int";

    /// <summary>Gets or sets the initial value.</summary>
    public string Value { get; set; } = "0";

    /// <summary>Gets or sets the optional Beckhoff ADS symbol mapping.</summary>
    public string? AdsSymbol { get; set; }

    /// <summary>Gets or sets the declared capacity of STRING and WSTRING tags.</summary>
    public int? StringLength { get; set; }
}
