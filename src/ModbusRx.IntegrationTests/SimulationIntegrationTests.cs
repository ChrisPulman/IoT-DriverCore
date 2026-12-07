// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using IoT.Driver.ModbusRx.Data;
using IoT.Driver.ModbusRx.Device;

namespace IoT.Driver.ModbusRx.IntegrationTests;

/// <summary>Integration tests for simulation and data generation.</summary>
[System.Diagnostics.DebuggerDisplay("SimulationIntegrationTests: {_disposables}")]
public sealed class SimulationIntegrationTests : IDisposable
{
    /// <summary>The Modbus slave address used by simulation tests.</summary>
    private const byte SlaveAddress = 1;

    /// <summary>The first valid register index.</summary>
    private const int FirstRegisterIndex = 1;

    /// <summary>The second valid register index.</summary>
    private const int SecondRegisterIndex = 2;

    /// <summary>The third valid register index.</summary>
    private const int ThirdRegisterIndex = 3;

    /// <summary>The interval between simulation updates, in milliseconds.</summary>
    private const int SimulationUpdateIntervalMilliseconds = 50;

    /// <summary>The initial delay that allows a simulation to produce data, in milliseconds.</summary>
    private const int InitialSimulationDelayMilliseconds = 200;

    /// <summary>The delay used when comparing generated patterns, in milliseconds.</summary>
    private const int PatternComparisonDelayMilliseconds = 100;

    /// <summary>The delay that allows server simulation values to change, in milliseconds.</summary>
    private const int SimulationChangeDelayMilliseconds = 600;

    /// <summary>The number of registers read when comparing simulated values.</summary>
    private const int RegisterReadCount = 10;

    /// <summary>The expected value stored in the third counting-pattern register.</summary>
    private const ushort ThirdRegisterExpectedValue = 2;

    /// <summary>The loopback address used by the simulated server connection.</summary>
    private const string LoopbackAddress = "127.0.0.1";

    /// <summary>The resources registered for cleanup.</summary>
    private readonly List<IDisposable> _disposables = [];

    /// <summary>Disposes test resources.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Dispose(true);

    /// <summary>Tests that simulation generates realistic sine wave data.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulationDataProvider_SineWaveGeneration_ShouldBeRealistic()
    {
        // Arrange
        const int length = 360; // One full cycle in degrees
        const double amplitude = 10_000;

        // Act
        var sineData = SimulationDataProvider.GenerateSineWave(length, amplitude, 1.0, 0.0);

        // Assert
        await TUnit.Assertions.Assert.That(sineData.Length).IsEqualTo(length);

        // Check that we have a proper sine wave
        await TUnit.Assertions.Assert.That(sineData[0]).IsEqualTo((ushort)amplitude); // sin(0) = 0, shifted by amplitude
        await TUnit.Assertions.Assert.That(sineData[90] > amplitude).IsTrue(); // sin(90 degrees) = 1, should be > amplitude
        await TUnit.Assertions.Assert.That(sineData[180]).IsEqualTo((ushort)amplitude); // sin(180 degrees) = 0, shifted by amplitude
        await TUnit.Assertions.Assert.That(sineData[270] < amplitude).IsTrue(); // sin(270 degrees) = -1, should be < amplitude
    }

    /// <summary>Tests square wave generation with different duty cycles.</summary>
    /// <param name="dutyCycle">The duty cycle to test.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    [TUnit.Core.Arguments(0.25)]
    [TUnit.Core.Arguments(0.5)]
    [TUnit.Core.Arguments(0.75)]
    public async Task SimulationDataProvider_SquareWaveGeneration_ShouldRespectDutyCycle(double dutyCycle)
    {
        // Arrange
        const int length = 100;
        const ushort highValue = 1000;
        const ushort lowValue = 0;

        // Act
        var squareData = SimulationDataProvider.GenerateSquareWave(length, highValue, lowValue, dutyCycle);

        // Assert
        var expectedHighCount = (int)(length * dutyCycle);
        var actualHighCount = CountEqual(squareData, highValue);

        // Allow for rounding differences
        await TUnit.Assertions.Assert.That(Math.Abs(actualHighCount - expectedHighCount) <= 1).IsTrue();
    }

    /// <summary>Tests that simulation provider can run continuously.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulationDataProvider_ContinuousSimulation_ShouldUpdateDataAsync()
    {
        // Arrange
        using var provider = new SimulationDataProvider();
        var dataStore = DataStoreFactory.CreateDefaultDataStore();

        // Capture initial values from valid Modbus addresses (starting at index 1)
        var initialValues = new[]
        {
            dataStore.HoldingRegisters[FirstRegisterIndex],
            dataStore.HoldingRegisters[SecondRegisterIndex],
            dataStore.HoldingRegisters[ThirdRegisterIndex],
        };

        // Act
        provider.Start(
            dataStore,
            TimeSpan.FromMilliseconds(SimulationUpdateIntervalMilliseconds),
            SimulationType.Random);
        await Task.Delay(InitialSimulationDelayMilliseconds); // Let it run for several update cycles
        provider.Stop();

        var finalValues = new[]
        {
            dataStore.HoldingRegisters[FirstRegisterIndex],
            dataStore.HoldingRegisters[SecondRegisterIndex],
            dataStore.HoldingRegisters[ThirdRegisterIndex],
        };

        // Assert
        await TUnit.Assertions.Assert.That(HasAnyChange(initialValues, finalValues)).IsTrue();
    }

