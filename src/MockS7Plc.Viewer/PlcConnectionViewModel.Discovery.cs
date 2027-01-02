// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using ReactiveUI;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Finds LAN endpoints for the connection being configured.</summary>
internal sealed partial class PlcConnectionViewModel
{
    /// <summary>Whether endpoint discovery is in progress.</summary>
    private bool _discovering;

    /// <summary>Gets the latest local discoveries for this profile.</summary>
    public IPEndPoint[] DiscoveredEndpoints
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Gets or sets the discovery result used to populate the endpoint fields.</summary>
    public IPEndPoint? SelectedEndpoint
    {
        get => field;
        set
        {
            _ = this.RaiseAndSetIfChanged(ref field, value);
            if (value is null || !CanEditEndpoint)
            {
                return;
            }

            Host = value.Address.ToString();
            Port = value.Port.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Gets whether endpoint discovery can be started.</summary>
    public bool CanDiscover
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Gets whether there are discovered endpoints to choose from.</summary>
    public bool HasDiscoveredEndpoints
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Scans connected IPv4 subnets for symbolic listeners.</summary>
    /// <returns>The discovery operation.</returns>
    private async Task DiscoverAsync()
    {
        _discovering = true;
        SelectedEndpoint = null;
        DiscoveredEndpoints = [];
        UpdateControls();
        Summary = "Searching local IPv4 networks…";
        try
        {
            var endpoints = await LanDiscovery.FindAsync(_lifetime.Token);
            if (!CanEditEndpoint)
            {
                return;
            }

            ShowDiscoveredEndpoints(endpoints);
        }
        catch (NetworkInformationException exception)
        {
            if (CanEditEndpoint)
            {
                Summary = $"Could not enumerate local network adapters. {exception.Message}";
            }
        }
        finally
        {
            _discovering = false;
            UpdateControls();
        }
    }

    /// <summary>Offers discovered hosts without implicitly trusting a certificate.</summary>
    /// <param name="endpoints">The discovered symbolic hosts.</param>
    private void ShowDiscoveredEndpoints(IPEndPoint[] endpoints)
    {
        if (endpoints.Length == 0)
        {
            Summary = "No simulator answered. Enter its IP address or DNS name to connect directly.";
            return;
        }

        DiscoveredEndpoints = endpoints;
        SelectedEndpoint = endpoints[0];
        Summary = $"Found {endpoints.Length:N0} on the local network. Enter the selected host's certificate fingerprint.";
    }
}
