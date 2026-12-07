// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IoT.Driver.Core;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
#if REACTIVE_SHIM
using IoT.Driver.OmronPlcRx.Reactive.Core;
using IoT.Driver.OmronPlcRx.Reactive.Enums;
using IoT.Driver.OmronPlcRx.Reactive.Results;
using IoT.Driver.OmronPlcRx.Reactive.Tags;
#else
using IoT.Driver.OmronPlcRx.Core;
using IoT.Driver.OmronPlcRx.Enums;
using IoT.Driver.OmronPlcRx.Results;
using IoT.Driver.OmronPlcRx.Tags;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.OmronPlcRx.Reactive;
#else
namespace IoT.Driver.OmronPlcRx;
#endif

/// <summary>Provides a deterministic, in-memory Omron PLC through <see cref="IOmronPlcRx"/>.</summary>
[System.Diagnostics.DebuggerDisplay("OmronPlcSimulator: {ObserveAll}")]
public sealed class OmronPlcSimulator : IOmronPlcRx
{
    /// <summary>Stores registered typed tags.</summary>
    private readonly ConcurrentDictionary<string, IPlcTag> _tags =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Stores current tag values independently from the caller-owned tag instances.</summary>
    private readonly ConcurrentDictionary<string, object?> _values =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Stores per-tag observable signals.</summary>
    private readonly ConcurrentDictionary<string, BehaviorSignal<object?>> _subjects =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Stores queued deterministic faults.</summary>
    private readonly ConcurrentDictionary<OmronSimulatorOperation, ConcurrentQueue<SimulatorFault>> _faults = new();

    /// <summary>Stores completed operation records.</summary>
    private readonly ConcurrentQueue<OmronSimulatorOperationRecord> _operations = new();

    /// <summary>Exposes completed operation records without creating snapshots on each read.</summary>
    private readonly IReadOnlyList<OmronSimulatorOperationRecord> _operationsView;

    /// <summary>Publishes aggregate tag changes.</summary>
    private readonly Signal<IPlcTag?> _all = new();

    /// <summary>Publishes operation errors.</summary>
    private readonly Signal<OmronPLCException?> _errors = new();

    /// <summary>Synchronizes connection and disposal state.</summary>
    private readonly System.Threading.Lock _stateGate = new();

    /// <summary>Stores the next operation sequence number.</summary>
    private long _sequence;

    /// <summary>Stores whether the simulated transport is connected.</summary>
    private bool _connected;

    /// <summary>Stores whether the simulator has been disposed.</summary>
    private bool _disposed;

    /// <summary>Stores the simulated PLC clock.</summary>
    private DateTimeOffset _clock;

