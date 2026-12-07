// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
#if !NETFRAMEWORK
using System.Runtime.Versioning;
#endif
#if REACTIVE_SHIM
using IoT.Driver.TwinCATRx.Core.Reactive;
#else
using IoT.Driver.TwinCATRx.Core;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.TwinCATRx.Reactive;
#else
namespace IoT.Driver.TwinCATRx;
#endif

/// <summary>Provides the default operating-system and Beckhoff dependencies.</summary>
internal sealed class RxTcAdsPlatform : IRxTcAdsPlatform
{
    /// <inheritdoc/>
    public bool IsWindowsServiceMonitoringSupported =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IAdsClientRuntime CreateAdsClient() => new AdsClientRuntime();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public ICodeGenerator CreateCodeGenerator() => new CodeGenerator();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<long> Interval(TimeSpan period) => Observable.Interval(period);

    /// <inheritdoc/>
    public void LoadSymbols(ICodeGenerator codeGenerator, string adsAddress, int port) =>
        _ = codeGenerator.LoadSymbols(adsAddress, port);

    /// <inheritdoc/>
#if !NETFRAMEWORK
    [SupportedOSPlatform("windows")]
#endif
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<IObservableServiceController> GetServices() =>
        ObservableServiceController.GetServices().Select(
            static service => (IObservableServiceController)service);

    /// <summary>Creates the default stateless platform.</summary>
    /// <returns>The default platform.</returns>
    internal static RxTcAdsPlatform CreateDefault() => new();
}
