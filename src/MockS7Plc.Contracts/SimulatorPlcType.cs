// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Selects the simulated Siemens PLC family.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SimulatorPlcType>))]
public enum SimulatorPlcType
{
    /// <summary>SIMATIC S7-1500.</summary>
    S71500 = 0,

    /// <summary>SIMATIC S7-1200.</summary>
    S71200 = 1,

    /// <summary>SIMATIC S7-300.</summary>
    S7300 = 2,

    /// <summary>SIMATIC S7-400.</summary>
    S7400 = 3,

    /// <summary>SIMATIC S7-200.</summary>
    S7200 = 4,

    /// <summary>LOGO! 0BA8.</summary>
    Logo0BA8 = 5,

    /// <summary>User-defined connection capabilities and identity.</summary>
    Custom = 6,
}
