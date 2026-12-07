// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Message;

namespace IoT.Driver.ModbusRx.UnitTests.Message;

/// <summary>Tests the ReadCoilsInputsRequestFixture behavior.</summary>
public class ReadCoilsInputsRequestFixture
{
    /// <summary>Creates the read coils request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadCoilsRequest()
    {
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value5, 1, Num.Value10);
        await Assert.Equal(Modbus.ReadCoils, request.FunctionCode);
        await Assert.Equal(Num.Value5, request.SlaveAddress);
        await Assert.Equal(1, request.StartAddress);
        await Assert.Equal(Num.Value10, request.NumberOfPoints);
    }

    /// <summary>Creates the read inputs request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadInputsRequest()
    {
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, Num.Value5, 1, Num.Value10);
        await Assert.Equal(Modbus.ReadInputs, request.FunctionCode);
        await Assert.Equal(Num.Value5, request.SlaveAddress);
        await Assert.Equal(1, request.StartAddress);
        await Assert.Equal(Num.Value10, request.NumberOfPoints);
    }

    /// <summary>Creates the read coils inputs request too much data.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CreateReadCoilsInputsRequestTooMuchData() =>
        await Assert.Throws<ArgumentOutOfRangeException>(
        static () => _ = new ReadCoilsInputsRequest(
        Modbus.ReadCoils,
        1,
        Num.Value2,
        Modbus.MaximumDiscreteRequestResponseSize + 1));

    /// <summary>Creates the maximum size of the read coils inputs request.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CreateReadCoilsInputsRequestMaxSize()
    {
        var response = new ReadCoilsInputsRequest(Modbus.ReadCoils, 1, Num.Value2, Modbus.MaximumDiscreteRequestResponseSize);
        await Assert.Equal(Modbus.MaximumDiscreteRequestResponseSize, response.NumberOfPoints);
    }

    /// <summary>Converts to string_readcoilsrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadCoilsRequest()
    {
        var request = new ReadCoilsInputsRequest(Modbus.ReadCoils, Num.Value5, 1, Num.Value10);
        await Assert.Equal("Read 10 coils starting at address 1.", request.ToString());
    }

    /// <summary>Converts to string_readinputsrequest.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task ToString_ReadInputsRequest()
    {
        var request = new ReadCoilsInputsRequest(Modbus.ReadInputs, Num.Value5, 1, Num.Value10);
        await Assert.Equal("Read 10 inputs starting at address 1.", request.ToString());
    }
}
