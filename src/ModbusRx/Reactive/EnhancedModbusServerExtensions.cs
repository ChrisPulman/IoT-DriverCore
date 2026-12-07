// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Data;
#else
using IoT.Driver.ModbusRx.Data;
#endif
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Device;
#else
using IoT.Driver.ModbusRx.Device;
#endif
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Utility;
#else
using IoT.Driver.ModbusRx.Utility;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive;
#else
namespace IoT.Driver.ModbusRx;
#endif

/// <summary>Enhanced reactive extensions for ModbusServer with performance optimizations.</summary>
public static class EnhancedModbusServerExtensions
{
    /// <summary>Extension members for <c>DataStoreEventArgs</c>.</summary>
    /// <param name="args">The event data that describes the data store change.</param>
    extension(DataStoreEventArgs args)
    {
        /// <summary>Executes the Get Data Length operation.</summary>
        /// <returns>The result.</returns>
        internal int GetDataLength() => args.Data is null ? 0 : args.Data.Option switch
            {
                DiscriminatedUnionOption.A => args.Data.A?.Count ?? 0,
                DiscriminatedUnionOption.B => args.Data.B?.Count ?? 0,
                _ => 0
            };
    }

    /// <summary>Extension members for <c>ModbusServer</c>.</summary>
    /// <param name="server">The Modbus server to observe.</param>
    extension(ModbusServer server)
    {
        /// <summary>Observes data-store writes without polling or elapsed-time dependencies.</summary>
        /// <returns>An observable that emits one snapshot for each completed data-store write.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<ModbusServerDataSnapshot> ObserveDataChangesEventDriven() =>
            ObserveDataChangesEventDriven(server, TimeProvider.System, null);

        /// <summary>Observes data-store writes without polling or elapsed-time dependencies.</summary>
        /// <param name="timeProvider">The time provider used for snapshot timestamps.</param>
        /// <param name="metrics">Optional deterministic observation counters.</param>
        /// <returns>An observable that emits one snapshot for each completed data-store write.</returns>
        /// <exception cref="InvalidOperationException">Thrown when <c>server.DataStore</c> is <see langword="null"/>.</exception>
        public IObservable<ModbusServerDataSnapshot> ObserveDataChangesEventDriven(
            TimeProvider? timeProvider,
            ModbusObservationMetrics? metrics)
        {
            server = ModbusGuard.NotNull(server, nameof(server));

            var dataStore = server.DataStore ?? throw new InvalidOperationException("The server data store is not initialized.");
            var snapshotTimeProvider = timeProvider ?? TimeProvider.System;

            return Observable.Create<ModbusServerDataSnapshot>(observer =>
            {
                void OnDataStoreWritten(object? sender, DataStoreEventArgs eventArgs)
                {
                    try
                    {
                        _ = sender;
                        metrics?.RecordWriteNotification(eventArgs);
                        var snapshot = CreateSnapshot(server, snapshotTimeProvider);
                        metrics?.RecordSnapshotCreated();
                        observer.OnNext(snapshot);
                        metrics?.RecordSnapshotEmitted();
                    }
                    catch (Exception exception)
                    {
                        observer.OnError(exception);
                    }
                }

                dataStore.DataStoreWrittenTo += OnDataStoreWritten;
                return new DataStoreWriteSubscription(() => dataStore.DataStoreWrittenTo -= OnDataStoreWritten);
            });
        }

        /// <summary>Observes data changes in the server with high-performance optimizations.</summary>
        /// <param name="interval">The observation interval in milliseconds.</param>
        /// <returns>An observable of data changes.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<ModbusServerDataSnapshot> ObserveDataChangesOptimized(int interval) =>
            ObserveDataChangesOptimized(server, interval, TimeProvider.System);

        /// <summary>Observes data changes in the server with high-performance optimizations.</summary>
        /// <param name="interval">The observation interval in milliseconds.</param>
        /// <param name="timeProvider">The time provider used for snapshot timestamps.</param>
        /// <returns>An observable of data changes.</returns>
        public IObservable<ModbusServerDataSnapshot> ObserveDataChangesOptimized(
            int interval,
            TimeProvider? timeProvider)
        {
            server = ModbusGuard.NotNull(server, nameof(server));

            var snapshotTimeProvider = timeProvider ?? TimeProvider.System;

            return Observable.Create<ModbusServerDataSnapshot>(observer =>
            {
                var disposables = new CompositeDisposable();
                var lastSnapshot = new ModbusServerDataSnapshot();
                var hasChanged = false;

                // Subscribe to data store events for immediate change detection
                if (server.DataStore is not null)
                {
                    var writeSubscription = Observable.FromEventPattern<DataStoreEventArgs>(
                        handler => server.DataStore.DataStoreWrittenTo += handler,
                        handler => server.DataStore.DataStoreWrittenTo -= handler)
                        .Select(static pattern => pattern.EventArgs)
                        .Subscribe(_ => hasChanged = true);

                    disposables.Add(writeSubscription);
                }

                // Periodic snapshot with change detection
                var timerSubscription = Observable.Interval(TimeSpan.FromMilliseconds(interval))
                    .Where(_ => hasChanged || lastSnapshot.IsEmpty)
                    .Select(_ => CreateSnapshot(server, snapshotTimeProvider))
                    .Where(snapshot => !snapshot.Equals(lastSnapshot))
                    .Subscribe(snapshot =>
                    {
                        lastSnapshot = snapshot;
                        hasChanged = false;
                        observer.OnNext(snapshot);
                    });

                disposables.Add(timerSubscription);

                return disposables;
            });
        }

