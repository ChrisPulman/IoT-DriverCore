// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ModbusMessageImplFixture behavior.</summary>
public class ModbusMessageImplFixture
{
    /// <summary>Modbuses the message ctor initializes properties.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ModbusMessageCtorInitializesProperties()
    {
        var messageImpl = new ModbusMessageImpl(Num.Value5, Modbus.ReadCoils);
        await Assert.Equal(Num.Value5, messageImpl.SlaveAddress);
        await Assert.Equal(Modbus.ReadCoils, messageImpl.FunctionCode);
    }

    /// <summary>Initializes this instance.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task Initialize()
    {
        var messageImpl = new ModbusMessageImpl();
        messageImpl.Initialize([1, Num.Value2, Num.Value9, Num.Value9, Num.Value9, Num.Value9]);
        await Assert.Equal(1, messageImpl.SlaveAddress);
        await Assert.Equal(Num.Value2, messageImpl.FunctionCode);
    }

    /// <summary>Checcks the initialize frame null.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ChecckInitializeFrameNull()
    {
        var messageImpl = new ModbusMessageImpl();
        _ = await Assert.Throws<ArgumentNullException>(() => messageImpl.Initialize(null!));
    }

    /// <summary>Initializes the invalid frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task InitializeInvalidFrame()
    {
        var messageImpl = new ModbusMessageImpl();
        _ = await Assert.Throws<FormatException>(() => messageImpl.Initialize([1]));
    }

    /// <summary>Protocols the data unit.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ProtocolDataUnit()
    {
        var messageImpl = new ModbusMessageImpl(Num.Value11, Modbus.ReadCoils);
        byte[] expectedResult =
        {
            Modbus.ReadCoils,
        };
        await Assert.Equal(expectedResult, messageImpl.ToProtocolDataUnit());
    }

    /// <summary>Messages the frame.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task MessageFrame()
    {
        var messageImpl = new ModbusMessageImpl(Num.Value11, Modbus.ReadHoldingRegisters);
        byte[] expectedMessageFrame =
        {
            11,
            Modbus.ReadHoldingRegisters,
        };
        await Assert.Equal(expectedMessageFrame, messageImpl.ToMessageFrame());
    }
}
