// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Advertises an explicitly selected local symbolic endpoint to its IPv4 subnet.</summary>
/// <param name="address">The local endpoint advertised to clients.</param>
internal sealed class SymbolicDiscoveryResponder(IPAddress address) : IAsyncDisposable
{
    /// <summary>The fixed discovery UDP port.</summary>
    internal const int Port = 1104;

    /// <summary>The first multicast address octet.</summary>
    private const int MulticastOctet = 224;

    /// <summary>The maximum accepted datagram size.</summary>
    private const int DatagramBytes = 256;

    /// <summary>The socket owned by the current listener generation.</summary>
    private Socket? _socket;

    /// <summary>The completion of the receive loop.</summary>
    private Task? _receiveTask;

    /// <summary>Stops discovery and waits until it no longer sends responses.</summary>
    /// <returns>The listener cleanup operation.</returns>
    public async ValueTask DisposeAsync()
    {
        _socket?.Dispose();
        _socket = null;
        if (_receiveTask is not { } receiveTask)
        {
            return;
        }

        await receiveTask.ConfigureAwait(false);
        _receiveTask = null;
    }

    /// <summary>Checks that an active Ethernet or other IPv4 interface owns the endpoint.</summary>
    /// <param name="address">The explicit local endpoint.</param>
    /// <returns>The interface index and subnet mask.</returns>
    /// <exception cref="ArgumentException">The endpoint is not a usable local IPv4 address.</exception>
    internal static (int Index, IPAddress Mask) GetInterface(IPAddress address)
    {
        if (IsUnicast(address) && !IPAddress.IsLoopback(address))
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up)
                {
                    continue;
                }

                var properties = adapter.GetIPProperties();
                foreach (var local in properties.UnicastAddresses)
                {
                    if (local.Address.Equals(address) && local.IPv4Mask is { } mask
                        && properties.GetIPv4Properties() is { } ipv4)
                    {
                        return (ipv4.Index, mask);
                    }
                }
            }
        }

        throw new ArgumentException("Symbolic discovery requires a concrete IPv4 unicast address assigned to an active local network interface.", nameof(address));
    }

    /// <summary>Checks a source against the advertised subnet without trusting request content.</summary>
    /// <param name="local">The advertised local address.</param>
    /// <param name="mask">Its IPv4 subnet mask.</param>
    /// <param name="source">The UDP peer address.</param>
    /// <returns>Whether the source is a usable address in the subnet.</returns>
    internal static bool IsLocalPeer(IPAddress local, IPAddress mask, IPAddress source)
    {
        if (!IsUnicast(source))
        {
            return false;
        }

        var localBytes = local.GetAddressBytes();
        var maskBytes = mask.GetAddressBytes();
        var sourceBytes = source.GetAddressBytes();
        var allHostBitsSet = true;
        var allHostBitsClear = true;
        for (var index = 0; index < sourceBytes.Length; index++)
        {
            if ((localBytes[index] & maskBytes[index]) != (sourceBytes[index] & maskBytes[index]))
            {
                return false;
            }

            var hostMask = (byte)~maskBytes[index];
            allHostBitsSet &= (sourceBytes[index] & hostMask) == hostMask;
            allHostBitsClear &= (sourceBytes[index] & hostMask) == 0;
        }

        return !allHostBitsSet && !allHostBitsClear;
    }

    /// <summary>Starts discovery after the symbolic TCP port has been assigned.</summary>
    /// <param name="tcpPort">The listening symbolic TCP port.</param>
    /// <exception cref="IOException">The discovery socket cannot bind.</exception>
    internal void Start(int tcpPort)
    {
        var network = GetInterface(address);
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            socket.ExclusiveAddressUse = true;
            socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.PacketInformation, true);
            socket.Bind(new IPEndPoint(IPAddress.Any, Port));
        }
        catch (SocketException exception)
        {
            socket.Dispose();
            throw new IOException($"Symbolic discovery cannot bind fixed IPv4 UDP port {Port}. Stop the other responder or disable symbolic discovery. {exception.Message}", exception);
        }

        _socket = socket;
        var response = Encoding.ASCII.GetBytes($"MockS7Plc S7CommPlus 1 {address} {tcpPort.ToString(CultureInfo.InvariantCulture)}");
        _receiveTask = ReceiveAsync(network.Index, network.Mask, response);
    }

    /// <summary>Rejects unspecified, multicast, reserved and broadcast IPv4 addresses.</summary>
    /// <param name="value">The address to check.</param>
    /// <returns>Whether the address is IPv4 unicast.</returns>
    private static bool IsUnicast(IPAddress value) => value.AddressFamily == AddressFamily.InterNetwork
        && value.GetAddressBytes() is var bytes && bytes[0] is > 0 and < MulticastOctet;

    /// <summary>Processes only exact discovery requests from the selected interface and subnet.</summary>
    /// <param name="interfaceIndex">The selected local receive interface.</param>
    /// <param name="mask">The local subnet mask.</param>
    /// <param name="response">The advertised endpoint bytes.</param>
    /// <returns>The receive loop completion.</returns>
    private async Task ReceiveAsync(int interfaceIndex, IPAddress mask, byte[] response)
    {
        var socket = _socket!;
        var buffer = new byte[DatagramBytes];
        while (true)
        {
            try
            {
                var received = await socket.ReceiveMessageFromAsync(buffer.AsMemory(), SocketFlags.None, new IPEndPoint(IPAddress.Any, 0)).ConfigureAwait(false);
                if (received.PacketInformation.Interface == interfaceIndex
                    && received.RemoteEndPoint is IPEndPoint peer
                    && IsLocalPeer(address, mask, peer.Address)
                    && buffer.AsSpan(0, received.ReceivedBytes).SequenceEqual("MockS7Plc DISCOVER 1"u8))
                {
                    await socket.SendToAsync(response.AsMemory(), SocketFlags.None, peer).ConfigureAwait(false);
                }
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException) when (socket.SafeHandle.IsClosed)
            {
                return;
            }
            catch (SocketException)
            {
                // A malformed or unreachable UDP peer does not stop discovery for other peers.
            }
        }
    }
}
