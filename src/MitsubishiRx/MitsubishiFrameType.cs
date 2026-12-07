// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Defines the MitsubishiFrameType values.</summary>
public enum MitsubishiFrameType
{
    /// <summary>Represents the OneE option.</summary>
    OneE = 0,

    /// <summary>Represents the ThreeE option.</summary>
    ThreeE = 1,

    /// <summary>Represents the FourE option.</summary>
    FourE = 2,

    /// <summary>Represents the OneC option.</summary>
    OneC = 3,

    /// <summary>Represents the ThreeC option.</summary>
    ThreeC = 4,

    /// <summary>Represents the FourC option.</summary>
    FourC = 5,
}
