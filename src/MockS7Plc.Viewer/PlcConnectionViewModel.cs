// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Owns one PLC endpoint and its independent monitoring and write state.</summary>
[DebuggerDisplay("{Name,nq} ({ConnectionStatus,nq})")]
internal sealed partial class PlcConnectionViewModel : ReactiveObject, IAsyncDisposable
{
    /// <summary>Stops discovery when the profile is removed.</summary>
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>The current symbolic connection, including while it is opening.</summary>
    private ViewerSession? _session;

    /// <summary>Whether a disconnected client is being disposed.</summary>
    private bool _disconnecting;

    /// <summary>Whether the profile has been released or is shutting down.</summary>
    private bool _disposed;

    /// <summary>The connection's polling loop.</summary>
    private Task _poll = Task.CompletedTask;

    /// <summary>The active refresh which a write must let finish.</summary>
    private Task _refresh = Task.CompletedTask;

    /// <summary>The active write, including its readback.</summary>
    private Task _write = Task.CompletedTask;

    /// <summary>Initializes a new instance of the <see cref="PlcConnectionViewModel"/> class.</summary>
    /// <param name="profile">The saved connection fields.</param>
    internal PlcConnectionViewModel(PlcProfile profile)
    {
        Name = profile.Name;
        Host = profile.Host;
        Port = profile.Port;
        Fingerprint = profile.Fingerprint;
        Connect = ReactiveCommand.CreateFromTask(ConnectAsync, this.WhenAnyValue(static viewModel => viewModel.CanEditEndpoint));
        Disconnect = ReactiveCommand.CreateFromTask(DisconnectAsync, this.WhenAnyValue(static viewModel => viewModel.CanDisconnect));
        Discover = ReactiveCommand.CreateFromTask(DiscoverAsync, this.WhenAnyValue(static viewModel => viewModel.CanDiscover));
        Write = ReactiveCommand.CreateFromTask(() => _write = WriteAsync(), this.WhenAnyValue(static viewModel => viewModel.CanEditWrite));
        PreviousPage = ReactiveCommand.Create(ShowPreviousPage, this.WhenAnyValue(static viewModel => viewModel.CanShowPreviousPage));
        NextPage = ReactiveCommand.Create(ShowNextPage, this.WhenAnyValue(static viewModel => viewModel.CanShowNextPage));
    }

    /// <summary>Gets or sets the profile name.</summary>
    public string Name
    {
        get => field;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the simulator IP address or DNS name.</summary>
    public string Host
    {
        get => field;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the symbolic TCP port.</summary>
    public string Port
    {
        get => field;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the simulator's expected TLS certificate fingerprint.</summary>
    public string Fingerprint
    {
        get => field;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the transport state and active endpoint.</summary>
    public string ConnectionStatus
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Disconnected";

    /// <summary>Gets the count or latest connection feedback for this profile.</summary>
    public string Summary
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Connect to view tags.";

    /// <summary>Gets whether symbol browsing finished successfully.</summary>
    public bool IsConnected
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets whether a write and its readback are in progress.</summary>
    public bool IsWriting
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets whether the connection fields are editable.</summary>
    public bool CanEditEndpoint
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Gets whether the current session can be disconnected.</summary>
    public bool CanDisconnect
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the command to open this PLC session.</summary>
    public ReactiveCommand<RxVoid, RxVoid> Connect { get; }

    /// <summary>Gets the command to close only this PLC session.</summary>
    public ReactiveCommand<RxVoid, RxVoid> Disconnect { get; }

    /// <summary>Gets the command to discover PLC endpoints.</summary>
    public ReactiveCommand<RxVoid, RxVoid> Discover { get; }

    /// <summary>Gets the command to write only to the selected tag on this PLC.</summary>
    public ReactiveCommand<RxVoid, RxVoid> Write { get; }

    /// <summary>Gets the command to display the preceding tag page.</summary>
    public ReactiveCommand<RxVoid, RxVoid> PreviousPage { get; }

    /// <summary>Gets the command to display the next tag page.</summary>
    public ReactiveCommand<RxVoid, RxVoid> NextPage { get; }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        UpdateControls();
        await _lifetime.CancelAsync();
        try
        {
            await _write;
            if (_session is not null)
            {
                await _session.DisposeAsync();
                _session = null;
            }

            await _disconnect;
            await _poll;
        }
        finally
        {
            DisposeCommands();
            _lifetime.Dispose();
        }
    }

    /// <summary>Captures the editable fields without retaining the live client or its values.</summary>
    /// <returns>The saved connection fields.</returns>
    internal PlcProfile CaptureProfile() => new(Name, Host, Port, Fingerprint);

    /// <summary>Updates derived command and view state.</summary>
    private void UpdateControls()
    {
        CanEditEndpoint = _session is null && !_disconnecting && !_disposed;
        CanDisconnect = _session is not null && !IsWriting && !_disposed;
        CanDiscover = CanEditEndpoint && !_discovering;
        HasDiscoveredEndpoints = CanEditEndpoint && DiscoveredEndpoints.Length != 0;
        UpdateTagControls();
    }

    /// <summary>Releases ReactiveUI commands after their owned operations stop.</summary>
    private void DisposeCommands()
    {
        Connect.Dispose();
        Disconnect.Dispose();
        Discover.Dispose();
        Write.Dispose();
        PreviousPage.Dispose();
        NextPage.Dispose();
    }
}
