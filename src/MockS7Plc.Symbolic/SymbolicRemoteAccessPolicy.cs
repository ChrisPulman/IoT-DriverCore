// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Snapshots exact source addresses before any protocol session is admitted.</summary>
internal sealed class SymbolicRemoteAccessPolicy
{
    /// <summary>The first IPv4 multicast octet; higher values are reserved or broadcast.</summary>
    private const byte FirstMulticastOctet = 224;

    /// <summary>The normalized, detached source address set.</summary>
    private readonly HashSet<IPAddress>? _addresses;

    /// <summary>Initializes a new instance of the <see cref="SymbolicRemoteAccessPolicy"/> class.</summary>
    /// <param name="addresses">Remote source literals, or null for compatibility.</param>
    /// <exception cref="ArgumentException">An entry is not a unicast IP literal.</exception>
    internal SymbolicRemoteAccessPolicy(string[]? addresses)
    {
        if (addresses is null)
        {
            return;
        }

        _addresses = [];
        foreach (var text in addresses)
        {
            _ = _addresses.Add(ParseAddress(text));
        }
    }

    /// <summary>Returns a detached, normalized configuration snapshot.</summary>
    /// <returns>The exact source literals, or null for unrestricted admission.</returns>
    internal string[]? GetAddresses()
    {
        if (_addresses is null)
        {
            return null;
        }

        var values = new string[_addresses.Count];
        var index = 0;
        foreach (var address in _addresses)
        {
            values[index] = address.ToString();
            index++;
        }

        return values;
    }

    /// <summary>Determines whether to admit an entire read/write protocol session.</summary>
    /// <param name="address">The TCP peer source address.</param>
    /// <returns>Whether the peer is admitted.</returns>
    internal bool Allows(IPAddress address)
    {
        address = Normalize(address);
        return IPAddress.IsLoopback(address) || _addresses is null || _addresses.Contains(address);
    }

    /// <summary>Validates an individual literal.</summary>
    /// <param name="text">The requested source address.</param>
    /// <returns>The normalized source.</returns>
    /// <exception cref="ArgumentException">The text is not a unicast literal.</exception>
    private static IPAddress ParseAddress(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text != text.Trim() || text.Contains('%', StringComparison.Ordinal) || !IPAddress.TryParse(text, out var address))
        {
            throw new ArgumentException("Use exact unicast IP address literals for symbolic remote clients.", nameof(text));
        }

        address = Normalize(address);
        ValidateUnicast(address);
        ValidateIpv4Text(text, address);
        return address;
    }

    /// <summary>Rejects noncanonical shorthand IPv4 expressions.</summary>
    /// <param name="text">The literal.</param>
    /// <param name="address">The normalized address.</param>
    /// <exception cref="ArgumentException">The IPv4 literal is shorthand.</exception>
    private static void ValidateIpv4Text(string text, IPAddress address)
    {
        if (address.AddressFamily == AddressFamily.InterNetwork && !text.Contains(':', StringComparison.Ordinal) && text != address.ToString())
        {
            throw new ArgumentException("Use four decimal octets for IPv4 source addresses.", nameof(text));
        }
    }

    /// <summary>Rejects unspecified and nonunicast source addresses.</summary>
    /// <param name="address">The normalized address.</param>
    /// <exception cref="ArgumentException">The address cannot identify a unicast peer.</exception>
    private static void ValidateUnicast(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        if (address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.IsIPv6Multicast
            || (address.AddressFamily == AddressFamily.InterNetwork && (bytes[0] == 0 || bytes[0] >= FirstMulticastOctet)))
        {
            throw new ArgumentException("Use unicast source addresses, excluding unspecified, multicast, and broadcast addresses.", nameof(address));
        }
    }

    /// <summary>Converts dual-stack IPv4 peers to their ordinary IPv4 identity.</summary>
    /// <param name="address">The source address.</param>
    /// <returns>The address used for exact equality.</returns>
    private static IPAddress Normalize(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
