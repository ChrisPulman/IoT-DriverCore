// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
#if NET8_0_OR_GREATER
using System.Runtime.Loader;
#endif
using TwinCAT.Ads;

#if REACTIVE_SHIM
namespace IoT.Driver.TwinCATRx.Core.Reactive;
#else
namespace IoT.Driver.TwinCATRx.Core;
#endif

/// <summary>Observable TwinCAT extensions.</summary>
public static class TwinCatRxExtensions
{
    /// <summary>Provides operations for the receiver.</summary>
    /// <param name="client">The receiver.</param>
    extension(AdsClient client)
    {
        /// <summary>Observes ADS state changed events.</summary>
        /// <returns>The ADS state changed observable sequence.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<AdsStateChangedEventArgs> AdsStateChangedObserver() =>
            Observable.FromEventPattern<EventHandler<AdsStateChangedEventArgs>, AdsStateChangedEventArgs>(
                handler => client.AdsStateChanged += handler,
                handler => client.AdsStateChanged -= handler).Select(static pattern => pattern.EventArgs);

        /// <summary>Polls ADS state from the client.</summary>
        /// <returns>The ADS state observable sequence.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<StateInfo> AdsStateObserver() =>
            Observable.Create<StateInfo>(observer =>
            {
                var timer = new Timer(
                    _ =>
                    {
                        try
                        {
                            observer.OnNext(
                                client.IsConnected ? client.ReadState() : new StateInfo { AdsState = AdsState.Invalid });
                        }
                        catch (Exception ex)
                        {
                            observer.OnError(ex);
                        }
                    },
                    null,
                    TimeSpan.Zero,
                    TimeSpan.FromSeconds(1));

                return ReactiveUI.Primitives.Disposables.Scope.Create(timer.Dispose);
            });
    }

    /// <summary>Provides operations for the receiver.</summary>
    /// <param name="settings">The receiver.</param>
    extension(ISettings? settings)
    {
        /// <summary>Adds a notification variable to the settings.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddNotification(string variableName) =>
            AddNotification(settings, variableName, DefaultNotificationCycleTimeMilliseconds, -1);

        /// <summary>Adds a notification variable to the settings.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="cycleTime">The polling cycle time.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddNotification(string variableName, int cycleTime) =>
            AddNotification(settings, variableName, cycleTime, -1);

        /// <summary>Adds a notification variable to the settings.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="cycleTime">The polling cycle time.</param>
        /// <param name="arraySize">The array size.</param>
        public void AddNotification(string variableName, int cycleTime, int arraySize)
        {
            if (settings is null)
            {
                return;
            }

            settings.Notifications.Add(new Notification(cycleTime, variableName, arraySize));
        }

        /// <summary>Adds an ADS notification with OnChange, a 100 ms cycle, and no delay.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddAdsNotification(string variableName) =>
            settings.AddAdsNotification(variableName, AdsTransMode.OnChange, DefaultNotificationCycleTimeMilliseconds, 0);

        /// <summary>Adds an ADS notification with a 100 ms cycle and no delay.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="adsTransMode">The ADS transmission mode.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddAdsNotification(string variableName, AdsTransMode adsTransMode) =>
            settings.AddAdsNotification(variableName, adsTransMode, DefaultNotificationCycleTimeMilliseconds, 0);

        /// <summary>Adds an OnChange ADS notification with no delay.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="cycleTime">The cycle time in milliseconds.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddAdsNotification(string variableName, int cycleTime) =>
            settings.AddAdsNotification(variableName, AdsTransMode.OnChange, cycleTime, 0);

        /// <summary>Adds an ADS notification with no delay.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="adsTransMode">The ADS transmission mode.</param>
        /// <param name="cycleTime">The cycle time in milliseconds.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddAdsNotification(string variableName, AdsTransMode adsTransMode, int cycleTime) =>
            settings.AddAdsNotification(variableName, adsTransMode, cycleTime, 0);

        /// <summary>Adds an OnChange ADS notification.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="cycleTime">The cycle time in milliseconds.</param>
        /// <param name="maxDelay">The maximum delivery delay in milliseconds.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddAdsNotification(string variableName, int cycleTime, int maxDelay) =>
            settings.AddAdsNotification(variableName, AdsTransMode.OnChange, cycleTime, maxDelay);

