// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.S7PlcRx.Mock;

/// <summary>Provides deterministic, byte-addressable S7 memory.</summary>
[System.Diagnostics.DebuggerDisplay("ManagedS7Memory: {_syncRoot}")]
public sealed class ManagedS7Memory
{
    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Synchronizes memory access and registration.</summary>
#if NET9_0_OR_GREATER
    private readonly Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif

    /// <summary>Stores registered memory areas.</summary>
    private readonly Dictionary<(S7MemoryArea Area, ushort DbNumber), byte[]> _areas = [];

    /// <summary>Occurs after bytes are written.</summary>
    public event EventHandler<S7MemoryChangedEventArgs>? Changed;

    /// <summary>Registers an existing buffer as a memory area.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="buffer">The backing buffer.</param>
    /// <exception cref="ArgumentNullException">Thrown when <c>buffer is null</c>.</exception>
    public void Register(S7MemoryArea area, ushort dbNumber, byte[] buffer)
    {
#if NET8_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(buffer);
#else
        if (buffer is null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }
#endif

        lock (_syncRoot)
        {
            _areas[(area, NormalizeDbNumber(area, dbNumber))] = buffer;
        }
    }

    /// <summary>Creates and registers a memory area.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="size">The size in bytes.</param>
    /// <returns>The registered buffer.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>size &lt;= 0</c>.</exception>
    public byte[] Register(S7MemoryArea area, ushort dbNumber, int size)
    {
#if NET8_0_OR_GREATER
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
#else
        if (size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }
#endif

        var buffer = new byte[size];
        Register(area, dbNumber, buffer);
        return buffer;
    }

    /// <summary>Removes a registered memory area.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <returns><see langword="true"/> when an area was removed.</returns>
    public bool Unregister(S7MemoryArea area, ushort dbNumber)
    {
        lock (_syncRoot)
        {
            return _areas.Remove((area, NormalizeDbNumber(area, dbNumber)));
        }
    }

    /// <summary>Gets a registered backing buffer.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <returns>The backing buffer.</returns>
    /// <exception cref="KeyNotFoundException">The requested operation is invalid.</exception>
    public byte[] GetBuffer(S7MemoryArea area, ushort dbNumber)
    {
        lock (_syncRoot)
        {
            return _areas.TryGetValue((area, NormalizeDbNumber(area, dbNumber)), out var buffer)
                ? buffer
                : throw new KeyNotFoundException($"S7 area {area}, DB {dbNumber} is not registered.");
        }
    }

    /// <summary>Reads a byte range.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>A copy of the requested bytes.</returns>
    public byte[] Read(S7MemoryArea area, ushort dbNumber, int offset, int length)
    {
        lock (_syncRoot)
        {
            var buffer = GetBufferCore(area, dbNumber);
            ValidateRange(buffer, offset, length);
            var result = new byte[length];
            Buffer.BlockCopy(buffer, offset, result, 0, length);
            return result;
        }
    }

    /// <summary>Writes a byte range.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="data">The bytes to write.</param>
    /// <exception cref="ArgumentNullException">Thrown when <c>data is null</c>.</exception>
    public void Write(S7MemoryArea area, ushort dbNumber, int offset, byte[] data)
    {
#if NET8_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(data);
#else
        if (data is null)
        {
            throw new ArgumentNullException(nameof(data));
        }
#endif

        var changed = Changed;
        byte[]? snapshot = null;
        lock (_syncRoot)
        {
            var buffer = GetBufferCore(area, dbNumber);
            ValidateRange(buffer, offset, data.Length);
            Buffer.BlockCopy(data, 0, buffer, offset, data.Length);
            if (changed is not null)
            {
                snapshot = (byte[])data.Clone();
            }
        }

        if (changed is not null && snapshot is not null)
        {
            changed(this, new(area, NormalizeDbNumber(area, dbNumber), offset, snapshot));
        }
    }

