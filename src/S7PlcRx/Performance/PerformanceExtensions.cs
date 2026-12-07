// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
#if NET8_0_OR_GREATER
using System.Runtime.InteropServices;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Performance;
#else
namespace IoT.Driver.S7PlcRx.Performance;
#endif

/// <summary>
/// Provides compositional methods for IRxS7 PLC instances to enable advanced performance monitoring, optimized read and
/// write operations, and benchmarking capabilities.
/// </summary>
/// <remarks>The methods in this class facilitate efficient interaction with PLCs by offering features such as
/// real-time performance metrics, automatic grouping and batching of read/write operations, and comprehensive
/// benchmarking. These extensions are designed to improve throughput, reliability, and observability when working with
/// industrial automation systems. All methods require a valid IRxS7 instance and may throw exceptions if invalid
/// arguments are supplied. Thread safety is ensured for performance data collection and metrics aggregation.</remarks>
public static class PerformanceExtensions
{
    /// <summary>Defines the default interval between performance samples.</summary>
    private const int DefaultMonitoringIntervalSeconds = 30;

    /// <summary>Defines the delay before reading a written value back for verification.</summary>
    private const int WriteVerificationDelayMilliseconds = 50;

    /// <summary>Defines the first valid separator position in a data-block address.</summary>
    private const int MinimumDataBlockDotIndex = 3;

    /// <summary>Defines the delay between latency benchmark samples.</summary>
    private const int LatencyTestDelayMilliseconds = 100;

    /// <summary>Defines the delay between reliability benchmark samples.</summary>
    private const int ReliabilityTestDelayMilliseconds = 50;

    /// <summary>Defines the maximum contribution of latency to the benchmark score.</summary>
    private const double LatencyScoreMaximum = 25;

    /// <summary>Defines the latency divisor used to calculate the latency score.</summary>
    private const double LatencyScoreDivisorMilliseconds = 20;

    /// <summary>Defines the maximum contribution of throughput to the benchmark score.</summary>
    private const double ThroughputScoreMaximum = 25;

    /// <summary>Defines the multiplier used to calculate the throughput score.</summary>
    private const double ThroughputScoreMultiplier = 2.5;

    /// <summary>Defines the maximum contribution of reliability to the benchmark score.</summary>
    private const double ReliabilityScoreMaximum = 50;

    /// <summary>Defines the maximum composite benchmark score.</summary>
    private const double BenchmarkScoreMaximum = 100;

    /// <summary>Stores the p er fo rm an ce co un te r s used by this instance.</summary>
    private static readonly ConcurrentDictionary<string, PerformanceCounter> PerformanceCounters = new();

    /// <summary>Stores the c on ne ct io nm et ri c s used by this instance.</summary>
    private static readonly ConcurrentDictionary<string, SimpleConnectionMetrics> ConnectionMetrics = new();

    /// <summary>
    /// Reads the specified tags from the PLC using optimized grouping and optional parallelization, returning a
    /// dictionary of tag names and their corresponding values.
    /// </summary>
    /// <typeparam name="T">The type of the value to read for each tag.</typeparam>
    /// <param name="plc">The PLC from which to read the tags.</param>
    /// <param name="tagNames">A collection of tag names to read from the PLC. Cannot be null. If empty, an empty
    /// dictionary is returned.</param>
    /// <param name="typeMarker">A value that allows the compiler to infer the tag value type.</param>
    /// <param name="optimizationConfig">An optional configuration that controls read optimization behavior, such as
    /// enabling parallel reads and setting
    /// inter-group delays. If null, default optimization settings are used.</param>
    /// <returns>A dictionary mapping each requested tag name to its read value. If a tag cannot be read, an exception
    /// is thrown
    /// and the dictionary may be incomplete.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> or <paramref name="tagNames"/> is
    /// null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if reading a tag fails due to a PLC communication error or
    /// invalid tag name.</exception>
    /// <remarks>Tags are grouped by data block for efficient reading. When parallel reads are enabled in the
    /// optimization configuration, tag groups are read concurrently to improve performance. The method records
    /// performance metrics and errors for diagnostic purposes. If an error occurs while reading a tag, the operation is
    /// aborted and an exception is thrown.</remarks>
    public static async Task<Dictionary<string, T?>> ReadOptimizedAsync<T>(
            IRxS7 plc,
            IEnumerable<string> tagNames,
            T? typeMarker,
            Optimization.ReadOptimizationConfig? optimizationConfig)
    {
        Guard.NotNull(plc, nameof(plc));
        Guard.NotNull(tagNames, nameof(tagNames));

        var config = optimizationConfig ?? new Optimization.ReadOptimizationConfig();
        var tagList = new List<string>(tagNames);

        var results = new Dictionary<string, T?>();

        if (tagList.Count == 0)
        {
            return results;
        }

        var counter = GetPerformanceCounter(plc);
#if NET8_0_OR_GREATER
        var operationStartTimestamp = Stopwatch.GetTimestamp();
#else
        var stopwatch = Stopwatch.StartNew();
#endif

        try
        {
            // Group tags by data block for optimization
            var groupedTags = GroupTagsByDataBlock(tagList, plc);

            var groupIndex = 0;
            foreach (var group in groupedTags)
            {
                await ReadOptimizedGroupAsync(plc, counter, config, group.Value, results);

                // Add delay between groups if configured
                groupIndex++;
                await DelayBetweenGroupsAsync(config.InterGroupDelayMs, groupIndex, groupedTags.Count);
            }

#if NET8_0_OR_GREATER
            counter.RecordOperation(Stopwatch.GetElapsedTime(operationStartTimestamp));
#else
            counter.RecordOperation(stopwatch.Elapsed);
#endif
            return results;
        }
        catch (Exception)
        {
            counter.RecordError();
            throw;
        }
    }