        /// <summary>Observes holding register changes with range filtering.</summary>
        /// <param name="startAddress">The start address to observe.</param>
        /// <param name="count">The number of registers to observe.</param>
        /// <param name="interval">The observation interval in milliseconds.</param>
        /// <returns>An observable of register values.</returns>
        public IObservable<ushort[]> ObserveHoldingRegistersOptimized(
            ushort startAddress,
            ushort count,
            int interval)
        {
            server = ModbusGuard.NotNull(server, nameof(server));

            return Observable.Create<ushort[]>(observer =>
            {
                var lastValues = new ushort[count];
                var hasChanged = false;

                var disposables = new CompositeDisposable();

                // Subscribe to relevant data store changes
                if (server.DataStore is not null)
                {
                    var writeSubscription = Observable.FromEventPattern<DataStoreEventArgs>(
                        handler => server.DataStore.DataStoreWrittenTo += handler,
                        handler => server.DataStore.DataStoreWrittenTo -= handler)
                        .Select(static pattern => pattern.EventArgs)
                        .Where(args => IsAddressInRange(args.StartAddress, GetDataLength(args), startAddress, count))
                        .Subscribe(_ => hasChanged = true);

                    disposables.Add(writeSubscription);
                }

                // Periodic observation with change detection
                var timerSubscription = Observable.Interval(TimeSpan.FromMilliseconds(interval))
                    .Where(_ => hasChanged || IsArrayEmpty(lastValues))
                    .Subscribe(_ =>
                    {
                        try
                        {
                            var currentValues = server.DataStore is { } dataStore
                                ? DataStoreExtensions.ReadHoldingRegistersOptimized(dataStore, startAddress, count)
                                : new ushort[count];

                            if (!ArraysEqual(currentValues, lastValues))
                            {
                                Array.Copy(currentValues, lastValues, count);
                                hasChanged = false;
                                observer.OnNext(currentValues);
                            }
                        }
                        catch (Exception ex)
                        {
                            observer.OnError(ex);
                        }
                    });

                disposables.Add(timerSubscription);

                return disposables;
            });
        }

        /// <summary>Observes coil changes with range filtering.</summary>
        /// <param name="startAddress">The start address to observe.</param>
        /// <param name="count">The number of coils to observe.</param>
        /// <param name="interval">The observation interval in milliseconds.</param>
        /// <returns>An observable of coil values.</returns>
        public IObservable<bool[]> ObserveCoilsOptimized(
            ushort startAddress,
            ushort count,
            int interval)
        {
            server = ModbusGuard.NotNull(server, nameof(server));

            return Observable.Create<bool[]>(observer =>
            {
                var lastValues = new bool[count];
                var hasChanged = false;

                var disposables = new CompositeDisposable();

                // Subscribe to relevant data store changes
                if (server.DataStore is not null)
                {
                    var writeSubscription = Observable.FromEventPattern<DataStoreEventArgs>(
                        handler => server.DataStore.DataStoreWrittenTo += handler,
                        handler => server.DataStore.DataStoreWrittenTo -= handler)
                        .Select(static pattern => pattern.EventArgs)
                        .Where(args => IsAddressInRange(args.StartAddress, GetDataLength(args), startAddress, count))
                        .Subscribe(_ => hasChanged = true);

                    disposables.Add(writeSubscription);
                }

                // Periodic observation with change detection
                var timerSubscription = Observable.Interval(TimeSpan.FromMilliseconds(interval))
                    .Where(_ => hasChanged || IsArrayEmpty(lastValues))
                    .Subscribe(_ =>
                    {
                        try
                        {
                            var currentValues = server.DataStore is { } dataStore
                                ? DataStoreExtensions.ReadCoilsOptimized(dataStore, startAddress, count)
                                : new bool[count];

                            if (!ArraysEqual(currentValues, lastValues))
                            {
                                Array.Copy(currentValues, lastValues, count);
                                hasChanged = false;
                                observer.OnNext(currentValues);
                            }
                        }
                        catch (Exception ex)
                        {
                            observer.OnError(ex);
                        }
                    });

                disposables.Add(timerSubscription);

                return disposables;
            });
        }

        /// <summary>Creates a buffered observable with change detection and batching.</summary>
        /// <param name="bufferSize">The buffer size for batching changes.</param>
        /// <param name="bufferTimeMilliseconds">The buffer time window in milliseconds.</param>
        /// <returns>An observable of batched data changes.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<ModbusServerDataSnapshot[]> ObserveDataChangesBuffered(
            int bufferSize,
            int bufferTimeMilliseconds) =>
            ObserveDataChangesBuffered(server, bufferSize, bufferTimeMilliseconds, TimeProvider.System);

