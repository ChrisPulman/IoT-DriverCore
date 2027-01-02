// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using IoT.Driver.S7PlcRx.Symbolic;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Runs and replaces only the symbolic session owned by this profile.</summary>
internal sealed partial class PlcConnectionViewModel
{
    /// <summary>The hexadecimal length of a SHA-256 fingerprint.</summary>
    private const int FingerprintLength = 64;

    /// <summary>The pause after one page refresh completes.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    /// <summary>The previous symbolic client's release, including overlapping close requests.</summary>
    private Task _disconnect = Task.CompletedTask;

    /// <summary>Recognizes expected transport and protocol errors.</summary>
    /// <param name="exception">The exception raised by a client operation.</param>
    /// <returns>Whether it should be reported in the viewer.</returns>
    private static bool IsConnectionFailure(Exception exception) =>
        exception is IOException or SocketException or TimeoutException or InvalidOperationException or ArgumentException
            or S7SymbolicException or AuthenticationException or OperationCanceledException;

    /// <summary>Validates the saved endpoint and opens a pinned connection.</summary>
    /// <returns>The connection attempt.</returns>
    private async Task ConnectAsync()
    {
        if (!CanEditEndpoint || ReadConnectionOptions() is not { } options)
        {
            return;
        }

        var session = new ViewerSession(options);
        _session = session;
        ConnectionStatus = $"Connecting · {session.Endpoint}";
        Summary = "Opening the TLS connection and browsing symbols…";
        UpdateControls();
        await OpenSessionAsync(session);
    }

    /// <summary>Validates the endpoint and requires an explicit certificate pin.</summary>
    /// <returns>The validated options or null after displaying an error.</returns>
    private S7SymbolicConnectionOptions? ReadConnectionOptions()
    {
        var host = Host.Trim().Trim('[', ']');
        if (!IPAddress.TryParse(host, out _) && Uri.CheckHostName(host) != UriHostNameType.Dns)
        {
            Summary = "Enter the simulator PC's IP address or DNS name.";
            return null;
        }

        if (!int.TryParse(Port.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > ushort.MaxValue)
        {
            Summary = "Enter a TCP port from 1 to 65535.";
            return null;
        }

        var pin = Fingerprint.Replace(":", string.Empty, StringComparison.Ordinal).Trim();
        if (pin.Length != FingerprintLength || !Array.TrueForAll(pin.ToCharArray(), Uri.IsHexDigit))
        {
            Summary = "Enter the simulator's 64-digit SHA-256 certificate fingerprint.";
            return null;
        }

        return new(host) { Port = port, CertificateSha256 = pin };
    }

    /// <summary>Browses the attached controller and starts its own polling loop.</summary>
    /// <param name="session">The client opening the connection.</param>
    /// <returns>The handshake and browse operation.</returns>
    private async Task OpenSessionAsync(ViewerSession session)
    {
        try
        {
            var tags = await session.ConnectAsync();
            if (_disposed || _session != session)
            {
                return;
            }

            _allTags = tags;
            IsConnected = true;
            ConnectionStatus = $"Connected · {session.Endpoint}";
            ApplyFilter();
            _poll = PollAsync(session, session.Token);
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            if (!_disposed && _session == session)
            {
                await DisconnectAsync($"Could not connect to {session.Endpoint}. {exception.Message}");
            }
        }
    }

    /// <summary>Refreshes the profile's current page while its connection remains open.</summary>
    /// <param name="session">The client being monitored.</param>
    /// <param name="token">The lifetime of this specific connection.</param>
    /// <returns>The polling operation.</returns>
    private async Task PollAsync(ViewerSession session, CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(PollInterval);
            do
            {
                if (_disposed || token.IsCancellationRequested)
                {
                    return;
                }

                if (!IsWriting && VisibleTags.Length != 0)
                {
                    _refresh = RefreshAsync(session, VisibleTags);
                    await _refresh;
                }
            }
            while (await timer.WaitForNextTickAsync(token));
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            if (!_disposed && _session == session)
            {
                await DisconnectAsync($"Connection to {session.Endpoint} ended. {exception.Message}");
            }
        }
    }

    /// <summary>Refreshes the rows captured at the beginning of a read.</summary>
    /// <param name="session">The open client.</param>
    /// <param name="page">The selected page at the start of the refresh.</param>
    /// <returns>The refresh operation.</returns>
    private async Task RefreshAsync(ViewerSession session, TagRow[] page)
    {
        await session.ReadPageAsync(page);
        UpdateTagControls();
    }

    /// <summary>Stops the active symbolic connection.</summary>
    /// <returns>The shutdown operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Task DisconnectAsync() => DisconnectAsync("Connect to view tags.");

    /// <summary>Clears this profile's live state and releases its connection.</summary>
    /// <param name="summary">The status to display after disconnecting.</param>
    /// <returns>The shutdown operation.</returns>
    private Task DisconnectAsync(string summary)
    {
        if (_session is not { } session)
        {
            return _disconnect;
        }

        _session = null;
        _disconnecting = true;
        IsConnected = false;
        _allTags = [];
        ApplyFilter();
        ConnectionStatus = "Disconnected";
        Summary = summary;
        return _disconnect = ReleaseSessionAsync(session);
    }

    /// <summary>Cancels and disposes the selected connection.</summary>
    /// <param name="session">The disconnected instance.</param>
    /// <returns>The disposal operation.</returns>
    private async Task ReleaseSessionAsync(ViewerSession session)
    {
        try
        {
            await session.DisposeAsync();
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            Summary = $"Could not close {session.Endpoint} cleanly. {exception.Message}";
        }
        finally
        {
            _disconnecting = false;
            UpdateControls();
        }
    }
}
