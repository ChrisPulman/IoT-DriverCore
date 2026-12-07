// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using IoT.Driver.ModbusRx.Utility;

namespace IoT.Driver.ModbusRx.UnitTests.Utility;

/// <summary>Tests the DiscriminatedUnionFixture behavior.</summary>
public class DiscriminatedUnionFixture
{
    /// <summary>Discriminateds the union create a.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DiscriminatedUnion_CreateA()
    {
        var du = DiscriminatedUnion<string, string>.CreateA("foo");
        await Assert.Equal(DiscriminatedUnionOption.A, du.Option);
        await Assert.Equal("foo", du.A);
    }

    /// <summary>Discriminateds the union create b.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DiscriminatedUnion_CreateB()
    {
        var du = DiscriminatedUnion<string, string>.CreateB("foo");
        await Assert.Equal(DiscriminatedUnionOption.B, du.Option);
        await Assert.Equal("foo", du.B);
    }

    /// <summary>Discriminateds the union allow nulls.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DiscriminatedUnion_AllowNulls()
    {
        var du = DiscriminatedUnion<object, object>.CreateB(null!);
        await Assert.Equal(DiscriminatedUnionOption.B, du.Option);
        await Assert.Null(du.B);
    }

    /// <summary>Accesses the invalid option a.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task AccessInvalidOption_A()
    {
        var du = DiscriminatedUnion<string, string>.CreateB("foo");
        _ = await Assert.Throws<InvalidOperationException>(() => du.A?.ToString());
    }

    /// <summary>Accesses the invalid option b.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task AccessInvalidOption_B()
    {
        var du = DiscriminatedUnion<string, string>.CreateA("foo");
        _ = await Assert.Throws<InvalidOperationException>(() => du.B?.ToString());
    }

    /// <summary>Discriminateds the union to string.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task DiscriminatedUnion_ToString()
    {
        var du = DiscriminatedUnion<string, string>.CreateA("foo");
        await Assert.Equal("foo", du.ToString());
    }
}
