// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if SERIAL
using System.IO.Ports;
#endif
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Device;
using IoT.Driver.ModbusRx.Message;
using IoT.Driver.ModbusRx.UnitTests.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Device;

/// <summary>Tests the ModbusSlaveFixture behavior.</summary>
[System.Diagnostics.DebuggerDisplay("ModbusSlaveFixture: {_testDataStore}")]
    public class ModbusSlaveFixture
{
    /// <summary>The test data store used by slave operation tests.</summary>
    private readonly DataStore _testDataStore;

    /// <summary>Initializes a new instance of the <see cref="ModbusSlaveFixture"/> class.</summary>
    public ModbusSlaveFixture() => _testDataStore = DataStoreFactory.CreateTestDataStore();

    /// <summary>Reads the discretes coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadDiscretesCoils()
    {
        var expectedResponse = new ReadCoilsInputsResponse(
            Modbus.ReadCoils,
            1,
            Num.Value2,
            new DiscreteCollection(false, true, false, true, false, true, false, true, false));
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, 1, 1, Num.Value9);
        var response = ModbusSlave.ReadDiscretes(request, _testDataStore, _testDataStore.CoilDiscretes);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.ByteCount, response.ByteCount);
    }

    /// <summary>Reads the discretes inputs.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadDiscretesInputs()
    {
        var expectedResponse = new ReadCoilsInputsResponse(
            Modbus.ReadInputs,
            1,
            Num.Value2,
            new DiscreteCollection(true, false, true, false, true, false, true, false, true));
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, 1, 1, Num.Value9);
        var response = ModbusSlave.ReadDiscretes(request, _testDataStore, _testDataStore.InputDiscretes);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.ByteCount, response.ByteCount);
    }

    /// <summary>Reads the registers holding registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadRegistersHoldingRegisters()
    {
        var expectedResponse = new ReadHoldingInputRegistersResponse(
            Modbus.ReadHoldingRegisters,
            1,
            new RegisterCollection(1, Num.Value2, Num.Value3, Num.Value4, Num.Value5, Num.Value6));
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadHoldingRegisters, 1, 0, Num.Value6);
        var response = ModbusSlave.ReadRegisters(request, _testDataStore, _testDataStore.HoldingRegisters);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.ByteCount, response.ByteCount);
    }

    /// <summary>Reads the registers input registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ReadRegistersInputRegisters()
    {
        var expectedResponse = new ReadHoldingInputRegistersResponse(
            Modbus.ReadInputRegisters,
            1,
            new RegisterCollection(Num.Value10, Num.Value20, Num.Value30, Num.Value40, Num.Value50, Num.Value60));
        var request = new ReadHoldingInputRegistersRequest(Modbus.ReadInputRegisters, 1, 0, Num.Value6);
        var response = ModbusSlave.ReadRegisters(request, _testDataStore, _testDataStore.InputRegisters);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(expectedResponse.ByteCount, response.ByteCount);
    }

    /// <summary>Writes the single coil.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteSingleCoil()
    {
        const ushort addressToWrite = 35;
        var valueToWrite = !_testDataStore.CoilDiscretes[addressToWrite + 1];
        var expectedResponse = new WriteSingleCoilRequestResponse(1, addressToWrite, valueToWrite);
        var request = new WriteSingleCoilRequestResponse(1, addressToWrite, valueToWrite);
        var response = ModbusSlave.WriteSingleCoil(request, _testDataStore, _testDataStore.CoilDiscretes);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        await Assert.Equal(valueToWrite, _testDataStore.CoilDiscretes[addressToWrite + 1]);
    }

    /// <summary>Writes the multiple coils.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteMultipleCoils()
    {
        const ushort startAddress = 35;
        const ushort numberOfPoints = 10;
        var val = !_testDataStore.CoilDiscretes[startAddress + 1];
        var expectedResponse = new WriteMultipleCoilsResponse(1, startAddress, numberOfPoints);
        var request = new WriteMultipleCoilsRequest(
            1,
            startAddress,
            new DiscreteCollection(val, val, val, val, val, val, val, val, val, val));
        var response = ModbusSlave.WriteMultipleCoils(request, _testDataStore, _testDataStore.CoilDiscretes);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
        var actualValues = new bool[numberOfPoints];
        for (var i = 0; i < actualValues.Length; i++)
        {
            actualValues[i] = _testDataStore.CoilDiscretes[startAddress + 1 + i];
        }

        await Assert.Equal([val, val, val, val, val, val, val, val, val, val], actualValues);
    }

    /// <summary>Writes the single register.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteSingleRegister()
    {
        const ushort startAddress = 35;
        const ushort value = 45;
        await Assert.NotEqual(value, _testDataStore.HoldingRegisters[startAddress - 1]);
        var expectedResponse = new WriteSingleRegisterRequestResponse(1, startAddress, value);
        var request = new WriteSingleRegisterRequestResponse(1, startAddress, value);
        var response = ModbusSlave.WriteSingleRegister(request, _testDataStore, _testDataStore.HoldingRegisters);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
    }

    /// <summary>Writes the multiple registers.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteMultipleRegisters()
    {
        const ushort startAddress = 35;
        ushort[] valuesToWrite = [1, 2, 3, 4, 5];
        var existingValues = new ushort[valuesToWrite.Length];
        for (var i = 0; i < existingValues.Length; i++)
        {
            existingValues[i] = _testDataStore.HoldingRegisters[startAddress - 1 + i];
        }

        await Assert.NotEqual(valuesToWrite, existingValues);
        var expectedResponse = new WriteMultipleRegistersResponse(1, startAddress, (ushort)valuesToWrite.Length);
        var request = new WriteMultipleRegistersRequest(1, startAddress, new RegisterCollection(valuesToWrite));
        var response = ModbusSlave.WriteMultipleRegisters(request, _testDataStore, _testDataStore.HoldingRegisters);
        await ModbusMessageFixture.AssertModbusMessagePropertiesAreEqual(expectedResponse, response);
    }

