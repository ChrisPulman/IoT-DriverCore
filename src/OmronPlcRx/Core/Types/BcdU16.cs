// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.OmronPlcRx.Reactive.Core.Types;
#else
namespace IoT.Driver.OmronPlcRx.Core.Types;
#endif

/// <summary>Unsigned 16-bit BCD numeric wrapper.</summary>
[System.Diagnostics.DebuggerDisplay("BcdU16: {Value}")]
public readonly record struct BcdU16
{
    /// <summary>Initializes a new instance of the <see cref="BcdU16"/> struct.</summary>
    /// <param name="value">The unsigned value.</param>
    public BcdU16(ushort value) => Value = value;

    /// <summary>Gets the numeric value.</summary>
    public ushort Value { get; }

    /// <inheritdoc />
    public override string ToString() => Value.ToString();

    /// <inheritdoc />
    public override int GetHashCode() => Value.GetHashCode();
}
