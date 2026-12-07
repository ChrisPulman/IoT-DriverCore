// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Optimization;
#else
namespace IoT.Driver.S7PlcRx.Optimization;
#endif

/// <summary>Specifies the type of operation to be performed in an optimized request.</summary>
/// <remarks>Use this enumeration to indicate whether a request is intended for reading, writing, or performing
/// diagnostic actions. The value selected may affect how the system processes or prioritizes the request.</remarks>
internal enum OptimizedRequestType
{
    /// <summary>Read operation.</summary>
    Read = 0,

    /// <summary>Write operation.</summary>
    Write = 1,

    /// <summary>Diagnostic operation.</summary>
    Diagnostic = 2,
}
