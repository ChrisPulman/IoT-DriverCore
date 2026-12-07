// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.Device;
#else
namespace IoT.Driver.ModbusRx.Device;
#endif

/// <summary>Provides Tcp Connection Event Args functionality.</summary>
internal sealed class TcpConnectionEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the Tcp Connection Event Args class.</summary>
    /// <param name="endPoint">The end Point value.</param>
    /// <exception cref="ArgumentException">Thrown when <c>endPoint.Length == 0</c>.</exception>
    public TcpConnectionEventArgs(string endPoint)
    {
        endPoint = ArgumentGuard.NotNull(endPoint, nameof(endPoint));

        if (endPoint.Length == 0)
        {
            throw new ArgumentException(Resources.EmptyEndPoint, nameof(endPoint));
        }

        EndPoint = endPoint;
    }

    /// <summary>Gets or sets the End Point value.</summary>
    internal string EndPoint { get; set; }
}
