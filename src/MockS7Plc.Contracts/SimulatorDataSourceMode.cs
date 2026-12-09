// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Selects where mapped symbolic values are read and written.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SimulatorDataSourceMode>))]
public enum SimulatorDataSourceMode
{
    /// <summary>Keeps all tag values in the simulator.</summary>
    Simulation = 0,

    /// <summary>Forwards mapped tags to a Beckhoff PLC via ADS.</summary>
    BeckhoffAds = 1,
}
