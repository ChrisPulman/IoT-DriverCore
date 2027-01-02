// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using IoT.Driver.S7PlcRx.Symbolic;
using IoT.Driver.S7PlcRx.Symbolic.Protocol;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Hosts a bounded S7Plus simulator for TLS sessions, symbolic browsing, and indexed scalar reads and writes.</summary>
/// <remarks>Authentication, subscriptions, alarms, whole-array transfers and PLC execution are not simulated.</remarks>
[System.Diagnostics.DebuggerDisplay("Port = {Port}, Connections = {ConnectionCount}")]
public sealed partial class S7PlusSimulatorServer : IAsyncDisposable
{
    /// <summary>The simulated data-block object class.</summary>
    private const uint DataBlockClass = 2574;

    /// <summary>The symbolic variable-name attribute identifier.</summary>
    private const uint VariableNameAttribute = 233;

    /// <summary>The handshake timeout in seconds.</summary>
    private const int HandshakeTimeoutSeconds = 15;

    /// <summary>The caller-owned TLS server certificate.</summary>
    private readonly X509Certificate2 _certificate;

    /// <summary>The caller-owned optional mapped value provider.</summary>
    private readonly ISimulatorSymbolSource? _symbolSource;

    /// <summary>Protects the symbol store and listener state.</summary>
    private readonly Lock _gate = new();

    /// <summary>Configured scalar values indexed by canonical path.</summary>
    private readonly Dictionary<string, Entry> _entries = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Configured scalar values indexed by native address.</summary>
    private readonly Dictionary<string, Entry> _addresses = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Encoded type relations used for symbolic browsing.</summary>
    private readonly Dictionary<uint, PlusObject> _types = [];

    /// <summary>Configured data-block objects.</summary>
    private readonly List<PlusObject> _roots = [];

    /// <summary>Loaded type relation identifiers indexed by data block.</summary>
    private readonly Dictionary<uint, uint> _rootTypes = [];

    /// <summary>Active client sessions and their completion tasks.</summary>
    private readonly ConcurrentDictionary<TcpClient, Task> _clients = new();

    /// <summary>The listener, token source, and task owned by the active generation.</summary>
    private ListenerGeneration? _generation;

    /// <summary>The shutdown operation draining the previous listener generation.</summary>
    private Task _shutdown = Task.CompletedTask;

    /// <summary>Whether the caller has released the server.</summary>
    private bool _disposed;

    /// <summary>Total accepted TCP connections.</summary>
    private long _connections;

    /// <summary>The immutable remote admission policy.</summary>
    private SymbolicRemoteAccessPolicy _remoteAccess = new(null);

    /// <summary>Successful scalar read count.</summary>
    private long _reads;

    /// <summary>Successful scalar write count.</summary>
    private long _writes;

    /// <summary>The next dynamically allocated type relation identifier.</summary>
    private uint _nextType = 0x90040000;

