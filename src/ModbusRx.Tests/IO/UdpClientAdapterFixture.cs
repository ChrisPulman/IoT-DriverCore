// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.IO;
using IoT.Driver.Serial;

namespace IoT.Driver.ModbusRx.UnitTests.IO;

/// <summary>Tests the UdpClientAdapterFixture behavior.</summary>
public class UdpClientAdapterFixture
{
    /// <summary>Reads the argument validation.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task Read_ArgumentValidationAsync()
    {
        using var adapter = new UdpClientAdapter(new UdpClientRx());

        // buffer
        await Assert.ThrowsAsync<ArgumentNullException>(() => adapter.ReadAsync(null!, 1, 1));

        // offset
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => adapter.ReadAsync(new byte[2], -1, Num.Value2));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => adapter.ReadAsync(new byte[2], Num.Value3, Num.Value3));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => adapter.ReadAsync(new byte[2], 0, -1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => adapter.ReadAsync(new byte[2], 1, Num.Value2));
    }

    /// <summary>Writes the argument validation.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Write_ArgumentValidation()
    {
        using var adapter = new UdpClientAdapter(new UdpClientRx());

        // buffer
        _ = await Assert.Throws<ArgumentNullException>(() => adapter.Write(null!, 1, 1));

        // offset
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => adapter.Write(new byte[2], -1, Num.Value2));
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => adapter.Write(new byte[2], Num.Value3, Num.Value3));
    }
}
