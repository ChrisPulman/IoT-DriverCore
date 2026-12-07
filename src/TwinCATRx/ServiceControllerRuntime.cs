// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ServiceProcess;
#if !NETFRAMEWORK
using System.Runtime.Versioning;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.TwinCATRx.Reactive;
#else
namespace IoT.Driver.TwinCATRx;
#endif

/// <summary>Adapts <see cref="ServiceController"/> to a replaceable service runtime.</summary>
#if !NETFRAMEWORK
[SupportedOSPlatform("windows")]
#endif
internal sealed class ServiceControllerRuntime : IServiceControllerRuntime
{
    /// <summary>Stores the wrapped service controller.</summary>
    private readonly ServiceController _service;

    /// <summary>Initializes a new instance of the <see cref="ServiceControllerRuntime"/> class.</summary>
    /// <param name="service">The wrapped service.</param>
    /// <exception cref="ArgumentNullException">Thrown when <c>service</c> is <see langword="null"/>.</exception>
    internal ServiceControllerRuntime(ServiceController service) =>
        _service = service ?? throw new ArgumentNullException(nameof(service));

    /// <inheritdoc/>
    public event EventHandler? Disposed
    {
        add => _service.Disposed += value;
        remove => _service.Disposed -= value;
    }

    /// <inheritdoc/>
    public bool CanStop => _service.CanStop;

    /// <inheritdoc/>
    public string DisplayName => _service.DisplayName;

    /// <inheritdoc/>
    public string ServiceName => _service.ServiceName;

    /// <inheritdoc/>
    public ServiceControllerStatus Status => _service.Status;

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _service.Dispose();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Refresh() => _service.Refresh();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Start() => _service.Start();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Stop() => _service.Stop();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void WaitForStatus(ServiceControllerStatus status) => _service.WaitForStatus(status);
}
