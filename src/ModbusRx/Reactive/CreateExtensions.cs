// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Data;
#else
using IoT.Driver.ModbusRx.Data;
#endif
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Device;
using IoT.Driver.ModbusRx.Reactive.Utility;
#else
using IoT.Driver.ModbusRx.Device;
using IoT.Driver.ModbusRx.Utility;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive;
#else
namespace IoT.Driver.ModbusRx;
#endif

/// <summary>Extension methods for Modbus reactive creation helpers.</summary>
public static class CreateExtensions
{
    /// <summary>Extension members for <c>IObservable&lt;(bool Connected, Exception? Error, IModbusSerialMaster? Master)&gt;</c>.</summary>
    /// <param name="source">The source to observe or convert.</param>
    extension(IObservable<(bool Connected, Exception? Error, IModbusSerialMaster? Master)> source)
    {
        /// <summary>Reads coils from the serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(bool[]? Data, Exception? Error)> ReadCoils(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadCoilsCore(source, slaveAddress, startAddress, numberOfPoints, interval);

        /// <summary>Reads coils from slave address 1.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(bool[]? Data, Exception? Error)> ReadCoils(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadCoils(source, startAddress, numberOfPoints, interval);

        /// <summary>Reads holding registers from the serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(ushort[]? Data, Exception? Error)> ReadHoldingRegisters(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadHoldingRegistersCore(source, slaveAddress, startAddress, numberOfPoints, interval);

        /// <summary>Reads holding registers from slave address 1.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(ushort[]? Data, Exception? Error)> ReadHoldingRegisters(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadHoldingRegisters(source, startAddress, numberOfPoints, interval);

        /// <summary>Reads discrete inputs from the serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(bool[]? Data, Exception? Error)> ReadInputs(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadInputsCore(source, slaveAddress, startAddress, numberOfPoints, interval);

        /// <summary>Reads discrete inputs from slave address 1.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(bool[]? Data, Exception? Error)> ReadInputs(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadInputs(source, startAddress, numberOfPoints, interval);

        /// <summary>Reads input registers from the serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(ushort[]? Data, Exception? Error)> ReadInputRegisters(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadInputRegistersCore(source, slaveAddress, startAddress, numberOfPoints, interval);

        /// <summary>Reads input registers from slave address 1.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(ushort[]? Data, Exception? Error)> ReadInputRegisters(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadInputRegisters(source, startAddress, numberOfPoints, interval);
    }

    /// <summary>Extension members for <c>IObservable&lt;(bool Connected, Exception? Error, ModbusIpMaster? Master)&gt;</c>.</summary>
    /// <param name="source">The source to observe or convert.</param>
    extension(IObservable<(bool Connected, Exception? Error, ModbusIpMaster? Master)> source)
    {
        /// <summary>Reads coils from the IP master stream.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(bool[]? Data, Exception? Error)> ReadCoils(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadCoilsCore(source, startAddress, numberOfPoints, interval);

        /// <summary>Reads holding registers from the IP master stream.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(ushort[]? Data, Exception? Error)> ReadHoldingRegisters(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadHoldingRegistersCore(source, startAddress, numberOfPoints, interval);

        /// <summary>Reads discrete inputs from the IP master stream.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(bool[]? Data, Exception? Error)> ReadInputs(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadInputsCore(source, startAddress, numberOfPoints, interval);

        /// <summary>Reads input registers from the IP master stream.</summary>
        /// <param name="startAddress">The start address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval.</param>
        /// <returns>An observable of data and error tuples.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<(ushort[]? Data, Exception? Error)> ReadInputRegisters(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            Create.ReadInputRegistersCore(source, startAddress, numberOfPoints, interval);
    }

    /// <summary>Extension members for <c>ModbusSlave</c>.</summary>
    /// <param name="slave">The Modbus slave to observe.</param>
    extension(ModbusSlave slave)
    {
        /// <summary>Observes reads from the data store.</summary>
        /// <returns>An observable of data-store events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<DataStoreEventArgs> ObserveDataStoreReadFrom() =>
            Create.ObserveDataStoreReadFromCore(slave);

        /// <summary>Observes received slave requests.</summary>
        /// <returns>An observable of request events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<ModbusSlaveRequestEventArgs> ObserveRequest() =>
            Create.ObserveRequestCore(slave);

        /// <summary>Observes completed writes.</summary>
        /// <returns>An observable of request events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<ModbusSlaveRequestEventArgs> ObserveWriteComplete() =>
            Create.ObserveWriteCompleteCore(slave);

        /// <summary>Observes writes to the data store.</summary>
        /// <returns>An observable of data-store events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<DataStoreEventArgs> ObserveDataStoreWrittenTo() =>
            Create.ObserveDataStoreWrittenToCore(slave);
    }

    /// <summary>Extension members for <c>ReadOnlySpan&lt;ushort&gt;</c>.</summary>
    /// <param name="inputs">The input to convert.</param>
    extension(ReadOnlySpan<ushort> inputs)
    {
        /// <summary>Converts register data to a double.</summary>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        /// <returns>A double value or null if insufficient data is available.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public double? ToDouble(int start, bool swapWords) =>
            Create.ToDoubleCore(inputs, start, swapWords);

        /// <summary>Converts register data to a float.</summary>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        /// <returns>A float value or null if insufficient data is available.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public float? ToFloat(int start, bool swapWords) =>
            Create.ToFloatCore(inputs, start, swapWords);
    }

    /// <summary>Extension members for <c>double</c>.</summary>
    /// <param name="input">The input to convert.</param>
    extension(double input)
    {
        /// <summary>Writes the double value to a register span.</summary>
        /// <param name="output">The output span.</param>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void FromDouble(Span<ushort> output, int start, bool swapWords) =>
            Create.FromDoubleCore(input, output, start, swapWords);

        /// <summary>Writes the double value to a register array.</summary>
        /// <param name="output">The output array.</param>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        public void FromDouble(ushort[] output, int start, bool swapWords)
        {
            output = ModbusGuard.NotNull(output, nameof(output));
            FromDouble(input, (Span<ushort>)output, start, swapWords);
        }
    }

    /// <summary>Extension members for <c>float</c>.</summary>
    /// <param name="input">The input to convert.</param>
    extension(float input)
    {
        /// <summary>Writes the float value to a register span.</summary>
        /// <param name="output">The output span.</param>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void FromFloat(Span<ushort> output, int start, bool swapWords) =>
            Create.FromFloatCore(input, output, start, swapWords);

        /// <summary>Writes the float value to a register array.</summary>
        /// <param name="output">The output array.</param>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        public void FromFloat(ushort[] output, int start, bool swapWords)
        {
            output = ModbusGuard.NotNull(output, nameof(output));
            FromFloat(input, (Span<ushort>)output, start, swapWords);
        }
    }

    /// <summary>Extension members for <c>ushort[]?</c>.</summary>
    /// <param name="inputs">The input to convert.</param>
    extension(ushort[]? inputs)
    {
        /// <summary>Converts register data to a double.</summary>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        /// <returns>A double value or null if insufficient data is available.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public double? ToDouble(int start, bool swapWords) =>
            ToDouble(inputs.AsSpan(), start, swapWords);

        /// <summary>Converts register data to a float.</summary>
        /// <param name="start">The start index.</param>
        /// <param name="swapWords">Whether to swap words.</param>
        /// <returns>A float value or null if insufficient data is available.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public float? ToFloat(int start, bool swapWords) =>
            ToFloat(inputs.AsSpan(), start, swapWords);
    }
}
