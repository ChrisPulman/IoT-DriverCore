// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Provides the simulator's family profiles.</summary>
public static class SimulatorPlcProfiles
{
    /// <summary>The default PDU for compact classic-only profiles.</summary>
    private const ushort CompactPduLength = 240;

    /// <summary>The default PDU for intermediate profiles.</summary>
    private const ushort StandardPduLength = 480;

    /// <summary>The default PDU for the S7-1500 and custom profiles.</summary>
    private const ushort ExtendedPduLength = 960;

    /// <summary>The suggested CPU slot for the S7-300 profile.</summary>
    private const byte S7300Slot = 2;

    /// <summary>The suggested CPU slot for the S7-400 profile.</summary>
    private const byte S7400Slot = 3;

    /// <summary>The standard S7 TCP listener port.</summary>
    private const int ClassicPort = 102;

    /// <summary>The separate port for the S7CommPlus listener.</summary>
    private const int SymbolicPort = 1103;

    /// <summary>The default DB, input, output and marker area size in bytes.</summary>
    private const int AreaSize = 4096;

    /// <summary>The default timer and counter area size in bytes.</summary>
    private const int TimerCounterSize = 512;

    /// <summary>Gets available profiles in display order.</summary>
    public static IReadOnlyList<SimulatorPlcProfile> All { get; } = Array.AsReadOnly<SimulatorPlcProfile>(
    [
        new(SimulatorPlcType.S7200, "SIMATIC S7-200", false, 0, 0, CompactPduLength, "6ES7214-1AD23-0XB0"),
        new(SimulatorPlcType.S7300, "SIMATIC S7-300", false, 0, S7300Slot, StandardPduLength, "6ES7315-2EH14-0AB0"),
        new(SimulatorPlcType.S7400, "SIMATIC S7-400", false, 0, S7400Slot, StandardPduLength, "6ES7414-3EM07-0AB0"),
        new(SimulatorPlcType.S71200, "SIMATIC S7-1200", true, 0, 1, StandardPduLength, "6ES7214-1AG40-0XB0"),
        new(SimulatorPlcType.S71500, "SIMATIC S7-1500", true, 0, 1, ExtendedPduLength, "6ES7516-3AN02-0AB0"),
        new(SimulatorPlcType.Logo0BA8, "LOGO! 0BA8", false, 0, 0, CompactPduLength, "6ED1052-1MD00-0BA8"),
        new(SimulatorPlcType.Custom, "Custom", true, 0, 1, ExtendedPduLength, string.Empty),
    ]);

    /// <summary>Resolves a supported PLC profile.</summary>
    /// <param name="plcType">The configured PLC family.</param>
    /// <returns>The matching profile.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The family is unsupported.</exception>
    public static SimulatorPlcProfile Get(SimulatorPlcType plcType)
    {
        foreach (var profile in All)
        {
            if (profile.PlcType == plcType)
            {
                return profile;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(plcType), plcType, "Select a supported PLC profile.");
    }

    /// <summary>Creates a complete starter simulation for a PLC family.</summary>
    /// <param name="plcType">The PLC family.</param>
    /// <returns>An independent configuration initialized with common settings.</returns>
    public static SimulatorConfiguration CreateConfiguration(SimulatorPlcType plcType)
    {
        var profile = Get(plcType);
        SimulatorTag[] tags = profile.SupportsSymbolic
            ? [new("Simulator.Enabled", "Bool", "True"), new("Simulator.Count", "DInt", "0"), new("Simulator.Message", "WString", "Ready")]
            : [];
        return new(
            "127.0.0.1",
            ClassicPort,
            SymbolicPort,
            0,
            [
                new("DataBlock", 1, AreaSize),
                new("Input", 0, AreaSize),
                new("Output", 0, AreaSize),
                new("Memory", 0, AreaSize),
                new("Counter", 0, TimerCounterSize),
                new("Timer", 0, TimerCounterSize),
            ],
            tags) { Connection = new() { PlcType = plcType } };
    }
}
