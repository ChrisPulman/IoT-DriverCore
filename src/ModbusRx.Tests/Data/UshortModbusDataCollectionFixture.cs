// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the UshortModbusDataCollectionFixture behavior.</summary>
[TUnit.Core.InheritsTests]
    public class UshortModbusDataCollectionFixture : ModbusDataCollectionFixture<ushort>
{
    /// <summary>Removes from read only.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Remove_FromReadOnly()
    {
        var source = GetArray();
        var col = new ModbusDataCollection<ushort>(new ReadOnlyCollection<ushort>(source));
        var expectedCount = source.Length;
        await Assert.False(col.Remove(GetNonExistentElement()));
        await Assert.True(col.Remove(source[3]));
        await Assert.Equal(expectedCount, col.Count);
    }

    /// <summary>Gets the array.</summary>
    /// <returns>A ushort.</returns>
    protected override ushort[] GetArray() =>
        [Num.Value5, Num.Value6, Num.Value7, Num.Value8, Num.Value9, Num.Value10, Num.Value11, Num.Value12, Num.Value13, Num.Value14, Num.Value15,];

    /// <summary>Gets the non existent element.</summary>
    /// <returns>A ushort.</returns>
    protected override ushort GetNonExistentElement() => Num.Value42;
}
