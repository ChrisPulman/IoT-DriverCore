// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>The persisted settings for one independent PLC session.</summary>
/// <param name="Name">The display name.</param>
/// <param name="Host">The PLC host.</param>
/// <param name="Port">The PLC port.</param>
/// <param name="Fingerprint">The optional certificate pin.</param>
internal sealed record PlcProfile(string Name, string Host, string Port, string Fingerprint)
{
    /// <summary>Returns safe defaults for missing JSON properties.</summary>
    /// <param name="index">The one-based connection number.</param>
    /// <returns>The normalized settings.</returns>
    internal PlcProfile Normalize(int index) => new(
        string.IsNullOrWhiteSpace(Name) ? $"PLC {index}" : Name.Trim(),
        string.IsNullOrWhiteSpace(Host) ? "127.0.0.1" : Host.Trim(),
        string.IsNullOrWhiteSpace(Port) ? "1103" : Port.Trim(),
        Fingerprint?.Trim() ?? string.Empty);
}
