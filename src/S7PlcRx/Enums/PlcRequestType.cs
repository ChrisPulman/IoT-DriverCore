// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Enums;
#else
namespace IoT.Driver.S7PlcRx.Enums;
#endif

/// <summary>Specifies whether a PLC request reads or writes data.</summary>
internal enum PlcRequestType
{
    /// <summary>The read.</summary>
    Read = 0,

    /// <summary>The write.</summary>
    Write = 1,
}
