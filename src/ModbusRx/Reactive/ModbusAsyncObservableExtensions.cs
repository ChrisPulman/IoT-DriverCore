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
#else
using IoT.Driver.ModbusRx.Device;
#endif
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Async;

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive;
#else
namespace IoT.Driver.ModbusRx;
#endif

/// <summary>Async-observable adapters for Modbus reactive operations.</summary>
public static class ModbusAsyncObservableExtensions
{
    /// <summary>Gets the serial-slave writer.</summary>
    private static ModbusSerialSlaveExtensions SerialSlaveWriter { get; } = new();

    /// <summary>Gets the TCP-slave writer.</summary>
    private static ModbusTcpSlaveExtensions TcpSlaveWriter { get; } = new();

    /// <summary>Gets the UDP-slave writer.</summary>
    private static ModbusUdpSlaveExtensions UdpSlaveWriter { get; } = new();

    /// <summary>Extension members for <c>IObservable&lt;(bool Connected, Exception? Error, IModbusSerialMaster? Master)&gt;</c>.</summary>
    /// <param name="source">The source to observe or convert.</param>
    extension(IObservable<(bool Connected, Exception? Error, IModbusSerialMaster? Master)> source)
    {
        /// <summary>Reads coils from a serial master and exposes the polling result as an async observable.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of coil data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadCoilsObservable(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadCoils(source, slaveAddress, startAddress, numberOfPoints, interval));

        /// <summary>Reads serial holding registers as an async observable.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of holding-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadHoldingRegistersObservable(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadHoldingRegisters(source, slaveAddress, startAddress, numberOfPoints, interval));

        /// <summary>Reads serial input registers as an async observable.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadInputRegistersObservable(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadInputRegisters(source, slaveAddress, startAddress, numberOfPoints, interval));

        /// <summary>Reads serial discrete inputs as an async observable.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadInputsObservable(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadInputs(source, slaveAddress, startAddress, numberOfPoints, interval));

