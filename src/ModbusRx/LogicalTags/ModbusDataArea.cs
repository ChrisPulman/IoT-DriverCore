// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.LogicalTags;
#else
namespace IoT.Driver.ModbusRx.LogicalTags;
#endif

/// <summary>Identifies a Modbus data area.</summary>
public enum ModbusDataArea
{
    /// <summary>Read/write coil bits.</summary>
    Coil = 0,

    /// <summary>Read-only discrete input bits.</summary>
    DiscreteInput = 1,

    /// <summary>Read/write holding registers.</summary>
    HoldingRegister = 2,

    /// <summary>Read-only input registers.</summary>
    InputRegister = 3,
}
