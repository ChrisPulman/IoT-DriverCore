// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Data;
#else
namespace IoT.Driver.ModbusRx.Data;
#endif

/// <summary>Types of data supported by the Modbus protocol.</summary>
public enum ModbusDataType
{
    /// <summary>Read/write register.</summary>
    HoldingRegister = 0,

    /// <summary>Readonly register.</summary>
    InputRegister = 1,

    /// <summary>Read/write discrete.</summary>
    Coil = 2,

    /// <summary>Readonly discrete.</summary>
    Input = 3,
}