        /// <summary>Creates a buffered observable with change detection and batching.</summary>
        /// <param name="bufferSize">The buffer size for batching changes.</param>
        /// <param name="bufferTimeMilliseconds">The buffer time window in milliseconds.</param>
        /// <param name="timeProvider">The time provider used for snapshot timestamps.</param>
        /// <returns>An observable of batched data changes.</returns>
        public IObservable<ModbusServerDataSnapshot[]> ObserveDataChangesBuffered(
            int bufferSize,
            int bufferTimeMilliseconds,
            TimeProvider? timeProvider)
        {
            server = ModbusGuard.NotNull(server, nameof(server));

            return ObserveDataChangesOptimized(server, OneHundred, timeProvider)
                .Buffer(bufferSize)
                .Select(CopyBufferedSnapshots)
                .Where(static buffer => buffer.Length > 0);
        }

        /// <summary>Executes the Create Snapshot operation.</summary>
        /// <param name="timeProvider">The time provider value.</param>
        /// <returns>The result.</returns>
        internal ModbusServerDataSnapshot CreateSnapshot(TimeProvider timeProvider)
        {
            try
            {
                var dataStore = server.DataStore;
                if (dataStore is null)
                {
                    return new();
                }

                // Read a reasonable range of data for snapshot
                const ushort maxRegisters = 100;
                const ushort maxCoils = 100;

                var holdingRegisters = DataStoreExtensions.ReadHoldingRegistersOptimized(
                    dataStore,
                    1,
                    Math.Min(maxRegisters, (ushort)Math.Max(1, dataStore.HoldingRegisters.Count - 1)));
                var inputRegisters = DataStoreExtensions.ReadInputRegistersOptimized(
                    dataStore,
                    1,
                    Math.Min(maxRegisters, (ushort)Math.Max(1, dataStore.InputRegisters.Count - 1)));
                var coils = DataStoreExtensions.ReadCoilsOptimized(
                    dataStore,
                    1,
                    Math.Min(maxCoils, (ushort)Math.Max(1, dataStore.CoilDiscretes.Count - 1)));
                var inputs = DataStoreExtensions.ReadInputsOptimized(
                    dataStore,
                    1,
                    Math.Min(maxCoils, (ushort)Math.Max(1, dataStore.InputDiscretes.Count - 1)));

                return new(
                    holdingRegisters,
                    inputRegisters,
                    coils,
                    inputs,
                    timeProvider.GetUtcNow());
            }
            catch
            {
                return new();
            }
        }
    }

    /// <summary>Extension members for <c>ushort</c>.</summary>
    /// <param name="startAddress">The start address of the range.</param>
    extension(ushort startAddress)
    {
        /// <summary>Determines whether two address ranges overlap.</summary>
        /// <param name="length">The length of the range that starts at the receiver.</param>
        /// <param name="observeStart">The start of the observed range.</param>
        /// <param name="observeCount">The length of the observed range.</param>
        /// <returns><see langword="true"/> when the ranges overlap.</returns>
        internal bool IsAddressInRange(int length, ushort observeStart, ushort observeCount) =>
            !((startAddress + length - 1) < observeStart || startAddress > (observeStart + observeCount - 1));
    }

    /// <summary>Executes the Arrays Equal operation.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="array1">The array1 value.</param>
    /// <param name="array2">The array2 value.</param>
    /// <returns>The result.</returns>
    internal static bool ArraysEqual<T>(T[] array1, T[] array2)
        where T : IEquatable<T>
    {
        if (array1.Length != array2.Length)
        {
            return false;
        }

        for (var i = 0; i < array1.Length; i++)
        {
            if (!array1[i].Equals(array2[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Executes the Is Array Empty operation.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="array">The array value.</param>
    /// <returns>The result.</returns>
    internal static bool IsArrayEmpty<T>(T[] array)
        where T : struct
    {
        for (var i = 0; i < array.Length; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(array[i], default))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Copies buffered snapshots into an array.</summary>
    /// <param name="snapshots">The buffered snapshots.</param>
    /// <returns>The copied snapshot array.</returns>
    private static ModbusServerDataSnapshot[] CopyBufferedSnapshots(IList<ModbusServerDataSnapshot> snapshots)
    {
        var result = new ModbusServerDataSnapshot[snapshots.Count];
        for (var i = 0; i < snapshots.Count; i++)
        {
            result[i] = snapshots[i];
        }

        return result;
    }

    /// <summary>Unsubscribes an event handler from a Modbus data store exactly once.</summary>
    /// <param name="unsubscribe">Removes the event handler from the data store.</param>
    private sealed class DataStoreWriteSubscription(
        Action unsubscribe) : IDisposable
    {
        /// <summary>Stores the unsubscription action until disposal.</summary>
        private Action? _unsubscribe = unsubscribe;

        /// <summary>Removes the handler from the data-store event.</summary>
        public void Dispose()
        {
            var unsubscribe = Interlocked.Exchange(ref _unsubscribe, null);
            if (unsubscribe is null)
            {
                return;
            }

            unsubscribe();
        }
    }
}
