// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using IoT.Driver.S7PlcRx.Mock;
using IoT.Driver.S7PlcRx.Simulator.Symbolic;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Owns the two listeners and their state for one configuration.</summary>
[DebuggerDisplay("{Configuration}")]
internal sealed class SimulatorInstance : IAsyncDisposable
{
    /// <summary>The maximum bytes addressable by the classic S7 protocol.</summary>
    private const int MaximumAreaBytes = 2 * 1024 * 1024;

    /// <summary>The maximum total backing memory per simulator.</summary>
    private const int MaximumMemoryBytes = 64 * 1024 * 1024;

    /// <summary>The maximum bytes accepted by one management memory operation.</summary>
    private const int MaximumTransferBytes = 64 * 1024;

    /// <summary>The number of hexadecimal digits per byte.</summary>
    private const int HexDigitsPerByte = 2;

    /// <summary>The minimum classic S7 PDU length.</summary>
    private const ushort MinimumPduLength = 240;

    /// <summary>The maximum classic S7 PDU length.</summary>
    private const ushort MaximumPduLength = 8192;

    /// <summary>The maximum number of classic memory areas.</summary>
    private const int MaximumAreas = 512;

    /// <summary>The maximum number of symbolic tags, including imported sets.</summary>
    private const int MaximumTags = 4096;

    /// <summary>The parsed bind address.</summary>
    private readonly IPAddress _address;

    /// <summary>The allocated buffers indexed by classic memory addresses.</summary>
    private readonly Dictionary<(S7MemoryArea Area, ushort DbNumber), byte[]> _areas = [];

    /// <summary>The direct memory listener.</summary>
    private readonly ManagedS7Server _classic;

    /// <summary>The symbolic listener and value store.</summary>
    private readonly S7PlusSimulatorServer _symbolic;

    /// <summary>The live data source owned by this instance, when selected.</summary>
    private readonly ISimulatorSymbolSource? _source;

    /// <summary>Whether the selected profile starts a symbolic listener.</summary>
    private readonly bool _symbolicEnabled;

    /// <summary>The optional LAN discovery listener.</summary>
    private readonly SymbolicDiscoveryResponder? _discovery;

    /// <summary>The classic port to reclaim if a configuration change must be rolled back.</summary>
    private int _classicPort;

    /// <summary>The symbolic port to reclaim if a configuration change must be rolled back.</summary>
    private int _symbolicPort;

    /// <summary>Initializes a new instance of the <see cref="SimulatorInstance"/> class.</summary>
    /// <param name="configuration">The requested PLC configuration.</param>
    /// <param name="certificate">The certificate for the symbolic listener.</param>
    /// <param name="createSource">Creates the live symbol source when selected.</param>
    /// <exception cref="ArgumentException">A memory area is duplicated or exceeds the size limit.</exception>
    internal SimulatorInstance(SimulatorConfiguration configuration, X509Certificate2 certificate, Func<SimulatorDataSourceSettings, ISimulatorSymbolSource> createSource)
    {
        _address = ValidateConfiguration(configuration);
        var connection = configuration.Connection;
        var profile = SimulatorPlcProfiles.Get(connection.PlcType);
        _symbolicEnabled = SimulatorConnections.EnableSymbolic(connection, profile);
        ValidatePorts(configuration, _symbolicEnabled);
        if (connection.EnableSymbolicDiscovery)
        {
            if (!_symbolicEnabled)
            {
                throw new ArgumentException("Enable S7CommPlus before enabling symbolic discovery.", nameof(configuration));
            }

            _ = SymbolicDiscoveryResponder.GetInterface(_address);
            _discovery = new(_address);
        }

        SimulatorDataSources.Validate(configuration, _symbolicEnabled);
        _ = new SymbolicRemoteAccessPolicy(connection.SymbolicAllowedRemoteAddresses);
        var memory = new ManagedS7Memory();
        var totalBytes = 0;
        foreach (var entry in configuration.Areas)
        {
            ArgumentNullException.ThrowIfNull(entry);
            var area = SimulatorValues.ParseArea(entry.Area, entry.DbNumber);
            if (entry.Size is < 1 or > MaximumAreaBytes || entry.Size > MaximumMemoryBytes - totalBytes)
            {
                throw new ArgumentException($"Invalid size or memory limit exceeded for {entry.Area} {entry.DbNumber}.", nameof(configuration));
            }

            var key = (area, entry.DbNumber);
            if (_areas.ContainsKey(key))
            {
                throw new ArgumentException($"Area {entry.Area} {entry.DbNumber} is defined twice.", nameof(configuration));
            }

            _areas.Add(key, memory.Register(area, entry.DbNumber, entry.Size));
            totalBytes += entry.Size;
        }

        var symbols = new SimulatorSymbol[configuration.Tags.Length];
        for (var index = 0; index < symbols.Length; index++)
        {
            var tag = configuration.Tags[index];
            ArgumentNullException.ThrowIfNull(tag);
            var value = SimulatorValues.ParseTag(tag.DataType, tag.Value);
            var narrow = string.Equals(tag.DataType, "String", StringComparison.OrdinalIgnoreCase);
            symbols[index] = new(tag.Path, value) { StringLength = tag.StringLength, IsNarrowString = narrow, AdsSymbol = tag.AdsSymbol };
        }

        _source = configuration.DataSource.Mode == SimulatorDataSourceMode.BeckhoffAds ? createSource(configuration.DataSource) : null;
        _symbolic = new(symbols, certificate, _source) { AllowedRemoteAddresses = connection.SymbolicAllowedRemoteAddresses };
        _classic = SimulatorConnections.CreateClassicServer(configuration, profile, memory);
        _classicPort = configuration.ClassicPort;
        _symbolicPort = configuration.SymbolicPort;
        Configuration = configuration;
    }