    /// <summary>Initializes a new instance of the <see cref="OmronPlcSimulator"/> class.</summary>
    public OmronPlcSimulator()
        : this(
            PlcType.NJ501,
            "NJ501-SIM",
            "1.0-SIM",
            true,
            new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="OmronPlcSimulator"/> class.</summary>
    /// <param name="initiallyConnected">Whether the simulated transport starts connected.</param>
    public OmronPlcSimulator(bool initiallyConnected)
        : this(
            PlcType.NJ501,
            "NJ501-SIM",
            "1.0-SIM",
            initiallyConnected,
            new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="OmronPlcSimulator"/> class.</summary>
    /// <param name="plcType">PLC model family reported to callers.</param>
    /// <param name="controllerModel">Controller model reported to callers.</param>
    /// <param name="controllerVersion">Controller version reported to callers.</param>
    /// <param name="initiallyConnected">Whether the simulated transport starts connected.</param>
    /// <param name="initialClock">Optional deterministic initial clock.</param>
    public OmronPlcSimulator(
        PlcType plcType,
        string controllerModel,
        string controllerVersion,
        bool initiallyConnected,
        DateTimeOffset initialClock)
    {
        ArgumentGuards.ThrowIfNullOrWhiteSpace(controllerModel, nameof(controllerModel));
        ArgumentGuards.ThrowIfNullOrWhiteSpace(controllerVersion, nameof(controllerVersion));

        PlcType = plcType;
        ControllerModel = controllerModel;
        ControllerVersion = controllerVersion;
        _connected = initiallyConnected;
        _clock = initialClock;
        _operationsView = new OperationListView(_operations);
    }

    /// <inheritdoc />
    public IObservable<IPlcTag?> ObserveAll => _all;

    /// <inheritdoc />
    public IObservable<OmronPLCException?> Errors => _errors;

    /// <inheritdoc />
    public PlcType PlcType { get; }

    /// <inheritdoc />
    public string ControllerModel { get; }

    /// <inheritdoc />
    public string ControllerVersion { get; }

    /// <inheritdoc />
    public bool IsDisposed
    {
        get
        {
            lock (_stateGate)
            {
                return _disposed;
            }
        }
    }

    /// <summary>Gets a value indicating whether the simulated transport is connected.</summary>
    public bool IsConnected
    {
        get
        {
            lock (_stateGate)
            {
                return _connected && !_disposed;
            }
        }
    }

    /// <summary>Gets the number of successful reconnections.</summary>
    public int ReconnectCount { get; private set; }

    /// <summary>Gets a read-only view of completed simulator operations.</summary>
    public IReadOnlyList<OmronSimulatorOperationRecord> Operations => _operationsView;

    /// <summary>Gets or sets simulated minimum cycle time in milliseconds.</summary>
    public double MinimumCycleTime { get; set; } = 1;

    /// <summary>Gets or sets simulated maximum cycle time in milliseconds.</summary>
    public double MaximumCycleTime { get; set; } = 3;

    /// <summary>Gets or sets simulated average cycle time in milliseconds.</summary>
    public double AverageCycleTime { get; set; } = 2;

    /// <summary>Connects the simulated transport.</summary>
    /// <returns>A task that represents the operation.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task ConnectAsync() => ConnectAsync(CancellationToken.None);

    /// <summary>Connects the simulated transport.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the operation.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task ConnectAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        ThrowQueuedFault(OmronSimulatorOperation.Connect, null, null);

        lock (_stateGate)
        {
            _connected = true;
        }

        Record(OmronSimulatorOperation.Connect, null, null, true);
        return Task.CompletedTask;
    }

    /// <summary>Disconnects the simulated transport while retaining memory and registrations.</summary>
    public void Disconnect()
    {
        ThrowIfDisposed();
        lock (_stateGate)
        {
            _connected = false;
        }
    }

    /// <summary>Reconnects the simulated transport while retaining memory and registrations.</summary>
    /// <returns>A task that represents the operation.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task ReconnectAsync() => ReconnectAsync(CancellationToken.None);

    /// <summary>Reconnects the simulated transport while retaining memory and registrations.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the operation.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public async Task ReconnectAsync(CancellationToken cancellationToken)
    {
        Disconnect();
        await ConnectAsync(cancellationToken).ConfigureAwait(false);
        ReconnectCount++;
    }

    /// <summary>Queues one disconnecting failure for the selected operation.</summary>
    /// <param name="operation">Operation to fail.</param>
    /// <param name="exception">Failure to wrap and publish.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void QueueFault(OmronSimulatorOperation operation, Exception exception) =>
        QueueFault(operation, exception, 1, true);

    /// <summary>Queues deterministic failures for the selected operation.</summary>
    /// <param name="operation">Operation to fail.</param>
    /// <param name="exception">Failure to wrap and publish.</param>
    /// <param name="occurrences">Number of consecutive failures to queue.</param>
    /// <param name="disconnect">Whether each failure disconnects the simulated transport.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void QueueFault(
        OmronSimulatorOperation operation,
        Exception exception,
        int occurrences,
        bool disconnect)
    {
        ThrowIfDisposed();
        OmronArgumentGuards.ThrowIfNull(exception, nameof(exception));
        OmronArgumentGuards.ThrowIfNegativeOrZero(occurrences, nameof(occurrences));

        var queue = _faults.GetOrAdd(operation, static _ => new());
        for (var index = 0; index < occurrences; index++)
        {
            queue.Enqueue(new(exception, disconnect));
        }
    }

