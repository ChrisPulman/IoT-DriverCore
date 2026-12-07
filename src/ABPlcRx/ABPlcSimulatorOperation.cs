// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVELIST_REACTIVE
namespace IoT.Driver.ABPlcRx.Reactive;
#else
namespace IoT.Driver.ABPlcRx;
#endif

/// <summary>Operations that can be recorded or faulted by <see cref="ABPlcSimulator"/>.</summary>
public enum ABPlcSimulatorOperation
{
    /// <summary>Create a tag handle.</summary>
    Create = 0,

    /// <summary>Destroy a tag handle.</summary>
    Destroy = 1,

    /// <summary>Abort outstanding tag IO.</summary>
    Abort = 2,

    /// <summary>Query tag status.</summary>
    GetStatus = 3,

    /// <summary>Lock a tag handle.</summary>
    Lock = 4,

    /// <summary>Unlock a tag handle.</summary>
    Unlock = 5,

    /// <summary>Read device memory into a tag handle.</summary>
    Read = 6,

    /// <summary>Write a tag handle into device memory.</summary>
    Write = 7,
}
