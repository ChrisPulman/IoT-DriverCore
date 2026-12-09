// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.S7PlcRx.Mock;

/// <summary>Describes the CPU module and order code exposed by the managed server.</summary>
[System.Diagnostics.DebuggerDisplay("{ModuleType}: {OrderCode}")]
public sealed class S7CpuIdentity
{
    /// <summary>Initializes a new instance of the <see cref="S7CpuIdentity"/> class.</summary>
    /// <param name="moduleType">The CPU module model.</param>
    /// <param name="orderCode">The Siemens order code.</param>
    /// <exception cref="ArgumentNullException">A supplied identity field is null.</exception>
    public S7CpuIdentity(string moduleType, string orderCode)
    {
        ModuleType = moduleType ?? throw new ArgumentNullException(nameof(moduleType));
        OrderCode = orderCode ?? throw new ArgumentNullException(nameof(orderCode));
    }

    /// <summary>Gets the CPU module model.</summary>
    public string ModuleType { get; }

    /// <summary>Gets the Siemens order code.</summary>
    public string OrderCode { get; }
}
