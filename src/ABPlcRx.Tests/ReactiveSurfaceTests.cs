// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Primitives.Async;
using TUnit.Assertions;
using TUnit.Core;
using PlcController = IoT.Driver.ABPlcRx.ABPlcRx;
using ReactiveIPlcTag = IoT.Driver.ABPlcRx.Reactive.IPlcTag;
using ReactivePlcController = IoT.Driver.ABPlcRx.Reactive.ABPlcRx;
using ReactivePlcTagResult = IoT.Driver.ABPlcRx.Reactive.PlcTagResult;
using ReactivePlcType = IoT.Driver.ABPlcRx.Reactive.PlcType;

namespace IoT.Driver.ABPlcRx.Tests;

/// <summary>Tests the high-level reactive PLC facade.</summary>
public sealed class ReactiveSurfaceTests
{
    /// <summary>Common logical counter tag name.</summary>
    private const string CounterTagName = "Counter";

    /// <summary>Default PLC scan group name.</summary>
    private const string DefaultGroupName = "Default";

    /// <summary>Loopback address used by facade tests.</summary>
    private const string LoopbackAddress = "127.0.0.1";

    /// <summary>Missing logical tag name used by validation tests.</summary>
    private const string MissingTagName = "Missing";

    /// <summary>Default test scan interval in milliseconds.</summary>
    private const int TestScanIntervalMilliseconds = 10;

    /// <summary>Timeout for synchronous observable completion in seconds.</summary>
    private const int CompletionTimeoutSeconds = 5;

    /// <summary>Sample interval used by sampled observable tests.</summary>
    private const int SampleIntervalMilliseconds = 100;

    /// <summary>Sample value used when writing to a missing variable.</summary>
    private const int MissingVariableWriteValue = 42;

    /// <summary>Verifies an empty ObserveMany request emits an empty dictionary.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ObserveManyWithNoVariablesEmitsEmptyDictionaryAsync()
    {
        using var plc = new PlcController(
            PlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));
        var completion = new TaskCompletionSource<IReadOnlyDictionary<string, object?>>(TaskCreationOptions.RunContinuationsAsynchronously);