        /// <summary>Adds a variable whose values are delivered by ADS notifications.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="adsTransMode">The ADS transmission mode.</param>
        /// <param name="cycleTime">The notification cycle time in milliseconds.</param>
        /// <param name="maxDelay">The maximum delivery delay in milliseconds.</param>
        /// <exception cref="ArgumentException">The variable name is empty or whitespace.</exception>
        /// <exception cref="ArgumentNullException">The variable name is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The cycle time or maximum delay is negative.</exception>
        public void AddAdsNotification(
            string variableName,
            AdsTransMode adsTransMode,
            int cycleTime,
            int maxDelay)
        {
            if (settings is null)
            {
                return;
            }

#if NET
            ArgumentException.ThrowIfNullOrWhiteSpace(variableName);
            ArgumentOutOfRangeException.ThrowIfNegative(cycleTime);
            ArgumentOutOfRangeException.ThrowIfNegative(maxDelay);
#else
            if (string.IsNullOrWhiteSpace(variableName))
            {
                throw new ArgumentException("The PLC variable name must not be empty.", nameof(variableName));
            }

            if (cycleTime < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cycleTime));
            }

            if (maxDelay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDelay));
            }
#endif

            settings.Notifications.Add(new AdsNotification(variableName, adsTransMode, cycleTime, maxDelay));
        }

        /// <summary>Adds a write variable to the settings.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void AddWriteVariable(string variableName) =>
            AddWriteVariable(settings, variableName, -1);

        /// <summary>Adds a write variable to the settings.</summary>
        /// <param name="variableName">The PLC variable name.</param>
        /// <param name="arraySize">The array size.</param>
        public void AddWriteVariable(string variableName, int arraySize)
        {
            if (settings is null)
            {
                return;
            }

            settings.WriteVariables.Add(new WriteVariable(variableName, arraySize));
        }
    }

    /// <summary>Provides operations for the receiver.</summary>
    /// <param name="dllFullName">The receiver.</param>
    extension(string dllFullName)
    {
        /// <summary>Loads an assembly from a DLL file path.</summary>
        /// <returns>The loaded assembly.</returns>
        [RequiresDynamicCode("Loads an assembly at runtime via Assembly.Load which requires dynamic code.")]
        [RequiresUnreferencedCode("Uses reflection-based assembly loading which may be trimmed.")]
        public Assembly? AssemblyLoad() =>
            File.Exists(dllFullName)
                ? LoadAssembly(Path.GetFullPath(dllFullName))
                : null;

        /// <summary>Gets a type from an assembly file.</summary>
        /// <param name="engineType">The type name.</param>
        /// <returns>The resolved type.</returns>
        [RequiresDynamicCode("Accesses type by name using reflection which may require dynamic code.")]
        [RequiresUnreferencedCode("Uses reflection to access type by name which may be trimmed in AOT.")]
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public Type? GetType(string engineType) =>
            AssemblyLoad(dllFullName)?.GetType(engineType);
    }

    /// <summary>Stores the default notification cycle time in milliseconds.</summary>
    private const int DefaultNotificationCycleTimeMilliseconds = 100;

    /// <summary>Repeats the observable sequence until it completes successfully.</summary>
    /// <typeparam name="TSource">The observable value type.</typeparam>
    /// <param name="source">The observable sequence.</param>
    /// <returns>The retrying observable sequence.</returns>
    public static IObservable<TSource?> OnErrorRetry<TSource>(IObservable<TSource?> source)
    {
        var checkedSource = Require(source, nameof(source));
        return checkedSource.Retry(int.MaxValue);
    }

    /// <summary>Runs the error handler and repeats the observable sequence.</summary>
    /// <typeparam name="TSource">The observable value type.</typeparam>
    /// <typeparam name="TException">The handled exception type.</typeparam>
    /// <param name="source">The observable sequence.</param>
    /// <param name="onError">The error handler.</param>
    /// <returns>The retrying observable sequence.</returns>
    public static IObservable<TSource?> OnErrorRetry<TSource, TException>(
        IObservable<TSource?> source,
        Action<TException> onError)
        where TException : Exception
    {
        var checkedSource = Require(source, nameof(source));
        var checkedOnError = Require(onError, nameof(onError));
        return OnErrorRetry(checkedSource, checkedOnError, TimeSpan.Zero);
    }

    /// <summary>Runs the error handler and repeats the observable sequence after a delay.</summary>
    /// <typeparam name="TSource">The observable value type.</typeparam>
    /// <typeparam name="TException">The handled exception type.</typeparam>
    /// <param name="source">The observable sequence.</param>
    /// <param name="onError">The error handler.</param>
    /// <param name="delay">The retry delay.</param>
    /// <returns>The retrying observable sequence.</returns>
    public static IObservable<TSource?> OnErrorRetry<TSource, TException>(
        IObservable<TSource?> source,
        Action<TException> onError,
        TimeSpan delay)
        where TException : Exception
    {
        var checkedSource = Require(source, nameof(source));
        var checkedOnError = Require(onError, nameof(onError));
        return OnErrorRetry(checkedSource, checkedOnError, int.MaxValue, delay);
    }

    /// <summary>Runs the error handler and repeats the observable sequence for the retry count.</summary>
    /// <typeparam name="TSource">The observable value type.</typeparam>
    /// <typeparam name="TException">The handled exception type.</typeparam>
    /// <param name="source">The observable sequence.</param>
    /// <param name="onError">The error handler.</param>
    /// <param name="retryCount">The retry count.</param>
    /// <returns>The retrying observable sequence.</returns>
    public static IObservable<TSource?> OnErrorRetry<TSource, TException>(
        IObservable<TSource?> source,
        Action<TException> onError,
        int retryCount)
        where TException : Exception
    {
        var checkedSource = Require(source, nameof(source));
        var checkedOnError = Require(onError, nameof(onError));
        return OnErrorRetry(checkedSource, checkedOnError, retryCount, TimeSpan.Zero);
    }

    /// <summary>Runs the error handler and repeats the observable sequence after a delay for the retry count.</summary>
    /// <typeparam name="TSource">The observable value type.</typeparam>
    /// <typeparam name="TException">The handled exception type.</typeparam>
    /// <param name="source">The observable sequence.</param>
    /// <param name="onError">The error handler.</param>
    /// <param name="retryCount">The retry count.</param>
    /// <param name="delay">The retry delay.</param>
    /// <returns>The retrying observable sequence.</returns>
    public static IObservable<TSource?> OnErrorRetry<TSource, TException>(
        IObservable<TSource?> source,
        Action<TException> onError,
        int retryCount,
        TimeSpan delay)
        where TException : Exception
    {
        var checkedSource = Require(source, nameof(source));
        var checkedOnError = Require(onError, nameof(onError));
        return OnErrorRetry(checkedSource, checkedOnError, retryCount, delay, TaskPoolSequencer.Default);
    }

    /// <summary>Retries an observable sequence using the supplied delay sequencer.</summary>
    /// <typeparam name="TSource">The observable value type.</typeparam>
    /// <typeparam name="TException">The handled exception type.</typeparam>
    /// <param name="source">The observable sequence.</param>
    /// <param name="onError">The error handler.</param>
    /// <param name="retryCount">The retry count.</param>
    /// <param name="delay">The retry delay.</param>
    /// <param name="delaySequencer">The delay sequencer.</param>
    /// <returns>The retrying observable sequence.</returns>
    public static IObservable<TSource?> OnErrorRetry<TSource, TException>(
        IObservable<TSource?> source,
        Action<TException> onError,
        int retryCount,
        TimeSpan delay,
        ISequencer delaySequencer)
        where TException : Exception
    {
        var checkedSource = Require(source, nameof(source));
        var checkedOnError = Require(onError, nameof(onError));
        var checkedDelaySequencer = Require(delaySequencer, nameof(delaySequencer));

        return Observable.Defer(() =>
        {
            var dueTime = delay.Ticks < 0 ? TimeSpan.Zero : delay;
            var empty = Observable.Empty<TSource?>();
            var count = 0;
            IObservable<TSource?>? self = null;
            self = checkedSource.Catch((TException ex) =>
            {
                checkedOnError(ex);

                count++;
                if (count >= retryCount)
                {
                    return Observable.Throw<TSource?>(ex);
                }

                return dueTime == TimeSpan.Zero
                    ? self!
                    : empty.Delay(dueTime, checkedDelaySequencer).Concat(self!);
            });
            return self;
        });
    }

    /// <summary>Loads the assembly at the normalized file path.</summary>
    /// <param name="fullPath">The normalized assembly file path.</param>
    /// <returns>The loaded assembly.</returns>
    [RequiresDynamicCode("Loads an assembly into the current process which requires dynamic code.")]
    [RequiresUnreferencedCode("The loaded assembly may depend on members removed by trimming.")]
    [SuppressMessage(
        "Security",
        "SES1402",
        Justification = "AssemblyLoad accepts a caller-supplied DLL path and must honor that exact path on .NET Framework.")]
    [SuppressMessage(
        "Usage",
        "SST2486",
        Justification = "Assembly.LoadFrom is the .NET Framework equivalent of exact-path AssemblyLoadContext loading.")]
    private static Assembly LoadAssembly(string fullPath)
    {
#if NET8_0_OR_GREATER
        return AssemblyLoadContext.Default.LoadFromAssemblyPath(fullPath);
#else
        return Assembly.LoadFrom(fullPath);
#endif
    }

    /// <summary>Returns a value or throws when it is null.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="parameterName">The parameter name.</param>
    /// <returns>The non-null value.</returns>
    /// <exception cref="ArgumentNullException">The value is null.</exception>
    private static T Require<T>(T? value, string parameterName)
        where T : class =>
        value ?? throw new ArgumentNullException(parameterName);
}