        /// <summary>Converts a serial master connection stream to an async observable.</summary>
        /// <returns>The async observable connection stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(
            bool Connected,
            Exception? Error,
            IModbusSerialMaster? Master)> ToModbusObservable() =>
            ToAsyncObservable(source);
    }

    /// <summary>Extension members for <c>IObservable&lt;(bool Connected, Exception? Error, ModbusIpMaster? Master)&gt;</c>.</summary>
    /// <param name="source">The source to observe or convert.</param>
    extension(IObservable<(bool Connected, Exception? Error, ModbusIpMaster? Master)> source)
    {
        /// <summary>Reads coils and exposes the polling result as an async observable.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of coil data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadCoilsObservable(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadCoils(source, startAddress, numberOfPoints, interval));

        /// <summary>Reads holding registers and exposes the polling result as an async observable.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of holding-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadHoldingRegistersObservable(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadHoldingRegisters(source, startAddress, numberOfPoints, interval));

        /// <summary>Reads input registers and exposes the polling result as an async observable.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadInputRegistersObservable(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadInputRegisters(source, startAddress, numberOfPoints, interval));

        /// <summary>Reads discrete inputs and exposes the polling result as an async observable.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadInputsObservable(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadInputs(source, startAddress, numberOfPoints, interval));

        /// <summary>Converts an IP master connection stream to an async observable.</summary>
        /// <returns>The async observable connection stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(
            bool Connected,
            Exception? Error,
            ModbusIpMaster? Master)> ToModbusObservable() =>
            new ObservableAsyncAdapter<(bool Connected, Exception? Error, ModbusIpMaster? Master)>(source);
    }

    /// <summary>Extension members for <c>IObservableAsync&lt;(bool Connected, Exception? Error, IModbusSerialMaster? Master)&gt;</c>.</summary>
    /// <param name="source">The source to observe or convert.</param>
    extension(IObservableAsync<(bool Connected, Exception? Error, IModbusSerialMaster? Master)> source)
    {
        /// <summary>Reads coils from an async serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of coil data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadCoils(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadCoils(
                    ToObservable(source),
                    slaveAddress,
                    startAddress,
                    numberOfPoints,
                    interval));

        /// <summary>Reads holding registers from an async serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of holding-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadHoldingRegisters(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadHoldingRegisters(
                    ToObservable(source),
                    slaveAddress,
                    startAddress,
                    numberOfPoints,
                    interval));

        /// <summary>Reads input registers from an async serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadInputRegisters(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadInputRegisters(
                    ToObservable(source),
                    slaveAddress,
                    startAddress,
                    numberOfPoints,
                    interval));

        /// <summary>Reads discrete inputs from an async serial master stream.</summary>
        /// <param name="slaveAddress">The Modbus slave address.</param>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadInputs(
            byte slaveAddress,
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadInputs(
                    ToObservable(source),
                    slaveAddress,
                    startAddress,
                    numberOfPoints,
                    interval));
    }

    /// <summary>Extension members for <c>IObservableAsync&lt;(bool Connected, Exception? Error, ModbusIpMaster? Master)&gt;</c>.</summary>
    /// <param name="source">The source to observe or convert.</param>
    extension(IObservableAsync<(bool Connected, Exception? Error, ModbusIpMaster? Master)> source)
    {
        /// <summary>Reads coils from an async IP master stream.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of coil data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadCoils(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadCoils(ToObservable(source), startAddress, numberOfPoints, interval));

        /// <summary>Reads holding registers from an async IP master stream.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of holding-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadHoldingRegisters(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadHoldingRegisters(
                    ToObservable(source),
                    startAddress,
                    numberOfPoints,
                    interval));

        /// <summary>Reads input registers from an async IP master stream.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input-register data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(ushort[]? Data, Exception? Error)> ReadInputRegisters(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(
                CreateExtensions.ReadInputRegisters(
                    ToObservable(source),
                    startAddress,
                    numberOfPoints,
                    interval));

        /// <summary>Reads discrete inputs from an async IP master stream.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="numberOfPoints">The number of points.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input data and errors.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(bool[]? Data, Exception? Error)> ReadInputs(
            ushort startAddress,
            ushort numberOfPoints,
            double interval) =>
            ToAsyncObservable(CreateExtensions.ReadInputs(ToObservable(source), startAddress, numberOfPoints, interval));
    }

    /// <summary>Extension members for <c>IObservableAsync&lt;ModbusSerialSlave&gt;</c>.</summary>
    /// <param name="slave">The Modbus slave to observe.</param>
    extension(IObservableAsync<ModbusSerialSlave> slave)
    {
        /// <summary>Writes coils to serial slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusSerialSlave> WriteCoilDiscretes(
            ushort startAddress,
            IObservableAsync<bool[]> valuesToWrite) =>
            ToAsyncObservable(
                SerialSlaveWriter.WriteCoilDiscretes(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes holding registers to serial slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusSerialSlave> WriteHoldingRegisters(
            ushort startAddress,
            IObservableAsync<ushort[]> valuesToWrite) =>
            ToAsyncObservable(
                SerialSlaveWriter.WriteHoldingRegisters(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes discrete inputs to serial slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusSerialSlave> WriteInputDiscretes(
            ushort startAddress,
            IObservableAsync<bool[]> valuesToWrite) =>
            ToAsyncObservable(
                SerialSlaveWriter.WriteInputDiscretes(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes input registers to serial slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusSerialSlave> WriteInputRegisters(
            ushort startAddress,
            IObservableAsync<ushort[]> valuesToWrite) =>
            ToAsyncObservable(
                SerialSlaveWriter.WriteInputRegisters(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));
    }

    /// <summary>Extension members for <c>IObservableAsync&lt;ModbusTcpSlave&gt;</c>.</summary>
    /// <param name="slave">The Modbus slave to observe.</param>
    extension(IObservableAsync<ModbusTcpSlave> slave)
    {
        /// <summary>Writes coils to TCP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusTcpSlave> WriteCoilDiscretes(
            ushort startAddress,
            IObservableAsync<bool[]> valuesToWrite) =>
            ToAsyncObservable(
                TcpSlaveWriter.WriteCoilDiscretes(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes holding registers to TCP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusTcpSlave> WriteHoldingRegisters(
            ushort startAddress,
            IObservableAsync<ushort[]> valuesToWrite) =>
            ToAsyncObservable(
                TcpSlaveWriter.WriteHoldingRegisters(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes discrete inputs to TCP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusTcpSlave> WriteInputDiscretes(
            ushort startAddress,
            IObservableAsync<bool[]> valuesToWrite) =>
            ToAsyncObservable(
                TcpSlaveWriter.WriteInputDiscretes(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes input registers to TCP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusTcpSlave> WriteInputRegisters(
            ushort startAddress,
            IObservableAsync<ushort[]> valuesToWrite) =>
            ToAsyncObservable(
                TcpSlaveWriter.WriteInputRegisters(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));
    }

    /// <summary>Extension members for <c>IObservableAsync&lt;ModbusUdpSlave&gt;</c>.</summary>
    /// <param name="slave">The Modbus slave to observe.</param>
    extension(IObservableAsync<ModbusUdpSlave> slave)
    {
        /// <summary>Writes coils to UDP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusUdpSlave> WriteCoilDiscretes(
            ushort startAddress,
            IObservableAsync<bool[]> valuesToWrite) =>
            ToAsyncObservable(
                UdpSlaveWriter.WriteCoilDiscretes(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes holding registers to UDP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusUdpSlave> WriteHoldingRegisters(
            ushort startAddress,
            IObservableAsync<ushort[]> valuesToWrite) =>
            ToAsyncObservable(
                UdpSlaveWriter.WriteHoldingRegisters(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes discrete inputs to UDP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusUdpSlave> WriteInputDiscretes(
            ushort startAddress,
            IObservableAsync<bool[]> valuesToWrite) =>
            ToAsyncObservable(
                UdpSlaveWriter.WriteInputDiscretes(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));

        /// <summary>Writes input registers to UDP slave streams from async observable values.</summary>
        /// <param name="startAddress">The starting address.</param>
        /// <param name="valuesToWrite">The values to write.</param>
        /// <returns>The async slave stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusUdpSlave> WriteInputRegisters(
            ushort startAddress,
            IObservableAsync<ushort[]> valuesToWrite) =>
            ToAsyncObservable(
                UdpSlaveWriter.WriteInputRegisters(
                    ToObservable(slave),
                    startAddress,
                    ToObservable(valuesToWrite)));
    }

    /// <summary>Extension members for <c>ModbusServer</c>.</summary>
    /// <param name="server">The Modbus server to observe.</param>
    extension(ModbusServer server)
    {
        /// <summary>Observes coil changes as an async observable.</summary>
        /// <param name="startAddress">The starting address to monitor.</param>
        /// <param name="count">The number of coils to monitor.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of coils.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<bool[]> ObserveCoilsObservable(
            ushort startAddress,
            ushort count,
            double interval) =>
            ToAsyncObservable(ModbusServerExtensions.ObserveCoils(server, startAddress, count, interval));

        /// <summary>Observes server data changes as an async observable.</summary>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of data snapshots.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<(
            ushort[] HoldingRegisters,
            ushort[] InputRegisters,
            bool[] Coils,
            bool[] Inputs)> ObserveDataChangesObservable(
                double interval) =>
            ToAsyncObservable(ModbusServerExtensions.ObserveDataChanges(server, interval));

        /// <summary>Observes discrete input changes as an async observable.</summary>
        /// <param name="startAddress">The starting address to monitor.</param>
        /// <param name="count">The number of inputs to monitor.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of discrete inputs.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<bool[]> ObserveDiscreteInputsObservable(
            ushort startAddress,
            ushort count,
            double interval) =>
            ToAsyncObservable(ModbusServerExtensions.ObserveDiscreteInputs(server, startAddress, count, interval));

        /// <summary>Observes holding-register changes as an async observable.</summary>
        /// <param name="startAddress">The starting address to monitor.</param>
        /// <param name="count">The number of registers to monitor.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of holding registers.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ushort[]> ObserveHoldingRegistersObservable(
            ushort startAddress,
            ushort count,
            double interval) =>
            ToAsyncObservable(ModbusServerExtensions.ObserveHoldingRegisters(server, startAddress, count, interval));

        /// <summary>Observes input-register changes as an async observable.</summary>
        /// <param name="startAddress">The starting address to monitor.</param>
        /// <param name="count">The number of registers to monitor.</param>
        /// <param name="interval">The polling interval in milliseconds.</param>
        /// <returns>An async observable of input registers.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ushort[]> ObserveInputRegistersObservable(
            ushort startAddress,
            ushort count,
            double interval) =>
            ToAsyncObservable(ModbusServerExtensions.ObserveInputRegisters(server, startAddress, count, interval));
    }

    /// <summary>Extension members for <c>ModbusSlave</c>.</summary>
    /// <param name="slave">The Modbus slave to observe.</param>
    extension(ModbusSlave slave)
    {
        /// <summary>Observes data-store reads as an async observable.</summary>
        /// <returns>An async observable of data-store events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<DataStoreEventArgs> ObserveDataStoreReadFromObservable() =>
            ToAsyncObservable(CreateExtensions.ObserveDataStoreReadFrom(slave));

        /// <summary>Observes data-store writes as an async observable.</summary>
        /// <returns>An async observable of data-store events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<DataStoreEventArgs> ObserveDataStoreWrittenToObservable() =>
            ToAsyncObservable(CreateExtensions.ObserveDataStoreWrittenTo(slave));

        /// <summary>Observes slave requests as an async observable.</summary>
        /// <returns>An async observable of request events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusSlaveRequestEventArgs> ObserveRequestObservable() =>
            ToAsyncObservable(CreateExtensions.ObserveRequest(slave));

        /// <summary>Observes write completion as an async observable.</summary>
        /// <returns>An async observable of request events.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservableAsync<ModbusSlaveRequestEventArgs> ObserveWriteCompleteObservable() =>
            ToAsyncObservable(CreateExtensions.ObserveWriteComplete(slave));
    }

    /// <summary>Converts a synchronous observable to an async observable.</summary>
    /// <typeparam name="T">The extension receiver item type.</typeparam>
    /// <param name="source">The extension receiver.</param>
    /// <returns>The async observable adapter.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static IObservableAsync<T> ToAsyncObservable<T>(IObservable<T> source) =>
        new ObservableAsyncAdapter<T>(source);

    /// <summary>Converts an async observable to a synchronous observable.</summary>
    /// <typeparam name="T">The extension receiver item type.</typeparam>
    /// <param name="source">The extension receiver.</param>
    /// <returns>The synchronous observable adapter.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static IObservable<T> ToObservable<T>(IObservableAsync<T> source) =>
        new ObservableAdapter<T>(source);

    /// <summary>Provides Observable Adapter functionality.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="source">The source value.</param>
    private sealed class ObservableAdapter<T>(IObservableAsync<T> source) : IObservable<T>
    {
        /// <summary>Executes the Subscribe operation.</summary>
        /// <param name="observer">The observer value.</param>
        /// <returns>The result.</returns>
        public IDisposable Subscribe(IObserver<T> observer)
        {
            var subscription = new AsyncToSyncSubscription<T>(source, observer);
            subscription.Connect();
            return subscription;
        }
    }

    /// <summary>Provides Async To Sync Subscription functionality.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="source">The source value.</param>
    /// <param name="observer">The observer value.</param>
    private sealed class AsyncToSyncSubscription<T>(
        IObservableAsync<T> source,
        IObserver<T> observer) : IDisposable, IObserverAsync<T>
    {
        /// <summary>Stores the cancellation Token Source value.</summary>
        private readonly CancellationTokenSource _cancellationTokenSource = new();

        /// <summary>Stores the subscription value.</summary>
        private IAsyncDisposable? _subscription;

        /// <summary>Stores the disposed value.</summary>
        private int _disposed;

        /// <summary>Executes the Connect operation.</summary>
        public void Connect() => _ = ConnectAsync();

        /// <summary>Executes the On Next Async operation.</summary>
        /// <param name="value">The value.</param>
        /// <param name="cancellationToken">The cancellation Token value.</param>
        /// <returns>The result.</returns>
        public ValueTask OnNextAsync(T value, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested || Volatile.Read(ref _disposed) != 0)
            {
                return default;
            }

            observer.OnNext(value);

            return default;
        }

        /// <summary>Executes the On Error Resume Async operation.</summary>
        /// <param name="error">The error value.</param>
        /// <param name="cancellationToken">The cancellation Token value.</param>
        /// <returns>The result.</returns>
        public ValueTask OnErrorResumeAsync(Exception error, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested || Volatile.Read(ref _disposed) != 0)
            {
                return default;
            }

            observer.OnError(error);

            return default;
        }

        /// <summary>Executes the On Completed Async operation.</summary>
        /// <param name="result">The result value.</param>
        /// <returns>The result.</returns>
        public ValueTask OnCompletedAsync(Result result)
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return default;
            }

            observer.OnCompleted();

            return default;
        }

        /// <summary>Executes the Dispose operation.</summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            try
            {
                _cancellationTokenSource.Cancel();
                var subscription = Interlocked.Exchange(ref _subscription, null);
                if (subscription is not null)
                {
                    subscription.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
            }
            finally
            {
                _cancellationTokenSource.Dispose();
            }
        }

        /// <summary>Executes the Dispose Async operation.</summary>
        /// <returns>The result.</returns>
        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }

        /// <summary>Executes the Connect Async operation.</summary>
        /// <returns>The result.</returns>
        private async Task ConnectAsync()
        {
            try
            {
                var subscription = await source.SubscribeAsync(this, _cancellationTokenSource.Token);
                if (Interlocked.CompareExchange(ref _subscription, subscription, null) is not null
                    || (Volatile.Read(ref _disposed) != 0
                        && ReferenceEquals(Interlocked.CompareExchange(ref _subscription, null, subscription), subscription)))
                {
                    await subscription.DisposeAsync();
                }
            }
            catch (Exception ex) when (Volatile.Read(ref _disposed) == 0)
            {
                observer.OnError(ex);
            }
        }
    }

    /// <summary>Provides Observable Async Adapter functionality.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="source">The source value.</param>
    private sealed class ObservableAsyncAdapter<T>(IObservable<T> source) : IObservableAsync<T>
    {
        /// <summary>Executes the Subscribe Async operation.</summary>
        /// <param name="observer">The observer value.</param>
        /// <param name="cancellationToken">The cancellation Token value.</param>
        /// <returns>The result.</returns>
        public ValueTask<IAsyncDisposable> SubscribeAsync(
            IObserverAsync<T> observer,
            CancellationToken cancellationToken)
        {
            var subscription = source.Subscribe(new AsyncObserverAdapter<T>(observer, cancellationToken));

            return new(new AsyncSubscription(subscription));
        }
    }

    /// <summary>Provides Async Observer Adapter functionality.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="observer">The observer value.</param>
    /// <param name="cancellationToken">The cancellation Token value.</param>
    private sealed class AsyncObserverAdapter<T>(
        IObserverAsync<T> observer,
        CancellationToken cancellationToken) : IObserver<T>
    {
        /// <summary>Executes the On Completed operation.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => CompleteValueTask(observer.OnCompletedAsync(Result.Success));

        /// <summary>Executes the On Error operation.</summary>
        /// <param name="error">The error value.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => CompleteValueTask(observer.OnErrorResumeAsync(error, cancellationToken));

        /// <summary>Executes the On Next operation.</summary>
        /// <param name="value">The value.</param>
        public void OnNext(T value)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            CompleteValueTask(observer.OnNextAsync(value, cancellationToken));
        }

        /// <summary>Completes a value task without blocking an already-completed operation.</summary>
        /// <param name="valueTask">The task to complete.</param>
        private static void CompleteValueTask(ValueTask valueTask)
        {
            if (valueTask.IsCompletedSuccessfully)
            {
                valueTask.GetAwaiter().GetResult();
                return;
            }

            _ = CompleteValueTaskAsync(valueTask);
        }

        /// <summary>Asynchronously completes a value task.</summary>
        /// <param name="valueTask">The task to complete.</param>
        /// <returns>A task that represents completion.</returns>
        private static async Task CompleteValueTaskAsync(ValueTask valueTask) =>
            await valueTask.ConfigureAwait(false);
    }

    /// <summary>Provides Async Subscription functionality.</summary>
    /// <param name="subscription">The subscription value.</param>
    private sealed class AsyncSubscription(IDisposable subscription) : IAsyncDisposable
    {
        /// <summary>Executes the Dispose Async operation.</summary>
        /// <returns>The result.</returns>
        public ValueTask DisposeAsync()
        {
            subscription.Dispose();
            return default;
        }
    }
}
