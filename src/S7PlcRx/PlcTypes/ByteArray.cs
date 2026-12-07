// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.PlcTypes;
#else
namespace IoT.Driver.S7PlcRx.PlcTypes;
#endif

/// <summary>Provides a growable pooled byte buffer.</summary>
/// <param name="size">The initial capacity of the internal buffer, in bytes. Must be greater than zero.</param>
/// <remarks>The buffer automatically grows as data is added. The internal array is rented from the shared array
/// pool and returned when disposed. This class is not thread-safe.</remarks>
[System.Diagnostics.DebuggerDisplay("ByteArray: {Span}")]
public class ByteArray(int size) : IDisposable
{
    /// <summary>The initial capacity used by the parameterless constructor.</summary>
    private const int DefaultCapacity = 32;

    /// <summary>The factor by which the pooled buffer grows.</summary>
    private const int GrowthFactor = 2;

    /// <summary>Stores the b uf f e r used by this instance.</summary>
    private byte[] _buffer = ArrayPool<byte>.Shared.Rent(size);

    /// <summary>Stores the p os it i o n used by this instance.</summary>
    private int _position;

    /// <summary>Stores the d is po s e d used by this instance.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="ByteArray"/> class.</summary>
    /// <remarks>This constructor is useful when the required initial capacity is not known in advance. The
    /// internal buffer will automatically expand as needed when additional bytes are added.</remarks>
    public ByteArray()
        : this(DefaultCapacity)
    {
    }

    /// <summary>Gets the current data as a span.</summary>
    /// <value>The current data as a span.</value>
    public ReadOnlySpan<byte> Span => _buffer.AsSpan(0, _position);

    /// <summary>Gets the current data as memory.</summary>
    /// <value>The current data as memory.</value>
    public ReadOnlyMemory<byte> Memory => _buffer.AsMemory(0, _position);

    /// <summary>Gets the current position (length of data).</summary>
    public int Length => _position;

    /// <summary>Copies the current data to a new array.</summary>
    /// <returns>A new array containing the current data.</returns>
    /// <remarks>Use <see cref="Span"/> or <see cref="Memory"/> when a non-copying read-only view is sufficient.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte[] ToArray() => Span.ToArray();

    /// <summary>Adds a byte value to the end of the buffer.</summary>
    /// <param name="item">The byte value to add to the buffer.</param>
    public void Add(byte item)
    {
        EnsureCapacity(_position + 1);
        _buffer[_position] = item;
        _position++;
    }

    /// <summary>Adds the specified sequence of bytes to the buffer.</summary>
    /// <param name="items">A read-only span containing the bytes to add. If empty, no action is taken.</param>
    /// <remarks>The buffer is automatically resized if necessary to accommodate the new items. The method
    /// does not throw an exception if the span is empty; in that case, the buffer remains unchanged.</remarks>
    public void Add(ReadOnlySpan<byte> items)
    {
        if (items.IsEmpty)
        {
            return;
        }

        EnsureCapacity(_position + items.Length);
        items.CopyTo(_buffer.AsSpan(_position));
        _position += items.Length;
    }

    /// <summary>Adds the specified array of bytes to the collection.</summary>
    /// <param name="items">An array of bytes to add. Cannot be null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(byte[] items) => Add(items.AsSpan());

    /// <summary>Adds the contents of the specified <see cref="ByteArray"/> to the collection.</summary>
    /// <param name="byteArray">The <see cref="ByteArray"/> instance whose contents will be added. Cannot be
    /// null.</param>
    public void Add(ByteArray byteArray)
    {
        Guard.NotNull(byteArray, nameof(byteArray));

        Add(byteArray.Span);
    }

    /// <summary>Resets the current position to the beginning.</summary>
    public void Clear() => _position = 0;

    /// <summary>Attempts to copy the written bytes to the specified destination buffer.</summary>
    /// <param name="destination">The buffer to which the written bytes will be copied. Must have a length
    /// greater than or equal to the number of
    /// bytes written.</param>
    /// <returns>true if the copy operation succeeds; otherwise, false.</returns>
    /// <remarks>No data is copied if the destination buffer is too small. The method does not modify the
    /// destination buffer if it returns false.</remarks>
    public bool TryCopyTo(Span<byte> destination)
    {
        if (destination.Length < _position)
        {
            return false;
        }

        Span.CopyTo(destination);
        return true;
    }

    /// <summary>Releases resources used by this instance.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
    /// <param name="disposing">
    /// <c>true</c> to release both managed and unmanaged resources; <c>false</c> to release
    /// only unmanaged resources.
    /// </param>
    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (!disposing || _buffer is null)
        {
            return;
        }

        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = null!;
    }

    /// <summary>Ensures the internal buffer has the requested capacity.</summary>
    /// <param name="required">The minimum required capacity of the internal buffer. Must be greater than zero.</param>
    /// <remarks>If the current buffer is smaller than the required capacity, a larger buffer is allocated and
    /// existing data is copied to it. The previous buffer is returned to the shared array pool. This method is intended
    /// for internal use to optimize buffer management and reduce allocations.</remarks>
    private void EnsureCapacity(int required)
    {
        if (required <= _buffer.Length)
        {
            return;
        }

        var newCapacity = Math.Max(required, _buffer.Length * GrowthFactor);
        var newBuffer = ArrayPool<byte>.Shared.Rent(newCapacity);

        _buffer.AsSpan(0, _position).CopyTo(newBuffer);
        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = newBuffer;
    }
}
