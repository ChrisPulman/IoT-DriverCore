// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Data;
#else
namespace IoT.Driver.ModbusRx.Data;
#endif

/// <summary>Types of simulation patterns available.</summary>
public enum SimulationType
{
    /// <summary>Random values.</summary>
    Random = 0,

    /// <summary>Counting up pattern.</summary>
    CountingUp = 1,

    /// <summary>Counting down pattern.</summary>
    CountingDown = 2,

    /// <summary>Sine wave pattern.</summary>
    SineWave = 3,

    /// <summary>Square wave pattern.</summary>
    SquareWave = 4,
}
