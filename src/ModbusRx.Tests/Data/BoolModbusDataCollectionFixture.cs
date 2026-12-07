// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the BoolModbusDataCollectionFixture behavior.</summary>
[TUnit.Core.InheritsTests]
    public class BoolModbusDataCollectionFixture : ModbusDataCollectionFixture<bool>
{
    /// <summary>Removes from read only.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Remove_FromReadOnly()
    {
        bool[] source =
        {
            false,
            false,
            false,
            true,
            false,
            false,
        };
        var col = new ModbusDataCollection<bool>(new ReadOnlyCollection<bool>(source));
        var expectedCount = source.Length;
        await Assert.True(col.Remove(source[3]));
        await Assert.Equal(expectedCount, col.Count);
    }

    /// <summary>Gets the array.</summary>
    /// <returns>A bool.</returns>
    protected override bool[] GetArray() => [false, false, true, false, false];

    /// <summary>Gets the non existent element.</summary>
    /// <returns>A bool.</returns>
    protected override bool GetNonExistentElement() => true;
}
