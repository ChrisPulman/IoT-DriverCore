// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Defines the DeviceNumberFormat values.</summary>
public enum DeviceNumberFormat
{
    /// <summary>Represents the Decimal option.</summary>
    Decimal = 0,

    /// <summary>Represents the Hexadecimal option.</summary>
    Hexadecimal = 1,

    /// <summary>Represents the Octal option.</summary>
    Octal = 2,

    /// <summary>Represents the XyVariable option.</summary>
    XyVariable = 3,
}