        using var subscription = plc.ObserveMany().Subscribe(
            new CaptureObserver<IReadOnlyDictionary<string, object?>>(completion.SetResult));
        var result = await TestCompatibility.WaitAsync(completion.Task, TimeSpan.FromSeconds(CompletionTimeoutSeconds));

        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>Verifies argument validation happens before native tag creation.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task AddUpdateTagItemValidationRunsBeforeNativeTagCreationAsync()
    {
        using var plc = new PlcController(
            PlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        _ = Assert.Throws<ArgumentException>(
            () => plc.AddUpdateTagItem<int>(string.Empty, "N7:0", DefaultGroupName, default));
        _ = Assert.Throws<ArgumentException>(
            () => plc.AddUpdateTagItem<int>(CounterTagName, string.Empty, DefaultGroupName, default));
        _ = Assert.Throws<ArgumentException>(
            () => plc.AddUpdateTagItem<int>(CounterTagName, "N7:0", string.Empty, default));
        await Assert.That(
                () => plc.AddUpdateTagItem<bool>("Flag", "BoolTest", DefaultGroupName, default))
            .ThrowsNothing();
        await Task.CompletedTask;
    }

    /// <summary>Verifies async-observable members wrap existing observable pipelines.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task AsyncObservableSurfaceWrapsExistingObservablePipelinesAsync()
    {
        using var plc = new PlcController(
            PlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        await Assert.That(plc.ObserveAllAsyncObservable).IsAssignableTo<IObservableAsync<IPlcTag?>>();
        await Assert.That(plc.ObserveAsyncObservable<int>(CounterTagName, default, -1))
            .IsAssignableTo<IObservableAsync<int>>();
        await Assert.That(plc.ObserveManyAsyncObservable())
            .IsAssignableTo<IObservableAsync<IReadOnlyDictionary<string, object?>>>();
        await Assert.That(plc.ObserveGroupAsyncObservable(DefaultGroupName))
            .IsAssignableTo<IObservableAsync<IPlcTag>>();
        await Assert.That(
                plc.ObserveSampledAsyncObservable<int>(
                    CounterTagName,
                    TimeSpan.FromMilliseconds(SampleIntervalMilliseconds),
                    default,
                    -1,
                    scheduler: null))
            .IsAssignableTo<IObservableAsync<int>>();
        await Assert.That(plc.ObserveErrorsAsyncObservable()).IsAssignableTo<IObservableAsync<PlcTagResult>>();
        await Assert.That(plc.ObservePingAsyncObservable(TimeSpan.FromSeconds(1), false, scheduler: null))
            .IsAssignableTo<IObservableAsync<bool>>();
    }

    /// <summary>Verifies missing variables return default values without creating tags.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ValueReturnsDefaultForMissingVariableAsync()
    {
        using var plc = new PlcController(
            PlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        await Assert.That(plc.GetValue<int>(MissingTagName, default, -1)).IsEqualTo(0);
        await Assert.That(plc.GetValue<string>(MissingTagName, default, -1)).IsNull();
        await Assert.That(() => plc.Value(MissingTagName, MissingVariableWriteValue, -1)).ThrowsNothing();
    }

    /// <summary>Verifies missing variables do not produce read or write results.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ReadWriteReturnNullForMissingVariableAsync()
    {
        using var plc = new PlcController(
            PlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        await Assert.That(plc.Read(MissingTagName)).IsNull();
        await Assert.That(plc.Write(MissingTagName)).IsNull();
    }

    /// <summary>Verifies the System.Reactive-flavoured facade exposes the same empty-stream behavior.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ReactiveObserveManyWithNoVariablesEmitsEmptyDictionaryAsync()
    {
        using var plc = new ReactivePlcController(
            ReactivePlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));
        var completion = new TaskCompletionSource<IReadOnlyDictionary<string, object?>>(TaskCreationOptions.RunContinuationsAsynchronously);

        using var subscription = plc.ObserveMany().Subscribe(
            new CaptureObserver<IReadOnlyDictionary<string, object?>>(completion.SetResult));
        var result = await TestCompatibility.WaitAsync(completion.Task, TimeSpan.FromSeconds(CompletionTimeoutSeconds));

        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the System.Reactive-flavoured facade validates arguments before native tag creation.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ReactiveAddUpdateTagItemValidationRunsBeforeNativeTagCreationAsync()
    {
        using var plc = new ReactivePlcController(
            ReactivePlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        _ = Assert.Throws<ArgumentException>(
            () => plc.AddUpdateTagItem<int>(string.Empty, "N7:0", DefaultGroupName, default));
        _ = Assert.Throws<ArgumentException>(
            () => plc.AddUpdateTagItem<int>(CounterTagName, string.Empty, DefaultGroupName, default));
        _ = Assert.Throws<ArgumentException>(
            () => plc.AddUpdateTagItem<int>(CounterTagName, "N7:0", string.Empty, default));
        await Assert.That(
                () => plc.AddUpdateTagItem<bool>("Flag", "BoolTest", DefaultGroupName, default))
            .ThrowsNothing();
    }

    /// <summary>Verifies the System.Reactive-flavoured async surface wraps observable pipelines.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ReactiveAsyncObservableSurfaceWrapsExistingObservablePipelinesAsync()
    {
        using var plc = new ReactivePlcController(
            ReactivePlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        await Assert.That(plc.ObserveAllAsyncObservable).IsAssignableTo<IObservableAsync<ReactiveIPlcTag?>>();
        await Assert.That(plc.ObserveAsyncObservable<int>(CounterTagName, default, -1))
            .IsAssignableTo<IObservableAsync<int>>();
        await Assert.That(plc.ObserveManyAsyncObservable())
            .IsAssignableTo<IObservableAsync<IReadOnlyDictionary<string, object?>>>();
        await Assert.That(plc.ObserveGroupAsyncObservable(DefaultGroupName))
            .IsAssignableTo<IObservableAsync<ReactiveIPlcTag>>();
        await Assert.That(
                plc.ObserveSampledAsyncObservable<int>(
                    CounterTagName,
                    TimeSpan.FromMilliseconds(SampleIntervalMilliseconds),
                    default,
                    -1,
                    scheduler: null))
            .IsAssignableTo<IObservableAsync<int>>();
        await Assert.That(plc.ObserveErrorsAsyncObservable()).IsAssignableTo<IObservableAsync<ReactivePlcTagResult>>();
        await Assert.That(plc.ObservePingAsyncObservable(TimeSpan.FromSeconds(1), false, scheduler: null))
            .IsAssignableTo<IObservableAsync<bool>>();
    }

    /// <summary>Verifies missing variables return defaults through the System.Reactive-flavoured facade.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task ReactiveMissingVariablesReturnDefaultsAsync()
    {
        using var plc = new ReactivePlcController(
            ReactivePlcType.SLC,
            LoopbackAddress,
            TimeSpan.FromMilliseconds(TestScanIntervalMilliseconds));

        await Assert.That(plc.GetValue<int>(MissingTagName, default, -1)).IsEqualTo(0);
        await Assert.That(plc.GetValue<string>(MissingTagName, default, -1)).IsNull();
        await Assert.That(() => plc.Value(MissingTagName, MissingVariableWriteValue, -1)).ThrowsNothing();
        await Assert.That(plc.Read(MissingTagName)).IsNull();
        await Assert.That(plc.Write(MissingTagName)).IsNull();
    }

    /// <summary>Observer that forwards values to an action.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    /// <param name="onNext">The action invoked for each value.</param>
    private sealed class CaptureObserver<T>(Action<T> onNext) : IObserver<T>
    {
        /// <summary>Handles completion.</summary>
        public void OnCompleted()
        {
        }

        /// <summary>Handles errors.</summary>
        /// <param name="error">The observed error.</param>
        public void OnError(Exception error)
        {
        }

        /// <summary>Handles values.</summary>
        /// <param name="value">The observed value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(T value) => onNext(value);
    }
}
