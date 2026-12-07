// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Provides the MitsubishiTransportRequest record.</summary>
/// <param name="Payload">The Payload parameter.</param>
/// <param name="ExpectedResponseLength">The ExpectedResponseLength parameter.</param>
/// <param name="Description">The Description parameter.</param>
[System.Diagnostics.DebuggerDisplay("MitsubishiTransportRequest: {ToString(),nq}")]
public sealed record MitsubishiTransportRequest(
    byte[] Payload,
    int? ExpectedResponseLength,
    string Description);