    /// <summary>Registers and seeds a typed tag in one deterministic operation.</summary>
    /// <typeparam name="T">Tag value type.</typeparam>
    /// <param name="tag">Tag definition.</param>
    /// <param name="value">Initial value.</param>
    public void Seed<T>(PlcTag<T> tag, T? value)
    {
        AddUpdateTagItem(tag);
        PublishValue(tag.TagName, value);
    }

    /// <inheritdoc />
    public void AddUpdateTagItem<T>(PlcTag<T> tag)
    {
        ThrowIfDisposed();
        OmronArgumentGuards.ThrowIfNull(tag, nameof(tag));

        _tags[tag.TagName] = tag;
        _ = _subjects.GetOrAdd(tag.TagName, CreateSubject);
        if (!_values.TryGetValue(tag.TagName, out var value))
        {
            return;
        }

        tag.Value = ConvertValue<T>(value);
    }

    /// <inheritdoc />
    public bool RemoveTagItem(string tagName)
    {
        ThrowIfDisposed();
        ArgumentGuards.ThrowIfNullOrWhiteSpace(tagName, nameof(tagName));
        var removedTag = _tags.TryRemove(tagName, out _);
        var removedValue = _values.TryRemove(tagName, out _);
        if (_subjects.TryRemove(tagName, out var subject))
        {
            subject.OnCompleted();
            subject.Dispose();
        }

        return removedTag || removedValue;
    }

    /// <inheritdoc />
    public IObservable<T?> Observe<T>(LogicalTagKey<T> tag)
    {
        ThrowIfDisposed();
        OmronArgumentGuards.ThrowIfNull(tag, nameof(tag));

        var subject = _subjects.GetOrAdd(tag.Name, CreateSubject);
        return subject.Select(ConvertValue<T>);
    }

    /// <inheritdoc />
    public T? GetValue<T>(LogicalTagKey<T> tag)
    {
        ThrowIfDisposed();
        OmronArgumentGuards.ThrowIfNull(tag, nameof(tag));

        return _values.TryGetValue(tag.Name, out var value) ? ConvertValue<T>(value) : default;
    }

    /// <inheritdoc />
    public Task<T?> ReadValueAsync<T>(
        LogicalTagKey<T> tag,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        EnsureRegistered(tag);
        EnsureConnected();
        ThrowQueuedFault(OmronSimulatorOperation.Read, tag.Name, null);

        var value = GetValue(tag);
        Record(OmronSimulatorOperation.Read, tag.Name, value, true);
        return Task.FromResult(value);
    }

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void SetValue<T>(LogicalTagKey<T> tag, T? value) => WriteValueAsync(tag, value, CancellationToken.None).GetAwaiter().GetResult();

    /// <inheritdoc />
    public Task WriteValueAsync<T>(
        LogicalTagKey<T> tag,
        T? value,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        EnsureRegistered(tag);
        EnsureConnected();
        ThrowQueuedFault(OmronSimulatorOperation.Write, tag.Name, value);

        PublishValue(tag.Name, value);
        Record(OmronSimulatorOperation.Write, tag.Name, value, true);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<ReadClockResult> ReadClockAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        EnsureConnected();
        ThrowQueuedFault(OmronSimulatorOperation.ReadClock, null, null);

        var result = new ReadClockResult { PacketsSent = 1, PacketsReceived = 1, Clock = _clock, DayOfWeek = (int)_clock.DayOfWeek, };
        Record(OmronSimulatorOperation.ReadClock, null, result.Clock, true);
        return Task.FromResult(result);
    }

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task<WriteClockResult> WriteClockAsync(
        DateTimeOffset newDateTime,
        CancellationToken cancellationToken) =>
        WriteClockAsync(newDateTime, (int)newDateTime.DayOfWeek, cancellationToken);

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task<WriteClockResult> WriteClockAsync(
        DateTimeOffset newDateTime,
        int newDayOfWeek,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        EnsureConnected();
        if (newDayOfWeek is < 0 or > ProtocolConstants.Six)
        {
            throw new ArgumentOutOfRangeException(nameof(newDayOfWeek));
        }

        ThrowQueuedFault(OmronSimulatorOperation.WriteClock, null, newDateTime);

        _clock = newDateTime.AddDays(newDayOfWeek - (int)newDateTime.DayOfWeek);
        Record(OmronSimulatorOperation.WriteClock, null, _clock, true);
        return Task.FromResult(new WriteClockResult { PacketsSent = 1, PacketsReceived = 1, });
    }