#if SERIAL
    /// <summary>
    /// ApplyRequest_VerifyModbusRequestReceivedEventIsFired.
    /// </summary>
    [TUnit.Core.Test]
    public async Task ApplyRequest_VerifyModbusRequestReceivedEventIsFired()
    {
        var eventFired = false;
        IModbusMessage? receivedMessage = null;
        ModbusSlave slave = ModbusSerialSlave.CreateAscii(1, new SerialPort());
        var request = new WriteSingleRegisterRequestResponse(1, 1, 1);
        slave.ModbusSlaveRequestReceived += (obj, args) =>
        {
            eventFired = true;
            receivedMessage = args.Message;
        };

        slave.ApplyRequest(request);
        await Assert.True(eventFired);
        await Assert.Equal(request, receivedMessage);
    }
#endif
    /// <summary>Writes the multip coils make sure we do not write remainder.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task WriteMultipCoils_MakeSureWeDoNotWriteRemainder()
    {
        // 0, false initialized data store
        var dataStore = DataStoreFactory.CreateDefaultDataStore();
        var request = new WriteMultipleCoilsRequest(1, 0, new DiscreteCollection(CreateCoils(Num.Value8, true))) { NumberOfPoints = Num.Value2 };
        _ = ModbusSlave.WriteMultipleCoils(request, dataStore, dataStore.CoilDiscretes);
        var actualCoils = new bool[Num.Value8];
        for (var i = 0; i < actualCoils.Length; i++)
        {
            actualCoils[i] = dataStore.CoilDiscretes[1 + i];
        }

        await Assert.Equal([true, true, false, false, false, false, false, false], actualCoils);
    }

    /// <summary>Creates a coil buffer filled with one value.</summary>
    /// <param name="count">The number of coils to create.</param>
    /// <param name="value">The coil value.</param>
    /// <returns>The populated coil buffer.</returns>
    private static bool[] CreateCoils(int count, bool value)
    {
        var result = new bool[count];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = value;
        }

        return result;
    }
}