    /// <summary>Reads packed bits under the memory lock.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="bitOffset">The bit address.</param>
    /// <param name="count">The bit count.</param>
    /// <returns>The packed bit values.</returns>
    internal byte[] ReadBits(S7MemoryArea area, ushort dbNumber, int bitOffset, int count)
    {
        lock (_syncRoot)
        {
            var buffer = GetBufferCore(area, dbNumber);
            ValidateRange(buffer, bitOffset / BitsPerByte, ((bitOffset % BitsPerByte) + count + (BitsPerByte - 1)) / BitsPerByte);
            var result = new byte[(count + (BitsPerByte - 1)) / BitsPerByte];
            for (var index = 0; index < count; index++)
            {
                if ((buffer[(bitOffset + index) / BitsPerByte] & (1 << ((bitOffset + index) % BitsPerByte))) != 0)
                {
                    result[index / BitsPerByte] |= (byte)(1 << (index % BitsPerByte));
                }
            }

            return result;
        }
    }

    /// <summary>Writes packed bits atomically while preserving neighboring bits.</summary>
    /// <param name="area">The area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <param name="bitOffset">The bit address.</param>
    /// <param name="count">The bit count.</param>
    /// <param name="data">The packed bit values.</param>
    internal void WriteBits(S7MemoryArea area, ushort dbNumber, int bitOffset, int count, byte[] data)
    {
        var changed = Changed;
        byte[]? snapshot = null;
        var offset = bitOffset / BitsPerByte;
        lock (_syncRoot)
        {
            var buffer = GetBufferCore(area, dbNumber);
            var length = ((bitOffset % BitsPerByte) + count + (BitsPerByte - 1)) / BitsPerByte;
            ValidateRange(buffer, offset, length);
            for (var index = 0; index < count; index++)
            {
                var mask = (byte)(1 << ((bitOffset + index) % BitsPerByte));
                var target = (bitOffset + index) / BitsPerByte;
                buffer[target] = (data[index / BitsPerByte] & (1 << (index % BitsPerByte))) != 0
                    ? (byte)(buffer[target] | mask)
                    : (byte)(buffer[target] & ~mask);
            }

            if (changed is not null)
            {
                snapshot = new byte[length];
                Buffer.BlockCopy(buffer, offset, snapshot, 0, length);
            }
        }

        if (changed is not null && snapshot is not null)
        {
            changed(this, new(area, NormalizeDbNumber(area, dbNumber), offset, snapshot));
        }
    }

    /// <summary>Normalizes non-DB area numbers to zero.</summary>
    /// <param name="area">The S7 memory area.</param>
    /// <param name="dbNumber">The requested DB number.</param>
    /// <returns>The DB number used to address the backing store.</returns>
    private static ushort NormalizeDbNumber(S7MemoryArea area, ushort dbNumber) =>
        area == S7MemoryArea.DataBlock ? dbNumber : (ushort)0;

    /// <summary>Validates a byte range.</summary>
    /// <param name="buffer">The registered backing buffer.</param>
    /// <param name="offset">The requested byte offset.</param>
    /// <param name="length">The requested byte count.</param>
    /// <exception cref="ArgumentOutOfRangeException">The requested operation is invalid.</exception>
    private static void ValidateRange(byte[] buffer, int offset, int length)
    {
        if (offset >= 0 && length >= 0 && offset <= buffer.Length - length)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(offset), "The requested range is outside the S7 area.");
    }

    /// <summary>Gets a registered buffer without taking the lock.</summary>
    /// <param name="area">The S7 memory area.</param>
    /// <param name="dbNumber">The DB number.</param>
    /// <returns>The registered backing buffer.</returns>
    /// <exception cref="KeyNotFoundException">The requested operation is invalid.</exception>
    private byte[] GetBufferCore(S7MemoryArea area, ushort dbNumber) =>
        _areas.TryGetValue((area, NormalizeDbNumber(area, dbNumber)), out var buffer)
            ? buffer
            : throw new KeyNotFoundException($"S7 area {area}, DB {dbNumber} is not registered.");
}