    /// <inheritdoc />
    public Task<ReadCycleTimeResult> ReadCycleTimeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        EnsureConnected();
        ThrowQueuedFault(OmronSimulatorOperation.ReadCycleTime, null, null);

        var minimumCycleTime = MinimumCycleTime;
        var maximumCycleTime = MaximumCycleTime;
        var averageCycleTime = AverageCycleTime;
        var result = new ReadCycleTimeResult { PacketsSent = 1, PacketsReceived = 1, MinimumCycleTime = minimumCycleTime, MaximumCycleTime = maximumCycleTime, AverageCycleTime = averageCycleTime, };
        Record(OmronSimulatorOperation.ReadCycleTime, null, result, true);
        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_stateGate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _connected = false;
        }

        foreach (var pair in _subjects)
        {
            var subject = pair.Value;
            subject.OnCompleted();
            subject.Dispose();
        }

        _subjects.Clear();
        _all.OnCompleted();
        _errors.OnCompleted();
        _all.Dispose();
        _errors.Dispose();
    }

    /// <summary>Converts a cached simulator value to a requested tag type.</summary>
    /// <typeparam name="T">Requested tag type.</typeparam>
    /// <param name="value">Cached value.</param>
    /// <returns>The typed value.</returns>
    private static T? ConvertValue<T>(object? value) =>
        value switch
        {
            null => default,
            T typed => typed,
            _ => (T)Convert.ChangeType(value, typeof(T)),
        };

    /// <summary>Creates the observable signal for a tag when it is first requested.</summary>
    /// <param name="name">Tag name.</param>
    /// <returns>The new observable signal.</returns>
    private BehaviorSignal<object?> CreateSubject(string name) =>
        new(_values.TryGetValue(name, out var current) ? current : default);

    /// <summary>Publishes and caches a tag value.</summary>
    /// <typeparam name="T">Tag value type.</typeparam>
    /// <param name="tagName">Logical tag name.</param>
    /// <param name="value">New value.</param>
    private void PublishValue<T>(string tagName, T? value)
    {
        _values[tagName] = value;
        if (_tags.TryGetValue(tagName, out var tag) && tag is PlcTag<T> typed)
        {
            typed.Value = value;
            _all.OnNext(typed);
        }

        _subjects.GetOrAdd(tagName, static _ => new(default)).OnNext(value);
    }

    /// <summary>Consumes and raises one queued fault.</summary>
    /// <param name="operation">Operation kind.</param>
    /// <param name="tagName">Optional logical tag name.</param>
    /// <param name="value">Optional operation value.</param>
    private void ThrowQueuedFault(OmronSimulatorOperation operation, string? tagName, object? value)
    {
        if (!_faults.TryGetValue(operation, out var queue) || !queue.TryDequeue(out var fault))
        {
            return;
        }

        if (fault.Disconnect)
        {
            lock (_stateGate)
            {
                _connected = false;
            }
        }

        var exception = fault.Exception as OmronPLCException
            ?? new OmronPLCException($"Simulated {operation} failure.", fault.Exception);
        Record(operation, tagName, value, false);
        _errors.OnNext(exception);
        throw exception;
    }

    /// <summary>Ensures that a logical tag exists with the requested type.</summary>
    /// <typeparam name="T">Tag value type.</typeparam>
    /// <param name="tag">Logical tag key.</param>
    /// <exception cref="KeyNotFoundException">The operation reports KeyNotFoundException.</exception>
    private void EnsureRegistered<T>(LogicalTagKey<T> tag)
    {
        OmronArgumentGuards.ThrowIfNull(tag, nameof(tag));

        _ = _tags.TryGetValue(tag.Name, out var registered) && registered.TagType == typeof(T)
            ? 0
            : throw new KeyNotFoundException($"Tag '{tag.Name}' not found or incorrect type.");
    }

    /// <summary>Ensures that the simulated transport is connected.</summary>
    /// <exception cref="OmronPLCException">The PLC request or response fails protocol validation.</exception>
    private void EnsureConnected() =>
        _ = IsConnected
            ? 0
            : throw new OmronPLCException("The simulated Omron PLC is disconnected.");

    /// <summary>Throws when the simulator has been disposed.</summary>
    /// <exception cref="ObjectDisposedException">The client has already been disposed.</exception>
    private void ThrowIfDisposed() =>
        _ = IsDisposed
            ? throw new ObjectDisposedException(nameof(OmronPlcSimulator))
            : 0;

    /// <summary>Records one completed operation.</summary>
    /// <param name="operation">Operation kind.</param>
    /// <param name="tagName">Optional logical tag name.</param>
    /// <param name="value">Optional operation value.</param>
    /// <param name="succeeded">Whether the operation succeeded.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void Record(
        OmronSimulatorOperation operation,
        string? tagName,
        object? value,
        bool succeeded) =>
        _operations.Enqueue(new(
            Interlocked.Increment(ref _sequence),
            operation,
            tagName,
            value,
            succeeded));

    /// <summary>Provides framework-compatible simulator argument validation.</summary>
    private static class ArgumentGuards
    {
        /// <summary>Throws when a required string is null, empty, or whitespace.</summary>
        /// <param name="value">Value to validate.</param>
        /// <param name="parameterName">Public parameter name.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is empty or whitespace.</exception>
        internal static void ThrowIfNullOrWhiteSpace(string? value, string parameterName)
        {
#if NET6_0_OR_GREATER
            ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
#else
            switch (value)
            {
                case null:
                    throw new ArgumentNullException(parameterName);
                case var text when string.IsNullOrWhiteSpace(text):
                    throw new ArgumentException("The value cannot be empty or whitespace.", parameterName);
            }
#endif
        }
    }

    /// <summary>Provides an allocation-free read-only view over the operation queue.</summary>
    private sealed class OperationListView : IReadOnlyList<OmronSimulatorOperationRecord>
    {
        /// <summary>Stores the queue exposed through this view.</summary>
        private readonly ConcurrentQueue<OmronSimulatorOperationRecord> _operations;

        /// <summary>Initializes a new instance of the <see cref="OperationListView"/> class.</summary>
        /// <param name="operations">Operation queue to expose.</param>
        internal OperationListView(ConcurrentQueue<OmronSimulatorOperationRecord> operations) => _operations = operations;

        /// <inheritdoc />
        public int Count => _operations.Count;

        /// <inheritdoc />
        public OmronSimulatorOperationRecord this[int index]
        {
            get => GetAt(index);
        }

        /// <inheritdoc />
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IEnumerator<OmronSimulatorOperationRecord> GetEnumerator() => _operations.GetEnumerator();

        /// <inheritdoc />
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>Gets the operation at a queue index.</summary>
        /// <param name="index">Zero-based operation index.</param>
        /// <returns>The operation record at the requested index.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>(uint)index &gt;= (uint)Count</c>.</exception>
        private OmronSimulatorOperationRecord GetAt(int index)
        {
            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var currentIndex = 0;
            foreach (var operation in _operations)
            {
                if (currentIndex == index)
                {
                    return operation;
                }

                currentIndex++;
            }

            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    /// <summary>Stores one queued deterministic fault.</summary>
    /// <param name="Exception">Failure to raise.</param>
    /// <param name="Disconnect">Whether the failure disconnects the simulator.</param>
    private sealed record SimulatorFault(Exception Exception, bool Disconnect);
}