    /// <summary>Gets the configuration that initialized the instance.</summary>
    internal SimulatorConfiguration Configuration { get; }

    /// <summary>Releases both listeners.</summary>
    /// <returns>A task representing cleanup.</returns>
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_discovery is not null)
            {
                await _discovery.DisposeAsync().ConfigureAwait(false);
            }

            _classic.Dispose();
            await _symbolic.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            if (_source is IAsyncDisposable disposable)
            {
                await disposable.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>Starts both listeners or releases their ports on startup failure.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing startup.</returns>
    /// <exception cref="IOException">A PLC listener could not bind its configured endpoint.</exception>
    internal async Task StartAsync(CancellationToken cancellationToken)
    {
        if (Configuration.Connection.EnableClassic)
        {
            try
            {
                _classic.Start(_address.ToString(), _classicPort);
            }
            catch (System.Net.Sockets.SocketException exception)
            {
                throw new IOException(
                    $"Classic S7 cannot bind {_address}:{_classicPort}. Choose a local address and unused port. {exception.Message}",
                    exception);
            }

            _classicPort = _classic.Port;
        }

        try
        {
            if (_symbolicEnabled)
            {
                try
                {
                    await _symbolic.StartAsync(_address, _symbolicPort, cancellationToken).ConfigureAwait(false);
                }
                catch (System.Net.Sockets.SocketException exception)
                {
                    throw new IOException(
                        $"Symbolic S7CommPlus cannot bind {_address}:{_symbolicPort}. Choose a local address and unused port. {exception.Message}",
                        exception);
                }

                _symbolicPort = _symbolic.Port;
                _discovery?.Start(_symbolicPort);
            }
        }
        catch
        {
            _classic.Stop();
            await _symbolic.StopAsync(CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Stops both listeners and disconnects their PLC clients.</summary>
    /// <returns>A task representing shutdown.</returns>
    internal async Task StopAsync()
    {
        if (_discovery is not null)
        {
            await _discovery.DisposeAsync().ConfigureAwait(false);
        }

        _classic.Stop();
        await _symbolic.StopAsync().ConfigureAwait(false);
    }

    /// <summary>Copies the live values of retained areas and unchanged tag definitions.</summary>
    /// <param name="previous">A stopped simulator instance.</param>
    internal void CopyValuesFrom(SimulatorInstance previous)
    {
        foreach (var (key, destination) in _areas)
        {
            if (previous._areas.TryGetValue(key, out var source))
            {
                Array.Copy(source, destination, Math.Min(source.Length, destination.Length));
            }
        }

        var previousTags = new Dictionary<string, SimulatorTag>(previous.Configuration.Tags.Length, StringComparer.Ordinal);
        foreach (var tag in previous.Configuration.Tags)
        {
            previousTags.Add(tag.Path, tag);
        }

        foreach (var tag in Configuration.Tags)
        {
            if (previousTags.TryGetValue(tag.Path, out var existing) && existing == tag)
            {
                _symbolic.Write(tag.Path, previous._symbolic.Read(existing.Path));
            }
        }
    }

    /// <summary>Reports the listener state and active configuration.</summary>
    /// <param name="certificateSha256">The TLS pin.</param>
    /// <returns>The current management status.</returns>
    internal SimulatorStatus GetStatus(string certificateSha256) =>
        new(
            Configuration,
            _classic.Port,
            _symbolic.Port,
            _classic.ClientsCount,
            _symbolic.ConnectionCount,
            _classic.ReadCount,
            _classic.WriteCount,
            _symbolic.ReadCount,
            _symbolic.WriteCount,
            _symbolicEnabled ? certificateSha256 : string.Empty);

    /// <summary>Copies a range of classic memory as hexadecimal text.</summary>
    /// <param name="area">The memory area name.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="offset">The starting byte offset.</param>
    /// <param name="length">The number of bytes to copy.</param>
    /// <returns>The current bytes.</returns>
    internal SimulatorMemoryValue ReadMemory(string area, ushort dbNumber, int offset, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, MaximumTransferBytes);
        var bytes = _classic.Memory.Read(SimulatorValues.ParseArea(area, dbNumber), dbNumber, offset, length);
        return new(Convert.ToHexString(bytes));
    }

    /// <summary>Writes hexadecimal bytes into classic memory.</summary>
    /// <param name="write">The write request.</param>
    /// <exception cref="ArgumentException">The input contains too many bytes or is empty.</exception>
    internal void WriteMemory(SimulatorMemoryWrite write)
    {
        if (string.IsNullOrEmpty(write.Hex) || write.Hex.Length > MaximumTransferBytes * HexDigitsPerByte)
        {
            throw new ArgumentException("Supply between 1 and 65536 bytes of hexadecimal data.", nameof(write));
        }

        var bytes = Convert.FromHexString(write.Hex);
        _classic.Memory.Write(SimulatorValues.ParseArea(write.Area, write.DbNumber), write.DbNumber, write.Offset, bytes);
    }

    /// <summary>Reads the current value of a symbolic tag.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The tag and its live value.</returns>
    internal async ValueTask<SimulatorTag> ReadTagAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var symbol = await _symbolic.ReadSymbolAsync(path, cancellationToken).ConfigureAwait(false);
        var dataType = symbol.IsNarrowString ? "String" : symbol.Value.DataType.ToString();
        var value = Convert.ToString(symbol.Value.Value, CultureInfo.InvariantCulture) ?? string.Empty;
        return new(path, dataType, value) { StringLength = symbol.StringLength, AdsSymbol = symbol.AdsSymbol };
    }

    /// <summary>Writes a symbolic tag using its configured type.</summary>
    /// <param name="write">The live write request.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The completed write operation.</returns>
    internal ValueTask WriteTagAsync(SimulatorTagWrite write, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(write.Path);
        var type = _symbolic.Read(write.Path).DataType;
        return _symbolic.WriteAsync(write.Path, SimulatorValues.ParseTag(type.ToString(), write.Value), cancellationToken);
    }

    /// <summary>Validates all listener options and bounds collection sizes.</summary>
    /// <param name="configuration">The request configuration.</param>
    /// <returns>The parsed bind address.</returns>
    /// <exception cref="ArgumentException">The address, PDU limit, or collection size is invalid.</exception>
    private static IPAddress ValidateConfiguration(SimulatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration.Areas);
        ArgumentNullException.ThrowIfNull(configuration.Tags);
        ArgumentNullException.ThrowIfNull(configuration.Connection);
        if (!IPAddress.TryParse(configuration.Address, out var address))
        {
            throw new ArgumentException("Enter an IPv4 or IPv6 bind address.", nameof(configuration));
        }

        if (configuration.PduLength is not 0 and (< MinimumPduLength or > MaximumPduLength))
        {
            throw new ArgumentException("Choose a classic PDU limit between 240 and 8192 bytes, or zero for the family default.", nameof(configuration));
        }

        if (configuration.Areas.Length > MaximumAreas || configuration.Tags.Length > MaximumTags)
        {
            throw new ArgumentException("Configure at most 512 memory areas and 4096 symbolic tags.", nameof(configuration));
        }

        return address;
    }

    /// <summary>Validates the ports of the two PLC protocol listeners.</summary>
    /// <param name="configuration">The requested simulator configuration.</param>
    /// <param name="symbolicEnabled">Whether the symbolic listener is enabled.</param>
    /// <exception cref="ArgumentException">The ports are out of range or conflict.</exception>
    private static void ValidatePorts(SimulatorConfiguration configuration, bool symbolicEnabled)
    {
        if (configuration.ClassicPort is < 0 or > IPEndPoint.MaxPort
            || configuration.SymbolicPort is < 0 or > IPEndPoint.MaxPort
            || (configuration.Connection.EnableClassic && symbolicEnabled
                && configuration.ClassicPort != 0 && configuration.ClassicPort == configuration.SymbolicPort))
        {
            throw new ArgumentException(
                "Choose distinct PLC ports between 1 and 65535, or zero for an automatically assigned port.",
                nameof(configuration));
        }
    }
}
