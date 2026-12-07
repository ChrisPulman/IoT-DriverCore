// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.PlcTypes;
#else
namespace IoT.Driver.S7PlcRx.PlcTypes;
#endif

/// <summary>Provides binary and numeric conversion helpers.</summary>
internal static class ConversionExtensions
{
    /// <summary>Defines the highest zero-based bit index in a byte.</summary>
    private const int MaximumBitIndex = 7;

    /// <summary>Defines the number of bits in a signed short.</summary>
    private const int ShortBitCount = 16;

    /// <summary>Defines the radix used for binary conversion.</summary>
    private const int BinaryRadix = 2;

    /// <summary>Extension members for <c>byte</c>.</summary>
    /// <param name="data">The data.</param>
    extension(byte data)
    {
        /// <summary>Determines whether the specified bit is set in a byte.</summary>
        /// <param name="bitPosition">The zero-based position of the bit to check.</param>
        /// <returns>Whether the specified bit is set.</returns>
        internal bool SelectBit(int bitPosition) => (data & (1 << bitPosition)) != 0;
    }

    /// <summary>Extension members for <c>float</c>.</summary>
    /// <param name="input">The input.</param>
    extension(float input)
    {
        /// <summary>Reinterprets a single-precision value as an unsigned integer.</summary>
        /// <returns>The corresponding unsigned integer.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal uint ConvertToUInt() => DWord.FromByteArray(LReal.ToByteArray(input));
    }

    /// <summary>Extension members for <c>int</c>.</summary>
    /// <param name="input">The input.</param>
    extension(int input)
    {
        /// <summary>Converts a signed integer to its unsigned representation.</summary>
        /// <returns>The corresponding unsigned value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal uint ConvertToUInt() => uint.Parse(input.ToString("X"), NumberStyles.HexNumber);
    }

    /// <summary>Extension members for <c>short</c>.</summary>
    /// <param name="input">The input.</param>
    extension(short input)
    {
        /// <summary>Converts a signed short to its unsigned representation.</summary>
        /// <returns>The corresponding unsigned value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ushort ConvertToUshort() => ushort.Parse(input.ToString("X"), NumberStyles.HexNumber);

        /// <summary>Converts a signed short to a 16-character binary string.</summary>
        /// <returns>The binary representation.</returns>
        internal string ValToBinString()
        {
            var longValue = (long)input;
            var text = new StringBuilder(ShortBitCount);
            for (var bit = 15; bit >= 0; bit--)
            {
                _ = text.Append((longValue & (long)Math.Pow(BinaryRadix, bit)) > 0 ? '1' : '0');
            }

            return text.ToString();
        }
    }

    /// <summary>Extension members for <c>string</c>.</summary>
    /// <param name="text">The text.</param>
    extension(string text)
    {
        /// <summary>Converts a binary string to a signed integer.</summary>
        /// <returns>The converted integer.</returns>
        internal int BinStringToInt32()
        {
            var result = 0;
            foreach (var character in text)
            {
                result = (result << 1) | (character == '1' ? 1 : 0);
            }

            return result;
        }

        /// <summary>Converts an eight-character binary string to a byte.</summary>
        /// <returns>The converted byte, or <see langword="null"/> when the length is invalid.</returns>
        internal byte? BinStringToByte() =>
            text.Length == 8 ? (byte)BinStringToInt32(text) : null;
    }

    /// <summary>Extension members for <c>uint</c>.</summary>
    /// <param name="input">The input.</param>
    extension(uint input)
    {
        /// <summary>Reinterprets an unsigned integer as a double-precision value.</summary>
        /// <returns>The corresponding floating-point value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal double ConvertToDouble() => LReal.FromByteArray(DWord.ToByteArray(input));

        /// <summary>Reinterprets an unsigned integer as a single-precision value.</summary>
        /// <returns>The corresponding floating-point value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal float ConvertToFloat() => Real.FromByteArray(DWord.ToByteArray(input));

        /// <summary>Converts an unsigned integer to its signed representation.</summary>
        /// <returns>The corresponding signed value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int ConvertToInt() => int.Parse(input.ToString("X"), NumberStyles.HexNumber);
    }

    /// <summary>Extension members for <c>ushort</c>.</summary>
    /// <param name="input">The input.</param>
    extension(ushort input)
    {
        /// <summary>Converts an unsigned short to its signed representation.</summary>
        /// <returns>The corresponding signed value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal short ConvertToShort() => short.Parse(input.ToString("X"), NumberStyles.HexNumber);
    }

    /// <summary>Sets a bit in a byte.</summary>
    /// <param name="data">The byte to modify.</param>
    /// <param name="index">The zero-based bit index.</param>
    /// <param name="value">The bit value.</param>
    internal static void SetBit(ref byte data, int index, bool value)
    {
        if ((uint)index > MaximumBitIndex)
        {
            return;
        }

        if (value)
        {
            data |= (byte)(1 << index);
            return;
        }

        data &= (byte)~(1 << index);
    }
}
