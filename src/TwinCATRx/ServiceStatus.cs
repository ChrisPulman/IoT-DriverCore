// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.TwinCATRx.Reactive;
#else
namespace IoT.Driver.TwinCATRx;
#endif

/// <summary>Service Status.</summary>
public enum ServiceStatus
{
    /// <summary>The unknown.</summary>
    Unknown = 0,

    /// <summary>The running.</summary>
    Running = 1,

    /// <summary>The stopped.</summary>
    Stopped = 2,

    /// <summary>The paused.</summary>
    Paused = 3,

    /// <summary>The stopping.</summary>
    Stopping = 4,

    /// <summary>The starting.</summary>
    Starting = 5,

    /// <summary>The status changing.</summary>
    StatusChanging = 6,

    /// <summary>The faulted.</summary>
    Faulted = 7,
}
