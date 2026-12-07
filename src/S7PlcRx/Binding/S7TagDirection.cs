// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Binding;

#else
namespace IoT.Driver.S7PlcRx.Binding;

#endif

/// <summary>Defines the PLC access direction for a generated tag binding.</summary>
public enum S7TagDirection
{
    /// <summary>The tag is read from and written to the PLC.</summary>
    ReadWrite = 0,

    /// <summary>The tag is read from the PLC only.</summary>
    ReadOnly = 1,

    /// <summary>The tag is written to the PLC only.</summary>
    WriteOnly = 2,
}
