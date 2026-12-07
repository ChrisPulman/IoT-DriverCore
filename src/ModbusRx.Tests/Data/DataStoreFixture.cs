// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Data;

namespace IoT.Driver.ModbusRx.UnitTests.Data;

/// <summary>Tests the DataStoreFixture behavior.</summary>
public class DataStoreFixture
{
    /// <summary>Stores the single false source value used by write tests.</summary>
    private static readonly bool[] FalseSourceValue = [false];

    /// <summary>Stores the single true source value used by write tests.</summary>
    private static readonly bool[] TrueSourceValue = [true];

    /// <summary>Reads the data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadData()
    {
        var slaveCol = new ModbusDataCollection<ushort>(0, 1, Num.Value2, Num.Value3, Num.Value4, Num.Value5, Num.Value6);
        var result = DataStore.ReadData<RegisterCollection, ushort>(new(), slaveCol, 1, Num.Value3, new());
        await Assert.Equal<IEnumerable<ushort>>([1, Num.Value2, Num.Value3], result);
    }

    /// <summary>Reads the data start address too large.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task ReadDataStartAddressTooLarge() =>
        await Assert.Throws<InvalidModbusRequestException>(
        static () => DataStore.ReadData<DiscreteCollection, bool>(new(), new(), Num.Value3, Num.Value2, new()));

    /// <summary>Reads the data count too large.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task ReadDataCountTooLarge() =>
        await Assert.Throws<InvalidModbusRequestException>(
        static () => DataStore.ReadData<DiscreteCollection, bool>(new(), new(true, false, true, true), 1, Num.Value5, new()));

    /// <summary>Reads the data start address zero.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public void ReadDataStartAddressZero() =>
        DataStore.ReadData<DiscreteCollection, bool>(new(), new(true, false, true, true, true, true), 0, Num.Value5, new());

    /// <summary>Writes the data single.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteDataSingle()
    {
        var destination = new ModbusDataCollection<bool>(true, true);
        var newValues = new DiscreteCollection(false);
        DataStore.WriteData(new(), newValues, destination, 0, new());
        await Assert.False(destination[1]);
    }

    /// <summary>Writes the data multiple.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteDataMultiple()
    {
        var destination = new ModbusDataCollection<bool>(false, false, false, false, false, false, true);
        var newValues = new DiscreteCollection(true, true, true, true);
        DataStore.WriteData(new(), newValues, destination, 0, new());
        await Assert.Equal<IEnumerable<bool>>([false, true, true, true, true, false, false, true], destination);
    }

    /// <summary>Writes the data too large.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteDataTooLarge()
    {
        var slaveCol = new ModbusDataCollection<bool>(true);
        var newValues = new DiscreteCollection(false, false);
        _ = await Assert.Throws<InvalidModbusRequestException>(() => DataStore.WriteData(new(), newValues, slaveCol, 1, new()));
    }

    /// <summary>Writes the data start address zero.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public void WriteDataStartAddressZero() => DataStore.WriteData(new(), FalseSourceValue, new(true, true), 0, new());

    /// <summary>Writes the data start address too large.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task WriteDataStartAddressTooLarge() =>
        await Assert.Throws<InvalidModbusRequestException>(
        static () => DataStore.WriteData(new(), TrueSourceValue, new(true), Num.Value2, new()));

    /// <summary>
    /// Modbus application protocol reference: http://modbus.org/docs/Modbus_Application_Protocol_V1_1b.pdf.
    /// In the PDU Coils are addressed starting at zero. Therefore coils numbered 1-16 are addressed as 0-15.
    /// So reading Modbus address 0 should get you array index 1 in the DataStore.
    /// This implies that the DataStore array index 0 can never be used.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task TestReadMapping()
    {
        var dataStore = DataStoreFactory.CreateDefaultDataStore();
        dataStore.HoldingRegisters.Insert(1, Num.Value45);
        dataStore.HoldingRegisters.Insert(Num.Value2, Num.Value42);
        await Assert.Equal(
            Num.Value45,
            DataStore.ReadData<RegisterCollection, ushort>(dataStore, dataStore.HoldingRegisters, 0, 1, new())[0]);
        await Assert.Equal(
            Num.Value42,
            DataStore.ReadData<RegisterCollection, ushort>(dataStore, dataStore.HoldingRegisters, 1, 1, new())[0]);
    }

