// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVELIST_REACTIVE
namespace IoT.Driver.ABPlcRx.Reactive;
#else
namespace IoT.Driver.ABPlcRx;
#endif

/// <summary>Allen Bradley PLC processor family.</summary>
public enum PlcType
{
    /// <summary>ControlLogix / CompactLogix Control Systems.</summary>
    LGX = 0,

    /// <summary>SLC / MicroLogix Controller.</summary>
    SLC = 1,

    /// <summary>PLC-5 Controllers.</summary>
    PLC5 = 2,
}
