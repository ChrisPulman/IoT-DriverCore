// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Optimization;
#else
namespace IoT.Driver.S7PlcRx.Optimization;
#endif

/// <summary>
/// Represents a change to a smart tag, including its name, previous and current values, the time of change, the amount
/// of change for numeric types, and associated metadata.
/// </summary>
/// <typeparam name="T">The smart tag value type.</typeparam>
/// <remarks>Use this class to track changes to smart tags in applications that require auditing, history, or
/// notification of tag value updates. The <see cref="ChangeAmount"/> property is intended for numeric types; for
/// non-numeric types, its value may be ignored. The <see cref="Metadata"/> dictionary can be used to store additional
/// context or information relevant to the change.</remarks>
[System.Diagnostics.DebuggerDisplay("SmartTagChange: {TagName}")]
public sealed class SmartTagChange<T>
{
    /// <summary>Gets or sets the tag name.</summary>
    public string TagName { get; set; } = string.Empty;

    /// <summary>Gets or sets the previous value.</summary>
    public T? PreviousValue { get; set; }

    /// <summary>Gets or sets the current value.</summary>
    public T? CurrentValue { get; set; }

    /// <summary>Gets or sets the change timestamp.</summary>
    public DateTimeOffset ChangeTime { get; set; }

    /// <summary>Gets or sets the amount of change for numeric types.</summary>
    public double ChangeAmount { get; set; }

    /// <summary>Gets additional metadata about the change.</summary>
    public Dictionary<string, object> Metadata { get; } = new();
}
