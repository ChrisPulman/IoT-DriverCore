// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Production;
#else
namespace IoT.Driver.S7PlcRx.Production;
#endif

/// <summary>Specifies the operational state of a circuit breaker.</summary>
/// <remarks>Use this enumeration to determine or set the current state of a circuit breaker implementation. The
/// state controls whether operations are allowed, blocked, or tested for recovery. Typical usage involves transitioning
/// between these states based on error rates or recovery attempts.</remarks>
public enum CircuitBreakerState
{
    /// <summary>Circuit is closed (normal operation).</summary>
    Closed = 0,

    /// <summary>Circuit is open (blocking operations).</summary>
    Open = 1,

    /// <summary>Circuit is half-open (testing recovery).</summary>
    HalfOpen = 2,
}
