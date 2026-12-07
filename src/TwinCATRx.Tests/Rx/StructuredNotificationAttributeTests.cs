// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.TwinCATRx.Tests.Rx;

/// <summary>Verifies how structured notifications retain their initial member address.</summary>
public sealed class StructuredNotificationAttributeTests
{
    /// <summary>Verifies that the effective address can be overridden after construction.</summary>
    /// <returns>A task that represents the test.</returns>
    [Test]
    public async Task MemberAddressOverridePreservesInitialMemberAddress()
    {
        const string initialAddress = "Temperature";
        StructuredNotificationAttribute attribute = new("Main.Structure", initialAddress);
        await TUnitAssert.That(attribute.MemberAddress).IsEqualTo(initialAddress);

        attribute.MemberAddress = "Pressure";

        await TUnitAssert.That(attribute.MemberAddress).IsEqualTo("Pressure");
        await TUnitAssert.That(attribute.InitialMemberAddress).IsEqualTo(initialAddress);
    }
}
