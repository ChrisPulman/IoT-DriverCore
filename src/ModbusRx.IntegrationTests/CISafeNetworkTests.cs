// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.Device;
using IoT.Driver.Serial;

namespace IoT.Driver.ModbusRx.IntegrationTests;

/// <summary>Example integration tests demonstrating CI-safe network testing patterns.</summary>
public class CISafeNetworkTests : NetworkTestBase
{
    /// <summary>The local loopback address.</summary>
    private const string LoopbackAddress = "127.0.0.1";

    /// <summary>The test register count.</summary>
    private const ushort RegisterCount = 5;

    /// <summary>The short server startup delay in milliseconds.</summary>
    private const int ServerStartupDelayMilliseconds = 200;

    /// <summary>The simulation startup delay in milliseconds.</summary>
    private const int SimulationStartupDelayMilliseconds = 100;

    /// <summary>The first expected test register value.</summary>
    private const ushort FirstRegisterValue = 100;

    /// <summary>The final expected test register value.</summary>
    private const ushort FinalRegisterValue = 500;

    /// <summary>The second expected test register value.</summary>
    private const ushort SecondRegisterValue = 200;

    /// <summary>The third expected test register value.</summary>
    private const ushort ThirdRegisterValue = 300;

    /// <summary>The fourth expected test register value.</summary>
    private const ushort FourthRegisterValue = 400;

    /// <summary>The external connectivity timeout in seconds.</summary>
    private const int ExternalConnectivityTimeoutSeconds = 10;

    /// <summary>Verifies a real TCP Modbus exchange against a deterministic loopback device.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulatedNetworkTest_ShouldConnectToLoopbackDeviceAsync()
    {
        using var server = new ModbusServer();
        var testData = new ushort[]
        {
            FirstRegisterValue,
            SecondRegisterValue,
            ThirdRegisterValue,
            FourthRegisterValue,
            FinalRegisterValue,
        };
        server.LoadSimulationData(testData, null, null, null);
        var tcpPort = await GetAvailablePortAsync();
        _ = server.StartTcpServer(tcpPort, 1);
        server.Start();
        await Task.Delay(ServerStartupDelayMilliseconds, CancellationToken);

        var canConnect = await TryConnectAsync(LoopbackAddress, tcpPort);
        await TUnit.Assertions.Assert.That(canConnect).IsTrue().Because("The deterministic Modbus loopback device was not reachable.");

        var client = new TcpClientRx(LoopbackAddress, tcpPort);
        using var master = ModbusIpMaster.CreateIp(client);

        var registers = await master.ReadHoldingRegistersAsync(1, 0, RegisterCount);
        await TUnit.Assertions.Assert.That(testData.SequenceEqual(registers)).IsTrue();
    }

    /// <summary>Test that works in both CI and local environments using localhost.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task LocalhostTest_ShouldWorkInAllEnvironmentsAsync()
    {
        // This test uses localhost/loopback only - safe for CI
        var server = new ModbusServer();
        RegisterDisposable(server);

        var testData = new ushort[]
        {
            FirstRegisterValue,
            SecondRegisterValue,
            ThirdRegisterValue,
            FourthRegisterValue,
            FinalRegisterValue,
        };
        server.LoadSimulationData(testData, null, null, null);

        var tcpPort = await GetAvailablePortAsync();
        _ = server.StartTcpServer(tcpPort, 1);
        server.Start();

        // Use CI-appropriate timeout
        await Task.Delay(ServerStartupDelayMilliseconds, CancellationToken);

        var client = new TcpClientRx(LoopbackAddress, tcpPort);
        var master = ModbusIpMaster.CreateIp(client);
        RegisterDisposable(master);

        var result = await master.ReadHoldingRegistersAsync(1, 0, RegisterCount);

        await TUnit.Assertions.Assert.That(result.Length).IsEqualTo(RegisterCount);
        await TUnit.Assertions.Assert.That(result[0]).IsEqualTo(FirstRegisterValue);
        await TUnit.Assertions.Assert.That(result[4]).IsEqualTo(FinalRegisterValue);
    }

    /// <summary>Test that demonstrates conditional behavior based on environment.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task ConditionalNetworkTest_ShouldAdaptToEnvironmentAsync()
    {
        if (IsRunningInGitHubActions)
        {
            // In GitHub Actions, test with mock/simulation only
            var server = new ModbusServer();
            RegisterDisposable(server);

            server.SimulationMode = true;
            server.Start();

            await Task.Delay(SimulationStartupDelayMilliseconds, CancellationToken);
            var data = server.GetCurrentData();

            await TUnit.Assertions.Assert.That(data.HoldingRegisters).IsNotNull();
        }
        else
        {
            // In local environment, can test with more comprehensive scenarios
            var server = new ModbusServer();
            RegisterDisposable(server);

            // Start multiple endpoints
            var tcpPort = await GetAvailablePortAsync();
            var udpPort = await GetAvailablePortAsync();

            _ = server.StartTcpServer(tcpPort, 1);
            _ = server.StartUdpServer(udpPort, 1);
            server.Start();

            await Task.Delay(ServerStartupDelayMilliseconds, CancellationToken);

            // Test TCP connection
            var tcpClient = new TcpClientRx(LoopbackAddress, tcpPort);
            var tcpMaster = ModbusIpMaster.CreateIp(tcpClient);
            RegisterDisposable(tcpMaster);

            var tcpResult = await tcpMaster.ReadHoldingRegistersAsync(1, 0, RegisterCount);
            await TUnit.Assertions.Assert.That(tcpResult).IsNotNull();

            // Test UDP connection
            var udpClient = new UdpClientRx();
            var endPoint = new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, udpPort);
            udpClient.Connect(endPoint);
            var udpMaster = ModbusIpMaster.CreateIp(udpClient);
            RegisterDisposable(udpMaster);

            var udpResult = await udpMaster.ReadHoldingRegistersAsync(1, 0, RegisterCount);
            await TUnit.Assertions.Assert.That(udpResult).IsNotNull();
        }
    }

    /// <summary>Verifies bounded TCP connectivity through a deterministic loopback listener.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task LoopbackConnectivityTest_ShouldConnectWithinTimeoutAsync()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (System.Net.IPEndPoint)listener.LocalEndpoint;

        var canConnect = await TryConnectAsync(
            LoopbackAddress,
            endpoint.Port,
            TimeSpan.FromSeconds(ExternalConnectivityTimeoutSeconds));

        await TUnit.Assertions.Assert.That(canConnect).IsTrue().Because("The deterministic loopback listener was not reachable.");
    }
}
