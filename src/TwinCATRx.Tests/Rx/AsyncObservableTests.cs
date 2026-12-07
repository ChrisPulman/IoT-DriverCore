// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using IoT.Driver.TwinCATRx;
using LeanTwinCatRxExtensions = IoT.Driver.TwinCATRx.TwinCatRxExtensions;

namespace IoT.Driver.TwinCATRx.Tests.Rx;

/// <summary>Tests async observable bridge behavior.</summary>
public class AsyncObservableTests
{
    /// <summary>The value expected from the selected observable variable.</summary>
    private const int ExpectedValue = 123;

    /// <summary>Verifies async observable observation over a classic stream.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ObserveAsync_Bridges_Classic_StreamAsync()
    {
        var data = new[]
        {
            (Variable: ".A", Data: (object?)ExpectedValue, Id: (string?)null),
            (Variable: ".B", Data: (object?)456, Id: (string?)null),
        };
        using var client = new RxFakeClient(Observable.FromEnumerable(data));

        var values = new List<int>();
        await using var subscription = await LeanTwinCatRxExtensions.ObserveAsyncObservable(
            client,
            ".A",
            static value =>
                (int)(value ?? throw new InvalidCastException("Expected an integer value."))).SubscribeAsync(
            new TestObserverAsync<int>(values.Add),
            CancellationToken.None);

        await TUnitAssert.That(values.Count).IsEqualTo(1);
        await TUnitAssert.That(values[0]).IsEqualTo(ExpectedValue);
    }

    /// <summary>Async observer used by bridge tests.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="onNext">The value handler.</param>
    private sealed class TestObserverAsync<T>(Action<T> onNext) : IObserverAsync<T>
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask DisposeAsync() => default;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask OnCompletedAsync(Result result) => default;

        /// <inheritdoc/>
        public ValueTask OnErrorResumeAsync(Exception error, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Async observer received an error.", error);

        /// <inheritdoc/>
        public ValueTask OnNextAsync(T value, CancellationToken cancellationToken)
        {
            onNext(value);
            return default;
        }
    }
}
