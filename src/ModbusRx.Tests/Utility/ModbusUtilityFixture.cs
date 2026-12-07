// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.CompilerServices;
using IoT.Driver.ModbusRx.Utility;

namespace IoT.Driver.ModbusRx.UnitTests.Utility;

/// <summary>Tests the ModbusUtilityFixture behavior.</summary>
public class ModbusUtilityFixture
{
    /// <summary>Gets the ASCII bytes from empty.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task GetAsciiBytesFromEmpty()
    {
        byte[] emptyBytes = [];
        ushort[] emptyRegisters = [];
        await Assert.Equal(emptyBytes, ModbusUtility.GetAsciiBytes(emptyBytes));
        await Assert.Equal(emptyBytes, ModbusUtility.GetAsciiBytes(emptyRegisters));
    }

    /// <summary>Gets the ASCII bytes from bytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task GetAsciiBytesFromBytes()
    {
        byte[] buf =
        {
            2,
            5,
        };
        byte[] expectedResult =
        {
            48,
            50,
            48,
            53,
        };
        var result = ModbusUtility.GetAsciiBytes(buf);
        await Assert.Equal(expectedResult, result);
    }

    /// <summary>Gets the ASCII bytes from ushorts.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task GetAsciiBytesFromUshorts()
    {
        ushort[] buf =
        {
            300,
            400,
        };
        byte[] expectedResult =
        {
            48,
            49,
            50,
            67,
            48,
            49,
            57,
            48,
        };
        var result = ModbusUtility.GetAsciiBytes(buf);
        await Assert.Equal(expectedResult, result);
    }

    /// <summary>Hexadecimals to bytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task HexToBytes() => Assert.Equal([Num.Value255], ModbusUtility.HexToBytes("FF"));

    /// <summary>Hexadecimals to bytes2.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task HexToBytes2() => Assert.Equal([Num.Value204, Num.Value255], ModbusUtility.HexToBytes("CCFF"));

    /// <summary>Hexadecimals to bytes empty.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task HexToBytesEmpty() => Assert.Equal([], ModbusUtility.HexToBytes(string.Empty));

    /// <summary>Hexadecimals to bytes null.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task HexToBytesNull() => await Assert.Throws<ArgumentNullException>(static () => ModbusUtility.HexToBytes(null!));

    /// <summary>Hexadecimals to bytes odd.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task HexToBytesOdd() => await Assert.Throws<FormatException>(static () => ModbusUtility.HexToBytes("CCF"));

    /// <summary>Calculates the CRC.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CalculateCrc()
    {
        var result = ModbusUtility.CalculateCrc([1, 1]);
        await Assert.Equal([Num.Value193, Num.Value224], result);
    }

    /// <summary>Calculates the CRC2.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task CalculateCrc2()
    {
        var result = ModbusUtility.CalculateCrc([Num.Value2, 1, Num.Value5, 0]);
        await Assert.Equal([Num.Value83, Num.Value12], result);
    }

    /// <summary>Calculates the CRC empty.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task CalculateCrcEmpty() => Assert.Equal([Num.Value255, Num.Value255], ModbusUtility.CalculateCrc([]));

    /// <summary>Calculates the CRC null.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CalculateCrcNull() => await Assert.Throws<ArgumentNullException>(static () => ModbusUtility.CalculateCrc(null!));

    /// <summary>Calculates the LRC.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task CalculateLrc() => Assert.Equal(Num.Value243, ModbusUtility.CalculateLrc([1, 1, 0, 1, 0, Num.Value10]));

    /// <summary>Calculates the LRC2.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public Task CalculateLrc2()
    {
        // : 02 01 0000 0001 FC
        return Assert.Equal(Num.Value252, ModbusUtility.CalculateLrc([Num.Value2, 1, 0, 0, 0, 1]));
    }

    /// <summary>Calculates the LRC null.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task CalculateLrcNull() => await Assert.Throws<ArgumentNullException>(static () => ModbusUtility.CalculateLrc(null!));

    /// <summary>Calculates the LRC empty.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task CalculateLrcEmpty() => Assert.Equal(0, ModbusUtility.CalculateLrc([]));

    /// <summary>Networks the bytes to host u int16.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task NetworkBytesToHostUInt16() => Assert.Equal(
        [1, Num.Value2],
        ModbusUtility.NetworkBytesToHostUInt16([0, 1, 0, Num.Value2]));

    /// <summary>Networks the bytes to host u int16 null.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task NetworkBytesToHostUInt16Null() =>
        await Assert.Throws<ArgumentNullException>(static () => ModbusUtility.NetworkBytesToHostUInt16(null!));

    /// <summary>Networks the bytes to host u int16 odd number of bytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public async Task NetworkBytesToHostUInt16OddNumberOfBytes() => await Assert.Throws<FormatException>(static () => ModbusUtility.NetworkBytesToHostUInt16([1]));

    /// <summary>Networks the bytes to host u int16 empty bytes.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [TUnit.Core.Test]
    public Task NetworkBytesToHostUInt16EmptyBytes() => Assert.Equal([], ModbusUtility.NetworkBytesToHostUInt16([]));

    /// <summary>Gets the double.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task GetDouble()
    {
        await Assert.Equal(0.0, ModbusUtility.GetDouble(0, 0, 0, 0));
        await Assert.Equal(1.0, ModbusUtility.GetDouble(Num.Value16368, 0, 0, 0));
        await Assert.Equal(
            Math.PI,
            ModbusUtility.GetDouble(Num.Value16393, Num.Value8699, Num.Value21572, Num.Value11544));
        await Assert.Equal(
            Num.Value500Point625,
            ModbusUtility.GetDouble(Num.Value16511, Num.Value18944, 0, 0));
    }

    /// <summary>Gets the single.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task GetSingle()
    {
        await Assert.Equal(0F, ModbusUtility.GetSingle(0, 0));
        await Assert.Equal(1F, ModbusUtility.GetSingle(Num.Value16256, 0));
        await Assert.Equal(
            Num.Value9999999Single,
            ModbusUtility.GetSingle(Num.Value19224, Num.Value38527));
        await Assert.Equal(
            Num.Value500Point625Single,
            ModbusUtility.GetSingle(Num.Value17402, Num.Value20480));
    }

    /// <summary>Gets the u int32.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TUnit.Core.Test]
    public async Task GetUInt32()
    {
        await Assert.Equal(0U, ModbusUtility.GetUInt32(0, 0));
        await Assert.Equal(1U, ModbusUtility.GetUInt32(0, 1));
        await Assert.Equal(Num.Value45Unsigned, ModbusUtility.GetUInt32(0, Num.Value45));
        await Assert.Equal(Num.Value65536Unsigned, ModbusUtility.GetUInt32(1, 0));
    }
}
