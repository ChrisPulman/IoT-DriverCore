// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Defines the MitsubishiConnectionState values.</summary>
public enum MitsubishiConnectionState
{
    /// <summary>Represents the Disconnected option.</summary>
    Disconnected = 0,

    /// <summary>Represents the Connecting option.</summary>
    Connecting = 1,

    /// <summary>Represents the Connected option.</summary>
    Connected = 2,

    /// <summary>Represents the Reconnecting option.</summary>
    Reconnecting = 3,

    /// <summary>Represents the Faulted option.</summary>
    Faulted = 4,
}
