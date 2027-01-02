// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using IoT.Driver.S7PlcRx.Simulator.Symbolic;

namespace IoT.Driver.MockS7Plc.Tests;

/// <summary>Verifies exact peer admission without connecting to a remote machine.</summary>
public sealed class SymbolicRemoteAccessPolicyTests
{
    /// <summary>The exact remote client used by the policy tests.</summary>
    private const string RemoteClient = "192.0.2.10";

    /// <summary>Existing callers retain remote access when no policy is supplied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullPolicyPreservesCompatibility()
    {
        var policy = new SymbolicRemoteAccessPolicy(null);
        await Assert.That(policy.Allows(IPAddress.Parse(RemoteClient))).IsTrue();
        await Assert.That(policy.GetAddresses()).IsNull();
    }

    /// <summary>An explicit empty policy rejects remote clients and preserves all loopback forms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyPolicyAdmitsOnlyLoopback()
    {
        var policy = new SymbolicRemoteAccessPolicy([]);
        await Assert.That(policy.Allows(IPAddress.Parse(RemoteClient))).IsFalse();
        await Assert.That(policy.Allows(IPAddress.Loopback)).IsTrue();
        await Assert.That(policy.Allows(IPAddress.IPv6Loopback)).IsTrue();
        await Assert.That(policy.Allows(IPAddress.Parse("::ffff:127.0.0.1"))).IsTrue();
    }

    /// <summary>Address normalization preserves exact equality and snapshots caller-owned arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConfiguredClientsAreExactNormalizedAndImmutable()
    {
        string[] addresses = ["::ffff:192.0.2.10", "2001:db8::10"];
        var policy = new SymbolicRemoteAccessPolicy(addresses);
        addresses[0] = "192.0.2.11";
        var snapshot = policy.GetAddresses()!;
        snapshot[0] = "192.0.2.12";
        await Assert.That(policy.Allows(IPAddress.Parse(RemoteClient))).IsTrue();
        await Assert.That(policy.Allows(IPAddress.Parse("::ffff:192.0.2.10"))).IsTrue();
        await Assert.That(policy.Allows(IPAddress.Parse("2001:db8::10"))).IsTrue();
        await Assert.That(policy.Allows(IPAddress.Parse("192.0.2.11"))).IsFalse();
        await Assert.That(policy.Allows(IPAddress.Parse("192.0.2.12"))).IsFalse();
        await Assert.That(policy.Allows(IPAddress.Parse("2001:db8::11"))).IsFalse();
    }

    /// <summary>Hostnames, subnet expressions, unspecified addresses and nonunicast addresses fail validation.</summary>
    /// <param name="address">The invalid source expression.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("localhost")]
    [Arguments("192.0.2.0/24")]
    [Arguments("0.0.0.0")]
    [Arguments("0.1.2.3")]
    [Arguments("::")]
    [Arguments("224.0.0.1")]
    [Arguments("255.255.255.255")]
    [Arguments("ff02::1")]
    [Arguments("::ffff:224.0.0.1")]
    [Arguments("127.1")]
    [Arguments("192.0.2.10 ")]
    [Arguments("fe80::1%2")]
    [Arguments("")]
    [Arguments(null)]
    public async Task InvalidSourceIsRejected(string? address) => await Assert.That(() => new SymbolicRemoteAccessPolicy([address!])).Throws<ArgumentException>();
}
