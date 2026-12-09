// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Defines the local management connection defaults.</summary>
public static class SimulatorManagement
{
    /// <summary>The name of the simulator in Windows Service Control Manager.</summary>
    public static readonly string ServiceName = "MockS7Plc";

    /// <summary>The default TCP port of the local management API.</summary>
    public static readonly int DefaultPort = 8102;

    /// <summary>The request header required by the local management API.</summary>
    public static readonly string ClientHeader = "X-MockS7Plc-Client";

    /// <summary>The required client header value.</summary>
    public static readonly string ClientVersion = "1";
}
