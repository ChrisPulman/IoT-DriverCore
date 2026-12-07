// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the RegisterCollectionFixture behavior.</summary>
public class RegisterCollectionFixture
{
    /// <summary>Bytes the count.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ByteCount()
    {
        var col = new RegisterCollection(1, Num.Value2, Num.Value3);
        await Assert.Equal(Num.Value6, col.ByteCount);
    }

    /// <summary>Creates new registercollection.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task NewRegisterCollection()
    {
        var col = new RegisterCollection(Num.Value5, Num.Value3, Num.Value4, Num.Value6);
        _ = await Assert.NotNull(col);
        await Assert.Equal(Num.Value4, col.Count);
        await Assert.Equal(Num.Value5, col[0]);
    }

    /// <summary>Creates new registercollectionfrombytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task NewRegisterCollectionFromBytes()
    {
        var col = new RegisterCollection([0, 1, 0, Num.Value2, 0, Num.Value3]);
        _ = await Assert.NotNull(col);
        await Assert.Equal(Num.Value3, col.Count);
        await Assert.Equal(1, col[0]);
        await Assert.Equal(Num.Value2, col[1]);
        await Assert.Equal(Num.Value3, col[2]);
    }

    /// <summary>Registers the collection network bytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RegisterCollectionNetworkBytes()
    {
        var col = new RegisterCollection(Num.Value5, Num.Value3, Num.Value4, Num.Value6);
        var bytes = col.ToNetworkBytes();
        _ = await Assert.NotNull(bytes);
        await Assert.Equal(Num.Value8, bytes.Length);
        await Assert.Equal([0, Num.Value5, 0, Num.Value3, 0, Num.Value4, 0, Num.Value6], bytes);
    }

    /// <summary>Registers the collection empty.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RegisterCollectionEmpty()
    {
        var col = new RegisterCollection();
        _ = await Assert.NotNull(col);
        await Assert.Empty(col.ToNetworkBytes());
    }

    /// <summary>Modifies the register.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ModifyRegister()
    {
        var col = new RegisterCollection(1, Num.Value2, Num.Value3, Num.Value4) { [0] = Num.Value5, };
        await Assert.Equal(Num.Value5, col[0]);
    }

    /// <summary>Adds the register.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task AddRegister()
    {
        var col = new RegisterCollection();
        await Assert.Empty(col);
        col.Add(Num.Value45);
        _ = await Assert.Single(col);
    }

    /// <summary>Removes the register.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task RemoveRegister()
    {
        var col = new RegisterCollection(Num.Value3, Num.Value4, Num.Value5);
        await Assert.Equal(Num.Value3, col.Count);
        col.RemoveAt(Num.Value2);
        await Assert.Equal(Num.Value2, col.Count);
    }
}
