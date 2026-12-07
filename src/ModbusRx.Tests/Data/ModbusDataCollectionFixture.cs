// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the ModbusDataCollectionFixture behavior.</summary>
/// <typeparam name="TData">The type of the data.</typeparam>
public abstract class ModbusDataCollectionFixture<TData>
    where TData : struct
{
    /// <summary>Defaults the contstructor.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DefaultContstructor()
    {
        var col = new ModbusDataCollection<TData>();
        await Assert.NotEmpty(col);
        _ = await Assert.Single(col);
        col.Add(default!);
        await Assert.Equal(Num.Value2, col.Count);
    }

    /// <summary>Contstructors the with parameters.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ContstructorWithParams()
    {
        var source = GetArray();
        var col = new ModbusDataCollection<TData>(source);
        await Assert.Equal(source.Length + 1, col.Count);
        await Assert.NotEmpty(col);
        col.Add(default!);
        await Assert.Equal(source.Length + Num.Value2, col.Count);
    }

    /// <summary>Contstructors the with i list.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ContstructorWithIList()
    {
        var source = GetList();
        var expectedCount = source.Count;
        var col = new ModbusDataCollection<TData>(source);
        await Assert.Equal(expectedCount + 1, source.Count);
        await Assert.Equal(expectedCount + 1, col.Count);
        source.Insert(0, default!);
        await Assert.Equal(source, col);
    }

    /// <summary>Contstructors the with i list from read only list.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ContstructorWithIList_FromReadOnlyList()
    {
        var source = GetList();
        var readOnly = new ReadOnlyCollection<TData>(source);
        var expectedCount = source.Count;
        var col = new ModbusDataCollection<TData>(readOnly);
        await Assert.Equal(expectedCount, source.Count);
        await Assert.Equal(expectedCount + 1, col.Count);
        source.Insert(0, default!);
        await Assert.Equal(source, col);
    }

    /// <summary>Sets the zero element using item.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task SetZeroElementUsingItem()
    {
        var source = GetArray();
        var col = new ModbusDataCollection<TData>(source);
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => col[0] = source[3]);
    }

    /// <summary>Zeroes the element using item negative.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ZeroElementUsingItem_Negative()
    {
        var source = GetArray();
        var col = new ModbusDataCollection<TData>(source);
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => col[0] = source[3]);
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => col.Insert(0, source[3]));
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => col.RemoveAt(0));

        // Remove forst zero/false
        _ = await Assert.Throws<ArgumentOutOfRangeException>(() => col.Remove(default!));
    }

    /// <summary>Clears this instance.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Clear()
    {
        var col = new ModbusDataCollection<TData>(GetArray());
        col.Clear();
        _ = await Assert.Single(col);
    }

    /// <summary>Removes this instance.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Remove()
    {
        var source = GetList();
        var col = new ModbusDataCollection<TData>(source);
        var expectedCount = source.Count - 1;
        await Assert.True(col.Remove(source[3]));
        await Assert.Equal(expectedCount, col.Count);
        await Assert.Equal(expectedCount, source.Count);
        await Assert.Equal(source, col);
    }

    /// <summary>Gets the array.</summary>
    /// <returns>A value of T.</returns>
    protected abstract TData[] GetArray();

    /// <summary>Gets the non existent element.</summary>
    /// <returns>A value of T.</returns>
    protected abstract TData GetNonExistentElement();

    /// <summary>Gets the list.</summary>
    /// <returns>A value of T.</returns>
    protected List<TData> GetList() => [.. GetArray()];
}
