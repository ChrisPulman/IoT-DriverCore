// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using IoT.Driver.S7PlcRx.Simulator;

namespace IoT.Driver.MockS7Plc.Tests;

/// <summary>Verifies discovery scope without transmitting LAN traffic.</summary>
public sealed class SymbolicDiscoveryResponderTests
{
    /// <summary>Only usable source addresses on the selected subnet can receive replies.</summary>
    /// <param name="source">The discovery peer.</param>
    /// <param name="expected">Whether the peer belongs to the usable subnet.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments("192.0.2.11", true)]
    [Arguments("192.0.2.10", true)]
    [Arguments("192.0.3.11", false)]
    [Arguments("192.0.2.0", false)]
    [Arguments("192.0.2.255", false)]
    [Arguments("0.0.0.0", false)]
    [Arguments("224.0.0.1", false)]
    [Arguments("255.255.255.255", false)]
    [Arguments("::ffff:192.0.2.11", false)]
    [Arguments("::1", false)]
    public async Task PeersMustBelongToLocalSubnet(string source, bool expected) =>
        await Assert.That(SymbolicDiscoveryResponder.IsLocalPeer(
            IPAddress.Parse("192.0.2.10"),
            IPAddress.Parse("255.255.255.0"),
            IPAddress.Parse(source))).IsEqualTo(expected);

    /// <summary>Discovery rejects unspecified, loopback and non-IPv4 bind addresses.</summary>
    /// <param name="address">The invalid advertisement endpoint.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments("0.0.0.0")]
    [Arguments("127.0.0.1")]
    [Arguments("224.0.0.1")]
    [Arguments("255.255.255.255")]
    [Arguments("::")]
    [Arguments("::1")]
    [Arguments("::ffff:192.0.2.10")]
    public async Task AdvertisementRequiresLocalIpv4Unicast(string address) =>
        await Assert.That(() => SymbolicDiscoveryResponder.GetInterface(IPAddress.Parse(address))).Throws<ArgumentException>();
}