    /// <summary>Initializes a new instance of the <see cref="S7PlusSimulatorServer"/> class. The caller owns the certificate.</summary>
    /// <param name="symbols">The scalar symbols.</param>
    /// <param name="certificate">A TLS server certificate with its private key.</param>
    /// <exception cref="ArgumentException">The certificate or symbol declarations are invalid.</exception>
    public S7PlusSimulatorServer(IEnumerable<SimulatorSymbol> symbols, X509Certificate2 certificate)
        : this(symbols, certificate, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="S7PlusSimulatorServer"/> class with an optional value source.</summary>
    /// <param name="symbols">The scalar symbols.</param>
    /// <param name="certificate">A caller-owned TLS certificate with its private key.</param>
    /// <param name="symbolSource">The caller-owned source for mapped symbols.</param>
    /// <exception cref="ArgumentException">The certificate or symbol declarations are invalid.</exception>
    public S7PlusSimulatorServer(IEnumerable<SimulatorSymbol> symbols, X509Certificate2 certificate, ISimulatorSymbolSource? symbolSource)
    {
        ArgumentNullException.ThrowIfNull(symbols);
        ArgumentNullException.ThrowIfNull(certificate);
        if (!certificate.HasPrivateKey)
        {
            throw new ArgumentException("A server certificate with a private key is required.", nameof(certificate));
        }

        _certificate = certificate;
        _symbolSource = symbolSource;
        var tree = new Node(string.Empty);
        foreach (var symbol in symbols)
        {
            RegisterSymbol(symbol, tree);
        }

        uint db = 1;
        foreach (var root in tree.Children.Values)
        {
            var area = 0x8a0e0000U + db;
            db++;
            var obj = new PlusObject(area, DataBlockClass);
            obj.Attributes.Add(VariableNameAttribute, new(S7SymbolicDataType.WString, root.Name));
            _roots.Add(obj);
            _rootTypes.Add(area, BuildType(root, area, []));
            AssignAddresses(root, root, area, []);
        }

        // The client always explores the five native areas when browsing.
        foreach (var nativeType in new[] { 0x90010000U, 0x90020000U, 0x90030000U, 0x90050000U, 0x90060000U })
        {
            _types.Add(nativeType, new(nativeType, 0));
        }
    }

    /// <summary>Gets or initializes exact remote source IP literals. Null preserves unrestricted access; an empty list admits loopback only. Loopback always remains admitted.</summary>
    public string[]? AllowedRemoteAddresses
    {
        get => _remoteAccess.GetAddresses();
        init => _remoteAccess = new(value);
    }

    /// <summary>Gets the actual listening port.</summary>
    public int Port
    {
        get
        {
            lock (_gate)
            {
                return (_generation?.Listener.LocalEndpoint as IPEndPoint)?.Port ?? 0;
            }
        }
    }

    /// <summary>Gets the number of currently connected TCP clients.</summary>
    public int ConnectionCount => _clients.Count;

    /// <summary>Gets the total number of accepted TCP connections.</summary>
    public long TotalConnectionCount => Interlocked.Read(ref _connections);

    /// <summary>Gets successful symbol reads, including management reads.</summary>
    public long ReadCount => Interlocked.Read(ref _reads);

    /// <summary>Gets successful symbol writes, including management writes.</summary>
    public long WriteCount => Interlocked.Read(ref _writes);

    /// <summary>Gets snapshots of current symbols.</summary>
    /// <returns>A detached snapshot of each configured symbol.</returns>
    public IReadOnlyList<SimulatorSymbol> GetSymbols()
    {
        lock (_gate)
        {
            var symbols = new SimulatorSymbol[_entries.Count];
            var index = 0;
            foreach (var entry in _entries.Values)
            {
                symbols[index] = entry.Symbol with { Value = Clone(entry.Value) };
                index++;
            }

            return symbols;
        }
    }

    /// <summary>Reads a scalar through the shared store.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <returns>A detached value snapshot.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public S7SymbolicValue Read(string path) => ReadSymbol(path).Value;

    /// <summary>Reads a symbol declaration with its current value.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <returns>The configured symbol and a detached value snapshot.</returns>
    public SimulatorSymbol ReadSymbol(string path)
    {
        lock (_gate)
        {
            var entry = _entries[Canonical(path)];
            _ = Interlocked.Increment(ref _reads);
            return entry.Symbol with { Value = Clone(entry.Value) };
        }
    }

    /// <summary>Writes a scalar through the shared store.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="value">The replacement value with the declared type.</param>
    public void Write(string path, S7SymbolicValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        lock (_gate)
        {
            SetValue(_entries[Canonical(path)], value);
        }
    }

    /// <summary>Starts accepting connections at the requested endpoint.</summary>
    /// <param name="address">The bind address.</param>
    /// <param name="port">The port, or zero for an available port.</param>
    /// <returns>A completed task after the listener starts.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task StartAsync(IPAddress address, int port) => StartAsync(address, port, CancellationToken.None);

    /// <summary>Starts accepting connections at the requested endpoint.</summary>
    /// <param name="address">The bind address.</param>
    /// <param name="port">The port, or zero for an available port.</param>
    /// <param name="cancellationToken">Cancellation for startup.</param>
    /// <returns>A completed task after the listener starts.</returns>
    /// <exception cref="InvalidOperationException">The listener is already running or still shutting down.</exception>
    public Task StartAsync(IPAddress address, int port, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_generation is not null || !_shutdown.IsCompleted)
            {
                throw new InvalidOperationException("The simulator is already running or still shutting down.");
            }

            var listener = Bind(address, port);
            var lifetime = new CancellationTokenSource();
            _generation = new(listener, lifetime, AcceptAsync(listener, lifetime.Token));
        }