    /// <summary>
    /// Writes multiple values to the PLC in an optimized manner, grouping operations and optionally verifying writes
    /// for accuracy.
    /// </summary>
    /// <typeparam name="T">The type of the values to be written to the PLC.</typeparam>
    /// <param name="plc">The PLC to which values are written.</param>
    /// <param name="values">A dictionary containing tag names and their corresponding values to write. Cannot be
    /// null.</param>
    /// <param name="optimizationConfig">An optional configuration object that controls optimization behavior, such as
    /// enabling parallel writes, write
    /// verification, and inter-group delays. If null, default optimization settings are used.</param>
    /// <returns>A task that represents the asynchronous operation. The result contains details about successful and
    /// failed
    /// writes, timing information, and any overall errors encountered during the operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> or <paramref name="values"/> is
    /// null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if write verification is enabled and a written value does not
    /// match the value read back from the PLC.</exception>
    /// <remarks>Writes are grouped by data block for performance optimization. If parallel writes are enabled
    /// in the configuration, write operations within each group are performed concurrently. When write verification is
    /// enabled, each value is read back after writing to ensure accuracy. Delays between groups can be configured to
    /// control write pacing. The method is thread-safe and intended for batch write scenarios to improve throughput and
    /// reliability.</remarks>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static Task<Optimization.WriteOptimizationResult> WriteOptimizedAsync<T>(
            IRxS7 plc,
            Dictionary<string, T> values,
            Optimization.WriteOptimizationConfig? optimizationConfig) =>
        WriteOptimizedAsync(plc, values, optimizationConfig, TimeProvider.System);

    /// <summary>
    /// Writes multiple values to the PLC in an optimized manner, grouping operations and optionally verifying writes
    /// for accuracy.
    /// </summary>
    /// <typeparam name="T">The type of the values to be written to the PLC.</typeparam>
    /// <param name="plc">The PLC to which values are written.</param>
    /// <param name="values">A dictionary containing tag names and their corresponding values to write. Cannot be
    /// null.</param>
    /// <param name="optimizationConfig">An optional configuration object that controls optimization behavior, such as
    /// enabling parallel writes, write
    /// verification, and inter-group delays. If null, default optimization settings are used.</param>
    /// <param name="timeProvider">The time provider.</param>
    /// <returns>A task that represents the asynchronous operation. The result contains details about successful and
    /// failed
    /// writes, timing information, and any overall errors encountered during the operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> or <paramref name="values"/> is
    /// null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if write verification is enabled and a written value does not
    /// match the value read back from the PLC.</exception>
    /// <remarks>Writes are grouped by data block for performance optimization. If parallel writes are enabled
    /// in the configuration, write operations within each group are performed concurrently. When write verification is
    /// enabled, each value is read back after writing to ensure accuracy. Delays between groups can be configured to
    /// control write pacing. The method is thread-safe and intended for batch write scenarios to improve throughput and
    /// reliability.</remarks>
    public static async Task<Optimization.WriteOptimizationResult> WriteOptimizedAsync<T>(
            IRxS7 plc,
            Dictionary<string, T> values,
            Optimization.WriteOptimizationConfig? optimizationConfig,
            TimeProvider timeProvider)
    {
        Guard.NotNull(plc, nameof(plc));
        Guard.NotNull(values, nameof(values));

        var config = optimizationConfig ?? new Optimization.WriteOptimizationConfig();
        var result = new Optimization.WriteOptimizationResult { StartTime = timeProvider.GetUtcNow().UtcDateTime };
        var counter = GetPerformanceCounter(plc);

        try
        {
            // Group writes by data block for optimization
            var groupedWrites = GroupWritesByDataBlock(values, plc);

            var groupIndex = 0;
            foreach (var group in groupedWrites)
            {
                await WriteOptimizedGroupAsync(plc, config, result, counter, group.Value);

                // Add delay between groups if configured
                groupIndex++;
                await DelayBetweenGroupsAsync(config.InterGroupDelayMs, groupIndex, groupedWrites.Count);
            }
        }
        catch (Exception ex)
        {
            result.OverallError = ex.Message;
        }

        result.EndTime = timeProvider.GetUtcNow().UtcDateTime;
        return result;
    }

    /// <summary>Extension members for <c>IRxS7</c>.</summary>
    /// <param name="plc">The PLC instance.</param>
    extension(IRxS7 plc)
    {
        /// <summary>
        /// Monitors the performance of the specified PLC and provides periodic updates as an observable sequence of
        /// performance metrics.
        /// </summary>
        /// <param name="monitoringInterval">The interval at which performance metrics are sampled. If null, defaults to 30
        /// seconds.</param>
        /// <returns>An observable sequence of <see cref="PerformanceMetrics"/> objects containing performance data for the
        /// PLC,
        /// emitted at each monitoring interval.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> is null.</exception>
        /// <remarks>The returned observable begins emitting metrics immediately and continues at the specified
        /// interval. Metrics include connection status, tag counts, operation rates, and error rates. The observable is hot
        /// and shared among subscribers; unsubscribing from all observers will stop monitoring until a new subscription is
        /// made.</remarks>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<PerformanceMetrics> MonitorPerformance(TimeSpan? monitoringInterval) =>
            MonitorPerformance(plc, monitoringInterval, TimeProvider.System);

        /// <summary>
        /// Monitors the performance of the specified PLC and provides periodic updates as an observable sequence of
        /// performance metrics.
        /// </summary>
        /// <param name="monitoringInterval">The interval at which performance metrics are sampled. If null, defaults to 30
        /// seconds.</param>
        /// <param name="timeProvider">The time provider.</param>
        /// <returns>An observable sequence of <see cref="PerformanceMetrics"/> objects containing performance data for the
        /// PLC,
        /// emitted at each monitoring interval.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> is null.</exception>
        /// <remarks>The returned observable begins emitting metrics immediately and continues at the specified
        /// interval. Metrics include connection status, tag counts, operation rates, and error rates. The observable is hot
        /// and shared among subscribers; unsubscribing from all observers will stop monitoring until a new subscription is
        /// made.</remarks>
        public IObservable<PerformanceMetrics> MonitorPerformance(TimeSpan? monitoringInterval, TimeProvider timeProvider)
        {
            Guard.NotNull(plc, nameof(plc));

            var interval = monitoringInterval ?? TimeSpan.FromSeconds(DefaultMonitoringIntervalSeconds);
            var metricsKey = $"{plc.IP}_{plc.PLCType}";

            return Observable.Timer(TimeSpan.Zero, interval)
                .Select(_ =>
                {
                    var activeTagCount = 0;
                    foreach (var item in plc.TagList.Values)
                    {
                        if (item is Tag { DoNotPoll: false })
                        {
                            activeTagCount++;
                        }
                    }

                    var metrics = new PerformanceMetrics
                    {
                        PLCIdentifier = metricsKey,
                        Timestamp = timeProvider.GetUtcNow(),
                        IsConnected = plc.IsConnectedValue,
                        TagCount = plc.TagList.Count,
                        ActiveTagCount = activeTagCount,
                    };

                    // Get or create performance counter
                    var counter = PerformanceCounters.GetOrAdd(metricsKey, static _ => new PerformanceCounter());
                    metrics.OperationsPerSecond = counter.GetOperationsPerSecond();
                    metrics.AverageResponseTime = counter.GetAverageResponseTime();
                    metrics.ErrorRate = counter.GetErrorRate();

                    // Get connection metrics
                    var connectionMetrics = ConnectionMetrics.GetOrAdd(metricsKey, static _ => new SimpleConnectionMetrics());
                    metrics.ConnectionUptime = connectionMetrics.GetUptime();
                    metrics.ReconnectionCount = connectionMetrics.ReconnectionCount;

                    return metrics;
                })
                .Publish()
                .RefCount();
        }

        /// <summary>Runs latency, throughput, and reliability benchmarks.</summary>
        /// <param name="benchmarkConfig">An optional configuration object specifying benchmark parameters. If null, default
        /// settings are used.</param>
        /// <returns>A task that represents the asynchronous operation. The result contains detailed benchmark metrics and
        /// scores for
        /// the PLC.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> is null.</exception>
        /// <remarks>The returned <see cref="BenchmarkResult"/> includes timing information, test scores, and any
        /// errors encountered during benchmarking. The method performs multiple tests and aggregates results to provide an
        /// overall score. This method does not throw on benchmark failures; errors are recorded in the result.</remarks>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public Task<BenchmarkResult> RunBenchmarkAsync(BenchmarkConfig? benchmarkConfig) =>
            RunBenchmarkAsync(plc, benchmarkConfig, TimeProvider.System);

        /// <summary>Runs latency, throughput, and reliability benchmarks.</summary>
        /// <param name="benchmarkConfig">An optional configuration object specifying benchmark parameters. If null, default
        /// settings are used.</param>
        /// <param name="timeProvider">The time provider.</param>
        /// <returns>A task that represents the asynchronous operation. The result contains detailed benchmark metrics and
        /// scores for
        /// the PLC.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> is null.</exception>
        /// <remarks>The returned <see cref="BenchmarkResult"/> includes timing information, test scores, and any
        /// errors encountered during benchmarking. The method performs multiple tests and aggregates results to provide an
        /// overall score. This method does not throw on benchmark failures; errors are recorded in the result.</remarks>
        public async Task<BenchmarkResult> RunBenchmarkAsync(BenchmarkConfig? benchmarkConfig, TimeProvider timeProvider)
        {
            Guard.NotNull(plc, nameof(plc));

            var config = benchmarkConfig ?? new BenchmarkConfig();
            var result = new BenchmarkResult { StartTime = timeProvider.GetUtcNow(), PLCIdentifier = $"{plc.IP}:{plc.PLCType}", };

            try
            {
                // Test connection latency
                await BenchmarkLatencyAsync(plc, result, config);

                // Test throughput
                await BenchmarkThroughputAsync(plc, result, config);

                // Test reliability
                await BenchmarkReliabilityAsync(plc, result, config);

                result.OverallScore = CalculateBenchmarkScore(result);
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Benchmark failed: {ex.Message}");
            }

            result.EndTime = timeProvider.GetUtcNow();
            return result;
        }

        /// <summary>
        /// Retrieves aggregated performance statistics for the specified PLC connection, including operation counts, error
        /// rates, response times, and connection metrics.
        /// </summary>
        /// <returns>A PerformanceStatistics object containing metrics such as total operations, error rate, average
        /// response time,
        /// connection uptime, and reconnection count for the specified PLC.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> is null.</exception>
        /// <remarks>The returned statistics reflect metrics collected since the application started or since the
        /// PLC connection was first established. This method is thread-safe and can be called concurrently from multiple
        /// threads.</remarks>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public PerformanceStatistics GetPerformanceStatistics() =>
            GetPerformanceStatistics(plc, TimeProvider.System);

        /// <summary>
        /// Retrieves aggregated performance statistics for the specified PLC connection, including operation counts, error
        /// rates, response times, and connection metrics.
        /// </summary>
        /// <param name="timeProvider">The time provider.</param>
        /// <returns>A PerformanceStatistics object containing metrics such as total operations, error rate, average
        /// response time,
        /// connection uptime, and reconnection count for the specified PLC.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="plc"/> is null.</exception>
        /// <remarks>The returned statistics reflect metrics collected since the application started or since the
        /// PLC connection was first established. This method is thread-safe and can be called concurrently from multiple
        /// threads.</remarks>
        public PerformanceStatistics GetPerformanceStatistics(TimeProvider timeProvider)
        {
            Guard.NotNull(plc, nameof(plc));

            var metricsKey = $"{plc.IP}_{plc.PLCType}";
            var counter = PerformanceCounters.GetOrAdd(metricsKey, static _ => new PerformanceCounter());
            var connectionMetrics = ConnectionMetrics.GetOrAdd(metricsKey, static _ => new SimpleConnectionMetrics());

            return new PerformanceStatistics
            {
                PLCIdentifier = metricsKey,
                TotalOperations = counter.TotalOperations,
                TotalErrors = counter.TotalErrors,
                AverageResponseTime = counter.GetAverageResponseTime(),
                OperationsPerSecond = counter.GetOperationsPerSecond(),
                ErrorRate = counter.GetErrorRate(),
                ConnectionUptime = connectionMetrics.GetUptime(),
                ReconnectionCount = connectionMetrics.ReconnectionCount,
                LastUpdated = timeProvider.GetUtcNow(),
            };
        }
    }

    /// <summary>
    /// Retrieves the performance counter associated with the specified PLC instance, creating a new counter if one does
    /// not already exist.
    /// </summary>
    /// <param name="plc">The PLC instance.</param>
    /// <returns>The performance counter corresponding to the specified PLC instance.</returns>
    /// <remarks>This method ensures that each PLC instance is associated with a unique performance counter.
    /// If a counter does not exist for the given PLC, a new one is created and stored for future retrieval.</remarks>
    private static PerformanceCounter GetPerformanceCounter(IRxS7 plc)
    {
        var metricsKey = $"{plc.IP}_{plc.PLCType}";
        return PerformanceCounters.GetOrAdd(metricsKey, static _ => new PerformanceCounter());
    }

    /// <summary>Reads a tag and records read failures in the performance counter.</summary>
    /// <typeparam name="T">The tag value type.</typeparam>
    /// <param name="plc">The PLC instance.</param>
    /// <param name="counter">The performance counter.</param>
    /// <param name="tagName">The tag name.</param>
    /// <returns>The read tag value paired with its name.</returns>
    /// <exception cref="InvalidOperationException">The current state does not support the operation.</exception>
    private static async Task<KeyValuePair<string, T?>> ReadOptimizedTagAsync<T>(
        IRxS7 plc,
        PerformanceCounter counter,
        string tagName)
    {
        try
        {
            var value = await plc.ReadAsync(new LogicalTagKey<T>(tagName));
            return new(tagName, value);
        }
        catch (Exception ex)
        {
            counter.RecordError();
            throw new InvalidOperationException($"Failed to read tag '{tagName}': {ex.Message}", ex);
        }
    }

    /// <summary>Reads a group of tags using the configured read strategy.</summary>
    /// <typeparam name="T">The tag value type.</typeparam>
    /// <param name="plc">The PLC instance.</param>
    /// <param name="counter">The performance counter.</param>
    /// <param name="config">The read optimization configuration.</param>
    /// <param name="tagNames">The tag names in the current group.</param>
    /// <param name="results">The aggregate result dictionary.</param>
    /// <returns>A task that represents the asynchronous read operation.</returns>
    private static async Task ReadOptimizedGroupAsync<T>(
        IRxS7 plc,
        PerformanceCounter counter,
        Optimization.ReadOptimizationConfig config,
        List<string> tagNames,
        Dictionary<string, T?> results)
    {
        if (config.EnableParallelReads)
        {
            var groupTasks = new List<Task<KeyValuePair<string, T?>>>(tagNames.Count);
            foreach (var tagName in tagNames)
            {
                groupTasks.Add(ReadOptimizedTagAsync<T>(plc, counter, tagName));
            }

            var groupResults = await Task.WhenAll(groupTasks);
            foreach (var result in groupResults)
            {
                results[result.Key] = result.Value;
            }

            return;
        }

        foreach (var tagName in tagNames)
        {
            var result = await ReadOptimizedTagAsync<T>(plc, counter, tagName);
            results[result.Key] = result.Value;
        }
    }

    /// <summary>Writes a tag and records write metrics.</summary>
    /// <typeparam name="T">The tag value type.</typeparam>
    /// <param name="plc">The PLC instance.</param>
    /// <param name="config">The write optimization configuration.</param>
    /// <param name="result">The write result to update.</param>
    /// <param name="counter">The performance counter.</param>
    /// <param name="kvp">The tag write pair.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>readBack is null || !EqualityComparer&lt;T&gt;.Default.Equals(readBack, kvp.Value)</c>.</exception>
    private static async Task WriteOptimizedTagAsync<T>(
        IRxS7 plc,
        Optimization.WriteOptimizationConfig config,
        Optimization.WriteOptimizationResult result,
        PerformanceCounter counter,
        KeyValuePair<string, T> kvp)
    {
        try
        {
#if NET8_0_OR_GREATER
            var operationStartTimestamp = Stopwatch.GetTimestamp();
#else
            var stopwatch = Stopwatch.StartNew();
#endif
            plc.Value(kvp.Key, kvp.Value);

            if (config.VerifyWrites)
            {
                await Task.Delay(WriteVerificationDelayMilliseconds);
                var readBack = await plc.ReadAsync(new LogicalTagKey<T>(kvp.Key));
                if (readBack is null || !EqualityComparer<T>.Default.Equals(readBack, kvp.Value))
                {
                    throw new InvalidOperationException($"Write verification failed for tag '{kvp.Key}'");
                }
            }

#if NET8_0_OR_GREATER
            var elapsed = Stopwatch.GetElapsedTime(operationStartTimestamp);
#else
            var elapsed = stopwatch.Elapsed;
#endif
            result.SuccessfulWrites[kvp.Key] = elapsed;
            counter.RecordOperation(elapsed);
        }
        catch (Exception ex)
        {
            result.FailedWrites[kvp.Key] = ex.Message;
            counter.RecordError();
        }
    }

    /// <summary>Writes a group of tags using the configured write strategy.</summary>
    /// <typeparam name="T">The tag value type.</typeparam>
    /// <param name="plc">The PLC instance.</param>
    /// <param name="config">The write optimization configuration.</param>
    /// <param name="result">The write result to update.</param>
    /// <param name="counter">The performance counter.</param>
    /// <param name="values">The grouped write values.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    private static async Task WriteOptimizedGroupAsync<T>(
        IRxS7 plc,
        Optimization.WriteOptimizationConfig config,
        Optimization.WriteOptimizationResult result,
        PerformanceCounter counter,
        Dictionary<string, T> values)
    {
        if (config.EnableParallelWrites)
        {
            var writeTasks = new List<Task>(values.Count);
            foreach (var kvp in values)
            {
                writeTasks.Add(WriteOptimizedTagAsync(plc, config, result, counter, kvp));
            }

            await Task.WhenAll(writeTasks);
            return;
        }

        foreach (var kvp in values)
        {
            await WriteOptimizedTagAsync(plc, config, result, counter, kvp);
        }
    }

    /// <summary>Applies an inter-group delay when configured and more groups remain.</summary>
    /// <param name="delayMs">The delay in milliseconds.</param>
    /// <param name="groupIndex">The one-based group index that has just completed.</param>
    /// <param name="groupCount">The total group count.</param>
    /// <returns>A task that represents the delay operation.</returns>
    private static Task DelayBetweenGroupsAsync(int delayMs, int groupIndex, int groupCount) =>
        delayMs > 0 && groupIndex < groupCount ? Task.Delay(delayMs) : Task.CompletedTask;

    /// <summary>Groups tag names by their associated data block.</summary>
    /// <param name="tagNames">An enumerable collection of tag names to be grouped by data block.</param>
    /// <param name="plc">The PLC instance used to resolve tag metadata.</param>
    /// <returns>A dictionary where each key is a data block identifier and the corresponding value is a list of tag
    /// names
    /// belonging to that data block.</returns>
    private static Dictionary<string, List<string>> GroupTagsByDataBlock(IEnumerable<string> tagNames, IRxS7 plc)
    {
        var grouped = new Dictionary<string, List<string>>();

        foreach (var tagName in tagNames)
        {
            var dataBlock = ExtractDataBlockFromTag(tagName, plc);
#if NET8_0_OR_GREATER
            ref var value = ref CollectionsMarshal.GetValueRefOrAddDefault(grouped, dataBlock, out var exists);
            if (!exists)
            {
                value = [];
            }

            value!.Add(tagName);
#else
            if (!grouped.TryGetValue(dataBlock, out var value))
            {
                value = [];
                grouped[dataBlock] = value;
            }

            value.Add(tagName);
#endif
        }

        return grouped;
    }

    /// <summary>Groups tag-value pairs by their associated data block.</summary>
    /// <typeparam name="T">The type of the values to be grouped by data block.</typeparam>
    /// <param name="values">A dictionary containing tag names as keys and their corresponding values to be
    /// grouped.</param>
    /// <param name="plc">The PLC instance used to resolve tag metadata.</param>
    /// <returns>A dictionary where each key is a data block name and the value is a dictionary of tag-value pairs
    /// belonging to
    /// that data block.</returns>
    /// <remarks>The grouping is based on the data block extracted from each tag using the provided PLC
    /// instance. Tags that resolve to the same data block are grouped together in the result.</remarks>
    private static Dictionary<string, Dictionary<string, T>> GroupWritesByDataBlock<T>(
        Dictionary<string, T> values,
        IRxS7 plc)
    {
        var grouped = new Dictionary<string, Dictionary<string, T>>();

        foreach (var kvp in values)
        {
            var dataBlock = ExtractDataBlockFromTag(kvp.Key, plc);
#if NET8_0_OR_GREATER
            ref var value = ref CollectionsMarshal.GetValueRefOrAddDefault(grouped, dataBlock, out var exists);
            if (!exists)
            {
                value = [];
            }

            value![kvp.Key] = kvp.Value;
#else
            if (!grouped.TryGetValue(dataBlock, out var value))
            {
                value = [];
                grouped[dataBlock] = value;
            }

            value[kvp.Key] = kvp.Value;
#endif
        }

        return grouped;
    }

    /// <summary>Extracts the data block address associated with the specified tag from the PLC instance.</summary>
    /// <param name="tagName">The name of the tag for which to retrieve the data block address. If the tag is not found,
    /// the tag name is used
    /// as the address.</param>
    /// <param name="plc">The PLC instance used to locate the tag.</param>
    /// <returns>A string containing the data block address corresponding to the specified tag. If the tag is not found,
    /// returns
    /// the result of extracting the address from the tag name.</returns>
    private static string ExtractDataBlockFromTag(string tagName, IRxS7 plc)
    {
        var res = TagOperations.GetTag(plc, tagName);

        // Try to get the tag from the tag list first
        return res.Tag is Tag tag ? ExtractDataBlockFromAddress(tag.Address) : ExtractDataBlockFromAddress(tagName);
    }

    /// <summary>Extracts the data block identifier from a given address string, if present.</summary>
    /// <param name="address">The address string to parse for a data block identifier. Can be null or empty.</param>
    /// <returns>A string containing the extracted data block identifier if the address is valid and formatted
    /// correctly;
    /// otherwise, "SYSTEM".</returns>
    /// <remarks>If the address does not start with "DB" (case-insensitive), is null or empty, or does not
    /// contain a valid data block segment, the method returns "SYSTEM".</remarks>
    private static string ExtractDataBlockFromAddress(string? address)
    {
        if (string.IsNullOrEmpty(address) || !address!.StartsWith("DB", StringComparison.OrdinalIgnoreCase))
        {
            return "SYSTEM";
        }

        var dotIndex = address.IndexOf('.');
        return dotIndex < MinimumDataBlockDotIndex ? "SYSTEM" : address[..dotIndex];
    }

    /// <summary>
    /// Measures the latency of CPU information retrieval operations on the specified PLC and records the results in the
    /// provided benchmark result object.
    /// </summary>
    /// <param name="plc">The PLC instance to benchmark.</param>
    /// <param name="result">The object in which the measured latency statistics and any errors encountered during the
    /// benchmark are
    /// recorded.</param>
    /// <param name="config">The configuration settings that specify how the latency benchmark is performed, including
    /// the number of test
    /// iterations.</param>
    /// <returns>A task that represents the asynchronous latency benchmarking operation.</returns>
    /// <remarks>This method performs multiple latency tests by repeatedly invoking CPU information retrieval
    /// on the PLC. The results include average, minimum, and maximum latency values in milliseconds, as well as any
    /// errors encountered during individual test iterations. The method does not throw exceptions for individual test
    /// failures; instead, errors are recorded in the result object.</remarks>
    private static async Task BenchmarkLatencyAsync(IRxS7 plc, BenchmarkResult result, BenchmarkConfig config)
    {
        var latencies = new List<double>();

        for (var i = 0; i < config.LatencyTestCount; i++)
        {
            try
            {
#if NET8_0_OR_GREATER
                var operationStartTimestamp = Stopwatch.GetTimestamp();
#else
                var stopwatch = Stopwatch.StartNew();
#endif
                await plc.GetCpuInfo();
#if NET8_0_OR_GREATER
                latencies.Add(Stopwatch.GetElapsedTime(operationStartTimestamp).TotalMilliseconds);
#else
                stopwatch.Stop();
                latencies.Add(stopwatch.Elapsed.TotalMilliseconds);
#endif

                if (i < config.LatencyTestCount - 1)
                {
                    await Task.Delay(LatencyTestDelayMilliseconds);
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Latency test {i + 1} failed: {ex.Message}");
            }
        }

        ApplyLatencyStatistics(result, latencies);
    }

    /// <summary>Applies aggregate latency statistics to a benchmark result.</summary>
    /// <param name="result">The benchmark result to update.</param>
    /// <param name="latencies">The collected latency samples.</param>
    private static void ApplyLatencyStatistics(BenchmarkResult result, List<double> latencies)
    {
        if (latencies.Count == 0)
        {
            return;
        }

        var total = 0.0;
        var minimum = double.MaxValue;
        var maximum = double.MinValue;
        foreach (var latency in latencies)
        {
            total += latency;
            minimum = latency < minimum ? latency : minimum;
            maximum = latency > maximum ? latency : maximum;
        }

        result.AverageLatencyMs = total / latencies.Count;
        result.MinLatencyMs = minimum;
        result.MaxLatencyMs = maximum;
    }

    /// <summary>
    /// Performs a throughput benchmark by repeatedly retrieving CPU information from the specified PLC and records the
    /// number of operations completed per second.
    /// </summary>
    /// <param name="plc">The PLC instance to benchmark.</param>
    /// <param name="result">The object that receives the benchmark results, including operations per second and any
    /// errors encountered
    /// during the test.</param>
    /// <param name="config">The configuration settings for the benchmark, including the duration of the throughput
    /// test.</param>
    /// <returns>A task that represents the asynchronous benchmark operation.</returns>
    /// <remarks>This method measures the maximum number of CPU information retrieval operations that can be
    /// performed on the PLC within the configured test duration. Any exceptions encountered during the benchmark are
    /// recorded in the result object. The method does not throw exceptions to the caller.</remarks>
    private static async Task BenchmarkThroughputAsync(IRxS7 plc, BenchmarkResult result, BenchmarkConfig config)
    {
        var operations = 0;
#if NET8_0_OR_GREATER
        var operationStartTimestamp = Stopwatch.GetTimestamp();
#else
        var stopwatch = Stopwatch.StartNew();
#endif

        try
        {
            while (
#if NET8_0_OR_GREATER
                Stopwatch.GetElapsedTime(operationStartTimestamp)
#else
                stopwatch.Elapsed
#endif
                < config.ThroughputTestDuration)
            {
                await plc.GetCpuInfo();
                operations++;
            }

#if NET8_0_OR_GREATER
            result.OperationsPerSecond = operations / Stopwatch.GetElapsedTime(operationStartTimestamp).TotalSeconds;
#else
            result.OperationsPerSecond = operations / stopwatch.Elapsed.TotalSeconds;
#endif
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Throughput test failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Performs a reliability benchmark by repeatedly querying CPU information from the specified PLC and records the
    /// success rate in the provided result object.
    /// </summary>
    /// <param name="plc">The PLC instance to benchmark.</param>
    /// <param name="result">The result object that will be updated with reliability statistics and any errors
    /// encountered during the
    /// benchmark.</param>
    /// <param name="config">The configuration settings for the benchmark, including the number of reliability test
    /// iterations to perform.</param>
    /// <returns>A task that represents the asynchronous operation of the reliability benchmark.</returns>
    /// <remarks>This method executes multiple read operations against the PLC to assess communication
    /// reliability. Errors encountered during individual operations are logged in the result object. The reliability
    /// rate is calculated as the ratio of successful operations to the total number of attempts.</remarks>
    private static async Task BenchmarkReliabilityAsync(IRxS7 plc, BenchmarkResult result, BenchmarkConfig config)
    {
        var successCount = 0;
        var totalOperations = config.ReliabilityTestCount;

        for (var i = 0; i < totalOperations; i++)
        {
            try
            {
                await plc.GetCpuInfo();
                successCount++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Reliability test {i + 1} failed: {ex.Message}");
            }

            if (i < totalOperations - 1)
            {
                await Task.Delay(ReliabilityTestDelayMilliseconds);
            }
        }

        result.ReliabilityRate = (double)successCount / totalOperations;
    }

    /// <summary>Calculates a composite benchmark score based on latency, throughput, and reliability metrics.</summary>
    /// <param name="result">The benchmark result containing average latency in milliseconds, operations per second, and
    /// reliability rate to
    /// be evaluated.</param>
    /// <returns>A double value representing the overall benchmark score, ranging from 0 to 100.</returns>
    /// <remarks>The score is determined by combining weighted contributions from latency, throughput, and
    /// reliability. Lower latency and higher throughput and reliability yield higher scores. The final score is capped
    /// at 100.</remarks>
    private static double CalculateBenchmarkScore(BenchmarkResult result)
    {
        var score = 0.0;

        // Latency score (lower is better)
        if (result.AverageLatencyMs > 0)
        {
            score += Math.Max(0, LatencyScoreMaximum - (result.AverageLatencyMs / LatencyScoreDivisorMilliseconds));
        }

        // Throughput score
        if (result.OperationsPerSecond > 0)
        {
            score += Math.Min(ThroughputScoreMaximum, result.OperationsPerSecond * ThroughputScoreMultiplier);
        }

        // Reliability score
        score += result.ReliabilityRate * ReliabilityScoreMaximum;

        return Math.Min(BenchmarkScoreMaximum, score);
    }
}
