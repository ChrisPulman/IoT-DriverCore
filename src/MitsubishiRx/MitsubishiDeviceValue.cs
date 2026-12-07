// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Provides the MitsubishiDeviceValue record.</summary>
/// <param name="Address">The Address parameter.</param>
/// <param name="Value">The Value parameter.</param>
[System.Diagnostics.DebuggerDisplay("MitsubishiDeviceValue: {ToString(),nq}")]
public sealed record MitsubishiDeviceValue(MitsubishiDeviceAddress Address, ushort Value);
