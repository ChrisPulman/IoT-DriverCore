// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if SERIAL
using System.Linq;
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.Extensions.Enron;

namespace IoT.Driver.ModbusRx.IntegrationTests;

/// <summary>
/// EnronFixture.
/// </summary>
/// <seealso cref="IoT.Driver.ModbusRx.IntegrationTests.NModbusSerialRtuMasterDl06SlaveFixture" />
public class EnronFixture : NModbusSerialRtuMasterDl06SlaveFixture
{
    /// <summary>
    /// Reads the holding registers32.
    /// </summary>
    [TUnit.Core.Test]
    public virtual async Task ReadHoldingRegisters32()
    {
        var registers = Master?.ReadHoldingRegisters32(SlaveAddress, 104, 2);
        await Assert.That(registers is not null && registers.SequenceEqual(new uint[] { 0, 0 })).IsTrue();
    }

    /// <summary>
    /// Reads the input registers32.
    /// </summary>
    [TUnit.Core.Test]
    public virtual async Task ReadInputRegisters32()
    {
        var registers = Master?.ReadInputRegisters32(SlaveAddress, 104, 2);
        await Assert.That(registers is not null && registers.SequenceEqual(new uint[] { 0, 0 })).IsTrue();
    }

    /// <summary>
    /// Writes the single register32.
    /// </summary>
    [TUnit.Core.Test]
    public virtual async Task WriteSingleRegister32()
    {
        const ushort testAddress = 200;
        const uint testValue = 350;

        var originalValue = Master!.ReadHoldingRegisters32(SlaveAddress, testAddress, 1)[0];
        await EnronModbusExtensions.WriteSingleRegister32Async(Master!, SlaveAddress, testAddress, testValue);
        await Assert.That(Master?.ReadHoldingRegisters32(SlaveAddress, testAddress, 1)[0]).IsEqualTo(testValue);
        await EnronModbusExtensions.WriteSingleRegister32Async(Master!, SlaveAddress, testAddress, originalValue);
        await Assert.That(Master!.ReadHoldingRegisters(SlaveAddress, testAddress, 1)[0]).IsEqualTo(originalValue);
    }

    /// <summary>
    /// Writes the multiple registers32.
    /// </summary>
    [TUnit.Core.Test]
    public virtual async Task WriteMultipleRegisters32()
    {
        const ushort testAddress = 120;
        var testValues = new uint[] { 10, 20, 30, 40, 50 };

        var originalValues = Master?.ReadHoldingRegisters32(SlaveAddress, testAddress, (ushort)testValues.Length);
        Master?.WriteMultipleRegisters32(SlaveAddress, testAddress, testValues);
        var newValues = Master?.ReadHoldingRegisters32(SlaveAddress, testAddress, (ushort)testValues.Length);
        await Assert.That(newValues is not null && testValues.SequenceEqual(newValues)).IsTrue();
        Master?.WriteMultipleRegisters32(SlaveAddress, testAddress, originalValues!);
    }
}
#endif
