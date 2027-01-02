// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Finds opt-in Mock S7 symbolic listeners on directly connected IPv4 subnets.</summary>
internal static class LanDiscovery
{
    /// <summary>The fixed discovery UDP port.</summary>
    private const int Port = 1104;

    /// <summary>The advertised address and TCP port.</summary>
    private const int EndpointFieldCount = 2;

    /// <summary>The exact response prefix shared by Mock S7 hosts.</summary>
    private const string ResponsePrefix = "MockS7Plc S7CommPlus 1 ";

    /// <summary>The time available for LAN responses.</summary>
    private static readonly TimeSpan SearchDuration = TimeSpan.FromSeconds(2);

    /// <summary>Sends a discovery datagram from each active IPv4 subnet.</summary>
    /// <param name="cancellationToken">The owning profile's lifetime.</param>
    /// <returns>Deduplicated symbolic endpoints advertised by local hosts.</returns>
    internal static async Task<IPEndPoint[]> FindAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SearchDuration);
        var probes = new List<Task<HashSet<IPEndPoint>>>();
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            foreach (var local in adapter.GetIPProperties().UnicastAddresses)
            {
                if (local.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(local.Address) && local.IPv4Mask is { } mask)
                {
                    probes.Add(ProbeAsync(local.Address, mask, timeout.Token));
                }
            }
        }

        var endpoints = new HashSet<IPEndPoint>();
        foreach (var response in await Task.WhenAll(probes).ConfigureAwait(false))
        {
            endpoints.UnionWith(response);
        }

        var result = new IPEndPoint[endpoints.Count];
        endpoints.CopyTo(result);
        Array.Sort(result, static (first, second) => string.CompareOrdinal(first.ToString(), second.ToString()));
        return result;
    }

    /// <summary>Collects replies to one interface's subnet broadcast.</summary>
    /// <param name="local">The sender's local IPv4 address.</param>
    /// <param name="mask">The local subnet mask.</param>
    /// <param name="token">The search deadline.</param>
    /// <returns>The advertised endpoint set.</returns>
    private static async Task<HashSet<IPEndPoint>> ProbeAsync(IPAddress local, IPAddress mask, CancellationToken token)
    {
        var result = new HashSet<IPEndPoint>();
        try
        {
            using var socket = new UdpClient(new IPEndPoint(local, 0)) { EnableBroadcast = true };
            var broadcast = local.GetAddressBytes();
            var maskBytes = mask.GetAddressBytes();
            for (var index = 0; index < broadcast.Length; index++)
            {
                broadcast[index] |= (byte)~maskBytes[index];
            }

            _ = await socket.SendAsync("MockS7Plc DISCOVER 1"u8.ToArray(), new(new IPAddress(broadcast), Port), token).ConfigureAwait(false);
            while (!token.IsCancellationRequested)
            {
                var reply = await socket.ReceiveAsync(token).ConfigureAwait(false);
                if (ReadEndpoint(reply) is { } endpoint)
                {
                    _ = result.Add(endpoint);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (SocketException)
        {
            // Other active interfaces can still return results if this one disconnects.
        }

        return result;
    }

    /// <summary>Validates that the response advertises its own IPv4 sender and a usable TCP port.</summary>
    /// <param name="reply">The received UDP response.</param>
    /// <returns>The advertised endpoint, or null for another datagram.</returns>
    private static IPEndPoint? ReadEndpoint(UdpReceiveResult reply)
    {
        var message = Encoding.ASCII.GetString(reply.Buffer);
        if (reply.RemoteEndPoint.Port != Port || !message.StartsWith(ResponsePrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var fields = message[ResponsePrefix.Length..].Split(' ', EndpointFieldCount);
        return fields.Length == EndpointFieldCount && string.Equals(fields[0], reply.RemoteEndPoint.Address.ToString(), StringComparison.Ordinal)
            && ushort.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port != 0
            ? new(reply.RemoteEndPoint.Address, port)
            : null;
    }
}
