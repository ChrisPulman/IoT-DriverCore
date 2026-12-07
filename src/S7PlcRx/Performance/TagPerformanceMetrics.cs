// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Performance;
#else
namespace IoT.Driver.S7PlcRx.Performance;
#endif

/// <summary>Represents operation counts, timings, and success rates for a tag.</summary>
/// <remarks>Use this class to track and analyze the performance of tag-related operations, such as reads and
/// writes, over time. The metrics provided can help identify bottlenecks, monitor reliability, and optimize system
/// performance. All properties are intended to be updated as new operation data becomes available.</remarks>
[System.Diagnostics.DebuggerDisplay("TagPerformanceMetrics: {TagName}")]
public class TagPerformanceMetrics
{
    /// <summary>Gets or sets the tag name.</summary>
    public string TagName { get; set; } = string.Empty;

    /// <summary>Gets or sets the total number of read operations.</summary>
    public long ReadOperations { get; set; }

    /// <summary>Gets or sets the total number of write operations.</summary>
    public long WriteOperations { get; set; }

    /// <summary>Gets or sets the average read time in milliseconds.</summary>
    public double AverageReadTimeMs { get; set; }

    /// <summary>Gets or sets the average write time in milliseconds.</summary>
    public double AverageWriteTimeMs { get; set; }

    /// <summary>Gets or sets the number of failed operations.</summary>
    public long FailedOperations { get; set; }

    /// <summary>Gets or sets the success rate (0.0 to 1.0).</summary>
    public double SuccessRate { get; set; }

    /// <summary>Gets or sets the last operation timestamp.</summary>
    public DateTimeOffset LastOperationTime { get; set; }
}
