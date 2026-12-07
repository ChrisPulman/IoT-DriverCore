// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Device;

namespace IoT.Driver.ModbusRx.UnitTests.Device;

/// <summary>Tests the TcpConnectionEventArgsFixture behavior.</summary>
public class TcpConnectionEventArgsFixture
{
    /// <summary>TCPs the connection event arguments null end point.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task TcpConnectionEventArgs_NullEndPoint() => await Assert.Throws<ArgumentNullException>(static () => _ = new TcpConnectionEventArgs(null!));

    /// <summary>TCPs the connection event arguments empty end point.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task TcpConnectionEventArgs_EmptyEndPoint() => await Assert.Throws<ArgumentException>(static () => _ = new TcpConnectionEventArgs(string.Empty));

    /// <summary>TCPs the connection event arguments.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task TcpConnectionEventArgs()
    {
        var args = new TcpConnectionEventArgs("foo");
        await Assert.Equal("foo", args.EndPoint);
    }
}
