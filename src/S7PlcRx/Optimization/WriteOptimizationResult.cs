// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Optimization;
#else
namespace IoT.Driver.S7PlcRx.Optimization;
#endif

/// <summary>
/// Represents the result of a write optimization operation, including timing information, per-write outcomes, and
/// overall error details.
/// </summary>
/// <remarks>Use this class to access detailed results of a write optimization process, such as the start and end
/// times, lists of successful and failed writes, and aggregate metrics like total duration and success rate. The
/// dictionaries provide per-write information, with keys typically representing write identifiers. This type is
/// immutable except for properties explicitly marked as settable.</remarks>
[System.Diagnostics.DebuggerDisplay("WriteOptimizationResult: {StartTime}")]
public sealed class WriteOptimizationResult
{
    /// <summary>Gets or sets the operation start time.</summary>
    public DateTimeOffset StartTime { get; set; }

    /// <summary>Gets or sets the operation end time.</summary>
    public DateTimeOffset EndTime { get; set; }

    /// <summary>Gets successful writes with their durations.</summary>
    public Dictionary<string, TimeSpan> SuccessfulWrites { get; } = [];

    /// <summary>Gets failed writes with error messages.</summary>
    public Dictionary<string, string> FailedWrites { get; } = [];

    /// <summary>Gets or sets any overall error message.</summary>
    public string? OverallError { get; set; }

    /// <summary>Gets the total operation duration.</summary>
    public TimeSpan TotalDuration => EndTime - StartTime;

    /// <summary>Gets the success rate.</summary>
    public double SuccessRate => SuccessfulWrites.Count + FailedWrites.Count > 0
        ? (double)SuccessfulWrites.Count / (SuccessfulWrites.Count + FailedWrites.Count)
        : 0.0;
}
