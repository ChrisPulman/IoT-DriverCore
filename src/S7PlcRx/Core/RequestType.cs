// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Core;
#else
namespace IoT.Driver.S7PlcRx.Core;
#endif

/// <summary>Types of optimization requests.</summary>
internal enum RequestType
{
    /// <summary>Read operation.</summary>
    Read = 0,

    /// <summary>Write operation.</summary>
    Write = 1,

    /// <summary>Batch read operation.</summary>
    BatchRead = 2,

    /// <summary>Batch write operation.</summary>
    BatchWrite = 3,
}
