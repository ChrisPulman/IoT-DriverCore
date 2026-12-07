// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Linq;
using System.Reflection;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ModbusMessageFixture behavior.</summary>
public class ModbusMessageFixture
{
    /// <summary>Protocols the data unit read coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ProtocolDataUnitReadCoilsRequest()
    {
        AbstractModbusMessage message = new ReadCoilsInputsRequest(Modbus.ReadCoils, 1, Num.Value100, Num.Value9);
        byte[] expectedResult =
        {
            Modbus.ReadCoils,
            0,
            100,
            0,
            9,
        };
        await Assert.Equal(expectedResult, message.ToProtocolDataUnit());
    }

    /// <summary>Messages the frame read coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task MessageFrameReadCoilsRequest()
    {
        AbstractModbusMessage message = new ReadCoilsInputsRequest(Modbus.ReadCoils, 1, Num.Value2, Num.Value3);
        byte[] expectedMessageFrame =
        {
            1,
            Modbus.ReadCoils,
            0,
            2,
            0,
            3,
        };
        await Assert.Equal(expectedMessageFrame, message.ToMessageFrame());
    }

    /// <summary>Modbuses the message to string overriden.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ModbusMessageToStringOverriden()
    {
        var messageTypes =
            from message in typeof(AbstractModbusMessage).GetTypeInfo().Assembly.GetTypes()
            let typeInfo = message.GetTypeInfo()
            where !typeInfo.IsAbstract && typeInfo.IsSubclassOf(typeof(AbstractModbusMessage))
            select message;
        foreach (var messageType in messageTypes)
        {
            _ = await Assert.NotNull(
                messageType.GetMethod(
                nameof(ToString),
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        }
    }

    /// <summary>Asserts the modbus message properties are equal.</summary>
    /// <param name="obj1">The obj1.</param>
    /// <param name="obj2">The obj2.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    internal static async Task AssertModbusMessagePropertiesAreEqual(IModbusMessage obj1, IModbusMessage obj2)
    {
        await Assert.Equal(obj1.FunctionCode, obj2.FunctionCode);
        await Assert.Equal(obj1.SlaveAddress, obj2.SlaveAddress);
        await Assert.Equal(obj1.ToMessageFrame(), obj2.ToMessageFrame());
        await Assert.Equal(obj1.ToProtocolDataUnit(), obj2.ToProtocolDataUnit());
    }
}