    /// <summary>Tests different simulation types produce different patterns.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulationDataProvider_DifferentTypes_ShouldProduceDifferentPatternsAsync()
    {
        // Arrange
        using var provider = new SimulationDataProvider();
        var dataStore1 = DataStoreFactory.CreateDefaultDataStore();
        var dataStore2 = DataStoreFactory.CreateDefaultDataStore();

        // Act - Run different simulation types
        provider.Start(
            dataStore1,
            TimeSpan.FromMilliseconds(SimulationUpdateIntervalMilliseconds),
            SimulationType.CountingUp);
        await Task.Delay(PatternComparisonDelayMilliseconds);
        provider.Stop();

        provider.Start(
            dataStore2,
            TimeSpan.FromMilliseconds(SimulationUpdateIntervalMilliseconds),
            SimulationType.SineWave);
        await Task.Delay(PatternComparisonDelayMilliseconds);
        provider.Stop();

        // Assert - Should produce different patterns
        var values1 = CopyFirst(dataStore1.HoldingRegisters, RegisterReadCount);
        var values2 = CopyFirst(dataStore2.HoldingRegisters, RegisterReadCount);

        await TUnit.Assertions.Assert.That(SequenceEqual(values1, values2)).IsFalse();
    }

    /// <summary>Tests that server with simulation can handle real client connections.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task ModbusServer_WithSimulation_ShouldServeRealtimeDataAsync()
    {
        // Arrange
        var server = new ModbusServer();
        _disposables.Add(server);

        var tcpPort = GetAvailablePort();
        _ = server.StartTcpServer(tcpPort, SlaveAddress);
        server.SimulationMode = true;
        server.Start();

        await Task.Delay(InitialSimulationDelayMilliseconds);

        var client = new IoT.Driver.Serial.TcpClientRx(LoopbackAddress, tcpPort);
        var master = ModbusIpMaster.CreateIp(client);
        _disposables.Add(master);

        // Act - Read data multiple times to see changes
        var reading1 = await master.ReadHoldingRegistersAsync(SlaveAddress, 0, RegisterReadCount);
        await Task.Delay(SimulationChangeDelayMilliseconds); // Wait for simulation to update
        var reading2 = await master.ReadHoldingRegistersAsync(SlaveAddress, 0, RegisterReadCount);

        // Assert - Data should have changed due to simulation
        await TUnit.Assertions.Assert.That(SequenceEqual(reading1, reading2)).IsFalse();
    }

    /// <summary>Tests boolean pattern generation for coils and inputs.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulationDataProvider_BooleanPatterns_ShouldBeCorrect()
    {
        // Arrange
        using var provider = new SimulationDataProvider();
        const int length = 8;

        // Act & Assert - AllTrue pattern
        var allTrue = provider.GenerateBooleanPattern(length, BooleanPattern.AllTrue);
        foreach (var value in allTrue)
        {
            await TUnit.Assertions.Assert.That(value).IsTrue();
        }

        // Act & Assert - AllFalse pattern
        var allFalse = provider.GenerateBooleanPattern(length, BooleanPattern.AllFalse);
        foreach (var value in allFalse)
        {
            await TUnit.Assertions.Assert.That(value).IsFalse();
        }

        // Act & Assert - Alternating pattern
        var alternating = provider.GenerateBooleanPattern(length, BooleanPattern.Alternating);
        for (var i = 0; i < length; i++)
        {
            await TUnit.Assertions.Assert.That(alternating[i]).IsEqualTo(i % SecondRegisterIndex == 0);
        }

        // Act & Assert - Random pattern (should have variation)
        var random = provider.GenerateBooleanPattern(PatternComparisonDelayMilliseconds, BooleanPattern.Random);
        await TUnit.Assertions.Assert.That(HasVariation(random)).IsTrue(); // Should have both true and false
    }

    /// <summary>Tests that sawtooth wave increases linearly.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulationDataProvider_SawtoothWave_ShouldIncreaseLinearly()
    {
        // Arrange
        const int length = 10;
        const ushort minValue = 0;
        const ushort maxValue = 900; // Use 900 to avoid overflow in calculations

        // Act
        var sawtoothData = SimulationDataProvider.GenerateSawtoothWave(length, maxValue, minValue);

        // Assert
        await TUnit.Assertions.Assert.That(sawtoothData.Length).IsEqualTo(length);
        await TUnit.Assertions.Assert.That(sawtoothData[0]).IsEqualTo(minValue);
        await TUnit.Assertions.Assert.That(sawtoothData[^1]).IsEqualTo(maxValue);

        // Check that values increase
        for (var i = 1; i < length; i++)
        {
            await TUnit.Assertions.Assert.That(sawtoothData[i] >= sawtoothData[i - 1]).IsTrue();
        }
    }