        return Task.CompletedTask;
    }

    /// <summary>Stops accepting connections and drains connected sessions.</summary>
    /// <returns>The shutdown operation.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task StopAsync() => StopAsync(CancellationToken.None);

    /// <summary>Stops accepting connections and drains connected sessions.</summary>
    /// <param name="cancellationToken">Cancellation while waiting for shutdown.</param>
    /// <returns>The shutdown operation.</returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Task shutdown;
        lock (_gate)
        {
            shutdown = BeginShutdown();
        }

        return shutdown.WaitAsync(cancellationToken);
    }

    /// <summary>Stops the server without disposing the caller's certificate.</summary>
    /// <returns>The shutdown operation.</returns>
    public ValueTask DisposeAsync()
    {
        Task shutdown;
        lock (_gate)
        {
            _disposed = true;
            shutdown = BeginShutdown();
        }

        return new(shutdown);
    }

    /// <summary>Validates a replacement scalar before local or backend writes.</summary>
    /// <param name="entry">The immutable declaration.</param>
    /// <param name="value">The replacement scalar.</param>
    /// <exception cref="InvalidOperationException">The symbol is read-only.</exception>
    /// <exception cref="ArgumentException">The value does not match its declaration.</exception>
    private static void ValidateWrite(Entry entry, S7SymbolicValue value)
    {
        if (entry.Symbol.IsReadOnly)
        {
            throw new InvalidOperationException("The symbol is read-only.");
        }

        if (value.DataType != entry.Symbol.Value.DataType || value.Flags != 0)
        {
            throw new ArgumentException("The scalar datatype must match its declaration.", nameof(value));
        }

        ValidateStringValue(value, entry.StringLength, entry.Symbol.IsNarrowString);
    }

    /// <summary>Binds a listener and releases it if startup fails.</summary>
    /// <param name="address">The IP address.</param>
    /// <param name="port">The TCP port.</param>
    /// <returns>The started listener.</returns>
    private static TcpListener Bind(IPAddress address, int port)
    {
        var listener = new TcpListener(address, port);
        try
        {
            listener.Start();
            return listener;
        }
        catch
        {
            listener.Dispose();
            throw;
        }
    }

    /// <summary>Adds a path member and its optional array coordinate.</summary>
    /// <param name="node">The containing declaration.</param>
    /// <param name="part">The path segment.</param>
    /// <returns>The scalar or structure element node.</returns>
    private static Node RegisterMember(Node node, S7SymbolPath part)
    {
        ref var child = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(node.Children, part.Name, out _);
        child ??= new(part.Name);
        if (part.Indices.Length == 0)
        {
            return child;
        }

        var coordinate = part.Indices[0];
        if (!child.Elements.TryGetValue(coordinate, out var element))
        {
            element = new(part.Name);
            child.Elements.Add(coordinate, element);
        }

        return element;
    }

    /// <summary>Detaches the active generation while holding the server lock.</summary>
    /// <returns>The shared shutdown operation.</returns>
    private Task BeginShutdown()
    {
        if (_generation is { } generation)
        {
            _generation = null;
            _shutdown = DrainAsync(generation);
        }

        return _shutdown;
    }

    /// <summary>Stops the listener and closes its clients after acceptance ends.</summary>
    /// <param name="generation">The detached listener, lifetime, and accept-loop task.</param>
    /// <returns>The shutdown operation.</returns>
    private async Task DrainAsync(ListenerGeneration generation)
    {
        using (generation.Lifetime)
        {
            try
            {
                try
                {
                    await generation.Lifetime.CancelAsync().ConfigureAwait(false);
                }
                finally
                {
                    generation.Listener.Dispose();
                }

                await generation.Accept.ConfigureAwait(false);
            }
            finally
            {
                foreach (var client in _clients)
                {
                    client.Key.Dispose();
                }

                await Task.WhenAll(_clients.Values).ConfigureAwait(false);
                _clients.Clear();
            }
        }
    }

    /// <summary>Validates a scalar and inserts its declaration into the symbol tree.</summary>
    /// <param name="symbol">The scalar declaration.</param>
    /// <param name="tree">The mutable symbol tree root.</param>
    /// <exception cref="ArgumentException">A declaration is duplicated or unsupported.</exception>
    private void RegisterSymbol(SimulatorSymbol symbol, Node tree)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(symbol.Value);
        var parts = S7SymbolPath.Parse(symbol.Path);
        if (parts.Length < 2 || parts[0].Indices.Length != 0 || Array.Exists(parts, static p => p.Indices.Length > 1))
        {
            throw new ArgumentException("Use data-block paths with at most one coordinate per member.", nameof(symbol));
        }

        var key = Canonical(symbol.Path);
        var stringLength = GetStringLength(symbol);
        ValidateStringValue(symbol.Value, stringLength, symbol.IsNarrowString);
        var entry = new Entry(symbol with { Path = key }, Clone(symbol.Value), stringLength);
        if (!_entries.TryAdd(key, entry))
        {
            throw new ArgumentException($"Duplicate symbol: {symbol.Path}", nameof(symbol));
        }

        _ = SoftType(symbol.Value.DataType);
        if (symbol.Value.Flags != 0)
        {
            throw new ArgumentException("Only scalar initial values are supported.", nameof(symbol));
        }

        var node = tree;
        foreach (var part in parts)
        {
            node = RegisterMember(node, part);
        }

        if (node.Entry is not null)
        {
            throw new ArgumentException("Duplicate symbolic declaration.", nameof(symbol));
        }

        node.Entry = entry;
    }

    /// <summary>Builds native type metadata and assigns stable local identifiers.</summary>
    /// <param name="node">The tree containing member declarations.</param>
    /// <param name="area">The data block access area.</param>
    /// <param name="prefix">The parent local identifier path.</param>
    /// <returns>The newly allocated type relation.</returns>
    /// <exception cref="ArgumentException">A scalar also contains child members.</exception>
    private uint BuildType(Node node, uint area, uint[] prefix)
    {
        if (node.Entry is not null || node.Children.Count == 0)
        {
            throw new ArgumentException("A scalar cannot also contain nested members.");
        }

        var typeId = _nextType++;
        var metadata = new List<byte>(new byte[4]);
        uint local = 2;
        foreach (var child in node.Children.Values)
        {
            var ids = new uint[prefix.Length + 1];
            prefix.CopyTo(ids, 0);
            ids[^1] = local;
            child.LocalId = local;
            PrepareArray(child);
            var shape = child.ElementShape ?? child;
            var relation = shape.Entry is null ? BuildType(shape, area, ids) : 0;
            AppendMemberMetadata(child, relation, local, metadata);
            local++;
        }

        var obj = new PlusObject(typeId, 0);
        var names = new string[node.Children.Count];
        node.Children.Keys.CopyTo(names, 0);
        obj.SetMetadata(metadata.ToArray(), names);
        _types.Add(typeId, obj);
        return typeId;
    }

    /// <summary>Validates and replaces a scalar while holding the store lock.</summary>
    /// <param name="entry">The configured store entry.</param>
    /// <param name="value">The replacement value.</param>
    /// <exception cref="InvalidOperationException">The symbol is read-only.</exception>
    /// <exception cref="ArgumentException">The value does not match its declaration.</exception>
    private void SetValue(Entry entry, S7SymbolicValue value)
    {
        ValidateWrite(entry, value);
        entry.Value = Clone(value);
        _ = Interlocked.Increment(ref _writes);
    }

    /// <summary>Accepts independent client sessions until listener shutdown.</summary>
    /// <param name="listener">The started listener.</param>
    /// <param name="token">The listener lifetime token.</param>
    /// <returns>The accept-loop completion.</returns>
    private async Task AcceptAsync(TcpListener listener, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                if (!AdmitClient(client))
                {
                    continue;
                }

                _ = Interlocked.Increment(ref _connections);
                var task = ServeAsync(client, token);
                _clients[client] = task;
                _ = ObserveClientAsync(client, task);
            }
        }
        catch (Exception exception) when (token.IsCancellationRequested && exception is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // Listener shutdown ends the accept loop.
        }
    }

    /// <summary>Disposes rejected peers before any protocol processing.</summary>
    /// <param name="client">The new TCP connection.</param>
    /// <returns>Whether the peer may start a session.</returns>
    private bool AdmitClient(TcpClient client)
    {
        if (client.Client.RemoteEndPoint is IPEndPoint endpoint && _remoteAccess.Allows(endpoint.Address))
        {
            return true;
        }

        client.Dispose();
        return false;
    }

    /// <summary>Removes a client after its session finishes.</summary>
    /// <param name="client">The connected TCP client.</param>
    /// <param name="task">The session completion task.</param>
    /// <returns>The observation completion.</returns>
    private async Task ObserveClientAsync(TcpClient client, Task task)
    {
        await task.ConfigureAwait(false);
        _ = _clients.TryRemove(client, out _);
    }

    /// <summary>Isolates a TLS symbolic session from other connected clients.</summary>
    /// <param name="client">The accepted TCP client.</param>
    /// <param name="token">The listener lifetime token.</param>
    /// <returns>The session completion.</returns>
    /// <exception cref="InvalidDataException">Malformed requests terminate the isolated session.</exception>
    private async Task ServeAsync(TcpClient client, CancellationToken token)
    {
        using (client)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(TimeSpan.FromSeconds(HandshakeTimeoutSeconds));
                var network = client.GetStream();
                var request = await CotpStream.ReadPacketAsync(network, timeout.Token).ConfigureAwait(false);
                if (request.Length < 7 || request[1] != 0xe0)
                {
                    throw new InvalidDataException("Expected a COTP connection request.");
                }

                byte[] confirm = [3, 0, 0, 14, 9, 0xd0, request[4], request[5], 0, 1, 0, 0xc0, 1, 10];
                await network.WriteAsync(confirm, timeout.Token).ConfigureAwait(false);
                await using var cotp = new CotpStream(network);
                var init = await ReadMessageAsync(cotp, timeout.Token).ConfigureAwait(false);
                var initReader = new PlusReader(init.Payload);
                initReader.Skip(WireDescriptorBytes);
                if (initReader.UInt16() != 0x05b3)
                {
                    throw new InvalidDataException("Expected TLS initialization.");
                }

                initReader.Skip(WireWordBytes);
                var sequence = initReader.UInt16();
                var initBody = new PlusWriter();
                initBody.Byte(0);
                await SendResponseAsync(cotp, init.Version, 0x05b3, sequence, initBody, timeout.Token).ConfigureAwait(false);
                await using var tls = new SslStream(cotp, true);
                await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = _certificate }, timeout.Token).ConfigureAwait(false);
                timeout.CancelAfter(Timeout.InfiniteTimeSpan);
                while (!token.IsCancellationRequested)
                {
                    var message = await ReadMessageAsync(tls, token).ConfigureAwait(false);
                    await RespondAsync(tls, message, token).ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (IsSessionFailure(exception))
            {
                // A failed session is isolated from other simulator connections.
            }
        }
    }

    /// <summary>Retains a scalar declaration, value and native address.</summary>
    /// <param name="symbol">The original declaration.</param>
    /// <param name="value">The current detached value.</param>
    /// <param name="stringLength">The declared string capacity, or zero for a non-string.</param>
    [System.Diagnostics.DebuggerDisplay("{Symbol.Path}")]
    private sealed class Entry(SimulatorSymbol symbol, S7SymbolicValue value, int stringLength)
    {
        /// <summary>Gets the configured scalar declaration.</summary>
        public SimulatorSymbol Symbol { get; } = symbol;

        /// <summary>Gets or sets the current scalar snapshot.</summary>
        public S7SymbolicValue Value { get; set; } = value;

        /// <summary>Gets the declared string capacity, or zero for a non-string.</summary>
        public int StringLength { get; } = stringLength;

        /// <summary>Gets or sets the assigned native access address.</summary>
        public S7SymbolicAddress Address { get; set; } = new(0, 0, []);
    }

    /// <summary>Collects nested declarations before native metadata is generated.</summary>
    /// <param name="name">The symbolic member name.</param>
    [System.Diagnostics.DebuggerDisplay("{Name}")]
    private sealed class Node(string name)
    {
        /// <summary>Gets the symbolic member name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets child declarations in insertion order.</summary>
        public Dictionary<string, Node> Children { get; } = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Gets or sets the scalar leaf declaration.</summary>
        public Entry? Entry { get; set; }

        /// <summary>Gets declared indexed elements.</summary>
        public SortedDictionary<int, Node> Elements { get; } = [];

        /// <summary>Gets or sets the shared array element schema.</summary>
        public Node? ElementShape { get; set; }

        /// <summary>Gets or sets the metadata member identifier.</summary>
        public uint LocalId { get; set; }

        /// <summary>Gets or sets the array lower coordinate.</summary>
        public int LowerBound { get; set; }

        /// <summary>Gets or sets the dense array span.</summary>
        public uint ArrayLength { get; set; }
    }

    /// <summary>Tracks the resources of one started listener.</summary>
    /// <param name="Listener">The TCP listener.</param>
    /// <param name="Lifetime">Cancellation for the listener and its clients.</param>
    /// <param name="Accept">The task accepting connections.</param>
    [System.Diagnostics.DebuggerDisplay("{Listener.LocalEndpoint}")]
    private sealed record ListenerGeneration(TcpListener Listener, CancellationTokenSource Lifetime, Task Accept);
}
