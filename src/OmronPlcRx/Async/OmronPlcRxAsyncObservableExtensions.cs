// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Threading;
using IoT.Driver.Core;
#if REACTIVE_SHIM
using IoT.Driver.OmronPlcRx.Reactive.Tags;
using IoT.Driver.Serial.Reactive;
#else
using IoT.Driver.OmronPlcRx.Tags;
using IoT.Driver.Serial;
#endif
using ReactiveUI.Primitives.Async;

#if REACTIVE_SHIM
namespace IoT.Driver.OmronPlcRx.Reactive.Async;
#else
namespace IoT.Driver.OmronPlcRx.Async;
#endif

/// <summary>Bridges Omron PLC classic Rx streams into ReactiveUI.Primitives.Async observables.</summary>
public static class OmronPlcRxAsyncObservableExtensions
{
    /// <summary>Observes a typed PLC tag as an async observable.</summary>
    /// <typeparam name="T">The tag value type.</typeparam>
    /// <param name="plc">The PLC reactive facade.</param>
    /// <param name="tag">The registered typed tag.</param>
    /// <returns>An async observable that can use ReactiveUI.Primitives.Async operators.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="plc"/> is null.</exception>
    public static IObservableAsync<T?> ObserveAsAsyncObservable<T>(
        IOmronPlcRx plc,
        LogicalTagKey<T> tag)
    {
#if NET6_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(plc);
#else
        if (plc is null)
        {
            throw new ArgumentNullException(nameof(plc));
        }
#endif

        return ObservableAsyncBridgeExtensions.ToAsyncObservable(plc.Observe(tag));
    }

    /// <summary>Provides async observable bridges for a PLC facade.</summary>
    /// <param name="plc">The PLC reactive facade.</param>
    extension(IOmronPlcRx plc)
    {
        /// <summary>Observes every changed PLC tag as an async observable.</summary>
        /// <returns>An async observable of all changed tags.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the PLC facade is null.</exception>
        public IObservableAsync<IPlcTag?> ObserveAllAsAsyncObservable()
        {
#if NET6_0_OR_GREATER
            ArgumentNullException.ThrowIfNull(plc);
#else
            if (plc is null)
            {
                throw new ArgumentNullException(nameof(plc));
            }
#endif

            return ObservableAsyncBridgeExtensions.ToAsyncObservable(plc.ObserveAll);
        }

        /// <summary>Observes PLC operational errors as an async observable.</summary>
        /// <returns>An async observable of PLC errors.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the PLC facade is null.</exception>
        public IObservableAsync<OmronPLCException?> ErrorsAsAsyncObservable()
        {
#if NET6_0_OR_GREATER
            ArgumentNullException.ThrowIfNull(plc);
#else
            if (plc is null)
            {
                throw new ArgumentNullException(nameof(plc));
            }
#endif

            return ObservableAsyncBridgeExtensions.ToAsyncObservable(plc.Errors);
        }
    }

    /// <summary>Observes a typed PLC tag as an async enumerable.</summary>
    /// <typeparam name="T">The tag value type.</typeparam>
    /// <param name="plc">The PLC reactive facade.</param>
    /// <param name="tag">The registered typed tag.</param>
    /// <param name="cancellationToken">Cancellation token for the async enumeration.</param>
    /// <returns>An async enumerable of tag values.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static IAsyncEnumerable<T?> ObserveValuesAsync<T>(
        IOmronPlcRx plc,
        LogicalTagKey<T> tag,
        CancellationToken cancellationToken) =>
        ObserveAsAsyncObservable(plc, tag)
            .TakeUntil(cancellationToken)
            .ToAsyncEnumerable(static () => System.Threading.Channels.Channel.CreateUnbounded<T?>());
}