    /// <summary>Datas the store read from event read holding registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DataStoreReadFromEvent_ReadHoldingRegisters()
    {
        DataStoreEventArgs? observedEvent = null;
        var dataStore = DataStoreFactory.CreateTestDataStore();
        var readFromEventFired = false;
        var writtenToEventFired = false;
        dataStore.DataStoreReadFrom += (obj, eventArgs) =>
        {
            observedEvent = eventArgs;
            readFromEventFired = true;
        };
        dataStore.DataStoreWrittenTo += (obj, eventArgs) => writtenToEventFired = true;
        _ = DataStore.ReadData<RegisterCollection, ushort>(dataStore, dataStore.HoldingRegisters, Num.Value3, Num.Value3, new());
        await Assert.True(readFromEventFired);
        await Assert.False(writtenToEventFired);
        var e = await Assert.NotNull(observedEvent);
        await Assert.Equal(Num.Value3, e.StartAddress);
        await Assert.Equal<IEnumerable<ushort>>([Num.Value4, Num.Value5, Num.Value6], await Assert.NotNull(e.Data?.B));
        await Assert.Equal(ModbusDataType.HoldingRegister, e.ModbusDataType);
    }

    /// <summary>Datas the store read from event read input registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DataStoreReadFromEvent_ReadInputRegisters()
    {
        DataStoreEventArgs? observedEvent = null;
        var dataStore = DataStoreFactory.CreateTestDataStore();
        var readFromEventFired = false;
        var writtenToEventFired = false;
        dataStore.DataStoreReadFrom += (obj, eventArgs) =>
        {
            observedEvent = eventArgs;
            readFromEventFired = true;
        };
        dataStore.DataStoreWrittenTo += (obj, eventArgs) => writtenToEventFired = true;
        _ = DataStore.ReadData<RegisterCollection, ushort>(dataStore, dataStore.InputRegisters, Num.Value4, 0, new());
        await Assert.True(readFromEventFired);
        await Assert.False(writtenToEventFired);
        var e = await Assert.NotNull(observedEvent);
        await Assert.Equal(Num.Value4, e.StartAddress);
        await Assert.Equal<IEnumerable<ushort>>([], await Assert.NotNull(e.Data?.B));
        await Assert.Equal(ModbusDataType.InputRegister, e.ModbusDataType);
    }

    /// <summary>Datas the store read from event read inputs.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DataStoreReadFromEvent_ReadInputs()
    {
        DataStoreEventArgs? observedEvent = null;
        var dataStore = DataStoreFactory.CreateTestDataStore();
        var readFromEventFired = false;
        var writtenToEventFired = false;
        dataStore.DataStoreReadFrom += (obj, eventArgs) =>
        {
            observedEvent = eventArgs;
            readFromEventFired = true;
        };
        dataStore.DataStoreWrittenTo += (obj, eventArgs) => writtenToEventFired = true;
        _ = DataStore.ReadData<DiscreteCollection, bool>(dataStore, dataStore.InputDiscretes, Num.Value4, 1, new());
        await Assert.True(readFromEventFired);
        await Assert.False(writtenToEventFired);
        var e = await Assert.NotNull(observedEvent);
        await Assert.Equal(Num.Value4, e.StartAddress);
        await Assert.Equal<IEnumerable<bool>>([false], await Assert.NotNull(e.Data?.A));
        await Assert.Equal(ModbusDataType.Input, e.ModbusDataType);
    }

