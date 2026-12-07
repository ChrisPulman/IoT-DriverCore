// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Defines the MitsubishiReactiveQuality values.</summary>
public enum MitsubishiReactiveQuality
{
    /// <summary>Represents the Good option.</summary>
    Good = 0,

    /// <summary>Represents the Bad option.</summary>
    Bad = 1,

    /// <summary>Represents the Stale option.</summary>
    Stale = 2,

    /// <summary>Represents the Heartbeat option.</summary>
    Heartbeat = 3,

    /// <summary>Represents the Error option.</summary>
    Error = 4,
}