    /// <summary>Tests comprehensive simulation with mixed data types.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TUnit.Core.Test]
    public async Task SimulationDataProvider_MixedDataTypes_ShouldLoadCorrectly()
    {
        // Arrange
        using var provider = new SimulationDataProvider();
        var dataStore = DataStoreFactory.CreateDefaultDataStore();

        // Act - Load different patterns
        provider.LoadTestPattern(dataStore, TestPattern.CountingUp);

        // Check holding registers (counting up) - use 1-based indexing
        await TUnit.Assertions.Assert.That(dataStore.HoldingRegisters[FirstRegisterIndex]).IsEqualTo((ushort)0); // First real value
        await TUnit.Assertions.Assert.That(dataStore.HoldingRegisters[SecondRegisterIndex]).IsEqualTo((ushort)1); // Second real value
        await TUnit.Assertions.Assert.That(dataStore.HoldingRegisters[ThirdRegisterIndex]).IsEqualTo(ThirdRegisterExpectedValue); // Third real value

        // Check that input registers match
        await TUnit.Assertions.Assert.That(dataStore.InputRegisters[FirstRegisterIndex]).IsEqualTo(dataStore.HoldingRegisters[FirstRegisterIndex]);
        await TUnit.Assertions.Assert.That(dataStore.InputRegisters[SecondRegisterIndex]).IsEqualTo(dataStore.HoldingRegisters[SecondRegisterIndex]);

        // Check coils (should reflect register values) - use 1-based indexing
        await TUnit.Assertions.Assert.That(dataStore.CoilDiscretes[FirstRegisterIndex]).IsFalse(); // 0 % 2 == 0 -> false
        await TUnit.Assertions.Assert.That(dataStore.CoilDiscretes[SecondRegisterIndex]).IsTrue(); // 1 % 2 == 1 -> true
        await TUnit.Assertions.Assert.That(dataStore.CoilDiscretes[ThirdRegisterIndex]).IsFalse(); // 2 % 2 == 0 -> false

        // Check inputs (inverted coils) - use 1-based indexing
        await TUnit.Assertions.Assert.That(dataStore.InputDiscretes[FirstRegisterIndex]).IsTrue(); // !false
        await TUnit.Assertions.Assert.That(dataStore.InputDiscretes[SecondRegisterIndex]).IsFalse(); // !true
        await TUnit.Assertions.Assert.That(dataStore.InputDiscretes[ThirdRegisterIndex]).IsTrue(); // !false
    }

    /// <summary>Copies the first values from the specified collection.</summary>
    /// <param name="values">The values to copy.</param>
    /// <param name="count">The maximum number of values to copy.</param>
    /// <returns>The copied values.</returns>
    private static ushort[] CopyFirst(IEnumerable<ushort> values, int count)
    {
        var result = new List<ushort>(count);

        foreach (var value in values)
        {
            if (result.Count >= count)
            {
                break;
            }

            result.Add(value);
        }

        return [.. result];
    }

    /// <summary>Counts values that match the expected value.</summary>
    /// <param name="values">The values to inspect.</param>
    /// <param name="expected">The value to count.</param>
    /// <returns>The number of matching values.</returns>
    private static int CountEqual(ushort[] values, ushort expected)
    {
        var count = 0;

        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] == expected)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Gets an available TCP port on the loopback adapter.</summary>
    /// <returns>The available port number.</returns>
    private static int GetAvailablePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        return port;
    }

    /// <summary>Determines whether any values differ between two arrays.</summary>
    /// <param name="initialValues">The initial values.</param>
    /// <param name="finalValues">The final values.</param>
    /// <returns><c>true</c> when any value has changed; otherwise, <c>false</c>.</returns>
    private static bool HasAnyChange(ushort[] initialValues, ushort[] finalValues)
    {
        var length = Math.Min(initialValues.Length, finalValues.Length);

        for (var i = 0; i < length; i++)
        {
            if (initialValues[i] != finalValues[i])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether the boolean values contain more than one value.</summary>
    /// <param name="values">The values to inspect.</param>
    /// <returns>
    /// <c>true</c> when the sequence contains both <c>true</c> and <c>false</c>;
    /// otherwise, <c>false</c>.
    /// </returns>
    private static bool HasVariation(bool[] values)
    {
        if (values.Length == 0)
        {
            return false;
        }

        var first = values[0];

        for (var i = 1; i < values.Length; i++)
        {
            if (values[i] != first)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether two arrays contain the same values in order.</summary>
    /// <param name="left">The left values.</param>
    /// <param name="right">The right values.</param>
    /// <returns><c>true</c> when both arrays contain the same values; otherwise, <c>false</c>.</returns>
    private static bool SequenceEqual(ushort[] left, ushort[] right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
    /// <param name="disposing">
    /// <c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.
    /// </param>
    private void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        foreach (var disposable in _disposables)
        {
            try
            {
                disposable?.Dispose();
            }
            catch (ObjectDisposedException)
            {
                // Expected during cleanup.
            }
            catch (InvalidOperationException)
            {
                // Expected during cleanup.
            }
            catch (SocketException)
            {
                // Expected during cleanup.
            }
        }

        _disposables.Clear();
    }
}