    /// <summary>Datas the store written to event write coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DataStoreWrittenToEvent_WriteCoils()
    {
        DataStoreEventArgs? observedEvent = null;
        var dataStore = DataStoreFactory.CreateTestDataStore();
        var readFromEventFired = false;
        var writtenToEventFired = false;
        dataStore.DataStoreWrittenTo += (obj, eventArgs) =>
        {
            observedEvent = eventArgs;
            writtenToEventFired = true;
        };
        dataStore.DataStoreReadFrom += (obj, eventArgs) => readFromEventFired = true;
        DataStore.WriteData(
            dataStore,
            new DiscreteCollection(true, false, true),
            dataStore.CoilDiscretes,
            Num.Value4,
            new());
        await Assert.False(readFromEventFired);
        await Assert.True(writtenToEventFired);
        var e = await Assert.NotNull(observedEvent);
        await Assert.Equal(Num.Value3, e.Data?.A?.Count);
        await Assert.Equal(Num.Value4, e.StartAddress);
        await Assert.Equal<IEnumerable<bool>>([true, false, true], await Assert.NotNull(e.Data?.A));
        await Assert.Equal(ModbusDataType.Coil, e.ModbusDataType);
    }

    /// <summary>Datas the store written to event write holding registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DataStoreWrittenToEvent_WriteHoldingRegisters()
    {
        DataStoreEventArgs? observedEvent = null;
        var dataStore = DataStoreFactory.CreateTestDataStore();
        var readFromEventFired = false;
        var writtenToEventFired = false;
        dataStore.DataStoreWrittenTo += (obj, eventArgs) =>
        {
            observedEvent = eventArgs;
            writtenToEventFired = true;
        };
        dataStore.DataStoreReadFrom += (obj, eventArgs) => readFromEventFired = true;
        DataStore.WriteData(
            dataStore,
            new RegisterCollection(Num.Value5, Num.Value6, Num.Value7),
            dataStore.HoldingRegisters,
            0,
            new());
        await Assert.False(readFromEventFired);
        await Assert.True(writtenToEventFired);
        var e = await Assert.NotNull(observedEvent);
        await Assert.Equal(Num.Value3, e.Data?.B?.Count);
        await Assert.Equal(0, e.StartAddress);
        await Assert.Equal<IEnumerable<ushort>>([Num.Value5, Num.Value6, Num.Value7], await Assert.NotNull(e.Data?.B));
        await Assert.Equal(ModbusDataType.HoldingRegister, e.ModbusDataType);
    }

    /// <summary>Updates this instance.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Update()
    {
        var newItems = new List<int>([Num.Value4, Num.Value5, Num.Value6]);
        var destination = new List<int>([1, Num.Value2, Num.Value3, Num.Value7, Num.Value8, Num.Value9]);
        DataStore.Update(newItems, destination, Num.Value3);
        await Assert.Equal<IEnumerable<int>>([1, Num.Value2, Num.Value3, Num.Value4, Num.Value5, Num.Value6], destination);
    }

    /// <summary>Updates the items too large.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UpdateItemsTooLarge()
    {
        var newItems = new List<int>([1, Num.Value2, Num.Value3, Num.Value7, Num.Value8, Num.Value9]);
        var destination = new List<int>([Num.Value4, Num.Value5, Num.Value6]);
        _ = await Assert.Throws<InvalidModbusRequestException>(() => DataStore.Update(newItems, destination, Num.Value3));
    }

    /// <summary>Updates the index of the negative.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task UpdateNegativeIndex()
    {
        var newItems = new List<int>([1, Num.Value2, Num.Value3, Num.Value7, Num.Value8, Num.Value9]);
        var destination = new List<int>([Num.Value4, Num.Value5, Num.Value6]);
        _ = await Assert.Throws<InvalidModbusRequestException>(() => DataStore.Update(newItems, destination, -1));
    }
}
