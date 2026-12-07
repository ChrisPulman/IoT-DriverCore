// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Data;
#else
namespace IoT.Driver.ModbusRx.Data;
#endif

/// <summary>Test pattern types.</summary>
public enum TestPattern
{
    /// <summary>Counting up from 0.</summary>
    CountingUp = 0,

    /// <summary>Counting down to 0.</summary>
    CountingDown = 1,

    /// <summary>Sine wave pattern.</summary>
    SineWave = 2,

    /// <summary>Square wave pattern.</summary>
    SquareWave = 3,

    /// <summary>Random values.</summary>
    Random = 4,

    /// <summary>All zeros.</summary>
    AllZeros = 5,

    /// <summary>All ones (max values).</summary>
    AllOnes = 6,
}
