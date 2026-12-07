// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace IoT.Driver.TwinCATRx.Reactive;
#else
namespace IoT.Driver.TwinCATRx;
#endif

/// <summary>Adapts notification actions to the observable observer contract.</summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="onNext">The value handler.</param>
/// <param name="onError">The error handler.</param>
/// <param name="onCompleted">The completion handler.</param>
internal sealed class ActionObserver<T>(Action<T> onNext, Action<Exception> onError, Action onCompleted) : IObserver<T>
{
    /// <summary>Stores the completion handler.</summary>
    private readonly Action _onCompleted = onCompleted;

    /// <summary>Stores the error handler.</summary>
    private readonly Action<Exception> _onError = onError;

    /// <summary>Stores the value handler.</summary>
    private readonly Action<T> _onNext = onNext;

    /// <summary>Notifies that the observable sequence completed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnCompleted() => _onCompleted();

    /// <summary>Notifies that the observable sequence failed.</summary>
    /// <param name="error">The observable error.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => _onError(error);

    /// <summary>Notifies that the observable sequence produced a value.</summary>
    /// <param name="value">The observable value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnNext(T value) => _onNext(value);
}
