// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if SERIAL
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.Device;

namespace IoT.Driver.ModbusRx.IntegrationTests;

/// <summary>
/// Base class for ModbusSerialMaster test fixtures.
/// </summary>
/// <seealso cref="IoT.Driver.ModbusRx.IntegrationTests.ModbusRxMasterFixtureBase" />
public abstract class ModbusSerialMasterFixtureBase : ModbusRxMasterFixtureBase
{
    /// <summary>Gets the serial device addressed by the fixture.</summary>
    protected abstract string SerialDeviceName { get; }

    /// <summary>Gets the transport used by the fixture.</summary>
    protected override string TransportName => "Serial";

    /// <summary>
    /// Returns the query data.
    /// </summary>
    /// <returns>A task representing the test operation.</returns>
    [TUnit.Core.Test]
    public virtual async Task ReturnQueryData()
    {
        await Assert.That(((ModbusSerialMaster)Master!).ReturnQueryData(SlaveAddress, 18)).IsTrue();
        await Assert.That(((ModbusSerialMaster)Master).ReturnQueryData(SlaveAddress, 5)).IsTrue();
    }
}
#endif
